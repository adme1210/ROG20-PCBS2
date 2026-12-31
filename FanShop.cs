using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using UnityEngine;
using Object=UnityEngine.Object;
public partial class Crate {
 const string Hel83="Case_ASUS_E20_HELIOS",Big83="Case_Fan_ASUS_E20_140",Eye140="Case_Fan_ASUS_ROG_140";
 const string FanA="Case_Fan_ASUS_E20_120",FanB="Case_Fan_ASUS_ROG_120",CoolID="Liquid_Cooler_ASUS_E20_360";
 static string ShopHtml(string name,string html){
  string Field(string row,string k,string v){
   var token="<td div=\""+k+"\">";int i=row.IndexOf(token,StringComparison.Ordinal);
   if(i<0)throw new InvalidDataException(k);
   i+=token.Length;return row.Substring(0,i)+v+row.Substring(row.IndexOf("</td>",i,StringComparison.Ordinal));
  }
  string Row(string id)=>Regex.Matches(html,@"<tr\b.*?</tr>",RegexOptions.Singleline).Cast<Match>().Single(x=>x.Value.Contains("div=\"ID\">"+id+"</td>")).Value;
  if(name=="Cases"&&!html.Contains(Hel83)){
   var source=Row("Case_Asus_1");var row=source;
   foreach(var entry in new Dictionary<string,string>{
    {"ID",Hel83},{"Part Name","ROG Strix Helios Edition 20"},{"Price","650"},{"SellPrice","216"},
    {"Level","1"},{"Use in Random Jobs","No"},{"Use For WC Jobs","No"},{"Use For Paint Case Jobs","No"},
    {"Concat name","(1) ASUS ROG Strix Helios Edition 20"},{"Product Page",""}})
     if(row.Contains("div=\""+entry.Key+"\">"))row=Field(row,entry.Key,entry.Value);
   if(!row.Contains(Hel83))return html;
   return html.Replace(source,source+"\r\n"+row);
  }
  if(name=="RAM"&&html.Contains("RAM_ASUS_E20_24")){
   string donor=Row("RAM_ASUS_E20_24"),extra="";
   foreach(int size in new[]{32,64}){
    string id="RAM_ASUS_E20_"+size;
    if(html.Contains(id))continue;
    int price=size==32?180:360;
    string item=Field(donor,"ID",id);
    item=Field(item,"Total Size (GB)",size.ToString());
    item=Field(item,"Size each (GB)",size.ToString());
    item=Field(item,"Price",price.ToString());
    item=Field(item,"SellPrice",(price/3).ToString());
    item=Field(item,"Concat name",$"(1) ASUS ROG Arcana DDR5 Edition 20 {size}GB (1x {size}GB) 6000");
    item=Field(item,"Product Page","");
    extra+="\r\n"+item;
   }
   return extra.Length==0?html:html.Replace(donor,donor+extra);
  }
  if(name=="Coolers"&&html.Contains(CoolID)){
   var row=Row(CoolID);return html.Replace(row,Field(row,"Player Lighting Control","Yes"));
  }
  if(name!="Case Fans"||html.Contains(FanA)||html.Contains(FanB))return html;
  var original=Row("Case_Fan_Adata_2");
  string Item(string id,string label,int price){
   var row=original;
   foreach(var entry in new Dictionary<string,string>{
    {"ID",id},{"Part Name",label},{"Manufacturer","ASUS"},{"Price",price.ToString()},{"SellPrice",(price/3).ToString()},
    {"Level","1"},{"Percent Through","1"},{"Use in Random Jobs","No"},{"Start In Freebuild Inventory","Yes"},
    {"In Shop","Yes"},{"Player Lighting Control","Yes"},{"Concat name","(1) ASUS "+label},{"Product Page",""},{"Licensor Approved","No"}})
    row=Field(row,entry.Key,entry.Value);
   return row;
  }
  return html.Replace(original,original+"\r\n"+Item(FanA,"ROG Edition 20 ARGB 120 - Anniversary",59)+"\r\n"+Item(FanB,"ROG Edition 20 ARGB 120 - Eye",49)+"\r\n"+Field(Item(Big83,"ROG Edition 20 ARGB 140 - Anniversary",69),"Size","140")+"\r\n"+Field(Item(Eye140,"ROG Edition 20 ARGB 140 - Eye",59),"Size","140"));
 }
 static readonly List<TextAsset> fanTables=new();
 static void FanLoad(PartsDatabase __instance){
  try{
   var tables=__instance.m_html;if(tables==null)return;
   for(int i=0;i<tables.Length;i++){
    var asset=tables[i];if(!asset)continue;
    var id=asset.Pointer;FanCatalog(ref asset);
    if(asset.Pointer!=id)tables[i]=asset;
   }
  }catch(Exception e){Warn(e);}
 }
 static void FanCatalog(ref TextAsset __0){
  try{
   if(!__0)return;
   string name=__0.name;if(name!="Case Fans"&&name!="Coolers"&&name!="RAM"&&name!="Cases")return;
   var text=__0.text;var next=ShopHtml(name,text);if(next==text)return;
   var copy=new TextAsset(TextAsset.CreateOptions.CreateNativeObject,next);copy.name=name;fanTables.Add(copy);__0=copy;
   self.Log.LogInfo("[Fan53] catalog "+name);
  }catch(Exception e){Warn(e);}
 }
 static void FanLed(LED __instance){
  try{
   if(__instance&&__instance.name.StartsWith("LC_ASUS_ROG_RYUJIN_360_EDITION20")){
    __instance.m_allowEffects=true;__instance.m_allowRecolour=true;
   }
  }catch(Exception e){Warn(e);}
 }
 static void FanRegister(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<LED> __3,PartInstance __5){
  try{
   string id=__5?.m_partId;
   if(__3==null||id!=Hel83&&id!=CoolID&&id!=Eye140&&id!=Big83&&id!=FanA&&id!=FanB)return;
   foreach(var led in __3)if(led&&(id!=CoolID||led.GetComponent<ComponentPC>())){
    led.m_allowEffects=true;led.m_allowRecolour=true;
   }
   self.Log.LogInfo("[Fan53] register "+id+" LEDs="+__3.Length);
  }catch(Exception e){Warn(e);}
 }
 sealed class FanData{
  public Vector3[] v,n;public Vector2[] uv;public int[][] tri;public int[] indices;
  public FanData(BinaryReader b){
   int len=b.ReadInt32();v=new Vector3[len];n=new Vector3[len];uv=new Vector2[len];
   Vector3 Read()=>new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
   for(int i=0;i<len;i++){v[i]=Read();n[i]=Read();uv[i]=new Vector2(b.ReadSingle(),b.ReadSingle());}
   int count=b.ReadInt32();tri=new int[count][];indices=new int[count];
   for(int j=0;j<count;j++){indices[j]=b.ReadInt32();tri[j]=new int[b.ReadInt32()];for(int i=0;i<tri[j].Length;i++)tri[j][i]=b.ReadInt32();}
  }
  public Mesh MeshFor(int key,Vector3 origin){
   if(cached.TryGetValue(key,out var existing)&&existing)return existing;
   bool big=key>=30;if(big)key-=30;bool aio=key>=10;
   var pos=new Vector3[v.Length];var normals=new Vector3[v.Length];
   for(int i=0;i<v.Length;i++){
    var q=v[i];var z=q.z-53.6f;var t=n[i];
    pos[i]=origin+(aio?new Vector3(-q.x*.00508f,-q.y*.00505f,-z*.00394f):new Vector3(q.x*(big?7f/6:1),-z,q.y*(big?7f/6:1))*.005f);
    normals[i]=aio?new Vector3(-t.x,-t.y,-t.z):new Vector3(t.x,-t.z,t.y);
   }
   var m=new Mesh();m.name="ROG20 ARGB "+key;m.vertices=pos;m.normals=normals;var mapped=uv;
   if(key==0||key==5){
    mapped=(Vector2[])uv.Clone();
    for(int j=0;j<tri.Length;j++)if(indices[j]==7)
     foreach(var i in tri[j])mapped[i]=key==0?new Vector2(1f-uv[i].x,uv[i].y):new Vector2(uv[i].x,1f-uv[i].y);
   }
   m.uv=mapped;m.subMeshCount=tri.Length;
   for(int j=0;j<tri.Length;j++){
    int[] t=tri[j];if(aio){t=(int[])t.Clone();Array.Reverse(t);}
    m.SetTriangles(t,j);
   }
   m.RecalculateBounds();m.RecalculateTangents();cached[big?key+30:key]=m;return m;
  }
 }
 static FanData[] fanData;
 static Dictionary<int,Mesh> cached=new();
 static Texture2D[] labels=new Texture2D[2];
 static void LoadFans(){
  if(fanData!=null)return;
  using var b=new BinaryReader(typeof(Crate).Assembly.GetManifestResourceStream("Fan53.bin"));
  for(int i=0;i<2;i++){
   int w=b.ReadInt32(),h=b.ReadInt32();var data=b.ReadBytes(w*h*4);var tx=new Texture2D(w,h,TextureFormat.RGBA32,false);
   var pin=GCHandle.Alloc(data,GCHandleType.Pinned);
   try{tx.LoadRawTextureData(pin.AddrOfPinnedObject(),data.Length);tx.Apply(false,true);}finally{pin.Free();}
   tx.hideFlags=HideFlags.DontUnloadUnusedAsset;labels[i]=tx;
  }
  fanData=new[]{new FanData(b),new FanData(b),new FanData(b)};
 }
 static void DropFans(){
  foreach(var m in cached.Values)Destroy(m);cached.Clear();
  foreach(var t in labels)Destroy(t);fanData=null;
  foreach(var t in fanTables)Destroy(t);fanTables.Clear();
 }
 partial class PC{
  bool fanRGB;
  sealed class FanFace{
   public MeshFilter f;public MeshRenderer r;public Mesh src,draw;public Material[] old,materials;
   public LED led;public ComponentPC comp;public Material strip;public string id;
   public void Release(){
    if(f&&f.sharedMesh==draw){
     if(r&&badge>=0)r.SetPropertyBlock(null,badge);
     if(r&&light>=0)r.SetPropertyBlock(null,light);f.sharedMesh=src;if(r)r.sharedMaterials=old;}
    if(materials!=null)foreach(var m in materials)Destroy(m);
   }
   public bool top69;public int badge=-1,light=-1;
   public MaterialPropertyBlock glow;
   public void Colorize(bool enabled,bool powered,Color? native){
    if(id==CoolID&&enabled&&native.HasValue){Paint(powered?native.Value:Color.black);return;}
    if(!strip)return;
    Color c=new Color(1,.61f,.14f);
    if(enabled&&led&&id==CoolID){
     var value=led.m_lightColor;
     if(channels58.TryGetValue(led.Pointer,out var ch)&&ch.source==led){
      if(ch.ready&&ch.color.maxColorComponent>0)value=ch.color;
      if(!ch.logged){self.Log.LogInfo("[RGB58] native="+value+" on="+led.m_isOn+" callback="+ch.ready);ch.logged=true;}
      if(value.maxColorComponent>0)c=value;
     }else if(value.maxColorComponent>0)c=value;
     c.a=1;
    }else if(enabled&&led){c=led.m_lightColor;c.a=1;if(!led.m_isOn)c=Color.black;}
    if(!powered||!comp||!comp.m_powered)c=Color.black;
    Paint(c);
   }
   void Paint(Color c){
    if(!strip||!r)return;
    if(glow!=null&&light>=0){
     glow.SetColor("_BaseColor",c*.72f);glow.SetColor("_EmissiveColor",c*2.35f);r.SetPropertyBlock(glow,light);
    }
    strip.SetColor("_BaseColor",c*.72f);strip.SetColor("_EmissiveColor",c*2.35f);
   }
  }
  readonly Dictionary<int,FanFace> faces=new();
  float middle69;
  void Reference69(){
   var slot=cas.GetComponentsInChildren<Slot>(true).FirstOrDefault(t=>t.name=="Slot_GPU_T");
   middle69=slot?cas.transform.InverseTransformPoint(slot.transform.position).y:0;
   if(!slot){
    foreach(var f in cas.GetComponentsInChildren<MeshFilter>()){
     if(!f.sharedMesh||f.sharedMesh.bounds.size.magnitude<1f)continue;
     if(f.name=="Chassis"||f.name=="Case"){middle69=cas.transform.InverseTransformPoint(f.transform.TransformPoint(f.sharedMesh.bounds.center)).y;break;}
    }
   }
  }
  bool Top69(MeshRenderer r,bool aio){
   if(aio&&cas.m_computer?.caseID?.m_partId=="Case_ASUS_E20_GR20")return false;var up=cas.transform.up;
   var axis=aio?r.transform.forward:r.transform.up;
   return Mathf.Abs(Vector3.Dot(axis,up))>.84f&&cas.transform.InverseTransformPoint(r.bounds.center).y>middle69+.035f;
  }

  public static int Mount77(Transform screws,string cid,List<Vector3> readOnly=null){
   if(!screws||string.IsNullOrEmpty(cid)||cid=="Case_ASUS_E20_GR20")return -1;
   int moved=0;var targets=new Dictionary<Transform,Vector3>();
   void Align(string suffix,float x,float z){
    var pin=screws.Find("screwStandoff"+suffix);if(!pin)return;
    var p=pin.localPosition;
    var target=new Vector3((-6.8f-x)/200f,p.y,(7f-z)/200f);
    targets[pin]=target;
   }
   void Apply(Transform pin,Vector3 target){
    var p=pin.localPosition;
    if((p-target).sqrMagnitude<.0000001f)return;
    pin.localPosition=target;moved++;
   }
   bool helios=cid is "Case_Asus_1" or Hel83;
   if(helios){
    Align("",143.07f,39.66f);Align(" (5)",18.36f,-115.59f);Align(" (6)",-139.43f,112.19f);
    Align(" (8)",-139.43f,-92.68f);Align(" (7)",-139.43f,39.66f);Align(" (1)",143.07f,-115.59f);
    Align(" (10)",18.36f,39.66f);Align(" (2)",143.07f,112.19f);Align(" (9)",18.36f,112.19f);
   }else{
    Align("",142.8f,38.4f);Align(" (5)",18.8f,-116f);Align(" (6)",-138.8f,111.8f);
    Align(" (8)",-139.4f,-93.4f);Align(" (7)",-138.8f,39f);Align(" (1)",143.2f,-116f);
    Align(" (10)",18.2f,38.8f);Align(" (2)",143f,111.8f);Align(" (9)",18.2f,111.2f);
   }
   if(targets.Count!=9)return -1;
   if(readOnly!=null){readOnly.AddRange(targets.Values);return 0;}
   foreach(var kv in targets)Apply(kv.Key,kv.Value);
   return moved;
  }
  static Mesh bare74,seated74;
  MeshRenderer board74;
  long next74;
  Transform[] lids81;
  void Open81(){
   if(!board74||lids81==null)return;
   void Tilt(int i,float y,float z,float cy,float cz,float target,float angle){
    var lid=lids81[i];if(!lid)return;
    var pos=lid.localPosition;
    float u=Mathf.Clamp01((pos.y-y)/.17f);
    float t=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((u-.3f)/.7f));
    var rot=Quaternion.AngleAxis(angle*(i==1?Mathf.Clamp01((u-.78f)/.22f):t),Vector3.right);
    float dest=z+cz+(target-z-cz)*t-(rot*new Vector3(0,cy,cz)).z;
    if(Mathf.Abs(pos.z-dest)>.000001f){pos.z=dest;lid.localPosition=pos;}
    if(Quaternion.Angle(lid.localRotation,rot)>.01f)lid.localRotation=rot;
   }
   Tilt(0,-.013f,.136f,.03665f,.061804f,.337f,0f);
   Tilt(1,-.020f,.439f,-.011388f,.051462f,.747f,-80f);
   Tilt(2,-.0096f,.761f,-.021525f,-.271267f,.747f,80f);
  }
  void Fit74(){
   if(now<next74||!board74)return;
   next74=now+900;
   try{
    var pc=cas.m_computer;
    if(pc?.motherboardID?.m_partId!="Motherboard_ASUS_E20_X870E")return;
    var f=board74.GetComponent<MeshFilter>();if(!f||!f.sharedMesh)return;
    bool installed=pc.cpuCoolerID?.m_partId==CoolID;
    if(!installed){
     if(seated74&&f.sharedMesh==seated74&&bare74)f.sharedMesh=bare74;
    }else if(f.sharedMesh.name=="ROG20_mb__MSI_X870E_GODLIKE"&&f.sharedMesh.isReadable){
     if(!seated74||!bare74){
      var src=f.sharedMesh;var verts=src.vertices;
      var ids=new HashSet<int>();foreach(int i in src.GetTriangles(31))ids.Add(i);
      if(ids.Count==2052&&verts.Length==311232){
       foreach(int i in ids)verts[i]+=new Vector3(.01875f,0,-.02625f);
       var copy=Object.Instantiate(src);copy.vertices=verts;copy.RecalculateBounds();
       copy.name=src.name;bare74=src;seated74=copy;
      }
     }
     if(seated74&&f.sharedMesh==bare74){f.sharedMesh=seated74;Note55("[Fit74] VRM seated");}
    }
   }catch(Exception e){Warn(e);}
  }
  void Seat73(MeshRenderer r){
   var cid=cas.m_computer?.caseID?.m_partId;
   var f=r.GetComponent<MeshFilter>();
   if(!f||!f.sharedMesh||f.sharedMesh.name!="ROG20_mb__MSI_X870E_GODLIKE"||string.IsNullOrEmpty(cid))return;
   var body=r.transform.parent;
   if(!body||body.name!="Static")return;
   var mover=body.parent;
   if(!mover||mover.name!="Mover")return;
   var slots=mover.Find("Slots");var ports=mover.Find("PowerConnectors");
   if(!slots||!ports)return;
   var gpu=slots.Find("GPU");if(!gpu)return;
   if(!board74||board74!=r||lids81==null){
    var group=slots.Find("M.2_Heatsinks");
    lids81=group?new Transform[]{group.Find("Cover2"),group.Find("Cover3"),group.Find("Cover4")}:null;
   }
   Mount77(mover.Find("Screws"),cid);board74=r;next74=0;Fit74();
   // Absolute offsets from the stock local transforms. Mover animation stays native.
   float shift=cid=="Case_ASUS_E20_GR20"?0f:-.068f;
   bool changed=false;
   void Seat(Transform t,float x){
    var p=t.localPosition;if(Mathf.Abs(p.x-x)<.000001f)return;
    p.x=x;t.localPosition=p;changed=true;
   }
   Seat(body,shift);Seat(slots,shift);Seat(ports,shift);Seat(gpu,-shift);
   if(changed)Note55($"[Seat73] {cid} inward mm={-200*shift}");
  }
  MeshRenderer rail58;Material[] before58;Material[] copies58;MeshFilter rf69;Mesh orig69,rail69;
  void Clear58(){
   if(rail58&&before58!=null&&copies58!=null){
    var m=rail58.sharedMaterials;
    if(m.Length>2&&m[1]==copies58[0])rail58.sharedMaterials=before58;
   }
   if(rf69&&rf69.sharedMesh==rail69)rf69.sharedMesh=orig69;
   if(rail69)Destroy(rail69);rf69=null;orig69=null;rail69=null;
   if(copies58!=null)foreach(var x in copies58)Destroy(x);
   rail58=null;copies58=null;before58=null;
  }
  void RadArt58(MeshRenderer r){
   if(cas.m_computer?.caseID?.m_partId=="Case_ASUS_E20_GR20"||!Top69(r,true)){if(rail58==r)Clear58();return;}
   if(rail58==r)return;
   var f=r.GetComponent<MeshFilter>();
   if(!f||!f.sharedMesh||f.sharedMesh.name!="ROG20_aio_Radiator")return;
   var m=r.sharedMaterials;if(m.Length<3)return;
   Clear58();rail58=r;before58=r.sharedMaterials;copies58=new Material[2];
   for(int i=1;i<=2;i++){
    var mat=copies58[i-1]=new Material(m[i]);
    foreach(var key in new[]{"_BaseColorMap","_MainTex"})if(mat.HasProperty(key)){
     mat.SetTextureScale(key,new Vector2(-1,-1));mat.SetTextureOffset(key,new Vector2(1,1));
    }
    m[i]=mat;
   }
   r.sharedMaterials=m;
   rf69=f;orig69=f.sharedMesh;
   if(orig69.isReadable&&orig69.vertexCount>9143){
    var v=orig69.vertices;
    float dz=Vector3.Dot(r.transform.forward,cas.transform.up)>0?-.025f:.025f;
    for(int i=9136;i<9144;i++){var q=v[i];q.z=.0392f+(q.z-.0392f)*.80f+dz;q.x=.004f+(q.x-.004f)*.80f;v[i]=q;}
    rail69=Object.Instantiate(orig69);rail69.vertices=v;rail69.RecalculateBounds();f.sharedMesh=rail69;
   }
   self.Log.LogInfo("[Rad69] top");
  }
  void CleanFans(bool all){
   if(all||!rail58&&copies58!=null)Clear58();
   foreach(var k in channels58.Where(p=>!p.Value.source).Select(p=>p.Key).ToArray())channels58.Remove(k);
   foreach(var kv in faces.ToArray()){
    var x=kv.Value;
    if(!all&&x.f&&x.r&&x.comp&&x.draw==x.f.sharedMesh&&x.id==Identify55(x.comp)&&(x.r.name=="FAN"||x.top69==Top69(x.r,x.id==CoolID)))continue;
    x.Release();faces.Remove(kv.Key);
   }
  }
  static string Identify55(ComponentPC cp){
   if(cp.name==Eye140||cp.name==Big83||cp.name==FanA||cp.name==FanB)return cp.name;
   var fan=cp.GetComponent<Fan>();
   if(fan){var id=fan.m_part?.m_partId;if(id==Eye140||id==Big83||id==FanA||id==FanB)return id;}
   return cp.Slot?.part?.m_partId??cp.GetPartInstance()?.m_partId;
  }
  public void AddFan(MeshRenderer r){
   var nm=r.name.Replace("(Clone)","").Trim();
   if(nm!="CaseFan"&&nm!="FAN"&&nm!="Case_1"&&nm!="Case_2"&&nm!="Case_3")return;
   int key=r.GetInstanceID();if(faces.ContainsKey(key))return;
   var owner=r.GetComponentInParent<Fan>();var cp=owner?owner.m_comp:null;if(!cp)cp=r.GetComponentInParent<ComponentPC>();if(!cp)return;
   var id=Identify55(cp);if(nm.StartsWith("Case_")&&cas.m_computer?.cpuCoolerID?.m_partId==CoolID)id=CoolID;
   bool aio=id==CoolID;
   if(!aio&&id!=Eye140&&id!=Big83&&id!=FanA&&id!=FanB)return;
   var f=r.GetComponent<MeshFilter>();if(!f||!f.sharedMesh)return;
   var orig=f.sharedMesh;
   if(aio&&!orig.name.StartsWith("ROG20_aio_Case_"))return;
   int k=nm=="FAN"?(id==FanA||id==Big83?1:2):0;
   var basis=r.sharedMaterial;
   if(k!=0){
    var holder=cp.transform.Find("model/CaseFan");
    if(holder)basis=holder.GetComponent<MeshRenderer>().sharedMaterial;
   }
   if(!basis)return;
   LoadFans();var data=fanData[k];
   var led=cp.GetComponent<LED>();
   if(aio&&led&&!channels58.ContainsKey(led.Pointer))channels58[led.Pointer]=new Signal58{source=led};
   var x=new FanFace{r=r,f=f,src=orig,old=r.sharedMaterials,comp=cp,id=id,led=led};
   try{
    var offset=aio?new Vector3(nm=="Case_3"?.6136006f:.6133006f,.002f,-.09318f):k==0?new Vector3(0,-.0031f,0):new Vector3(0,.0079f,0);
    x.top69=Top69(r,aio);
    x.draw=data.MeshFor((id==Big83||id==Eye140?30:0)+(aio?(x.top69?20:10)+nm.Last()-'0':k==0&&x.top69?5:k),offset);
    // HDRP linear albedos. Match ROG20_aio_0_Graphene without changing the UI palette.
    Color[] colors={
     new Color(.0185f,.0185f,.0232f),new Color(.025f,.026f,.030f),
     Tint("efc478"),Color.white,new Color(.021f,.022f,.026f),
     new Color(.007f,.007f,.0097f),new Color(.0513f,.0513f,.0612f),
     Color.white,Color.white};
    float[] smooth={.55f,.54f,.69f,.4f,.58f,.44f,.46f,.4f,.4f};
    float[] metal={.36f,.42f,.78f,.18f,.47f,.16f,.29f,.18f,.18f};
    x.materials=new Material[data.indices.Length];
    for(int j=0;j<x.materials.Length;j++){
     var t=data.indices[j];var mat=x.materials[j]=new Material(basis);
     var tex=t>=7?labels[t-7]:Texture2D.whiteTexture;
     mat.SetTexture("_BaseColorMap",tex);mat.SetTexture("_MainTex",tex);
     mat.SetColor("_BaseColor",colors[t]);mat.SetColor("_Color",colors[t]);
     mat.SetFloat("_Smoothness",smooth[t]);mat.SetFloat("_Metallic",metal[t]);
     mat.SetColor("_EmissiveColor",Color.black);
     if(aio&&t==7)x.badge=j;
     if(aio&&t==3){x.light=j;x.glow=new MaterialPropertyBlock();}
     if(t==3){x.strip=mat;mat.SetTexture("_EmissiveColorMap",Texture2D.whiteTexture);}
    }
    f.sharedMesh=x.draw;r.sharedMaterials=x.materials;faces[key]=x;
    if(x.badge>=0){
     var badge=new MaterialPropertyBlock();
     badge.SetTexture("_BaseColorMap",labels[0]);badge.SetTexture("_MainTex",labels[0]);
     badge.SetVector("_BaseColorMap_ST",new Vector4(1,1,0,0));
     badge.SetColor("_BaseColor",Color.white);badge.SetColor("_EmissiveColor",Color.black);
     r.SetPropertyBlock(badge,x.badge);
    }
    self.Log.LogInfo("[Fan53] "+id+" "+nm+" nativeLED="+(bool)led);
   }catch{x.Release();throw;}
  }
 }
}


public partial class Crate {
 static Sprite[] icons55=new Sprite[10];
 static int Accessory76(string label){
  string n=(label??"").Trim().ToLowerInvariant().Replace(" ","");
  if(n.Contains("pci")&&(n.Contains("罩")||n.Contains("盖")||n.Contains("挡板")||n.Contains("cover")||n.Contains("blank")))return 8;
  if(n.Contains("后面板")||n.Contains("後面板")||n.Contains("rearpanel")||n.Contains("backpanel"))return 9;
  return -1;
 }
 static bool Inventory55(ItemDisplay __instance,PartDesc __0){
  if(__0?.m_id!="Case_ASUS_E20_GR20")return Icon55(__instance.componentImage,__0);
  int i=Accessory76(__instance.title?.text);
  if(i<0&&__instance.title&& !string.IsNullOrEmpty(__instance.title.text)&&!__instance.title.text.Contains("GR20"))return true;
  return Icon55(__instance.componentImage,__0,i);
 }
 static void Refresh76(ItemDisplay __instance){
  try{
   if(!__instance||!__instance.componentImage||!__instance.title)return;
   var img=__instance.componentImage;
   if(__instance.item?.m_partId!="Case_ASUS_E20_GR20"&&(!icons55[6]||img.sprite!=icons55[6]))return;
   string title=__instance.title.text??"";
   int i=Accessory76(title);
   if(i<0&&title.Contains("GR20"))i=6;
   if(i>=0)Icon55(img,null,i);
  }catch(Exception ex){Warn(ex);}
 }
 static bool Shop55(BaseShopItem __instance,PartDesc __0)=>Icon55(__instance.m_productImage,__0);
 static bool Icon55(UnityEngine.UI.Image image,PartDesc part,int forced=-1){
  try{
   int index=part?.m_id switch{
    Eye140=>1,Big83=>0,FanA=>0,FanB=>1,"Motherboard_ASUS_E20_X870E"=>2,
    "RAM_ASUS_E20_24" or "RAM_ASUS_E20_32" or "RAM_ASUS_E20_64"=>3,
    CoolID=>4,"PSU_ASUS_E20_3000"=>5,"Case_ASUS_E20_GR20"=>6,
    "GPU_ASUS_E20_5090" or "GPU_ASUS_E20_5090_32G"=>7,_=>-1};
   if(forced>=0)index=forced;
   if(index<0||!image)return true;
   if(!icons55[index]){
    using var b=new BinaryReader(typeof(Crate).Assembly.GetManifestResourceStream("Icons55.bin"));
    b.BaseStream.Position=index*262144;var data=b.ReadBytes(262144);
    if(data.Length!=262144)return true;
    var tx=new Texture2D(256,256,TextureFormat.RGBA32,false);
    var pin=GCHandle.Alloc(data,GCHandleType.Pinned);
    try{tx.LoadRawTextureData(pin.AddrOfPinnedObject(),data.Length);tx.Apply(false,true);}finally{pin.Free();}
    tx.hideFlags=HideFlags.DontUnloadUnusedAsset;
    var s=Sprite.Create(tx,new Rect(0,0,256,256),new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect);
    s.hideFlags=HideFlags.DontUnloadUnusedAsset;icons55[index]=s;
    self.Log.LogInfo("[Icon55] "+index);
   }
   image.overrideSprite=null;image.sprite=icons55[index];return false;
  }catch(Exception e){Warn(e);return true;}
 }
 static HashSet<string> diag55=new();
 static void Note55(string s){if(diag55.Count<120&&diag55.Add(s))self.Log.LogInfo("[AIO55] "+s);}
 static void Rad55(Slot __instance,Case __0,PartDescCooler __1,bool __result){
  try{if(__instance&&__0&&__1?.m_id==CoolID)Note55(__0.m_computer?.caseID?.m_partId+" "+__instance.name+" candidate="+__result);}catch(Exception e){Warn(e);}
 }
 static bool Panel88(Slot slot,string part){
  if(!slot||slot.name!="Slot_Multifuncion"||slot.GetCase()?.m_computer?.caseID?.m_partId!=Hel83)return false;
  return part is "Motherboard_ASUS_E20_X870E" or "GPU_ASUS_E20_5090_32G" or "GPU_ASUS_E20_5090";
 }
 static bool Hit89(Slot s,ComponentPC c){
  if(!s||s.name!="Slot_Multifuncion"||!c)return false;
  return Panel88(s,c.name)||Panel88(s,c.Slot?.part?.m_partId)||Panel88(s,c.GetPartInstance()?.m_partId);
 }
 static bool Open90(Slot s){
  if(!s||s.name!="Slot_Multifuncion")return false;
  var pc=s.GetCase();if(!pc||pc.m_computer?.caseID?.m_partId!=Hel83)return false;
  if(s.part!=null&&s.CurrentComponent&&!s.SpawnedPlaceholderForBlocking)return false;
  foreach(var lid in pc.GetComponentsInChildren<Slot>(true))
   if(lid&&lid.name=="Slot_Lid_Left"&&lid.part!=null&&!lid.SpawnedPlaceholderForBlocking)return false;
  return true;
 }
 static void AllowPanel90(Slot __instance,ref bool __result){
  if(!__result)return;
  try{if(Open90(__instance)){__result=false;Note55("Helios90 panel installation clearance");}}catch(Exception e){Warn(e);}
 }
 static void Before89(Slot __instance){
  try{
    if(!__instance||__instance.name!="Slot_Multifuncion"||__instance.GetCase()?.m_computer?.caseID?.m_partId!=Hel83)return;
    if(Open90(__instance)){
     __instance.m_dynamicBlockedBy?.Clear();
     __instance.m_dynamicComponentCollidesWith?.Clear();
     return;
    }
    var hits=__instance.m_dynamicComponentCollidesWith;
    if(hits!=null){
     var drop=new List<ComponentPC>();
     foreach(var h in hits)if(Hit89(__instance,h))drop.Add(h);
     foreach(var h in drop)hits.Remove(h);
    }
  }catch(Exception e){Warn(e);}
 }
 static void Block55(Slot __instance,PartDesc __2,ref Il2CppSystem.Collections.Generic.List<IBlocker> __result){
  try{
   if(__result==null||!__instance)return;var save=__instance.GetCase()?.m_computer;if(save?.caseID?.m_partId==Hel83&&__instance.name=="Slot_Multifuncion"){
    var allowed=new Il2CppSystem.Collections.Generic.List<IBlocker>();
    if(Open90(__instance)){__result=allowed;return;}
    foreach(var item in __result){
     var other=item?.TryCast<Slot>();
     if(other&&other.GetCase()==__instance.GetCase()&&(Panel88(__instance,other.part?.m_partId)||Hit89(__instance,other.CurrentComponent)))continue;
     if(Hit89(__instance,item?.TryCast<ComponentPC>()))continue;
     allowed.Add(item);
    }
    __result=allowed;return;
   }
   if(__result.Count==0)return;
   if(save?.motherboardID?.m_partId!="Motherboard_ASUS_E20_X870E"&&__2?.m_id!=CoolID)return;
   var s=__instance;
   var caseId=save?.caseID?.m_partId;
   if(s.name=="Slot_GPU_T"&&(caseId=="Case_Asus_1"||caseId==Hel83)&&!s.m_GPURiserMBSlot){
    var gpu=s.CurrentComponent;
    string id68=__2?.m_id;
    if(string.IsNullOrEmpty(id68))id68=s.part?.m_partId;
    if(string.IsNullOrEmpty(id68)&&gpu)id68=gpu.name;
    var covers=save.casePciCovers;
    if(covers!=null&&covers.Length==10&&Permit68(id68,covers[0],covers[1],covers[2])){
     var result68=new Il2CppSystem.Collections.Generic.List<IBlocker>();
     foreach(var b in __result){
      var slot=b?.TryCast<Slot>();
      if(slot&&slot.name=="Slot_PCI_Cover_01"&&slot.GetCase()==s.GetCase())continue;
      result68.Add(b);
     }
     if(result68.Count!=__result.Count){
      self.Log.LogInfo("[PCI68] kept cover 01; remaining="+result68.Count);
      __result=result68;if(result68.Count==0)return;
     }
    }
   }
   if((caseId=="Case_Asus_1"||caseId==Hel83)&&s.name.StartsWith("Slot_PCI_Cover_")&&Empty67(s)){
    var keep67=new Il2CppSystem.Collections.Generic.List<IBlocker>();
    foreach(var b in __result){
     var slot=b?.TryCast<Slot>();
     if(slot&&slot.GetCase()==s.GetCase()&&Skip67(s.name,slot.name))continue;
     keep67.Add(b);
    }
    if(keep67.Count!=__result.Count){
     Note55("[PCI67] "+s.name+" remaining="+keep67.Count);
     __result=keep67;if(keep67.Count==0)return;
    }
   }
   if(save?.motherboardID?.m_partId=="Motherboard_ASUS_E20_X870E"&&
      ((caseId=="Case_Asus_1"||caseId==Hel83)&&s.name.Trim()=="Slot_Case Fan 2 (Radiator)"||
       caseId=="Case_Cooler_Master_4"&&s.name.Trim()=="Fan_Slot_03 (Radiator)")){
    var preview=s.CurrentComponent;
    var id=__2?.m_id;
    if(string.IsNullOrEmpty(id))id=s.part?.m_partId;
    if(string.IsNullOrEmpty(id)&&preview)id=preview.name;
    Note55("RC14 "+caseId+" "+s.name+" part="+id+" placeholder="+s.SpawnedPlaceholderForBlocking);
    if(id==CoolID&&(save.cpuCoolerID==null||s.SpawnedPlaceholderForBlocking)){
     var keep=new Il2CppSystem.Collections.Generic.List<IBlocker>();
     foreach(var item in __result){
      var slot=item?.TryCast<Slot>();
      if(slot&&slot.name==(caseId=="Case_Cooler_Master_4"?"MB_Slot":"Slot_Motherboard")&&slot.GetCase()==s.GetCase())continue;
      keep.Add(item);
     }
     if(keep.Count!=__result.Count){
      Note55("RC14 "+caseId+" MB only removed="+(__result.Count-keep.Count)+" retained="+keep.Count);
      __result=keep;if(keep.Count==0)return;
     }
    }
   }
   var msg=s.GetCase()?.m_computer?.caseID?.m_partId+" "+s.name+" blockers="+__result.Count+" pipes="+s.m_AIOPipeBlockers?.Length;
   if(s.m_dynamicBlockedBy!=null)foreach(var c in s.m_dynamicBlockedBy)if(c)msg+=" blockedBy="+c.name;
   if(s.m_dynamicComponentCollidesWith!=null)foreach(var c in s.m_dynamicComponentCollidesWith)if(c)msg+=" collision="+c.name;
   foreach(var v in __result)if(v!=null)msg+=" "+(v.TryCast<UnityEngine.Component>()?.name??"other");
   Note55(msg);
  }catch(Exception e){Warn(e);}
 }
}
public partial class Crate {
 static void Travel56(Slot __instance,ComponentPC __0){
  try{if(__instance&&__0&&__instance.GetCase()?.m_computer?.motherboardID?.m_partId=="Motherboard_ASUS_E20_X870E")
   Note55("travel "+__instance.name+" by "+__0.name);}catch(Exception e){Warn(e);}
 }
 static bool Contact56(Slot __instance,ComponentPC __0){
  try{
   if(Hit89(__instance,__0))return false;
   if(!__instance||!__0)return true;
   var cas=__instance.GetCase();if(!cas)return true;
   var pc=cas.m_computer;
   const string mb="Motherboard_ASUS_E20_X870E";
   if(pc?.motherboardID?.m_partId!=mb||pc.caseID?.m_partId=="Case_ASUS_E20_GR20")return true;
   var a=__instance.CurrentComponent;var b=__0;
   string msg=pc.caseID?.m_partId+" contact "+__instance.name+" "+(a?a.name:"empty")+" by "+b.name;
   Note55(msg);
   if(!a||!(a.name==CoolID&&b.name==mb||b.name==CoolID&&a.name==mb))return true;
   var cooler=a.name==CoolID?a:b;var board=a.name==mb?a:b;
   var left=cooler.GetComponentsInChildren<MeshRenderer>(true);
   var right=board.GetComponentsInChildren<MeshRenderer>(true);
   bool head=false,rad=false,pcb=false;
   foreach(var r in left){
    var f=r.GetComponent<MeshFilter>();if(!f||!f.sharedMesh)return true;
    var n=f.sharedMesh.name;
    head|=n.StartsWith("ROG20_aio_Blockhead");rad|=n.StartsWith("ROG20_aio_Radiator");
    var bounds=r.bounds;if(bounds.size.sqrMagnitude<1e-12f)return true;
    bounds.Expand(.002f);
    foreach(var s in right){
     var h=s.GetComponent<MeshFilter>();if(!h||!h.sharedMesh||s.bounds.size.sqrMagnitude<1e-12f)return true;
     pcb|=h.sharedMesh.name.StartsWith("ROG20_mb_");
     if(bounds.Intersects(s.bounds)){Note55(msg+" retained "+n+" "+h.sharedMesh.name);return true;}
    }
   }
   if(!head||!rad||!pcb)return true;
   Note55(msg+" separated");return false;
  }catch(Exception e){Warn(e);return true;}
 }
}
public partial class Crate {
 sealed class Signal58{public LED source;public Color color;public bool ready,logged;}
 static Dictionary<IntPtr,Signal58> channels58=new();
 static void Rgb58(LED __instance,Color __0){
  if(__instance!=null&&channels58.TryGetValue(__instance.Pointer,out var s)){
   s.color=__0;s.ready|=__0.maxColorComponent>0;
  }
 }
}
public partial class Crate {
 partial class PC {
  LEDConfig nativeConfig59; LEDDriver driver59; string last59;
  void Bind59(){
   nativeConfig59=null;driver59=null;
   if(!sim||!fanRGB)return;
   try{
    var face=faces.Values.FirstOrDefault(x=>x.id==CoolID&&x.led);
    if(face==null)return;
    var d=sim.m_LEDDriver;if(d==null)return;
    foreach(var cfg in d.GetEffects()){
     if(cfg==null)continue;
     var led=d.GetLEDForConfig(cfg);
     bool match=led&&led.Pointer==face.led.Pointer;
     if(!match){
      var group=d.GetAllLEDForConfig(cfg);
      if(group!=null)foreach(var member in group)if(member&&member.Pointer==face.led.Pointer){match=true;break;}
     }
     if(match){
      nativeConfig59=cfg;driver59=d;if(sim.m_isRunning&&identified)Sync64(cfg,false);
      var tag=cfg.m_effect+" enabled="+cfg.m_isEnabled+" base="+cfg.m_colour.Get();
      if(last59!=tag){self.Log.LogInfo("[RGB59] "+tag);last59=tag;}
      return;
     }
    }
    if(last59!="missing"){last59="missing";self.Log.LogInfo("[RGB59] no matching LED config");}
   }catch(Exception e){Warn(e);}
  }
  Color? Sample59(bool powered){
   if(!powered||!fanRGB||nativeConfig59==null||driver59==null)return null;
   try{
    var cfg=nativeConfig59;
    if(!cfg.m_isEnabled)return Color.black;
    var col=cfg.m_effect==LEDEffect.STATIC?cfg.m_colour.Get():cfg.GetColorAtTime(driver59.m_time);
    col.a=1;return col;
   }catch(Exception e){nativeConfig59=null;Warn(e);return null;}
  }
 }
}
public partial class Crate {
 public sealed class Light64 {
  public bool On{get;set;}
  public int Effect{get;set;}
  public int[] Modes{get;set;}
  public float[] Data{get;set;}
  public static Light64 Read(LEDConfig x){
   var a=x.m_colour.Get();var b=x.m_colour2.Get();
   return new Light64{On=x.m_isEnabled,Effect=(int)x.m_effect,
    Modes=new[]{(int)x.m_effectDirection,(int)x.m_effectAddressableAnimType,(int)x.m_effectColourMode,(int)x.m_effectMusicColourMode,(int)x.m_effectTemperatureMode},
    Data=new[]{a.r,a.g,a.b,b.r,b.g,b.b,x.m_speed,x.m_speedModifier,x.m_offset,x.m_modulo,x.m_EffectMisc1}};
  }
  public bool Valid()=>Effect>=0&&Effect<(int)LEDEffect.COUNT&&Modes?.Length==5&&Data?.Length==11&&Data.All(float.IsFinite);
  public bool Black()=>On&&Effect==(int)LEDEffect.STATIC&&Data[0]==0&&Data[1]==0&&Data[2]==0;
  public bool Same(Light64 other)=>other!=null&&other.Valid()&&On==other.On&&Effect==other.Effect&&Data.SequenceEqual(other.Data)&&Modes.SequenceEqual(other.Modes);
  public void Write(LEDConfig x){
   var a=Data;var m=Modes;
   x.m_colour=new ColorSerializable(new Color(a[0],a[1],a[2]));
   x.m_colour2=new ColorSerializable(new Color(a[3],a[4],a[5]));
   x.m_speed=a[6];x.m_speedModifier=a[7];x.m_offset=a[8];x.m_modulo=a[9];x.m_EffectMisc1=a[10];
   x.m_effectDirection=(LEDConfig.EffectDirection)m[0];x.m_effectAddressableAnimType=(LEDConfig.EffectAddressableAnimationType)m[1];
   x.m_effectColourMode=(LEDConfig.EffectColourMode)m[2];x.m_effectMusicColourMode=(LEDConfig.EffectMusicColourMode)m[3];x.m_effectTemperatureMode=(LEDConfig.EffectTemperatureMode)m[4];
   x.m_effect=(LEDEffect)Effect;x.m_isEnabled=On;
  }
 }
 partial class PC {
  bool wasOn64;Light64 saved64;IntPtr bound64;long applyUntil64;
  public void Sync64(LEDConfig cfg,bool applied){
   var live=Light64.Read(cfg);if(!live.Valid())return;
   bool fresh=bound64!=cfg.Pointer;bound64=cfg.Pointer;
   if(live.Same(saved64))return;
   if(!applied&&(fresh||now>=applyUntil64)){
    if(fresh&&live.Black()&&saved64?.Valid()==true){
     saved64.Write(cfg);self.Log.LogInfo("[RGB64] restored "+cfg.m_effect);return;
    }
    if(live.Black()||!live.On||fresh&&saved64!=null)return;
   }
   saved64=live;Persist();self.Log.LogInfo("[RGB64] saved "+cfg.m_effect+" enabled="+live.On);
  }
  public void Applied64(LightingApp app){
   if(!fanRGB||!identified||!sim||!sim.m_isRunning||nativeConfig59==null||app.m_selected==null)return;
   foreach(var row in app.m_selected)if(row&&row.m_config!=null&&(row.m_config.Pointer==nativeConfig59.Pointer||row.m_led&&faces.Values.Any(f=>f.id==CoolID&&f.led==row.m_led))){
    applyUntil64=now+1800;Sync64(nativeConfig59,true);return;
   }
  }
 }
 static void Apply64(LightingApp __instance){
  try{var c=__instance.m_case;if(c&&pcs.TryGetValue(c.Pointer,out var pc))pc.Applied64(__instance);}catch(Exception e){Warn(e);}
 }
}
public partial class Crate {
 static bool Skip67(string target,string blocker){
  if(!target.StartsWith("Slot_PCI_Cover_")||!int.TryParse(target.Substring(15),out var n)||n<1||n>8)return false;
  return blocker=="Slot_PCI_Shield_Cover"||blocker=="Slot_PCI_Cover_09"||blocker=="Slot_PCI_Cover_10";
 }
 static bool Empty67(Slot slot){
  if(!slot||!slot.name.StartsWith("Slot_PCI_Cover_")||!int.TryParse(slot.name.Substring(15),out var n)||n<1||n>8)return false;
  var c=slot.GetCase();if(!c)return false;
  var save=c.m_computer;
  if(save?.caseID?.m_partId is not ("Case_Asus_1" or Hel83)||save.motherboardID?.m_partId!="Motherboard_ASUS_E20_X870E")return false;
  var covers=save.casePciCovers;
  if(covers==null||covers.Length!=10||covers[n-1]||(slot.part!=null&&!slot.SpawnedPlaceholderForBlocking)||save.pciSlots==null)return false;
  foreach(var gpu in save.pciSlots)if(gpu!=null)return false;
  var slots=c.GetGPUSlots();if(slots==null)return false;
  foreach(var g in slots)if(g&&!g.SpawnedPlaceholderForBlocking&&(g.part!=null||g.CurrentComponent))return false;
  return true;
 }
 static bool Path67(Slot __instance,ComponentPC __0){
  try{
   if(Hit89(__instance,__0))return false;
   if(!__instance||!__0||!__instance.name.StartsWith("Slot_PCI_Cover_")||!Empty67(__instance))return true;
   if((__0.name=="Case_Asus_1"||__0.name==Hel83)&&__0.GetComponentInParent<Case>()==__instance.GetCase()&&
      (__instance.name=="Slot_PCI_Cover_02"||__instance.name=="Slot_PCI_Cover_03"||__instance.name=="Slot_PCI_Cover_04")){
     Note55("[PCI67] empty cover travel "+__instance.name);return false;
   }
   var other=__0.Slot;
   if(other&&other.GetCase()==__instance.GetCase()&&Skip67(__instance.name,other.name))return false;
   return true;
  }catch(Exception e){Warn(e);return true;}
 }
}


public partial class Crate {
 static void BeforePosts77(Slot __instance,ComponentPC __0,out Transform __state){
  __state=null;
  try{
   if(!__instance||!__0)return;
   var cas=__instance.GetCase();if(!cas)return;
   var cid=cas.m_computer?.caseID?.m_partId;
   if(string.IsNullOrEmpty(cid)||cid=="Case_ASUS_E20_GR20")return;
   var tr=__0.transform;
   var mover=tr.name=="Mover"?tr:tr.Find("Mover");
   if(!mover)return;
   var body=mover.Find("Static/_MSI_X870E_GODLIKE");
   if(!body)return;
   var mf=body.GetComponent<MeshFilter>();
   if(!mf||!mf.sharedMesh||mf.sharedMesh.name!="ROG20_mb__MSI_X870E_GODLIKE")return;
   var pins=mover.Find("Screws");
   if(!pins)return;
   if(!pins.gameObject.scene.IsValid()){
    __state=pins;
    self.Log.LogInfo("[Mount77] template input, correcting generated instances only");
    return;
   }
   int n=PC.Mount77(pins,cid);
   if(n<0)return;
   __state=pins;
   self.Log.LogInfo($"[Mount77] before {cid} pins=9 adjusted={n}");
  }catch(Exception e){Warn(e);}
 }
 static void AfterPosts77(Slot __instance,Transform __state){
  try{
   if(!__state||!__instance)return;
   var cas=__instance.GetCase();if(!cas)return;
   var targets=new List<Vector3>();
   if(PC.Mount77(__state,cas.m_computer?.caseID?.m_partId,targets)<0)return;
   var slot=__instance.transform;
   Vector3 Position77(Vector3 point){
    var mm=new Vector3(-6.8f-point.x*200f,1f+point.y*200f,7f-point.z*200f);
    return slot.position+slot.rotation*(mm*.001f);
   }
   Vector3 Local77(Vector3 pos){
    var mm=Quaternion.Inverse(slot.rotation)*(pos-slot.position)*1000f;
    return new Vector3((-6.8f-mm.x)/200f,(mm.y-1f)/200f,(7f-mm.z)/200f);
   }
   if(targets.Count!=9)return;
   var used=new HashSet<int>();int moved=0;float worst=0;
   foreach(var post in cas.GetComponentsInChildren<Screw>(true)){
    if(!post||!post.m_isStandOff)continue;
    var tr=post.transform;
    var local=Local77(tr.position);
    if(Mathf.Abs(local.y+.10f)>.12f)continue;
    float best=.22f;int pick=-1;
    for(int j=0;j<targets.Count;j++){
     var delta=targets[j]-local;delta.y=0;
     if(delta.magnitude<best){best=delta.magnitude;pick=j;}
    }
    if(pick<0||!used.Add(pick))continue;
    var target=targets[pick];target.y=local.y;
    if(best>.0005f){tr.position=Position77(target);moved++;}
    worst=Mathf.Max(worst,(Local77(tr.position)-target).magnitude*200f);
   }
   self.Log.LogInfo($"[Mount77] generated matched={used.Count} adjusted={moved} residualMm={worst:F3}");
  }catch(Exception e){Warn(e);}
 }
}



