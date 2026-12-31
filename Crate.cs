using UnityEngine;using UnityEngine.UI;using Object=UnityEngine.Object;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Diagnostics;
using HarmonyLib;
using UnityEngine.EventSystems;
using Json=System.Text.Json.JsonSerializer;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime;
[BepInPlugin("local.rog20.crate","ARMOURY CRATE","1.17.14.16")]
public partial class Crate:BasePlugin {
 static Crate self; static Harmony patch=new("local.rog20.crate");
 static string dir=Path.Combine(Paths.PluginPath,"ROG20Crate"),lib=Path.Combine(Paths.ConfigPath,"ROG20","Library");
 static long now=>Environment.TickCount64;
 static int warnings;
 static void Warn(Exception e){if(warnings++<30)self.Log.LogWarning(e.GetBaseException().ToString());}
 static void Destroy(Object o){if(o)Object.Destroy(o);}
 class ThorSide {
  public MeshRenderer host;
  public Screen face;
  GameObject mount;
  Material digits;
  List<Material> trim=new();
  Dictionary<int,MaterialPropertyBlock> previous=new();
  List<Mesh> meshes=new();
  public void Release(){
   face?.Release();face=null;
   if(mount)mount.SetActive(false);
   if(host)foreach(var pair in previous)host.SetPropertyBlock(pair.Value.isEmpty?null:pair.Value,pair.Key);
   previous.Clear();foreach(var m in trim)Destroy(m);trim.Clear();
   Destroy(mount);Destroy(digits);foreach(var m in meshes)Destroy(m);
   meshes.Clear();host=null;
  }
  public void Attach(MeshRenderer r){
   host=r;
   var materials=r.sharedMaterials;
   Material Find(int id){
    string prefix="ROG20_psu_"+id+"_";
    foreach(var m in materials)if(m&&m.name.StartsWith(prefix))return m;
    throw new InvalidDataException(prefix);
   }
   for(int i=0;i<materials.Length;i++){
    var m=materials[i];if(!m)continue;
    bool shell=m.name.Contains("Hairline black aluminium");
    if(!shell&&!m.name.StartsWith("ROG20_psu_8_"))continue;
    var orig=new MaterialPropertyBlock();r.GetPropertyBlock(orig,i);previous[i]=orig;
    var b=new MaterialPropertyBlock();r.GetPropertyBlock(b,i);
    b.SetColor("_BaseColor",shell?new Color(.72f,.72f,.75f):new Color(.91f,.76f,.49f));
    b.SetFloat("_Smoothness",shell?.32f:.54f);r.SetPropertyBlock(b,i);
   }
   mount=new GameObject("Thor OLED");mount.transform.SetParent(r.transform,false);
   using var f=new BinaryReader(File.OpenRead(Path.Combine(dir,"Thor.oled")));
   foreach(int expected in new[]{1,8,7,9,10}){
    int id=f.ReadInt32(),n=f.ReadInt32(),count=f.ReadInt32();
    if(id!=expected||n!=(id==10?4:132)||count!=(id==10?6:132))throw new InvalidDataException();
    var v=new Vector3[n];var normal=new Vector3[n];var uv=new Vector2[n];var ix=new int[count];
    float F()=>f.ReadSingle();
    for(int i=0;i<n;i++){v[i]=new Vector3(F(),F(),F());normal[i]=new Vector3(F(),F(),F());uv[i]=new Vector2(F(),F());}
    for(int i=0;i<count;i++)ix[i]=f.ReadInt32();
    if(id==10)continue;
    if(id==9)for(int j=0;j<n;j++)uv[j]=new Vector2(.5f+(.0279f-v[j].z)/.039f,.5f+(v[j].y-.044f)/.010f);
    var mesh=new Mesh();meshes.Add(mesh);
    mesh.vertices=v;mesh.normals=normal;mesh.uv=uv;mesh.triangles=ix;mesh.RecalculateBounds();
    var go=new GameObject("Thor OLED "+id);go.layer=r.gameObject.layer;go.transform.SetParent(mount.transform,false);
    go.AddComponent<MeshFilter>().sharedMesh=mesh;
    var child=go.AddComponent<MeshRenderer>();
    if(id!=9){
     if(id==7||id==8){
      var frame=new Material(Find(id));trim.Add(frame);
      frame.SetColor("_EmissiveColor",new Color(.13f,.085f,.035f));
      frame.SetColor("_BaseColor",new Color(.84f,.68f,.38f));
      child.sharedMaterial=frame;
     }else child.sharedMaterial=Find(id);
     continue;
    }
    digits=new Material(Find(7));digits.name="Thor live watts";
    digits.EnableKeyword("_EMISSIVE_COLOR_MAP");
    digits.SetColor("_BaseColor",Color.white);digits.SetColor("_EmissiveColor",Color.white);
    digits.SetFloat("_Metallic",0);digits.SetFloat("_Smoothness",.66f);
    child.sharedMaterial=digits;
    face=new Screen{r=child,slot=0,key="W",label="Thor"};face.Bind();
   }
   self.Log.LogInfo("Thor OLED bound / renderer="+r.Pointer);
  }
 }
 class Clip {
 public byte[] bytes;public int w,h,len,frames,duration;public int[] end;
 public Clip(string file){
 if(new FileInfo(file).Length>41943040)throw new InvalidDataException();
 bytes=File.ReadAllBytes(file);
 if(BitConverter.ToInt32(bytes,0)!=0x31304341)throw new InvalidDataException();
 w=BitConverter.ToInt32(bytes,4);h=BitConverter.ToInt32(bytes,8);
 if(w<1||w>768||h<1||h>512)throw new InvalidDataException();
 len=w*h*4;frames=(bytes.Length-12)/(len+4);
 if(frames<1||frames>240||12+frames*(len+4)!=bytes.Length)throw new InvalidDataException();
 end=new int[frames];for(int i=0;i<frames;i++){duration+=Math.Clamp(BitConverter.ToInt32(bytes,12+i*(len+4)),20,60000);end[i]=duration;}}
 public int Frame(long t){
  int pos=(int)(Math.Max(0L,t)%duration);
  int l=0,r=end.Length-1;
  while(l<r){int m=l+(r-l)/2;if(end[m]<=pos)l=m+1;else r=m;}
  return l;
 }
 }
 static Dictionary<string,Clip> clips=new();
 static Clip Get(string file){
 if(!clips.TryGetValue(file,out var c)){
 c=new Clip(file);while(clips.Count>0&&clips.Values.Sum(q=>q.bytes.Length)+c.bytes.Length>100000000)clips.Remove(clips.Keys.First());clips[file]=c;}
 return c;}
 static string Default(int slot)=>Path.Combine(dir,slot==19?"ROG-20-Ryujin.ac":"ROG-20-Astral.ac");
 static string[] presets={"周年纪念","金色流光","赤红轨迹","星河","翡翠矩阵","数字未来","启动动画"};
 static bool PairArt(string file)=>file!=null&&Path.GetFileName(file).StartsWith("fx")&&Path.GetFileName(file)!="fx3.ac";
 static int Preset(string file){
  if(file==null||!String.Equals(Path.GetDirectoryName(file),dir,StringComparison.OrdinalIgnoreCase))return -1;
  return int.TryParse(Path.GetFileNameWithoutExtension(file),out int n)&&n>=0&&n<presets.Length?n:-1;
 }
 class Setting {
  public string[] queue=Array.Empty<string>();
  public long started;
  public int interval=10000;
  public bool shuffle,cross,sync,mirror,flip,cover;
  public string file;
  public float zoom=1,speed=1,px,py,ox=.08f,oy=.8f;
  public int turn,light=100,mask,sz=2,tone;
  public bool once,dials;public int quality=1;
  public string[] group=Array.Empty<string>();
  public Setting Copy()=>(Setting)MemberwiseClone();
  public string Select(long clock,out long local){
   long elapsed=Math.Max(0L,clock-started);local=(long)(elapsed*speed);
   if(queue.Length==0)return file;
   long step=elapsed/interval;
   if(once&&step>=queue.Length){
    step=queue.Length-1;
    local=(long)((elapsed-step*interval)*speed);
   } else
   local=(long)((elapsed%interval)*speed);
   int ix=(int)(step%queue.Length);
   if(shuffle&&queue.Length>1)ix=(int)(((ulong)step*2654435761ul ^ ((ulong)step*2246822519ul>>11))% (uint)queue.Length);
   return queue[ix];
  }
 }
 static readonly HashSet<string> failed=new(StringComparer.OrdinalIgnoreCase);
 class Player{
  public Texture2D tex;
  ScreenPixels pixels;
  Clip prev;
  int last=-1, watts=int.MinValue;
  long retry;
  string requested;bool paired;
  int options;string[] lastData;
  public void Release(){
   if(tex)Destroy(tex);
   tex=null;prev=null;last=-1;watts=int.MinValue;pixels=null;requested=null;paired=false;
  }
  int lastSlot;
  bool Ensure(int slot,int quality=1){
   if(tex&&pixels!=null&&tex.width==pixels.Width&&tex.height==pixels.Height&&tex.isReadable&&
     lastSlot==slot&&pixels.Quality==quality)return false;
   Release();
   lastSlot=slot;pixels=new ScreenPixels(slot,quality);
   tex=new Texture2D(pixels.Width,pixels.Height,TextureFormat.RGBA32,false);
   tex.hideFlags=HideFlags.DontSave;
   tex.wrapMode=TextureWrapMode.Clamp;
   tex.filterMode=FilterMode.Bilinear;
   return true;
  }
  void Upload(){
   var pin=GCHandle.Alloc(pixels.Data,GCHandleType.Pinned);
   try{
    tex.LoadRawTextureData(pin.AddrOfPinnedObject(),pixels.Data.Length*4);
    tex.Apply(false,false);
   }catch{Release();throw;}
   finally{pin.Free();}
  }
  public void Watt(int value,int quality=1){
   if(!Ensure(31,quality)&&watts==value)return;
   pixels.Watts(value);Upload();watts=value;
  }
  public void Draw(string file,long time,int slot,Setting s,string[] values=null,bool curve=false,int resolution=-1){
   Ensure(slot,curve?1:resolution<0?s.quality:resolution);
   if(file==null)file=Default(slot);
   if(prev==null||requested!=file||now>=retry){
    string incoming=file;
    retry=now+1500;
    Clip read;
    try{
     if(!File.Exists(file))throw new FileNotFoundException("Media missing");
     read=Get(file);
     retry=long.MaxValue;
    }catch(Exception ex){
     if(failed.Add(file))Warn(ex);
     file=Default(slot);read=Get(file);
    }
    if(read!=prev)last=-1;
    prev=read;requested=incoming;paired=Preset(file)>=0||PairArt(file);
   }
   int i=prev.Frame(s.once?Math.Min(time,prev.duration-1):time);
   bool changed=pixels.Layout(prev.w,prev.h,paired,s.cross,s.mirror,s.flip,s.cover,s.zoom,s.turn,s.px,s.py);
   int opt=HashCode.Combine(s.light,s.mask,s.sz,s.tone,s.ox,s.oy,curve,s.dials);
   if(opt!=options||s.mask!=0&&lastData!=values)changed=true;
   options=opt;lastData=values;pixels.Light=s.light;
   if(!changed&&last==i)return;
   pixels.Frame(prev.bytes,16+i*(prev.len+4));
   if(s.mask!=0&&values!=null)Telemetry.Draw(pixels.Data,pixels.Width,pixels.Height,values,s.mask,s.ox,s.oy,s.sz,s.tone,s.dials);
   if(curve)pixels.Curve();
   Upload();last=i;
  }
 }
 class Screen {
  public MeshRenderer r;
  public MaterialPropertyBlock orig=new(),block=new();
  public int slot;
  public Player p=new();
  public string key,label;
  Texture2D applied;
  bool lit;
  long refresh,nextInvisible,distanceAt;bool far;
  static readonly string[] maps={"_BaseColorMap","_MainTex","_EmissiveColorMap"};
  public void Bind(){r.GetPropertyBlock(orig,slot);r.GetPropertyBlock(block,slot);}
  public void Show(bool on,Setting s,int value,long clock,string[] values=null){
   if(!r)return;
   if(on&&lit&&applied&&!r.isVisible&&clock<nextInvisible)return;
   int quality=s.quality;
   if(on&&quality==2&&slot!=31){
    if(clock>=distanceAt){
     distanceAt=clock+800;
     try{var camera=Camera.main;if(camera){float dist=(camera.transform.position-r.transform.position).magnitude;
      if(dist>2.5f)far=true;else if(dist<1.8f)far=false;}}catch{distanceAt=long.MaxValue;}
    }
    if(far)quality=1;
   }
   nextInvisible=clock+200;
   if(on){
    if(slot==31||slot==0)p.Watt(value,s.quality);
    else {var file=s.Select(clock,out long local);p.Draw(file,local,slot,s,values,false,quality);}
   }
   Texture2D current=on?p.tex:Texture2D.blackTexture;
   if(!current)return;
   if(lit==on&&applied&&applied.Pointer==current.Pointer&&clock<refresh)return;
   foreach(string map in maps){
    block.SetTexture(map,current);
    block.SetVector(map+"_ST",new Vector4(1,1,0,0));
   }
   r.SetPropertyBlock(block,slot);applied=current;lit=on;refresh=clock+1000;
  }
  public void Release(){
   try{if(r&&slot==31)Dark82(r);else if(r)r.SetPropertyBlock(orig.isEmpty?null:orig,slot);}catch(Exception e){Warn(e);}
   finally{p.Release();applied=null;}
  }
 }


 partial class PC{
  readonly Dictionary<int,(MeshFilter filter,Mesh original,Mesh updated)> frames=new();
  void ClearFrames(bool all){
   foreach(var pair in frames.ToArray()){
    var (filter,original,updated)=pair.Value;
    if(!all&&filter&&filter.sharedMesh==updated)continue;
    if(filter&&filter.sharedMesh==updated)filter.sharedMesh=original;
    Destroy(updated);frames.Remove(pair.Key);
   }
  }
  static void CenterPoint(ref float x,ref float y,float cx,float cy,bool core){
   float u=(x-cx)/.00508f,v=(y-cy)/.00505f;
   float a=Math.Abs(u),b=Math.Abs(v);
   float radius=64.05f+((a*a+b*b)>65*65?1:-1)*(core?5.5f:6.05f);
   float width=(core?.90f:1.45f)*(Math.Abs(a-b)>6?1:-1)*(a>b?1:-1);
   x=cx+Math.Sign(u)*(radius+width)*.70710678118f*.00508f;
   y=cy+Math.Sign(v)*(radius-width)*.70710678118f*.00505f;
  }
  void CenterFrame(MeshRenderer r){
   var filter=r.GetComponent<MeshFilter>();if(!filter)return;
   var src=filter.sharedMesh;if(!src||src.vertexCount!=11394||src.subMeshCount!=10)return;
   var id=filter.GetInstanceID();if(frames.ContainsKey(id))return;
   var name=src.name;
   if(!(name.StartsWith("ROG20_aio_Case_1")||name.StartsWith("ROG20_aio_Case_2")||name.StartsWith("ROG20_aio_Case_3")))return;
   var vs=src.vertices;var ns=src.normals;var ts=src.tangents;double sx=0,sy=0;
   for(int i=7592;i<7784;i++){sx+=vs[i].x;sy+=vs[i].y;}
   float cx=(float)(sx/192),cy=(float)(sy/192);
   if(Math.Abs(cx-.613f)>.002f||Math.Abs(cy-.002f)>.002f)return;
   for(int i=7592;i<7784;i++){
    var v=vs[i];
    var u=v.x-cx;var w=v.y-cy;
    float delta=Math.Sign(u*w)*(Math.Abs(u)>Math.Abs(w)?1:-1)*(.86f-Mathf.PI*.25f);
    float cs=Mathf.Cos(delta),sn=Mathf.Sin(delta);
    var n=ns[i];ns[i]=new Vector3(n.x*cs-n.y*sn,n.x*sn+n.y*cs,n.z);
    var t=ts[i];ts[i]=new Vector4(t.x*cs-t.y*sn,t.x*sn+t.y*cs,t.z,t.w);
    CenterPoint(ref v.x,ref v.y,cx,cy,i>=7688);vs[i]=v;
   }
   var copy=Object.Instantiate(src);
   try{
    copy.name=name+" Center45";copy.vertices=vs;copy.normals=ns;copy.tangents=ts;
    filter.sharedMesh=copy;frames[id]=(filter,src,copy);
    self.Log.LogInfo("[Fan45] "+name+" centered 4 guides");
   }catch{filter.sharedMesh=src;Destroy(copy);throw;}
  }


  readonly ThorSide thor=new();readonly Setting sideDefault=new();
  public Case cas;
  public ComputerSim sim;
  public OS os;
  public GameObject window,icon,install;
  public RawImage preview;
  public bool installed,gold,anniversary;
  public long scan,tick,start;
  public string selected;
  int index,mode,profile=1;
  long sample,previewFrom;
  int watt=-1,fromW=-1,lastW=-1,targetW=-1;
  long changedAt;
  int DisplayWatts(bool on,long time){
   if(!on||watt<0)return lastW=targetW=-1;
   if(watt!=targetW){fromW=lastW<0?watt:lastW;targetW=watt;changedAt=time;}
   double t=Math.Clamp((time-changedAt)/240.0,0,1);
   return lastW=(int)Math.Round(fromW+(targetW-fromW)*t*t*(3-2*t));
  }
  readonly Dictionary<IntPtr,Screen> screens=new();
  readonly Player viewer=new();
  readonly Player companion=new(); RawImage dual;
  List<string> files=new();
  readonly Dictionary<string,Setting> settings=new();
  Setting edit=new();
  readonly List<string> queue=new();
  bool showingQueue;
  string status="选择设备，预览后点应用";
  Text statusLine;
  public bool shortGold;
  string[] Keys()=>screens.Values.Where(s=>s.slot!=31).Select(s=>s.key).Distinct().OrderBy(x=>x).ToArray();
  string media;
  readonly MachineStore store=new();
  bool identified;
  public void Identify(){
   if(identified||!store.TryRead(cas,sim,out var json))return;
   identified=true;
   if(string.IsNullOrEmpty(json))return;
   try{
    var d=Json.Deserialize<Bundle>(json);
    if(d==null)return;
    legacyWiring=d.Wiring;
    installed=d.Installed;gold=d.Gold;saved64=d.Radiator;fanRGB=d.FanRGB;anniversary=d.Anniversary;shortGold=anniversary&&d.ShortGold;
    RefreshLibrary();RestoreState(d.Devices,true);
    if(installed&&os&&!icon)Desktop();
   }catch(Exception e){Warn(e);}
  }
  class Bundle {
   public string Wiring{get;set;}
   public bool Anniversary{get;set;}
   public bool ShortGold{get;set;}
   public bool Installed {get;set;}
   public Light64 Radiator{get;set;} public bool FanRGB {get;set;}
   public bool Gold {get;set;}
   public State[] Devices {get;set;}
  }
  public class State {
   public string Device{get;set;}
   public string FileKey{get;set;}
   public string[] Items{get;set;}
   public int Delay{get;set;}
   public float Speed{get;set;}
   public float Zoom{get;set;}
   public bool Shuffle{get;set;}
   public bool Mirror{get;set;}
   public bool Flip{get;set;}
   public bool Span{get;set;}
   public bool Sync{get;set;}
   public bool Fill{get;set;}
   public int Turn{get;set;}
   public int Light{get;set;}=100;
   public int Quality{get;set;}=1;public bool Dials{get;set;}
   public bool Once{get;set;}
   public string[] Linked{get;set;}
   public float PanX{get;set;}
   public float PanY{get;set;}
   public int Mask{get;set;}
   public int Size{get;set;}=2;
   public int Tone{get;set;}
   public float X{get;set;}=.08f;
   public float Y{get;set;}=.8f;
  }
  static bool IsImported(string f)=>f!=null&&Path.GetFileName(f)=="clip.ac";
  static string Relative(string f)=>string.IsNullOrEmpty(f)?"":IsImported(f)?Path.GetFileName(Path.GetDirectoryName(f)):Path.GetFileName(f);
  string Resolve(string k)=>string.IsNullOrEmpty(k)?null:files.FirstOrDefault(f=>Relative(f)==k);
  static string Marks(string kind)=>Path.Combine(Paths.ConfigPath,"ROG20","Media",kind);
  static bool Marked(string key,string kind)=>!string.IsNullOrEmpty(key)&&File.Exists(Path.Combine(Marks(kind),key));
  static void Marker(string key,string kind,bool value){
   if(String.IsNullOrEmpty(key)||key!=Path.GetFileName(key)||key=="."||key=="..")return;
   var d=Marks(kind);Directory.CreateDirectory(d);
   string f=Path.Combine(d,key);if(value)File.WriteAllText(f,"1");else File.Delete(f);
  }
  readonly Dictionary<string,string> names=new();
  string DefaultLabel(string f){
   if(f==null)return "默认动画";
   if(names.TryGetValue(f,out var cached))return cached;
   var n=Preset(f);
   var label=n>=0?presets[n]:Relative(f) switch{
    "fx0.ac"=>"黑金觉醒","fx1.ac"=>"周年星尘","fx2.ac"=>"机械之眼","fx3.ac"=>"跨屏 · 能量传输","fx4.ac"=>"赛博脉冲","fx5.ac"=>"启动自检",
    "direction.ac"=>"方向校验","ROG-20-Ryujin.ac"=>"龙神 · 周年","ROG-20-Astral.ac"=>"夜神 · 周年","Ribbon.ac"=>"跨屏 · 金色脉冲",_=>"自定义素材"};
   if(IsImported(f)){
    string p=Path.Combine(Path.GetDirectoryName(f),"name.txt");
    try{if(File.Exists(p)&&new FileInfo(p).Length<4096)label=File.ReadAllText(p).Replace("\r"," ").Replace("\n"," ");}catch(IOException){}
   }
   return names[f]=label;
  }
  void RefreshLibrary(){
   names.Clear();Directory.CreateDirectory(lib);
   files=new[]{"ROG-20-Ryujin","ROG-20-Astral","Ribbon","0","1","2","3","4","5","direction","fx0","fx1","fx2","fx3","fx4","fx5"}.Select(n=>Path.Combine(dir,n+".ac"))
    .Concat(Directory.GetDirectories(lib).Where(d=>Path.GetFileName(d).Length==64&&Path.GetFileName(d).All(Uri.IsHexDigit)&&!Marked(Path.GetFileName(d),"hidden")).OrderBy(d=>d).Select(d=>Path.Combine(d,"clip.ac")).Where(File.Exists)).ToList();
   index=Math.Max(0,files.IndexOf(media));media=files[index];
  }
  void Select(string key){
   selected=key;
   if(key==null||!settings.TryGetValue(key,out var s))s=new Setting();
   edit=s.Copy();excluded.Clear();
   if(s.group.Length>0)foreach(var k in Keys())if(k!=key&&!s.group.Contains(k))excluded.Add(k);
   queue.Clear();queue.AddRange(s.queue);
   media=s.file??Default(key=="AIO"?19:57);
   if(files.Count>0){index=Math.Max(0,files.IndexOf(media));media=files[index];}
   mode=s.cross?2:s.sync?1:0;showingQueue=queue.Count>0;
   previewFrom=s.started>0?s.started:now;
   qpage=qactive=0;AlignPage();
  }
  void Status(string msg){status=msg;if(statusLine)statusLine.text=Lang78.Text(msg);}
  void Apply(){
   var keys=Keys();
   if(!keys.Contains(selected)){Status("未检测到兼容的设备");return;}
   if(mode==2&&(!keys.Contains("AIO")||excluded.Contains("AIO")||!keys.Any(k=>k!="AIO"&&!excluded.Contains(k)))){Status("跨屏播放需要同时连接水冷头和显卡");return;}
   var stamp=now;
   var q=showingQueue?queue.ToArray():Array.Empty<string>();
   var targets=keys.Where(k=>(mode!=0&&!excluded.Contains(k))||k==selected).ToArray();
   foreach(var k in targets){
    var s=edit.Copy();s.file=media;
    if(mode==1&&q.Length==0&&(media==Default(19)||media==Default(57)))s.file=Default(k=="AIO"?19:57);
    s.started=stamp;s.cross=mode==2;s.sync=mode==1;s.queue=q;s.group=mode==0?Array.Empty<string>():targets;
    settings[k]=s;
   }
   self.Log.LogInfo($"Apply case={cas.Pointer} devices={string.Join(",",targets)} mode={mode} clips={q.Length}");
   if(settings.TryGetValue("W",out var pow))pow.quality=edit.quality;
   previewFrom=stamp;start=0;sample=0;Persist();
   Status("已应用至 "+string.Join(" + ",targets)+"    /    "+store.Status);
  }
  State[] Capture(IEnumerable<string> keys)=>keys.Where(k=>k!="W"&&!k.StartsWith("#")).Select(k=>{
   var s=settings[k];return new State{Device=k,FileKey=Relative(s.file),Items=s.queue.Select(Relative).ToArray(),Delay=s.interval,
    Speed=s.speed,Zoom=s.zoom,Shuffle=s.shuffle,Mirror=s.mirror,Flip=s.flip,Span=s.cross,Sync=s.sync,Fill=s.cover,
    Turn=s.turn,Light=s.light,Mask=s.mask,Size=s.sz,Tone=s.tone,X=s.ox,Y=s.oy,PanX=s.px,PanY=s.py,Quality=s.quality,Dials=s.dials,Once=s.once,Linked=s.group};
  }).ToArray();
  void Persist(){
   store.Save(Json.Serialize(new Bundle{Radiator=saved64,Wiring=legacyWiring,ShortGold=shortGold,Anniversary=anniversary,Installed=installed,FanRGB=fanRGB,Gold=gold,Devices=Capture(settings.Keys)}));
  }
  string ProfilePath()=>Path.Combine(Paths.ConfigPath,"ROG20","Profiles","display-"+profile+".json");
  void SavePreset(){
   var list=Capture(Keys());if(list.Length==0){Status("没有可保存的设备");return;}
   var f=ProfilePath();Directory.CreateDirectory(Path.GetDirectoryName(f));
   File.WriteAllText(f+".tmp",Json.Serialize(list));File.Move(f+".tmp",f,true);
   Status("已保存至 P"+profile);
  }
  void LoadPreset(){
   string f=ProfilePath();if(!File.Exists(f)){Status("P"+profile+" 暂无配置");return;}
   if(new FileInfo(f).Length>1048576){Status("预设文件过大");return;}
   RefreshLibrary();RestoreState(Json.Deserialize<State[]>(File.ReadAllText(f)),false);Select(selected);Persist();
  }
  void RestoreState(State[] list,bool auto){
   var stamp=now;int count=0;bool missing=false;
   if(list!=null)foreach(var a in list.Take(16)){
    if(a==null||a.Device==null||!float.IsFinite(a.Zoom)||!float.IsFinite(a.Speed))continue;
    if(!auto&&!Keys().Contains(a.Device))continue;
    if(a.Device!="AIO"&&!(a.Device.StartsWith("PCI ")&&int.TryParse(a.Device.Substring(4),out _)))continue;
    var file=Resolve(a.FileKey);
    var q=a.Items??Array.Empty<string>();
    var items=q.Take(100).Select(Resolve).Where(x=>x!=null).ToArray();
    if((file==null&&!String.IsNullOrEmpty(a.FileKey))||items.Length!=q.Length)missing=true;
    settings[a.Device]=new Setting{file=file,queue=items,interval=Math.Clamp(a.Delay,5000,60000),started=stamp,speed=Math.Clamp(a.Speed,.25f,3),zoom=Math.Clamp(a.Zoom,1,3),cross=a.Span,sync=a.Sync,mirror=a.Mirror,flip=a.Flip,cover=a.Fill,shuffle=a.Shuffle,
     light=Math.Clamp(a.Light,10,160),turn=a.Turn&3,sz=Math.Clamp(a.Size,1,3),mask=a.Mask&2047,tone=a.Tone&3,px=Math.Clamp(a.PanX,-1,1),py=Math.Clamp(a.PanY,-1,1),ox=Math.Clamp(a.X,0,1),oy=Math.Clamp(a.Y,0,1),quality=Math.Clamp(a.Quality,0,2),dials=a.Dials,once=a.Once,group=a.Linked??Array.Empty<string>()};count++;
   }
   Status((auto?"恢复设备配置":"载入 P"+profile)+"  ·  "+count+" 块屏幕"+(missing?"  ·  部分素材缺失":""));
  }


 public void Scan(){
 var live=new HashSet<IntPtr>();var save=cas.m_computer;if(save==null)return;
 if(save.caseID?.m_partId==Hel83)Apply84();else if(inks87!=null)Clear83();Reference69();CleanFans(false);ClearFrames(false);bool foundThor=false;
 foreach(var r in cas.GetComponentsInChildren<MeshRenderer>()){
 try{if(r.name=="_MSI_X870E_GODLIKE")Seat73(r);if(r.name=="Radiator")RadArt58(r);AddFan(r);if(!faces.ContainsKey(r.GetInstanceID()))CenterFrame(r);}catch(Exception e){Warn(e);}
 int k=r.name=="GPU_Frame"?57:r.name=="Blockhead"?19:r.name=="Chassis"&&save.caseID?.m_partId=="Case_ASUS_E20_GR20"?31:-1;
 if(k<0){
  if(!foundThor&&save.psuID?.m_partId=="PSU_ASUS_E20_3000"){
   var mf=r.GetComponent<MeshFilter>();
   if(mf&&mf.sharedMesh&&mf.sharedMesh.name.StartsWith("ROG20_psu_MSI_MEG_AI_1600T_PCIE5")&&!mf.sharedMesh.name.Contains("_FAN")&&!mf.sharedMesh.name.Contains("_Fan_Shell")){
    foundThor=true;
    if(!thor.host||thor.host.Pointer!=r.Pointer||thor.face==null||!thor.face.r){
     thor.Release();
     try{thor.Attach(r);}catch(Exception ex){thor.Release();Warn(ex);}
    }
   }
  }
  continue;
 }
 var ms=r.sharedMaterials;if(ms.Length<=k||!ms[k])continue;
 var name=ms[k].name;
 if(!name.StartsWith(k==19?"ROG20_aio_32_AMOLED":k==31?"ROG20_case_32_Silkscreen":"ROG20_gpu_58_Panoramic AMOLED"))continue;
 var id=r.Pointer;live.Add(id);
 if(screens.TryGetValue(id,out var prev)&&prev.r&&prev.slot==k&&k!=57)continue;
 string key=k==31?"W":"AIO";
 string label=key;
 if(k==57){
 var comp=r.GetComponentInParent<ComponentPC>();
 var part=comp?.Slot?.part??comp?.GetPartInstance();
 int pci=-1;
 if(part!=null&&save.pciSlots!=null)for(int j=0;j<save.pciSlots.Length;j++)if(save.pciSlots[j]?.Pointer==part.Pointer)pci=j;
 if(pci<0&&comp?.Slot!=null){
 var slots=cas.GetGPUSlots();if(slots!=null)for(int j=0;j<slots.Length;j++)if(slots[j]?.Pointer==comp.Slot.Pointer){pci=j;break;}}
 key=pci>=0?"PCI "+pci:"#"+r.GetInstanceID();
 label=(part?.m_partId?.EndsWith("_32G")==true?"32G ":part?.m_partId=="GPU_ASUS_E20_5090"?"24G ":"GPU ")+key;
 }
 if(prev!=null){
  if(prev.r&&prev.slot==k&&prev.key==key&&prev.label==label)continue;
  prev.Release();screens.Remove(id);
 }
 var s=new Screen{r=r,slot=k,key=key,label=label};s.Bind();screens[id]=s;
 if(!settings.ContainsKey(key))settings[key]=new Setting{quality=key=="W"?settings.Values.Select(q=>q.quality).DefaultIfEmpty(1).Max():1};
 self.Log.LogInfo($"Bind case={cas.Pointer} renderer={id} slot={k} key={label} material={name}");
 }
 if(!foundThor&&thor.face!=null)thor.Release();
 foreach(var id in screens.Keys.Except(live).ToArray()){screens[id].Release();screens.Remove(id);}
 }
  string[] shown=Array.Empty<string>();
  readonly Telemetry telemetry=new();
  readonly Dictionary<string,string[]> readings=new();
  static readonly string[] unavailable=Enumerable.Repeat("--",11).ToArray();
  int PreviewSlot=>selected=="AIO"?19:57;
  string[] Metrics(string k)=>k!=null&&readings.TryGetValue(k,out var a)?a:unavailable;
  void Sample(){
   telemetry.Desktop=os;
   var cached=new Dictionary<int,string[]>();
   foreach(var k in Keys().Concat(new[]{"AIO"}).Distinct()){
    int slot=k=="AIO"?-1:k.StartsWith("PCI ")&&int.TryParse(k.Substring(4),out int i)?i:-2;
    if(!cached.TryGetValue(slot,out var vals))cached[slot]=vals=telemetry.Read(cas,sim,slot);
    readings[k]=vals;
   }
   var values=Metrics(selected??"AIO");
   foreach(var p in dynamicLabels){
    if(!p.Value)continue;
    string txt=p.Key switch {
     "clock"=>DateTime.Now.ToString("HH:mm:ss"),
     "power"=>screens.Values.Any(s=>s.slot==31)?"电源屏   /   "+values[8]:"未检测到周年功耗屏",
     _=>p.Key.StartsWith("v")&&int.TryParse(p.Key.Substring(1),out int n)?values[n]:null
    };
    txt=Lang78.Text(txt);if(txt!=null&&txt!=p.Value.text)p.Value.text=txt;
   }
  }
  long progressAt;
  public void Update(bool on){
   long stamp=now;if(stamp<tick&&on==wasOn64)return;
   tick=stamp+(!on&&!window?250:40);
   if(stamp>=shellTick){
    shellTick=stamp+400;
    if(activeApp&&activeApp.isActiveAndEnabled)Entry(activeApp);
    if(icon&&icon.activeInHierarchy&&stamp>=nextPlace){nextPlace=stamp+1800;Place();}
   }
   if(window&&os&&os.m_desktop&&window.transform.parent!=os.m_desktop.transform)Close();
   if(stamp>=scan||on&&!wasOn64){
    scan=stamp+1200;Identify();Scan();Bind59();
    if(window&&introStream==null&&!Keys().SequenceEqual(shown))Open();
   }
   if(!on){watt=-1;sample=0;bound64=IntPtr.Zero;nativeConfig59=null;driver59=null;}wasOn64=on;var native59=Sample59(on);foreach(var face in faces.Values)face.Colorize(fanRGB,on,native59);
   if(stamp>=sample&&sim&&on){
    sample=stamp+500;
    if(window||thor.face!=null||screens.Values.Any(z=>z.slot==31)){
     try{var w=sim.GetWattage();watt=float.IsFinite(w)&&w>=0?(int)Math.Round(w):-1;}
     catch(Exception e){watt=-1;Warn(e);}
    }
    if(window||settings.Values.Any(o=>o.mask!=0))try{Sample();}catch(Exception e){Warn(e);}
   }
   int displayed=DisplayWatts(on,stamp);
   if(gold83){Panel90();Front88(on,native59);}
   foreach(var s in screens.Values){
    try{s.Show(on&&(s.slot!=31||cas.m_computer?.psuID?.m_partId=="PSU_ASUS_E20_3000"),settings[s.key],displayed,stamp,Metrics(s.key));}
    catch(Exception e){s.p.Release();Warn(e);}
   }
   if(thor.face!=null){
    try{thor.face.Show(on,settings.TryGetValue("W",out var ws)?ws:sideDefault,displayed,stamp);}
    catch(Exception e){Warn(e);}
   }
   if(importing!=null){
    if(importing.HasExited)FinishImport();
    else if(stamp>=progressAt){
     progressAt=stamp+300;
     try{if(File.Exists(result+".progress"))Status("导入进度  "+File.ReadAllText(result+".progress").Trim());}catch(IOException){}
    }
   }
   if(introStream!=null){IntroTick(stamp);return;}
   if(preview&&window&&window.activeInHierarchy&&files.Count>0){
    {
     edit.started=previewFrom;edit.cross=mode==2;edit.file=media;
     if(mode==1&&edit.queue.Length==0&&(media==Default(19)||media==Default(57)))edit.file=Default(PreviewSlot);
     var f=edit.Select(stamp,out long local);
     viewer.Draw(f,local,PreviewSlot,edit,Metrics(selected??"AIO"),true);
     if(dual){
      int other=PreviewSlot==19?57:19;
      var second=mode==1&&(f==Default(19)||f==Default(57))?Default(other):f;
      companion.Draw(second,local,other,edit,Metrics(other==19?"AIO":shown.FirstOrDefault(k=>k!="AIO"&&!excluded.Contains(k))),true);
      if(companion.tex)dual.texture=companion.tex;
     }
    }
    if(viewer.tex&&(!preview.texture||preview.texture.Pointer!=viewer.tex.Pointer))preview.texture=viewer.tex;
   }
  }
  public void Dispose(){
   foreach(var s in screens.Values)s.Release();
   Clear83();CleanFans(true);ClearFrames(true);EndWires();thor.Release();screens.Clear();Close();Destroy(icon);Destroy(install);store.Dispose();
   importing?.Dispose();importing=null;
  }
  FileStream introStream;
  Texture2D introTexture;
  GameObject curtain,skipButton;
  int introFrame,introCount,introDraws,introMs;
  long introLast;
  string introName,introSource;
  void IntroLog(string msg){
   self.Log.LogInfo($"[Intro] {msg} case={cas.Pointer} via={introSource} asset={introName} frame={introFrame} uploads={introDraws} elapsed={introMs}");
  }
  void LaunchFromDesktop(){
   if(!os||!os.m_desktop)return;
   if(window&&window.activeSelf){
    window.transform.SetAsLastSibling();
    if(introStream==null)IntroLog("focus");
    return;
   }
   bool resume=window;
   if(!resume){
    start=0;page=0;Scan();RefreshLibrary();var keys=Keys();
    Select(keys.Contains(selected)?selected:keys.FirstOrDefault());
   }
   BeginIntro(resume?"restore":"desktop");
  }
  void FinishIntro(string why,bool show){
   if(introStream!=null)IntroLog(why);
   if(curtain)curtain.SetActive(false);
   Destroy(curtain);curtain=null;skipButton=null;
   Destroy(introTexture);introTexture=null;
   introStream?.Dispose();introStream=null;introPixels=null;
   if(show&&window&&os&&os.m_desktop){Open();IntroLog("panel");}
  }
  void SkipIntro(){
   if(introStream!=null&&introMs>=760)FinishIntro("skip",true);
  }
  byte[] introPixels;
  void BeginIntro(string source){
   if(introStream!=null||!os||!os.m_desktop)return;
   introSource=source;
   bool full=anniversary&&!shortGold;
   introName=full?"Anniversary.bc1":anniversary?"Edition20.intro":"Classic.intro";
   introCount=full?275:52;
   introMs=introDraws=0;introFrame=-1;
   try{
    FrameWindow();
    foreach(var p in pool.Values)if(p.go)p.go.SetActive(false);
    window.SetActive(true);
    int w=full?1024:832,h=full?576:528;
    int bytes=full?w*h/2:w*h*4;
    introStream=File.OpenRead(Path.Combine(dir,introName));
    if(introStream.Length!=(long)bytes*introCount)throw new InvalidDataException("Invalid intro length: "+introName);
    introPixels=new byte[bytes];
    introTexture=new Texture2D(w,h,full?TextureFormat.DXT1:TextureFormat.RGBA32,false);
    introTexture.hideFlags=HideFlags.DontSave;
    curtain=Box(window.transform,0,0,Panel.W,Panel.H);
    curtain.name="ROG20 Splash";
    var bg=curtain.AddComponent<Image>();bg.color=Color.black;bg.raycastTarget=true;
    var img=Box(curtain.transform,0,0,Panel.W,(float)Panel.W*h/w).AddComponent<RawImage>();
    img.raycastTarget=false;img.texture=introTexture;img.uvRect=new Rect(0,1,1,-1);
    skipButton=ButtonAt(curtain.transform,"跳过  ›",454,-305,104,SkipIntro,true);
    skipButton.SetActive(false);
    UploadIntro(0);
    introLast=-1;
    IntroLog("begin");
   }catch(Exception e){Warn(e);FinishIntro("load-error",true);}
  }
  void UploadIntro(int frame){
   int n=introPixels.Length;
   introStream.Position=(long)n*frame;
   for(int i=0;i<n;){int k=introStream.Read(introPixels,i,n-i);if(k==0)throw new EndOfStreamException();i+=k;}
   var pin=GCHandle.Alloc(introPixels,GCHandleType.Pinned);
   try{introTexture.LoadRawTextureData(pin.AddrOfPinnedObject(),n);introTexture.Apply(false,false);}
   finally{pin.Free();}
   introFrame=frame;introDraws++;
  }
  void IntroTick(long stamp){
   if(!window){FinishIntro("lost-window",false);return;}
   if(!curtain||!introTexture){FinishIntro("lost-surface",true);return;}
   if(!curtain.activeInHierarchy){introLast=-1;return;}
   if(introLast<0){introLast=stamp;IntroLog("active");return;}
   introMs+=(int)Math.Clamp(stamp-introLast,0L,100L);introLast=stamp;
   int frame=introMs/40;
   if(frame>=introCount){FinishIntro("complete",true);return;}
   try{
    if(skipButton&&!skipButton.activeSelf&&introMs>=760)skipButton.SetActive(true);
    if(frame!=introFrame)UploadIntro(frame);
   }catch(Exception e){Warn(e);FinishIntro("play-error",true);}
  }
  public void Close(){
   FinishIntro("closed",false);
   if(window)window.SetActive(false);
   Destroy(window);window=null;preview=null;dual=null;statusLine=null;viewer.Release();companion.Release();pool.Clear();dynamicLabels.Clear();
   foreach(var t in thumbs.Values)Destroy(t);thumbs.Clear();
  }
  Color accent=>gold?Tint("9c722c"):Tint("bc1030");


  static GameObject Box(Transform parent,float x,float y,float w,float h){
   var go=new GameObject("ROG20");var rt=go.AddComponent<RectTransform>();rt.SetParent(parent,false);
   rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(.5f,.5f);rt.sizeDelta=new Vector2(w,h);rt.anchoredPosition=new Vector2(x,y);return go;
  }
  static Text Caption(Transform parent,string label,float x,float y,float w,int size=16){
   var txt=Box(parent,x,y,w,32).AddComponent<Text>();
   txt.font=Typeface();
   txt.fontSize=size;txt.alignment=TextAnchor.MiddleCenter;txt.supportRichText=false;txt.text=Lang78.Text(label);txt.resizeTextForBestFit=true;txt.resizeTextMinSize=9;txt.resizeTextMaxSize=size;txt.raycastTarget=false;
   return txt;
  }
  GameObject ButtonAt(Transform parent,string label,float x,float y,float width,Action act,bool neutral=false){
   var go=Box(parent,x,y,width,36);var image=go.AddComponent<Image>();image.color=neutral?new Color(.15f,.16f,.20f):accent;
   var btn=go.AddComponent<Button>();btn.targetGraphic=image;
   Caption(go.transform,label,0,0,width-4);
   btn.onClick.AddListener((UnityEngine.Events.UnityAction)(Action)(()=>{try{act();}catch(Exception e){Status("操作失败，请检查插件日志");Warn(e);}}));return go;
  }
  long nextPlace,shellTick;public long confirmUntil;
  string rowState;
  public AddProgramApp activeApp;
  static RawImage Badge(Transform parent,float x,float y,float size,string key){
   var img=Box(parent,x,y,size,size).AddComponent<RawImage>();
   img.uvRect=new Rect(0,1,1,-1);img.raycastTarget=false;img.texture=Art(key);return img;
  }
  static Button Hit(GameObject target,Action action,bool light){
   var surface=target.AddComponent<Image>();surface.color=Color.white;
   var b=target.AddComponent<Button>();b.targetGraphic=surface;
   var cb=b.colors;cb.normalColor=new Color(1,1,1,light?.17f:0);
   cb.highlightedColor=new Color(.65f,.82f,1,light?.5f:.23f);
   cb.selectedColor=cb.highlightedColor;cb.pressedColor=new Color(.28f,.57f,1,.34f);
   cb.fadeDuration=.08f;b.colors=cb;
   b.onClick.AddListener((UnityEngine.Events.UnityAction)(Action)(()=>{try{action();}catch(Exception e){Warn(e);}}));
   return b;
  }
  void Place(){
   if(!icon||!os||!os.m_desktop)return;
   var root=os.m_desktop.rectTransform;
   var area=root.rect;if(area.width<100||area.height<100)return;
   var busy=new List<Vector2>();float size=40;
   var icons=os.m_icons;
   if(icons!=null)for(int i=0;i<icons.Count;i++){
    var native=icons[i];if(!native||!native.gameObject.activeInHierarchy||!native.m_image)continue;
    var rt=native.m_image.rectTransform;
    var pt=root.InverseTransformPoint(rt.TransformPoint(rt.rect.center));
    var q=root.InverseTransformPoint(rt.TransformPoint(rt.rect.center+Vector2.right*rt.rect.width));
    if(area.Contains(pt)){
     busy.Add(new Vector2(pt.x-area.center.x,pt.y-area.center.y));
     size=Math.Clamp(Math.Abs(q.x-pt.x),29,58);
    }
   }
   float stepX=size*2.35f,stepY=size*2.12f;
   float x0=-area.width/2+stepX*.55f,y0=area.height/2-size*.85f;
   if(busy.Count>0){
    var first=busy.OrderBy(v=>v.x).First();var top=busy.Max(v=>v.y);
    if(first.x<0&&top>0){x0=first.x;y0=top;}
    var dx=busy.Select(v=>v.x-first.x).Where(v=>v>size*1.45f).DefaultIfEmpty(stepX).Min();
    var dy=busy.Select(v=>top-v.y).Where(v=>v>size*1.25f).DefaultIfEmpty(stepY).Min();
    if(dx<stepX*1.6f)stepX=dx;if(dy<stepY*1.6f)stepY=dy;
   }
   var rect=icon.GetComponent<RectTransform>();
   float scale=Math.Min(size/40,Math.Min(stepX/96,stepY/78));
   rect.localScale=new Vector3(scale,scale,1);
   for(int pass=0;pass<2;pass++){
    if(pass==1){x0=-area.width/2+stepX*.55f;y0=area.height/2-size*.85f;}
    for(float x=x0;x<=area.width/2-44*scale;x+=stepX)
     for(float y=y0;y>=-area.height/2+60*scale+35;y-=stepY){
      if(busy.Any(v=>Math.Abs(v.x-x)<stepX*.78f&&Math.Abs(v.y-y)<stepY*.79f))continue;
      rect.anchoredPosition=new Vector2(x,y-15*scale);return;
     }
   }
  }
  public void Desktop(){
   if(icon)icon.SetActive(false);Destroy(icon);icon=null;
   if(!installed||!os||!os.m_desktop)return;
   icon=Box(os.m_desktop.transform,-260,154,94,78);icon.name="ROG20 Desktop";
   Hit(icon,()=>{
    LaunchFromDesktop();
   },false);
   Badge(icon.transform,0,15,40,"shortcut");
   var text=Caption(icon.transform,"Armoury Crate",0,-18,94,13);
   text.color=Color.white;text.resizeTextForBestFit=true;text.resizeTextMinSize=10;text.resizeTextMaxSize=13;
   var shade=text.gameObject.AddComponent<UnityEngine.UI.Shadow>();
   shade.effectColor=new Color(0,0,0,.85f);shade.effectDistance=new Vector2(1,-1);
   Place();
  }
  static bool Match(string q)=>string.IsNullOrWhiteSpace(q)||"armoury crate 奥创中心 奧創中心 rog armory crate".Contains(q.Trim(),StringComparison.OrdinalIgnoreCase);
  public void Entry(AddProgramApp app){
   if(!app||!app.m_programList||!app.m_windowFrame)return;
   if(!activeApp||activeApp.Pointer!=app.Pointer)confirmUntil=0;
   activeApp=app;
   var content=app.m_programList.content;if(!content)return;
   bool add=app.m_addMode;
   var search=app.m_searchBar?app.m_searchBar.text:"";
   bool tabs=app.m_addButton&&app.m_removeButton&&app.m_addButton.gameObject.activeInHierarchy&&app.m_removeButton.gameObject.activeInHierarchy;
   bool visible=Match(search)&&(!tabs||add!=installed);
   bool asking=installed&&now<confirmUntil;
   string state=$"{installed}/{asking}/{visible}";
   if(install&&install.transform.parent==content&&rowState==state)return;
   if(install)install.SetActive(false);Destroy(install);install=null;
   rowState=state;
   if(!visible){confirmUntil=0;return;}
   float height=59;
   var prefab=app.programIconPrefab;
   if(prefab){
    var rt=prefab.GetComponent<RectTransform>();
    if(rt&&rt.rect.height>40&&rt.rect.height<94)height=rt.rect.height;
   }
   install=Box(content,0,0,Math.Max(280,content.rect.width),height);
   install.name="ROG20 Armoury Crate";
   var layout=install.AddComponent<LayoutElement>();layout.preferredHeight=height;layout.minHeight=height;layout.flexibleWidth=1;
   Hit(install,()=>{
    if(!app||!app.isActiveAndEnabled||(tabs&&app.m_addMode==installed))return;
    if(installed&&now>=confirmUntil){confirmUntil=now+5000;Entry(app);return;}
    confirmUntil=0;installed=!installed;Persist();Close();Desktop();Entry(app);
    self.Log.LogInfo("Installed="+installed+" case="+cas.Pointer);
   },true);
   void Align(RectTransform r,float anchor,float dx,float dy){
    r.anchorMin=r.anchorMax=new Vector2(anchor,.5f);r.anchoredPosition=new Vector2(dx,dy);
   }
   float logo=height*.78f;
   Align(Badge(install.transform,0,0,logo,"shortcut").rectTransform,0,height*.52f,0);
   var main=Caption(install.transform,asking?"再次点击确认卸载":"Armoury Crate",0,0,174,13);
   main.alignment=TextAnchor.MiddleLeft;main.color=Tint(asking?"b5243c":"171b25");
   main.rectTransform.pivot=new Vector2(0,.5f);Align(main.rectTransform,0,height*1.14f,8);
   var sub=Caption(install.transform,asking?"保留屏幕设置和素材":"奥创中心   ·   ROG",0,0,164,11);
   sub.alignment=TextAnchor.MiddleLeft;sub.color=Tint("555e70");sub.rectTransform.pivot=new Vector2(0,.5f);Align(sub.rectTransform,0,height*1.14f,-10);
   Align(Badge(install.transform,0,0,height*.62f,installed?"minus":"plus").rectTransform,1,-height*.86f,0);
   install.transform.SetAsFirstSibling();
  }

  Process importing;
  string result;
  void Import(string mode){
   if(importing!=null){Status("请等待当前导入完成");return;}
   Directory.CreateDirectory(lib);
   string runtime=Path.Combine(dir,"Runtime","python.exe");
   if(!File.Exists(runtime))runtime="python.exe";
   result=Path.Combine(lib,".result-"+Guid.NewGuid().ToString("N")+".txt");
   var psi=new ProcessStartInfo(runtime){UseShellExecute=false,CreateNoWindow=true};
   psi.Environment["ROG20_LANG"]=Lang78.Current.ToString();
   foreach(var arg in new[]{"-B",Path.Combine(dir,"decode.py"),mode,lib,result})psi.ArgumentList.Add(arg);
   if(mode=="rename")psi.ArgumentList.Add(Relative(media));
   importing=Process.Start(psi);Status(mode=="rename"?"正在重命名…":"正在导入…");
  }
  void FinishImport(){
   int exit=importing.ExitCode;
   try{File.Delete(result+".progress");}catch(IOException){}
   importing.Dispose();importing=null;
   if(exit!=0||!File.Exists(result)){Status("导入失败，请检查 Python 和 Pillow");self.Log.LogWarning("Import exit "+exit+" result missing");return;}
   var rows=File.ReadAllLines(result);File.Delete(result);
   if(rows.Length!=4){Status("无法读取导入结果");return;}
   self.Log.LogInfo($"Import {rows[0]} accepted={rows[2]} failed={rows[3]}");
   if(rows[0]!="ok"){
    Status(rows[0]=="cancel"?"已取消":rows[0]=="empty"?"目录中没有支持的素材":"导入失败，请查看 Library/errors.txt");return;
   }
   if(rows[1].Length==64&&rows[1].All(Uri.IsHexDigit))Marker(rows[1],"hidden",false);
   RefreshLibrary();
   string imported=Resolve(rows[1]);
   if(imported==null){Status("缓存不可用");return;}
   media=imported;index=files.IndexOf(media);showingQueue=false;previewFrom=now;start=0;
   Status("已导入或更新 "+rows[2]+" 项，失败 "+rows[3]+" 项。点应用播放");
   filter=0;AlignPage();
   if(window)Open();
  }
  int page,filter,offset,qpage,qactive,devicePage;
  bool confirm;
  readonly HashSet<string> excluded=new();
  int[] Picks()=>Enumerable.Range(0,files.Count).Where(i=>filter switch{1=>!IsImported(files[i]),2=>IsImported(files[i]),3=>Marked(Relative(files[i]),"fav"),_=>true}).ToArray();
  void AlignPage(){offset=page==1?Math.Max(0,Array.IndexOf(Picks(),index))/10*10:index/6*6;}
  void RevertFile(string file){
   foreach(var k in settings.Keys.ToArray()){
    var s=settings[k];
    if(s.file==file)s.file=null;
    if(s.queue.Contains(file))s.queue=s.queue.Where(x=>x!=file).ToArray();
   }
   queue.RemoveAll(f=>f==file);if(queue.Count==0)showingQueue=false;
   if(thumbs.Remove(file,out var tex))Destroy(tex);
   RefreshLibrary();AlignPage();if(window)Open();
  }
  void PlayAt(int i){
   index=i;media=files[i];showingQueue=false;previewFrom=now;
   Status("预览   /   "+DefaultLabel(media));
  }
  void ActionFor(string id){
   try{
    bool confirmed=confirm;confirm=false;start=0;
    int d=id.EndsWith("-")?-1:1;
    int n=0;bool Num(string prefix)=>id.StartsWith(prefix,StringComparison.Ordinal)&&int.TryParse(id.Substring(prefix.Length),out n);
    if(Num("seek")){previewFrom=now-(long)(Get(media).duration*n/10.0/edit.speed);showingQueue=false;}
    else if(Num("page")){page=n;AlignPage();}
    else if(Num("file")){PlayAt(n);}
    else if(Num("dev")){Select(shown[n]);Status("正在编辑   /   "+selected);}
    else if(Num("link")){
     if(shown[n]!=selected&&!excluded.Add(shown[n]))excluded.Remove(shown[n]);
     Status("参与联动的设备   /   "+string.Join(" + ",shown.Where(k=>!excluded.Contains(k))));
    }
    else if(Num("filter")){filter=n;offset=0;}
    else if(Num("mode")){mode=n;excluded.Clear();Status(n==0?"仅更改选中的设备":n==1?"同步起播，点设备右侧的勾选参与联动的屏幕":"选择金色脉冲可预览连续跨屏动画");}
    else if(Num("size"))edit.sz=n;
    else if(Num("quality")){edit.quality=n;Status("画质已预选，回设备页点应用生效");}
    else if(Num("tone"))edit.tone=n;
    else if(Num("metric")){edit.mask^=1<<n;Status("可在预览区拖动监控文字，点应用生效");}
    else if(Num("preset"))profile=n;
    else if(Num("up")||Num("down")){
     int to=n+(id.StartsWith("up")?-1:1);
     if(to>=0&&to<queue.Count){(queue[to],queue[n])=(queue[n],queue[to]);qactive=to;qpage=to/6*6;previewFrom=now;}
    }else if(Num("del")){
     queue.RemoveAt(n);qactive=Math.Max(0,Math.Min(n,queue.Count-1));qpage=qactive/6*6;
     showingQueue=queue.Count>0;previewFrom=now;
    }else if(Num("q")){
     qactive=n;showingQueue=true;media=queue[n];index=files.IndexOf(media);
     previewFrom=now-n*edit.interval;
    }else switch(id){
     case "close":Close();return;
     case "fanGold":case "fanRGB":fanRGB=id=="fanRGB";Persist();Status(fanRGB?"风扇 RGB 已交给原生灯光软件":"风扇已切换为金色常亮");break;
     case "classicIntro":case "goldIntro":case "shortIntro":anniversary=id!="classicIntro";shortGold=id=="shortIntro";Persist();Status("已保存启动动画，下次打开时播放");break;
     case "introPreview":BeginIntro("preview");return;
     case "min":if(window)window.SetActive(false);return;
     case "lang78":Lang78.Next();break;
     case "red":case "gold":case "theme":gold=id=="theme"?!gold:id=="gold";Persist();break;
     case "pick":case "scan":case "rename":Import(id);return;
     case "refresh":RefreshLibrary();AlignPage();Status("媒体库已更新");break;
     case "folder":
      var inbox=Path.Combine(lib,"Inbox");Directory.CreateDirectory(inbox);Process.Start("explorer.exe","\""+inbox+"\"");return;
     case "unhide":
      foreach(var folder in Directory.GetDirectories(lib)){
       var key=Path.GetFileName(folder);
       if(key.Length==64&&key.All(Uri.IsHexDigit))Marker(key,"hidden",false);
      }
      RefreshLibrary();filter=2;offset=0;Status("已重新显示移除的素材");break;
     case "fav":
      Marker(Relative(media),"fav",!Marked(Relative(media),"fav"));break;
     case "no":break;
     case "remove":
      if(!IsImported(media))return;
      if(!confirmed){confirm=true;break;}
      var discard=media;Marker(Relative(discard),"hidden",true);clips.Remove(discard);
      foreach(var pc in pcs.Values)if(pc.files.Count>0)pc.RevertFile(discard);
      Status("已移出媒体库，保留缓存和原文件");break;
     case "prev":case "next":
      int step=page==1?10:6,max=page==1?Picks().Length:files.Count;
      offset+=step*(id=="prev"?-1:1);if(offset<0)offset=Math.Max(0,max-1)/step*step;else if(offset>=max)offset=0;break;
     case "dev-":case "dev+":devicePage=(devicePage/3+d+(shown.Length+2)/3)%((shown.Length+2)/3)*3;break;
     case "qprev":case "qnext":
      qpage+=id=="qprev"?-6:6;if(qpage<0)qpage=Math.Max(0,queue.Count-1)/6*6;else if(qpage>=queue.Count)qpage=0;break;
     case "fill":edit.cover=!edit.cover;break;
     case "loop":edit.once=!edit.once;previewFrom=now;break;
     case "rotate":edit.turn=(edit.turn+1)%4;break;
     case "mirror":edit.mirror=!edit.mirror;break;
     case "flip":edit.flip=!edit.flip;break;
     case "zoom-":case "zoom+":edit.zoom=Math.Clamp(edit.zoom+.25f*d,1,3);break;
     case "light-":case "light+":edit.light=Math.Clamp(edit.light+10*d,10,160);break;
     case "speed-":case "speed+":edit.speed=Math.Clamp(edit.speed+.25f*d,.25f,3);previewFrom=now;break;
     case "interval-":case "interval+":edit.interval=Math.Clamp(edit.interval+d*5000,5000,60000);break;
     case "center":edit.px=edit.py=0;break;
     case "dial":edit.dials=!edit.dials;break;
     case "none":edit.mask=0;break;
     case "centerData":edit.ox=edit.oy=.5f;break;
     case "default":edit=new();mode=0;queue.Clear();PlayAt(files.IndexOf(Default(PreviewSlot)));AlignPage();Status("已预览默认设置，点应用生效");break;
     case "cancel":Select(selected);Status("已还原到上次应用的画面");break;
     case "apply":Apply();break;
     case "add":
      if(page==0&&showingQueue){page=2;break;}
      if(queue.Count>=100){Status("播放列表已满");return;}
      queue.Add(media);qactive=queue.Count-1;qpage=qactive/6*6;showingQueue=true;previewFrom=now;
      Status("已加入列表   /   "+queue.Count+" 项");break;
     case "queue":showingQueue=!showingQueue&&queue.Count>0;previewFrom=now;break;
     case "random":edit.shuffle=!edit.shuffle;break;
     case "clear":queue.Clear();showingQueue=false;qactive=qpage=0;break;
     case "save":SavePreset();break;
     case "load":LoadPreset();break;
    }
    Open();
   }catch(Exception e){Status("操作失败，请查看插件日志");Warn(e);}
  }
  Panel DisplayState(){
   int[] picks=Picks();
   if(page==1&&offset>=picks.Length)offset=0;
   if(devicePage>=shown.Length)devicePage=0;
   var names=shown.Select(k=>{
    if(k=="AIO")return "RYUJIN 360";
    var label=screens.Values.First(s=>s.key==k).label;
    string suffix=k.StartsWith("PCI ")?k.Substring(4):"?";
    return (label.StartsWith("32G")?"5090 32G":label.StartsWith("24G")?"5090 D V2":"GPU")+"  ·  "+suffix;
   }).ToArray();
   string fitting(float n)=>n.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture);
   return new Panel{fanRGB=fanRGB,shortGold=shortGold,anniversary=anniversary,
    quality=edit.quality,dials=edit.dials,page=page,mode=mode,slot=PreviewSlot,filter=filter,devicePage=devicePage,selected=Array.IndexOf(shown,selected),devices=names,
    links=shown.Select(k=>!excluded.Contains(k)).ToArray(),gold=gold,media=files.Select(DefaultLabel).ToArray(),filename=DefaultLabel(media),
    idx=index,picks=picks,offset=offset,qpage=qpage,qactive=qactive,seconds=edit.interval/1000,
    playList=showingQueue,items=queue.Select(DefaultLabel).ToArray(),random=edit.shuffle,once=edit.once,
    light=edit.light,fill=edit.cover,mirror=edit.mirror,flip=edit.flip,turn=edit.turn,zoom=fitting(edit.zoom),speed=fitting(edit.speed),
    tier=profile,mask=edit.mask,sz=edit.sz,tone=edit.tone,values=Metrics(selected??"AIO"),sensors=Telemetry.Labels,
    status=status,clock=DateTime.Now.ToString("HH:mm:ss"),hasPower=screens.Values.Any(s=>s.slot==31),value=watt<0?"--":watt.ToString(),
    confirm=confirm,favorite=Marked(Relative(media),"fav"),local=IsImported(media),
    machine="自动保存   /   "+store.Status+"      ·      媒体库由所有电脑共享",
    hint=IsImported(media)?"本地导入   /   原件移走后仍可使用":index<2?"周年配对素材   /   项目自制":"内置动画与校验图   /   项目自制"};
  }


  static readonly Dictionary<string,Texture2D> art=new();
  static Font uiFont;
  static bool ownsFont;
  static Color Tint(string hex){
   int c=Convert.ToInt32(hex,16);
   return new Color(((c>>16)&255)/255f,((c>>8)&255)/255f,(c&255)/255f,1);
  }
  static Font Typeface(){
   if(uiFont)return uiFont;
   try{
    uiFont=Font.CreateDynamicFontFromOSFont("Microsoft YaHei",20);
    if(uiFont){ownsFont=true;uiFont.hideFlags=HideFlags.DontSave;}
   }catch(Exception e){Warn(e);}
   if(!uiFont){ownsFont=false;uiFont=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");}
   return uiFont;
  }
  public static void DropArt(){
   foreach(var t in art.Values)Destroy(t);art.Clear();if(ownsFont)Destroy(uiFont);uiFont=null;
  }
  static Texture2D MakeTexture(int w,int h,uint[] data){
   var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
   var pin=GCHandle.Alloc(data,GCHandleType.Pinned);
   try{
    tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;tex.hideFlags=HideFlags.DontSave;
    tex.LoadRawTextureData(pin.AddrOfPinnedObject(),w*h*4);tex.Apply(false,true);
    return tex;
   }catch{Destroy(tex);throw;}finally{pin.Free();}
  }
  static Texture2D Art(string key){
   if(!art.TryGetValue(key,out var t)||!t)art[key]=t=key=="back"?MakeTexture(422,320,Artwork.Back()):MakeTexture(64,64,Artwork.Icon(key));
   return t;
  }
  readonly Dictionary<string,Texture2D> thumbs=new();
  Texture2D Thumb(string file){
   if(thumbs.TryGetValue(file,out var tex)&&tex)return tex;
   try{
    using var r=new BinaryReader(File.OpenRead(file));
    if(r.ReadInt32()!=0x31304341)throw new InvalidDataException();
    int w=r.ReadInt32(),h=r.ReadInt32();r.ReadInt32();
    if(w<1||h<1||w>768||h>512)throw new InvalidDataException();
    var bytes=r.ReadBytes(w*h*4);
    if(bytes.Length!=w*h*4)throw new EndOfStreamException();
    var buf=MemoryMarshal.Cast<byte,uint>(bytes.AsSpan());
    int stride=Math.Max(1,w/156),tw=w/stride,th=Math.Max(1,h/stride);
    var data=new uint[tw*th];
    for(int y=0;y<th;y++)for(int x=0;x<tw;x++)data[y*tw+x]=buf[(h-1-y*stride)*w+x*stride];
    return thumbs[file]=MakeTexture(tw,th,data);
   }catch(Exception e){if(failed.Add(file))Warn(e);return Texture2D.blackTexture;}
  }
  class Piece {
   public GameObject go;public Text text;public Image box;public RawImage image;
   public string command;public RectTransform rect;
  }
  readonly Dictionary<string,Piece> pool=new();
  readonly Dictionary<string,Text> dynamicLabels=new();
  float displayScale=1;
  void Drag(BaseEventData raw){
   try{
    var p=raw.TryCast<PointerEventData>();if(p==null||!preview)return;
    var delta=p.delta;float dx=delta.x/(displayScale*preview.rectTransform.rect.width),dy=-delta.y/(displayScale*preview.rectTransform.rect.height);
    if(page==3){edit.ox=Math.Clamp(edit.ox+dx,0,1);edit.oy=Math.Clamp(edit.oy+dy,0,1);}
    else{edit.px=Math.Clamp(edit.px+dx*2,-1,1);edit.py=Math.Clamp(edit.py+dy*2,-1,1);}
   }catch(Exception e){Warn(e);}
  }
  Piece Create(Panel.Node n){
   var p=new Piece();p.go=Box(window.transform,0,0,1,1);p.rect=p.go.GetComponent<RectTransform>();
   if(n.k=="text"){
    var t=p.text=p.go.AddComponent<Text>();t.font=Typeface();t.supportRichText=false;t.raycastTarget=false;
    t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;
   }else if(n.k=="box"){
    var b=p.box=p.go.AddComponent<Image>();b.raycastTarget=n.act!=""||n.w==Panel.W;
    if(n.act!=""){
     var btn=p.go.AddComponent<Button>();btn.targetGraphic=b;
     btn.onClick.AddListener((UnityEngine.Events.UnityAction)(Action)(()=>ActionFor(p.command)));
    }
   }else{
    p.image=p.go.AddComponent<RawImage>();p.image.uvRect=new Rect(0,1,1,-1);p.image.raycastTarget=n.k=="preview";
    if(n.k=="preview"){
     try{
      var trg=p.go.AddComponent<EventTrigger>();
      var item=new EventTrigger.Entry{eventID=EventTriggerType.Drag};
      item.callback.AddListener((UnityEngine.Events.UnityAction<BaseEventData>)(Action<BaseEventData>)Drag);
      trg.triggers.Add(item);
     }catch(Exception e){Warn(e);}
    }
   }
   return p;
  }
  void FrameWindow(){
   if(!window){
    pool.Clear();window=Box(os.m_desktop.transform,0,0,Panel.W,Panel.H);
    window.name="ROG20 Armoury Crate";
   }
   var bounds=os.m_desktop.GetComponent<RectTransform>();
   displayScale=bounds&&bounds.rect.width>=400&&bounds.rect.height>=300?
    Math.Min(1.5f,Math.Min((bounds.rect.width-16)/Panel.W,(bounds.rect.height-38)/Panel.H)):.72f;
   window.transform.localScale=new Vector3(displayScale,displayScale,1);
   window.transform.SetAsLastSibling();
  }
  void Open(){
   if(introStream!=null||!os||!os.m_desktop)return;
   if(files.Count==0)RefreshLibrary();
   shown=Keys();if(shown.Length>0&&!shown.Contains(selected))Select(shown[0]);
   if(shown.Length==0)selected=null;
   edit.queue=showingQueue?queue.ToArray():Array.Empty<string>();
   FrameWindow();
   foreach(var p in pool.Values)if(p.go)p.go.SetActive(false);
   dynamicLabels.Clear();preview=null;dual=null;statusLine=null;
   var counts=new Dictionary<string,int>();var live=new HashSet<string>();
   var nodes=DisplayState().Build();
   foreach(var n in nodes){
    var kind=n.k+(n.act==""?"":"!");
    counts.TryGetValue(kind,out var i);counts[kind]=i+1;
    string key=kind+i;
    if(!pool.TryGetValue(key,out var p)||!p.go)p=pool[key]=Create(n);
    p.go.SetActive(true);p.command=n.act;p.rect.SetAsLastSibling();
    int w=n.w,h=n.h;
    if(p.text){
     var t=p.text;t.text=Lang78.Text(n.txt??"");t.color=Tint(n.c);t.fontSize=n.size;t.fontStyle=n.bold?FontStyle.Bold:FontStyle.Normal;
     t.alignment=n.align==1?TextAnchor.MiddleCenter:n.align==2?TextAnchor.MiddleRight:TextAnchor.MiddleLeft;
     t.resizeTextForBestFit=true;t.resizeTextMinSize=Math.Min(10,n.size);t.resizeTextMaxSize=n.size;
     if(n.bind=="status")statusLine=t;
     if(n.bind!="")dynamicLabels[n.bind]=t;
    }else if(p.box){p.box.color=Tint(n.c);p.box.raycastTarget=n.act!=""||n.w==Panel.W;}
    else{
     var r=p.image;r.color=Tint(n.c);
     if(n.k=="dual"){dual=r;r.texture=companion.tex?companion.tex:Texture2D.blackTexture;}
     else if(n.k=="preview"){preview=r;r.texture=viewer.tex?viewer.tex:Texture2D.blackTexture;}
     else if(n.k=="thumb"){
      string file=files[int.Parse(n.txt)];live.Add(file);var t=Thumb(file);r.texture=t;
      float s=Math.Min((float)w/t.width,(float)h/t.height);
      w=Math.Max(1,(int)(t.width*s));h=Math.Max(1,(int)(t.height*s));
     }else r.texture=Art(n.k=="back"?"back":n.txt);
    }
    p.rect.sizeDelta=new Vector2(w,h);p.rect.anchoredPosition=new Vector2(n.x+(n.w-Panel.W)*.5f,(Panel.H-n.h)*.5f-n.y);
   }
   if(thumbs.Count>22)foreach(var k in thumbs.Keys.Except(live).ToArray()){Destroy(thumbs[k]);thumbs.Remove(k);}
   sample=0;
  }



 }
 static Dictionary<IntPtr,PC> pcs=new();
 static PC Find(Case c){if(!c)return null;if(!pcs.TryGetValue(c.Pointer,out var pc))pcs[c.Pointer]=pc=new PC{cas=c};return pc;}
 static void Tick(ComputerSim __instance){
 try{var pc=Find(__instance.m_case);if(pc==null)return;if(pc.sim&&pc.sim.Pointer!=__instance.Pointer)pc.scan=0;pc.sim=__instance;pc.Update(__instance.m_isRunning);pc.WireTick();}catch(Exception e){Warn(e);}}
 static void Off(ComputerSim __instance){try{var pc=Find(__instance.m_case);if(pc!=null){pc.tick=0;pc.Close();pc.Update(false);}}catch(Exception e){Warn(e);}}
 static void Dark82(MeshRenderer r){
  var m=r.sharedMaterials;
  if(m.Length<=31||!m[31]||!m[31].name.StartsWith("ROG20_case_32_Silkscreen Wattage display"))return;
  var b=new MaterialPropertyBlock();r.GetPropertyBlock(b,31);
  foreach(var prop in new[]{"_BaseColorMap","_MainTex","_EmissiveColorMap"})b.SetTexture(prop,Texture2D.blackTexture);
  r.SetPropertyBlock(b,31);
 }
 static void Init82(Case __instance){
  try{
   if(!__instance)return;
   Init84(__instance);
   foreach(var r in __instance.GetComponentsInChildren<MeshRenderer>(true))if(r&&r.name=="Chassis")Dark82(r);
  }catch(Exception e){Warn(e);}
 }
 static void Remove(Case __instance){try{if(pcs.Remove(__instance.Pointer,out var pc))pc.Dispose();}catch(Exception e){Warn(e);}}
 static void ListApp(AddProgramApp __instance){
 try{var os=__instance.m_windowFrame?.m_os;if(!os||os.RunningOnTablet?.Invoke()==true)return;var pc=Find(os.GetCase());if(pc==null)return;
 pc.os=os;pc.Identify();pc.Entry(__instance);}catch(Exception e){Warn(e);}}
 static void Startup(OS __instance){try{if(__instance.RunningOnTablet?.Invoke()==true)return;var pc=Find(__instance.GetCase());if(pc!=null){pc.os=__instance;pc.Identify();pc.Desktop();}}catch(Exception e){Warn(e);}}
 static void Hide(AddProgramApp __instance){
 try{var c=__instance.m_windowFrame?.m_os?.GetCase();if(c&&pcs.TryGetValue(c.Pointer,out var pc)){if(pc.activeApp&&pc.activeApp.Pointer!=__instance.Pointer)return;pc.activeApp=null;pc.confirmUntil=0;Destroy(pc.install);pc.install=null;}}catch(Exception e){Warn(e);}}
 static int fanLog;
 static void Init84(Case c){
  try{if(c&&c.m_computer?.caseID?.m_partId==Hel83)Find(c)?.Apply84();}catch(Exception ex){Warn(ex);}
 }
 static void InspectFan(Fan __instance, Slot __0){
  try{if(__0)Init84(__0.GetCase());}catch(Exception ex){Warn(ex);}
  try{if(__instance&&__0&&(__instance.name==Eye140||__0.part?.m_partId==Eye140||__instance.name==Big83||__0.part?.m_partId==Big83||__instance.name==FanA||__instance.name==FanB||__0.part?.m_partId==FanA||__0.part?.m_partId==FanB)){
 var pc=Find(__0.GetCase());if(pc!=null)foreach(var r in __instance.GetComponentsInChildren<MeshRenderer>(true)){self.Log.LogInfo("[Fan55] "+__instance.name+" "+r.name);pc.AddFan(r);}
 }}catch(Exception e){Warn(e);}
 try{if(fanLog++<40&&__instance&&__0)self.Log.LogInfo($"Fan init {__instance.name} slot={__0.name} case={__0.GetCase()?.m_computer?.caseID?.m_partId}");}catch{}
 }
 public override void Load(){
 self=this;
 void Hook(Type type,string name,string cb,bool pre=false){
 var h=new HarmonyMethod(typeof(Crate),cb);patch.Patch(AccessTools.Method(type,name),pre?h:null,pre?null:h);}
 try{Hook(typeof(ComputerSim),"Update",nameof(Tick));Hook(typeof(ComputerSim),"TurnOff",nameof(Off),true);Hook(typeof(Case),"OnDestroy",nameof(Remove),true);Hook(typeof(AddProgramApp),"UpdateProgramList",nameof(ListApp));Hook(typeof(AddProgramApp),"OnDisable",nameof(Hide),true);Hook(typeof(OS),"OnStartup",nameof(Startup));try{Hook(typeof(Fan),"SetupModularFan",nameof(InspectFan));}catch(Exception ex){Warn(ex);}AddGuards();
 try{Hook(typeof(LightingApp),"OnApply",nameof(Apply64));Hook(typeof(LightingApp),"OnPowerButtonPressed",nameof(Apply64));}catch(Exception e){Warn(e);}
 try{Hook(typeof(CableInstance),"Update",nameof(Cable70));Hook(typeof(CableMesh),"Update",nameof(Mesh75));Hook(typeof(CableMesh),"BuildMesh",nameof(Mesh75));}catch(Exception ex){Warn(ex);}
 try{
  var mk=AccessTools.Method(typeof(Slot),"InstantiateStandOffs",new[]{typeof(ComponentPC)});
  patch.Patch(mk,prefix:new HarmonyMethod(typeof(Crate),nameof(BeforePosts77)),postfix:new HarmonyMethod(typeof(Crate),nameof(AfterPosts77)));
  Log.LogInfo("[Mount77] generation hook ready");
 }catch(Exception ex){Warn(ex);}
 try{Hook(typeof(Slot),"InstantiatePreloadedPart",nameof(Spawn66));Hook(typeof(Slot),"InstantiatePlaceholderPart",nameof(Spawn66));}catch(Exception e){Warn(e);}
 try{Hook(typeof(Fan),"EnableBlur",nameof(Blur66),true);}catch(Exception e){Warn(e);}
 try{Hook(typeof(Slot),"AddToDynamicBlockedBy",nameof(Path67),true);}catch(Exception e){Warn(e);}
 try{Hook(typeof(Slot),"SetPCIBlockers",nameof(Prepare68),true);}catch(Exception e){Warn(e);}
 try{Hook(typeof(ComponentPC),"SetupPCISlots",nameof(Align65),true);}catch(Exception e){Warn(e);}
 try{Hook(typeof(ItemDisplay),"LoadImageLocal",nameof(Inventory55),true);Hook(typeof(ItemDisplay),"Initialise",nameof(Refresh76));Hook(typeof(ItemDisplay),"RefreshItem",nameof(Refresh76));}catch(Exception ex){Warn(ex);}
 try{Hook(typeof(BaseShopItem),"LoadImageLocal",nameof(Shop55),true);}catch(Exception ex){Warn(ex);}
 try{Hook(typeof(Slot),"AddToDynamicCollidesWith",nameof(Contact56),true);}catch(Exception ex){Warn(ex);}
 try{Hook(typeof(Slot),"AddToDynamicBlockedBy",nameof(Travel56),true);}catch(Exception ex){Warn(ex);}
 foreach(var check90 in new[]{"IsBlockedByEATXMB","get_componentCollides","get_pathBlocked","get_blockedNoCollision","get_blocked","Blocked"})
  try{Hook(typeof(Slot),check90,nameof(AllowPanel90));}catch(Exception e){Warn(e);}
 try{Hook(typeof(Slot),"CurrentBlockers",nameof(Block55));Hook(typeof(Slot),"CurrentBlockers",nameof(Before89),true);}catch(Exception ex){Warn(ex);}
 try{Hook(typeof(Slot),"CanInstallFanOrRadiator",nameof(Rad55));}catch(Exception ex){Warn(ex);}
 try{Hook(typeof(CableApp),"OnEnable",nameof(Offer));Hook(typeof(CableApp),"AddItem",nameof(PriceKit),true);}catch(Exception e){Warn(e);}
 try{Hook(typeof(PartsDatabase),"Load",nameof(FanLoad),true);}catch(Exception e){Warn(e);}
 try{Hook(typeof(PartsDatabase),"ImportFromHTML",nameof(FanCatalog),true);}catch(Exception e){Warn(e);}
 try{Hook(typeof(LED),"SetColourInternal",nameof(Rgb58));}catch(Exception e){Warn(e);}
 try{Hook(typeof(LED),"Awake",nameof(FanLed),true);Hook(typeof(LEDDriver),"RegisterLEDs",nameof(FanRegister),true);}catch(Exception e){Warn(e);}
 try{Hook(typeof(Case),nameof(Case.Start),nameof(Init82));}catch(Exception e){Warn(e);}
 MachineStore.Register(patch,msg=>Log.LogInfo(msg));Log.LogInfo("Edition 20 / 1.17.14.16 ready");}
 catch{patch.UnpatchSelf();throw;}}
 public override bool Unload(){patch.UnpatchSelf();foreach(var pc in pcs.Values)pc.Dispose();pcs.Clear();clips.Clear();failed.Clear();MachineStore.Reset();DropFans();PC.DropArt();return true;}
}



public partial class Crate {
 static int Start62(string slot,float z,int current){
  if(slot=="Slot_GPU_T"&&current==1&&Math.Abs(z-.38181f)<.001f)return 2;
  if(slot=="Slot_GPU_B"&&current==5&&Math.Abs(z-.790648f)<.001f)return 6;
  return current;
 }
 static void Align65(ComponentPC __instance){
  try{
   if(!__instance)return;
   var name=__instance.name;
   if(name!="Motherboard_ASUS_E20_X870E"&&!name.StartsWith("MB_ASUS_ROG_CROSSHAIR_X870E_EDITION20")&&__instance.Slot?.part?.m_partId!="Motherboard_ASUS_E20_X870E")return;
   var c=__instance.GetComponentInParent<Case>();
   if(!c&&__instance.Slot)c=__instance.Slot.GetCase();
   var id=c?c.m_computer?.caseID?.m_partId:null;
   if(string.IsNullOrEmpty(id)||id=="Case_ASUS_E20_GR20")return;
   foreach(var slot in __instance.GetComponentsInChildren<Slot>(true)){
    var old=slot.firstSlotOccupied;
    int start=Start62(slot.name,slot.transform.localPosition.z,old);
    if(old==start||slot.m_GPURiserMBSlot)continue;
    slot.firstSlotOccupied=start;
    self.Log.LogInfo($"[PCI65] {id} {slot.name} {old}->{start}");
   }
  }catch(Exception e){Warn(e);}
 }
}
public partial class Crate {
 static int count66;
 static bool Mismatch66(string name,int vertices,int weights){
  return vertices>0&&weights!=vertices&&(name=="ROG20 ARGB 1"||name=="ROG20 ARGB 2"||
    name.StartsWith("ROG20_gpu_Fans.")||name.StartsWith("ROG20_gpu_Astral_Rear_Fan")||name.StartsWith("ROG20_aio_Fan_"));
 }
 static void Blur66(Fan __instance,ref bool __0){
  try{
   if(!__0||!__instance)return;
   var renderer=__instance.fanRenderer;
   var f=renderer?renderer.GetComponent<MeshFilter>():null;
   if(!f&&__instance.rotator)f=__instance.rotator.GetComponent<MeshFilter>();
   if(!f||!f.sharedMesh)return;
   var mesh=f.sharedMesh;
   if(!mesh.name.StartsWith("ROG20"))return;
   int weights=__instance.BlurData?.Weights?.Length??0;
   if(!Mismatch66(mesh.name,mesh.vertexCount,weights))return;
   __0=false;
   if(count66++<20)self.Log.LogInfo($"[Blur66] {mesh.name} vertices={mesh.vertexCount} weights={weights}");
  }catch(Exception e){Warn(e);}
 }
 static int Display66(string id,string renderer){
  if(id==CoolID&&renderer=="Blockhead")return 19;
  if((id=="GPU_ASUS_E20_5090"||id=="GPU_ASUS_E20_5090_32G")&&renderer=="GPU_Frame")return 57;
  return -1;
 }
 static void Spawn66(Slot __instance,PartInstance __0,ComponentPC __result){
  try{
   if(__instance&&__result&&(__instance.name is "Slot_Lid_Left" or "Slot_PSU_Cover_01" or "Slot_Multifuncion" or "Slot_Lid_Right")){
    var owner=__instance.GetCase();
    if(owner&&owner.m_computer?.caseID?.m_partId==Hel83)Find(owner)?.Spawn88(__result);
   }
   var id=__0?.m_partId;
   if(!__result||!__instance||(id!="Motherboard_ASUS_E20_X870E"&&id!=CoolID&&id!="GPU_ASUS_E20_5090"&&id!="GPU_ASUS_E20_5090_32G"))return;
   var cas=__instance.GetCase();
   var pc=cas&&cas.m_computer!=null?Find(cas):null;
   if(pc!=null)pc.scan=0;
   foreach(var r in __result.GetComponentsInChildren<MeshRenderer>(true)){
    if(!r)continue;
    if(pc!=null&&(id==CoolID||id=="Motherboard_ASUS_E20_X870E"))try{pc.Assemble70(r,id);}catch(Exception e){Warn(e);}
    int k=Display66(id,r.name);
    if(k<0)continue;
    var m=r.sharedMaterials;
    if(m.Length<=k||!m[k]||!m[k].name.StartsWith(k==19?"ROG20_aio_32_AMOLED":"ROG20_gpu_58_Panoramic AMOLED"))continue;
    var b=new MaterialPropertyBlock();r.GetPropertyBlock(b,k);
    foreach(var prop in new[]{"_BaseColorMap","_MainTex","_EmissiveColorMap"})b.SetTexture(prop,Texture2D.blackTexture);
    r.SetPropertyBlock(b,k);
    self.Log.LogInfo("[Display66] "+id+" black on creation");
   }
  }catch(Exception e){Warn(e);}
 }
 partial class PC{
  public void Assemble70(MeshRenderer r,string id){
   if(id=="Motherboard_ASUS_E20_X870E"){
    if(r.name=="_MSI_X870E_GODLIKE")Seat73(r);
    return;
   }
   if(r.name=="Radiator"){Reference69();RadArt58(r);}
   if(r.name=="Case_1"||r.name=="Case_2"||r.name=="Case_3"){
    Reference69();AddFan(r);
   }
  }
  IntPtr seen70;
  public void CableReady70(IntPtr cable){
   if(now<nextCheck)return;
   WireTick();
   if(seen70==cable)return;
   seen70=cable;Reference69();CleanFans(false);
   foreach(var r in cas.GetComponentsInChildren<MeshRenderer>()){
    if(r.name=="_MSI_X870E_GODLIKE")Seat73(r);
    if(r.name=="Radiator")RadArt58(r);
    if(r.name=="Case_1"||r.name=="Case_2"||r.name=="Case_3")AddFan(r);
   }
  }
 }
}
public partial class Crate {
 static bool Permit68(string id,bool one,bool two,bool three){
  return one&&!two&&!three&&(id=="GPU_ASUS_E20_5090"||id=="GPU_ASUS_E20_5090_32G");
 }
 static void Prepare68(Slot __instance,int __0){
  try{
   var s=__instance;
   if(!s||__0!=2||s.name!="Slot_GPU_T"||s.m_GPURiserMBSlot||s.firstSlotOccupied!=1)return;
   var c=s.GetCase();var save=c?c.m_computer:null;
   if(save?.caseID?.m_partId is not ("Case_Asus_1" or Hel83)||save.motherboardID?.m_partId!="Motherboard_ASUS_E20_X870E")return;
   if(Start62(s.name,s.transform.localPosition.z,1)!=2)return;
   s.firstSlotOccupied=2;self.Log.LogInfo("[PCI68] Helios X870E top 02+03");
  }catch(Exception e){Warn(e);}
 }
}
public partial class Crate {
 static void Mesh75(CableMesh __instance){
  try{
   if(!__instance)return;
   var line=__instance.m_CableInstance;
   if(!line||!line.m_case)return;
   if(!line.Installing&&!line.Uninstalling&&!__instance.m_isPreview){
    if(line.m_cableMesh==__instance&&pcs.TryGetValue(line.m_case.Pointer,out var pc))pc.Check80(line);
    return;
   }
   if(line.m_cableMesh==__instance)Find(line.m_case)?.Motion75(line);
  }catch(Exception e){Warn(e);}
 }
 static void Cable70(CableInstance __instance){
  try{
   if(!__instance)return;
   if(__instance.m_case&&__instance.m_cableMesh&&(__instance.Installing||__instance.Uninstalling||__instance.m_cableMesh.m_isPreview)){
    Find(__instance.m_case)?.Motion75(__instance);return;
   }
   if(__instance.m_case&&pcs.TryGetValue(__instance.m_case.Pointer,out var wirePC))wirePC.Finish75(__instance);
   if(!__instance.m_end||__instance.m_end.id!="MB_FAN_CPU")return;
   var c=__instance.m_case;
   if(c&&c.m_computer?.cpuCoolerID?.m_partId==CoolID)Find(c)?.CableReady70(__instance.Pointer);
  }catch(Exception e){Warn(e);}
 }
}

internal static class Lang78 {
 static readonly Dictionary<string,string[]> map=new(){
  {"周年纪念",new[]{"周年紀念","Anniversary"}},
  {"金色流光",new[]{"金色流光","Golden Flow"}},
  {"赤红轨迹",new[]{"赤紅軌跡","Red Trail"}},
  {"星河",new[]{"星河","Galaxy"}},
  {"翡翠矩阵",new[]{"翡翠矩陣","Emerald Matrix"}},
  {"数字未来",new[]{"數字未來","Digital Future"}},
  {"启动动画",new[]{"啟動動畫","Startup animation"}},
  {"选择设备",new[]{"選擇裝置","Select device"}},
  {"预览后点应用",new[]{"預覽后點應用","Preview, then apply"}},
  {"默认动画",new[]{"預設動畫","Default animation"}},
  {"黑金觉醒",new[]{"黑金覺醒","Golden Awakening"}},
  {"周年星尘",new[]{"周年星塵","Stardust"}},
  {"机械之眼",new[]{"機械之眼","Mechanical Eye"}},
  {"跨屏",new[]{"跨屏","Span"}},
  {"能量传输",new[]{"能量傳輸","Energy Transfer"}},
  {"赛博脉冲",new[]{"賽博脈沖","Cyber Pulse"}},
  {"启动自检",new[]{"啟動自檢","Startup check"}},
  {"方向校验",new[]{"方向校驗","Orientation test"}},
  {"龙神",new[]{"龍神","Ryujin"}},
  {"周年",new[]{"周年","Anniversary"}},
  {"夜神",new[]{"夜神","Astral"}},
  {"金色脉冲",new[]{"金色脈沖","Golden Pulse"}},
  {"自定义素材",new[]{"自定義素材","Custom media"}},
  {"未检测到兼容的设备",new[]{"未檢測到兼容的裝置","No compatible devices"}},
  {"跨屏播放需要同时连接水冷头和显卡",new[]{"跨屏播放需要同時連接水冷頭和顯示卡","Span mode requires both the cooler and GPU"}},
  {"已应用至",new[]{"已應用至","Applied to"}},
  {"没有可保存的设备",new[]{"沒有可保存的裝置","No devices to save"}},
  {"已保存至",new[]{"已保存至","Saved to"}},
  {"暂无配置",new[]{"暫無配置","No profile yet"}},
  {"预设文件过大",new[]{"預設檔案過大","Preset too large"}},
  {"恢复设备配置",new[]{"恢復裝置配置","Restore profile"}},
  {"载入",new[]{"載入","Load"}},
  {"块屏幕",new[]{"塊螢幕","displays"}},
  {"部分素材缺失",new[]{"部分素材缺失","Missing media"}},
  {"电源屏",new[]{"電源屏","PSU display"}},
  {"未检测到周年功耗屏",new[]{"未檢測到周年功耗屏","No power display detected"}},
  {"导入进度",new[]{"匯入進度","Import progress"}},
  {"跳过",new[]{"跳過","Skip"}},
  {"操作失败",new[]{"操作失敗","Action failed"}},
  {"请检查插件日志",new[]{"請檢查插件日誌","Check plugin log"}},
  {"奥创中心",new[]{"奧創中心","Armoury Crate"}},
  {"再次点击确认卸载",new[]{"再次點擊確認解除安裝","Click again to uninstall"}},
  {"保留屏幕设置和素材",new[]{"保留螢幕設定和素材","Keep settings and media"}},
  {"请等待当前导入完成",new[]{"請等待當前匯入完成","Wait for import to finish"}},
  {"正在重命名",new[]{"正在重命名","Renaming"}},
  {"正在导入",new[]{"正在匯入","Importing"}},
  {"导入失败",new[]{"匯入失敗","Import failed"}},
  {"请检查",new[]{"請檢查","Check"}},
  {"和",new[]{"和","and"}},
  {"无法读取导入结果",new[]{"無法讀取匯入結果","Cannot read import result"}},
  {"已取消",new[]{"已取消","Cancelled"}},
  {"目录中没有支持的素材",new[]{"目錄中沒有支持的素材","No supported media found"}},
  {"请查看",new[]{"請查看","See"}},
  {"缓存不可用",new[]{"快取不可用","Cache unavailable"}},
  {"已导入或更新",new[]{"已匯入或更新","Imported or updated"}},
  {"项",new[]{"項","items"}},
  {"失败",new[]{"失敗","failed"}},
  {"点应用播放",new[]{"點應用播放","Apply to play"}},
  {"预览",new[]{"預覽","Preview"}},
  {"正在编辑",new[]{"正在編輯","Editing"}},
  {"参与联动的设备",new[]{"參與聯動的裝置","Linked devices"}},
  {"仅更改选中的设备",new[]{"僅更改選中的裝置","Selected device only"}},
  {"同步起播",new[]{"同步起播","Start together"}},
  {"点设备右侧的勾选参与联动的屏幕",new[]{"點裝置右側的勾選參與聯動的螢幕","Tick displays to link them"}},
  {"选择金色脉冲可预览连续跨屏动画",new[]{"選擇金色脈沖可預覽連續跨屏動畫","Preview Golden Pulse in Span mode"}},
  {"画质已预选",new[]{"畫質已預選","Quality selected"}},
  {"回设备页点应用生效",new[]{"回裝置頁點應用生效","Apply on Devices"}},
  {"可在预览区拖动监控文字",new[]{"可在預覽區拖動監控文字","Drag the overlay in preview"}},
  {"点应用生效",new[]{"點應用生效","Apply to confirm"}},
  {"风扇",new[]{"風扇","Fan"}},
  {"已交给原生灯光软件",new[]{"已交給原生燈光軟體","Controlled by native lighting"}},
  {"风扇已切换为金色常亮",new[]{"風扇已切換為金色常亮","Fans set to steady gold"}},
  {"已保存启动动画",new[]{"已保存啟動動畫","Startup animation saved"}},
  {"下次打开时播放",new[]{"下次打開時播放","Plays on next launch"}},
  {"媒体库已更新",new[]{"媒體庫已更新","Media updated"}},
  {"已重新显示移除的素材",new[]{"已重新顯示移除的素材","Hidden media restored"}},
  {"已移出媒体库",new[]{"已移出媒體庫","Removed from library"}},
  {"保留缓存和原文件",new[]{"保留快取和原檔案","Files and cache kept"}},
  {"已预览默认设置",new[]{"已預覽預設設定","Previewing defaults"}},
  {"已还原到上次应用的画面",new[]{"已還原到上次應用的畫面","Restored last applied view"}},
  {"播放列表已满",new[]{"播放清單已滿","Playlist full"}},
  {"已加入列表",new[]{"已加入列表","Added to playlist"}},
  {"请查看插件日志",new[]{"請查看插件日誌","Check plugin log"}},
  {"自动保存",new[]{"自動保存","Auto-save"}},
  {"媒体库由所有电脑共享",new[]{"媒體庫由所有電腦共享","Shared across all PCs"}},
  {"本地导入",new[]{"本地匯入","Local import"}},
  {"原件移走后仍可使用",new[]{"原件移走后仍可使用","Cached for offline playback"}},
  {"周年配对素材",new[]{"周年配對素材","Paired anniversary media"}},
  {"项目自制",new[]{"項目自制","Original"}},
  {"内置动画与校验图",new[]{"內置動畫與校驗圖","Built-in media and tests"}},
  {"手动预设",new[]{"手動預設","Manual preset"}},
  {"识别中",new[]{"識別中","Detecting"}},
  {"随存档保存",new[]{"隨存檔保存","Saved with game"}},
  {"待游戏存档",new[]{"待游戲存檔","Save pending"}},
  {"黑金",new[]{"黑金","Gold"}},
  {"黑红",new[]{"黑紅","Red"}},
  {"设备",new[]{"裝置","Devices"}},
  {"媒体库",new[]{"媒體庫","Library"}},
  {"播放列表",new[]{"播放清單","Playlist"}},
  {"监控",new[]{"監控","Monitor"}},
  {"设置",new[]{"設定","Settings"}},
  {"硬件监控",new[]{"硬體監控","Hardware monitor"}},
  {"未检测到支持的屏幕",new[]{"未檢測到支持的螢幕","No supported displays"}},
  {"可浏览素材",new[]{"可瀏覽素材","Browse media"}},
  {"共享媒体库",new[]{"共享媒體庫","Shared library"}},
  {"设为预览",new[]{"設為預覽","Preview"}},
  {"添加到播放列表",new[]{"添加到播放清單","Add to playlist"}},
  {"返回设备",new[]{"返回裝置","Devices"}},
  {"应用画面与画质",new[]{"應用畫面與畫質","Apply settings"}},
  {"恢复默认",new[]{"恢復預設","Reset"}},
  {"取消",new[]{"取消","Cancel"}},
  {"应用",new[]{"應用","Apply"}},
  {"屏幕预览",new[]{"螢幕預覽","Display preview"}},
  {"点击时间轴跳转",new[]{"點擊時間軸跳轉","Click timeline to seek"}},
  {"在预览中拖动数据位置",new[]{"在預覽中拖動數據位置","Drag overlay to move"}},
  {"屏幕设置",new[]{"螢幕設定","Display settings"}},
  {"独立",new[]{"獨立","Solo"}},
  {"同步",new[]{"同步","Sync"}},
  {"缩放",new[]{"縮放","Zoom"}},
  {"填充",new[]{"填充","Fill"}},
  {"适应",new[]{"適應","Fit"}},
  {"亮度",new[]{"亮度","Brightness"}},
  {"旋转",new[]{"旋轉","Rotate"}},
  {"速度",new[]{"速度","Speed"}},
  {"单次",new[]{"單次","Once"}},
  {"循环",new[]{"循環","Loop"}},
  {"水平镜像",new[]{"水平鏡像","Mirror"}},
  {"上下翻转",new[]{"上下翻轉","Flip"}},
  {"居中画面",new[]{"居中畫面","Center"}},
  {"硬件数据叠加",new[]{"硬體數據疊加","Sensor overlay"}},
  {"播放列表已启用",new[]{"播放清單已啟用","Playlist enabled"}},
  {"图像与动画",new[]{"圖像與動畫","Images and animations"}},
  {"正在预览播放列表",new[]{"正在預覽播放清單","Playlist preview"}},
  {"可在预览区拖动画面",new[]{"可在預覽區拖動畫面","Drag to reposition"}},
  {"导入素材",new[]{"匯入素材","Import media"}},
  {"全部",new[]{"全部","All"}},
  {"内置",new[]{"內置","Built-in"}},
  {"已导入",new[]{"已匯入","Imported"}},
  {"收藏",new[]{"收藏","Favorites"}},
  {"打开目录",new[]{"打開目錄","Folder"}},
  {"扫描目录",new[]{"掃描目錄","Scan folder"}},
  {"刷新",new[]{"刷新","Refresh"}},
  {"这里还没有素材",new[]{"這里還沒有素材","No media yet"}},
  {"移除后使用此素材的屏幕将回退",new[]{"移除后使用此素材的螢幕將回退","Affected displays will fall back"}},
  {"原文件和缓存都会保留",new[]{"原檔案和快取都會保留","Files and cache will be kept"}},
  {"确认移除",new[]{"確認移除","Remove"}},
  {"取消收藏",new[]{"取消收藏","Unfavorite"}},
  {"恢复已移除",new[]{"恢復已移除","Restore hidden"}},
  {"重命名",new[]{"重命名","Rename"}},
  {"移除",new[]{"移除","Remove"}},
  {"当前素材",new[]{"當前素材","Current media"}},
  {"从媒体库选择",new[]{"從媒體庫選擇","Choose media"}},
  {"使用播放列表",new[]{"使用播放清單","Use playlist"}},
  {"使用单素材",new[]{"使用單素材","Single item"}},
  {"随机播放",new[]{"隨機播放","Shuffle"}},
  {"顺序播放",new[]{"順序播放","In order"}},
  {"选择素材后添加到列表",new[]{"選擇素材后添加到列表","Choose media to add"}},
  {"切换间隔",new[]{"切換間隔","Interval"}},
  {"秒",new[]{"秒","s"}},
  {"清空",new[]{"清空","Clear"}},
  {"到时切换素材",new[]{"到時切換素材","Timed transitions"}},
  {"长动画可能会提前结束",new[]{"長動畫可能會提前結束","Long clips may end early"}},
  {"文字大小",new[]{"文字大小","Font size"}},
  {"小",new[]{"小","S"}},
  {"中",new[]{"中","M"}},
  {"大",new[]{"大","L"}},
  {"文字颜色",new[]{"文字顏色","Text color"}},
  {"白",new[]{"白","White"}},
  {"金",new[]{"金","Gold"}},
  {"红",new[]{"紅","Red"}},
  {"青",new[]{"青","Cyan"}},
  {"叠加监控",new[]{"疊加監控","Overlay"}},
  {"仪表模式",new[]{"儀表模式","Gauges"}},
  {"文字模式",new[]{"文字模式","Text"}},
  {"居中",new[]{"居中","Center"}},
  {"清除",new[]{"清除","Clear"}},
  {"应用主题",new[]{"應用主題","Theme"}},
  {"经典黑红",new[]{"經典黑紅","Classic Red"}},
  {"周年黑金",new[]{"周年黑金","Anniversary Gold"}},
  {"默认",new[]{"預設","Default"}},
  {"周年官网",new[]{"周年官網","Official intro"}},
  {"黑金短版",new[]{"黑金短版","Short Gold"}},
  {"预览动画",new[]{"預覽動畫","Preview"}},
  {"机箱风扇与周年冷排",new[]{"機箱風扇與周年冷排","Case fans and AIO"}},
  {"关闭",new[]{"關閉","Off"}},
  {"金色常亮",new[]{"金色常亮","Steady gold"}},
  {"开启",new[]{"開啟","On"}},
  {"原生灯光",new[]{"原生燈光","Game RGB"}},
  {"使用游戏原生灯光软件调节颜色与灯效",new[]{"使用游戲原生燈光軟體調節顏色與燈效","Use the in-game lighting app to control effects"}},
  {"通电后金色常亮",new[]{"通電后金色常亮","Steady gold when powered"}},
  {"手动配置文件",new[]{"手動配置檔案","Manual profiles"}},
  {"仅保存已应用的设置",new[]{"僅保存已應用的設定","Saves applied settings only"}},
  {"读入后立即更新当前电脑的匹配设备",new[]{"讀入后立即更新當前電腦的匹配裝置","Loading updates matching devices on this PC."}},
  {"保存到",new[]{"保存到","Save to"}},
  {"屏幕画质",new[]{"螢幕畫質","Display quality"}},
  {"高清模式远景自动降档",new[]{"高清模式遠景自動降檔","HD scales down at distance"}},
  {"节能",new[]{"節能","Eco"}},
  {"标准",new[]{"標準","Standard"}},
  {"高清",new[]{"高清","HD"}},
  {"温度",new[]{"溫度","Temperature"}},
  {"平均频率",new[]{"平均頻率","Avg. clock"}},
  {"使用率",new[]{"使用率","Usage"}},
  {"设定频率",new[]{"設定頻率","Set clock"}},
  {"功耗",new[]{"功耗","Power"}},
  {"物理内存占用",new[]{"物理記憶體使用量","RAM usage"}},
  {"风扇平均转速",new[]{"風扇平均轉速","Avg. fan speed"}},
  {"整机功耗",new[]{"整機功耗","System power"}},
  {"本地时间",new[]{"本地時間","Local time"}},
  {"游戏桌面时间",new[]{"游戲桌面時間","In-game time"}},
 };
 static readonly System.Text.RegularExpressions.Regex words=new(@"[一-鿿]+");
 static string FileName=>Path.Combine(BepInEx.Paths.ConfigPath,"ROG20","language.txt");
 static int Read(){
  try{if(int.TryParse(File.ReadAllText(FileName),out int i)&&i>=0&&i<=3)return i;}catch{}
  return 0;
 }
 static int choice=Read(),game=3;
 static long next;
 internal static int Detect(string code,string name){
  var s=((code??"")+" "+(name??"")).Replace('_','-').ToLowerInvariant();
  if(s.Contains("hant")||s.Contains("zh-tw")||s.Contains("zh-hk")||s.Contains("zh-mo")||s.Contains("繁")||s.Contains("traditional")||s.Contains("chinese (traditional)")||s.Contains("chinesetraditional"))return 2;
  return s.StartsWith("zh")||s.Contains("chinese")||s.Contains("中文")?1:3;
 }
 internal static int Current{get{
  if(choice!=0)return choice;
  if(Environment.TickCount64>=next){
   next=Environment.TickCount64+500;
   try{game=Detect(I2.Loc.LocalizationManager.CurrentLanguageCode,I2.Loc.LocalizationManager.CurrentLanguage);}catch{game=3;}
  }
  return game;
 }}
 internal static void Next(){
  choice=(choice+1)%4;
  try{Directory.CreateDirectory(Path.GetDirectoryName(FileName));File.WriteAllText(FileName,choice.ToString());}catch{}
 }
 internal static string Label=>choice==0?Current==1?"跟随游戏":Current==2?"跟隨遊戲":"Auto":new[]{"","简体中文","繁體中文","English"}[choice];
 internal static string Text(string s){
  if(string.IsNullOrEmpty(s)||!words.IsMatch(s))return s;
  int mode=Current;if(mode==1)return s;
  var result=s;
  var chunks=words.Matches(s);for(int k=chunks.Count-1;k>=0;k--){var match=chunks[k];
   if(map.TryGetValue(match.Value,out var pair))result=result.Remove(match.Index,match.Length).Insert(match.Index,pair[mode-2]);
  }
  return mode==3?result.Replace("。",". ").Replace("，",", ").Replace("：",": ").Replace("、",", "):result;
 }
}

