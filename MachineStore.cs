using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.Json;
using BepInEx;
using HarmonyLib;

// Additive sidecars. All hooks observe only. Never assign to game fields or save objects.
// ComputerSave/PartInstance pointers are scoped to a single load, never written to disk.
internal sealed class MachineStore : IDisposable {
    const int Limit=1048576;
    static readonly object Gate=new();
    static Action<string> write;
    static bool hooked;
    static int generation;
    static string root;
    // PCBS2's m_lastSaveTime can contain only a calendar date. Refuse stale
    // associations even after a same-day external replacement of a save slot.
    // Game archives are opened read-only, pre/post write and at load only.
    static string Archive(SaveGameHeader h){
        string n=h?.m_saveName;
        if(string.IsNullOrWhiteSpace(n)||n!=Path.GetFileName(n)||n.IndexOfAny(Path.GetInvalidFileNameChars())>=0)return null;
        string path=Path.Combine(Paths.GameRootPath,"Saves",n+".binary.zip");
        var fi=new FileInfo(path);
        if(!fi.Exists)return "";
        if(fi.Length<22||fi.Length>128L*1024*1024||(fi.Attributes&FileAttributes.ReparsePoint)!=0)return null;
        using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,64*1024,FileOptions.SequentialScan);
        using var digest=SHA256.Create();
        var sha=Convert.ToHexString(digest.ComputeHash(stream));
        var check=new FileInfo(path);
        if(!check.Exists||check.Length!=fi.Length||fi.LastWriteTimeUtc!=check.LastWriteTimeUtc)return null;
        return sha;
    }
    sealed class Ticket {
        public string original,name;
        public SaveGame save;
        public SaveGameHeader header;
    }
    static Ticket writing;
    static readonly Dictionary<int,(Case owner,Packet p)> owners=new();
    static int errors;
    static void Log(string s){try{write?.Invoke("[Auto] "+s);}catch{}}
    static void Error(Exception e){if(errors++<10)Log("skip / "+e.GetType().Name);}
    static string Hash(string s)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)));
    static string Fields(params object[] values)=>Hash(JsonSerializer.Serialize(values));

    sealed class Entry {
        public string Fingerprint{get;set;}
        public string Settings{get;set;}
    }
    // Each slot belongs to one exact snapshot. A newly saved snapshot rewrites all
    // slot associations from the live computer objects, including when PCs moved.
    sealed class Packet {
        public string json;
        public int age=generation;
        public bool blocked;
    }
    sealed class Snapshot {
        public string file;
        public Dictionary<string,Entry> rows=new();
        public Dictionary<Packet,string> slots=new();
        public void Add(string slot,string fingerprint,Packet p){
            if(slots.ContainsKey(p)){p.blocked=true;return;}
            slots.Add(p,slot);
            rows.Add(slot,new Entry{Fingerprint=fingerprint,Settings=p.json});
        }
        public bool Flush(){
            bool used=false;
            foreach(var kv in slots){
                var v=kv.Key;
                rows[kv.Value].Settings=v.blocked?null:v.json;
                if(rows[kv.Value].Settings!=null)used=true;
            }
            if(!used&&!File.Exists(file))return false;
            byte[] data=JsonSerializer.SerializeToUtf8Bytes(rows);
            if(data.Length>16*Limit)throw new InvalidDataException();
            Directory.CreateDirectory(root);
            string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{File.WriteAllBytes(tmp,data);File.Move(tmp,file,true);}
            finally{try{if(File.Exists(tmp))File.Delete(tmp);}catch{}}
            return true;
        }
    }
    static Snapshot active;
    // Retain live wrappers while keyed by their managed IL2CPP object addresses.
    // A bounded map trades a missed old alias for avoiding native address reuse.
    static Dictionary<IntPtr,(ComputerSave hold,Packet p)> computers=new();
    static Dictionary<IntPtr,(PartInstance hold,Packet p)> cases=new();
    static Dictionary<int,(Case owner,Packet p)> spawning=new();
    static Packet Lookup(ComputerSave pc){
        if(pc==null)return null;
        if(computers.TryGetValue(pc.Pointer,out var a))return a.p;
        var part=pc.caseID;
        return part!=null&&cases.TryGetValue(part.Pointer,out var b)?b.p:null;
    }
    static void Remember(ComputerSave pc,Packet p){
        if(pc==null||p==null)return;
        if(computers.Count>=384&&!computers.ContainsKey(pc.Pointer))computers.Remove(First(computers));
        computers[pc.Pointer]=(pc,p);
        var c=pc.caseID;
        if(c==null)return;
        if(cases.Count>=256&&!cases.ContainsKey(c.Pointer))cases.Remove(First(cases));
        if(cases.TryGetValue(c.Pointer,out var old)&&old.p!=p){old.p.blocked=p.blocked=true;return;}
        cases[c.Pointer]=(c,p);
    }
    static IntPtr First<T>(Dictionary<IntPtr,T> map){foreach(var key in map.Keys)return key;return IntPtr.Zero;}
    static void Clear(){generation++;active=null;writing=null;owners.Clear();computers.Clear();cases.Clear();spawning.Clear();}
    public static void Reset(){lock(Gate){Clear();write=null;hooked=false;errors=0;}}
    static IEnumerable<(string,ComputerSave)> All(SaveGame s){
        var b=s.computersOnBenches;
        if(b!=null)for(int i=0;i<b.Count;i++)yield return ("B"+i,b[i]);
        var t=s.computersInStorage;
        if(t!=null)for(int i=0;i<t.Count;i++)yield return ("S"+i,t[i]);
        yield return ("H",s.carryingComputer);
    }
    static Snapshot SnapshotFor(SaveGame s,SaveGameHeader h,bool loading,string digest){
        if(s==null||h==null||string.IsNullOrWhiteSpace(h.m_saveName)||string.IsNullOrEmpty(digest))return null;
        // Header fields scope the save. This hash is not a hardware ID.
        string scope=Fields("profile3",h.m_p,(int)h.m_gameMode,h.m_saveName,h.m_scene);
        string path=Path.Combine(root,scope+".json");
        var snap=new Snapshot{file=path};
        Dictionary<string,Entry> prior=null;
        if(loading&&File.Exists(path))try{
            if(new FileInfo(path).Length>16*Limit)throw new InvalidDataException();
            prior=JsonSerializer.Deserialize<Dictionary<string,Entry>>(File.ReadAllBytes(path));
        }catch(Exception e){Error(e);prior=null;}
        int found=0;
        foreach(var (index,c) in All(s)){
            if(c?.caseID==null)continue;
            // Validated immediately after deserialization before any hardware swap.
            // A disk alone, a bench index alone, or a GPU model can never claim a profile.
            var drives=new List<int>();
            var m2=c.m2Slots;
            if(m2!=null)for(int i=0;i<m2.Length;i++)drives.Add(m2[i]?.m_software?.m_uniqueID??-1);
            var sata=c.storageSlots;
            if(sata!=null)for(int i=0;i<sata.Length;i++)drives.Add(sata[i]?.m_software?.m_uniqueID??-1);
            string fingerprint=Fields(scope,digest,index,c.caseID.m_partId,c.CustomisationID,c.m_status?.jobID,c.m_status?.isShopPC,c.motherboardID?.m_partId,c.cpuID?.m_partId,drives);
            var packet=Lookup(c)??new Packet();
            if(loading&&prior!=null&&prior.TryGetValue(index,out var row)&&row!=null&&row.Fingerprint==fingerprint&&row.Settings!=null&&row.Settings.Length<=Limit){
                packet.json=row.Settings;found++;
            }
            Remember(c,packet);
            snap.Add(index,fingerprint,packet);
        }
        if(loading)Log($"snapshot PCs={snap.rows.Count} matched={found}");
        return snap;
    }
    static void Loaded(SaveGame __0,SaveGameHeader __1){
        lock(Gate){
            if(!hooked)return;
            try{Clear();active=SnapshotFor(__0,__1,true,Archive(__1));if(active==null)Log("unverified archive / waiting for next game save");}
            catch(Exception e){Error(e);}
        }
    }
    static void Spawn(ComputerSave __0,Case __1){
        lock(Gate)try{
            if(!hooked)return;
            if(!__1)return;
            var p=Lookup(__0);
            int key=__1.GetInstanceID();
            if(p!=null)spawning[key]=(__1,p);else spawning.Remove(key);
            if(spawning.Count>128)spawning.Clear();
        }catch(Exception e){Error(e);}
    }
    static void Copied(Case __0,ComputerSave __result){
        lock(Gate)try{
            if(!hooked)return;
            if(!__0||__result==null)return;
            var p=Lookup(__0.m_computer);
            int key=__0.GetInstanceID();
            if(p==null&&owners.TryGetValue(key,out var own)&&own.owner&&own.owner.Pointer==__0.Pointer)p=own.p;
            if(p==null&&spawning.TryGetValue(key,out var live)&&live.owner&&live.owner.Pointer==__0.Pointer)p=live.p;
            if(p!=null)Remember(__result,p);
        }catch(Exception e){Error(e);}
    }
    static void Writing(){
        lock(Gate)try{
            if(!hooked)return;
            writing=null;
            var payload=SaveLoadSystem.SaveData;
            var header=payload?.Header;
            if(header==null||payload.Save==null||string.IsNullOrEmpty(header.m_saveName))return;
            var sha=Archive(header);
            if(sha!=null)writing=new Ticket{original=sha,name=header.m_saveName,save=payload.Save,header=header};
        }catch(Exception e){Error(e);}
    }
    static void Written(){
        lock(Gate)try{
            if(!hooked)return;
            var t=writing;
            if(t==null||t.name!=t.header.m_saveName)return;
            string archive=Archive(t.header);
            // A write that failed or is still in progress must not relabel old bytes.
            if(string.IsNullOrEmpty(archive)||archive==t.original)return;
            writing=null;
            var target=SnapshotFor(t.save,t.header,false,archive);
            if(target==null)return;
            if(target.Flush())Log("snapshot updated / PCs="+target.rows.Count);
            active=target;
        }catch(Exception e){Error(e);}
    }
    public static void Register(Harmony harmony,Action<string> log){
        lock(Gate){
            write=log;
            root=Path.Combine(Paths.ConfigPath,"ROG20","Computers");
            bool Hook(string api,string action,bool post=false){
                try{
                    var fn=AccessTools.Method(typeof(SaveLoadSystem),api);
                    if(fn==null)return false;
                    var cb=new HarmonyMethod(typeof(MachineStore),action);
                    harmony.Patch(fn,post?null:cb,post?cb:null);return true;
                }catch(Exception e){Error(e);return false;}
            }
            bool load=Hook("LoadComputersData",nameof(Loaded));
            bool spawn=Hook("LoadComputerAsync",nameof(Spawn));
            bool copy=Hook("SaveComputer",nameof(Copied),true);
            bool save=Hook("WriteSaveFileWindows",nameof(Writing));
            bool post=Hook("WriteSaveFileWindows",nameof(Written),true);
            bool finish=Hook("ClearSaveThreadData",nameof(Written));
            hooked=load&&copy&&save&&(post||finish);
            Log($"hooks load={load} spawn={spawn} copy={copy} write={save} post={post} finalize={finish}");
        }
    }
    Packet item;
    int bound;
    string pending;
    public string Status { get{
        lock(Gate){
            if(!hooked)return "手动预设";
            if(item==null)return "识别中";
            if(item.age!=generation||item.blocked)return "手动预设";
            if(active!=null&&active.slots.ContainsKey(item))return "随存档保存";
            return "待游戏存档";
        }
    }}
    public bool TryRead(Case cas,ComputerSim sim,out string json){
        lock(Gate){
            json=null;
            try{
                if(!cas||cas.m_computer?.caseID==null)return false;
                var c=cas.m_computer;
                var key=cas.GetInstanceID();
                item=Lookup(c);
                if(spawning.Remove(key,out var mapped)&&mapped.owner&&mapped.owner.Pointer==cas.Pointer){
                    if(item==null)item=mapped.p;
                    else if(item!=mapped.p)item.blocked=mapped.p.blocked=true;
                }
                if(item==null)item=new Packet();
                // A clone in another live case must not inherit by alias alone.
                foreach(var pair in owners){
                    var other=pair.Value;
                    if(other.p==item&&other.owner&&other.owner.Pointer!=cas.Pointer){
                        item.blocked=true;
                        Log("ambiguous live owner / manual preset");
                        break;
                    }
                }
                bound=key;owners[key]=(cas,item);
                Remember(c,item);
                if(pending!=null){string temp=pending;pending=null;Save(temp);}
                else if(!item.blocked&&hooked)json=item.json;
                return true;
            }catch(Exception e){Error(e);return false;}
        }
    }
    public void Save(string json){
        lock(Gate)try{
            if(string.IsNullOrEmpty(json)||json.Length>Limit)return;
            if(item==null){pending=json;return;}
            if(!hooked||item.age!=generation||item.blocked||item.json==json)return;
            string old=item.json;
            item.json=json;
            try{if(active!=null&&active.slots.ContainsKey(item))active.Flush();}
            catch{item.json=old;throw;}
        }catch(Exception e){Error(e);}
    }
    public void Dispose(){lock(Gate){
        if(owners.TryGetValue(bound,out var entry)&&entry.p==item)owners.Remove(bound);
        item=null;pending=null;
    }}
}

