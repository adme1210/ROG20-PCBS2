using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

public partial class Crate {
 partial class PC {
  // Per case. Only the illuminated inlays follow the user's lighting settings.
  Material gold83,panel91,stamp91;
  long next91;
  bool? last92;
  bool power92;
  int slot92=-1;
  readonly MaterialPropertyBlock panelBlock92=new();
  bool selected93;
  void Update92(bool on,Color rgb){
   if(now>=next91||power92!=on){
    next91=now+300;power92=on;selected93=true;
   }
   bool lit=selected93&&on&&rgb.maxColorComponent>.001f;
   var tint=lit?rgb*.82f:new Color(.94f,.73f,.35f);
   var glow=lit?rgb*3.2f:Color.black;
   tint.a=1;glow.a=1;
   float metal=lit?0f:.58f;
   panel91.SetColor("_BaseColor",tint);panel91.SetColor("_Color",tint);
   panel91.SetFloat("_Metallic",metal);panel91.SetColor("_EmissiveColor",glow);
   panelBlock92.SetColor("_BaseColor",tint);panelBlock92.SetColor("_Color",tint);
   panelBlock92.SetFloat("_Metallic",metal);panelBlock92.SetColor("_EmissiveColor",glow);
   panelBlock92.SetFloat("_Smoothness",lit?.26f:.54f);
   if(slot92<0)return;
   foreach(var f in panels87.Values){
    if(!f.print||!f.original||f.original.name!="Multifuncion")continue;
    var mr=f.print.GetComponent<MeshRenderer>();
    if(mr)mr.SetPropertyBlock(panelBlock92,slot92);
   }
   if(last92!=lit){last92=lit;self.Log.LogInfo("[Helios93] RGB="+rgb+" B="+selected93+" powered="+on+" lit="+lit+" submesh="+slot92);}
  }
  static readonly string switch91=Path.Combine(BepInEx.Paths.ConfigPath,"ROG20-Helios-B.on");
  readonly Dictionary<int,MeshRenderer> glass91=new();
  void Glass91(MeshRenderer r){
   var key=r.GetInstanceID();
   if(glass91.TryGetValue(key,out var old)&&old==r)return;
   var mats=r.sharedMaterials;
   if(mats.Length<2||!mats[0]||!mats[1]||!mats[0].name.StartsWith("MAT_Glass")||!mats[1].name.StartsWith("MAT_Glass"))return;
   for(int j=0;j<2;j++){
    var block=new MaterialPropertyBlock();r.GetPropertyBlock(block,j);
    var col=new Color(.094f,.094f,.094f,.145f);
    block.SetColor("_BaseColor",col);block.SetColor("_Color",col);
    r.SetPropertyBlock(block,j);
   }
   glass91[key]=r;
  }
  Material[] inks87;
  long next84;
  readonly Dictionary<int, Finish87> panels87=new();
  readonly Dictionary<int, Mesh> foil87=new();
  readonly Dictionary<int, Material[]> swatches87=new();
  readonly HashSet<int> skipped87=new();
  static int Part87(string name)=>name switch{
   "Case_Top"=>8,"Case_Front"=>10,"Case_Front_Decals"=>0,"Strap"=>1,"Multifuncion"=>5,"PSU_Cover_01"=>6,"Lid_Right"=>7,_=>-1
  };
  sealed class Finish87 {
   public MeshRenderer source;
   public MeshFilter filter;
   public Mesh original,clean;
   public GameObject print;
   public bool front,wasHidden;
   public void Release(){
    if(filter&&clean&&filter.sharedMesh==clean)filter.sharedMesh=original;
    if(front&&source)source.forceRenderingOff=wasHidden;
    if(print)Destroy(print);
    if(clean)Destroy(clean);
   }
  }
  Transform panelSlot95;
  Vector3 home95;
  void Align95(){
   if(!panelSlot95){
    var s=cas.GetComponentsInChildren<Slot>(true).FirstOrDefault(x=>x&&x.name=="Slot_Multifuncion");
    if(!s||!s.transform.parent)return;
    panelSlot95=s.transform;home95=panelSlot95.localPosition;
   }
   var target=home95;
   if(cas.m_computer?.motherboardID?.m_partId=="Motherboard_ASUS_E20_X870E"){
    var model=cas.transform.Find("Model");
    target+=panelSlot95.parent.InverseTransformVector((model?model:cas.transform).TransformVector(Vector3.forward*.115f));
   }
   if(panelSlot95.localPosition!=target){
    panelSlot95.localPosition=target;
    self.Log.LogInfo("[Helios95] panel delta="+(target-home95));
   }
  }
  void Clear83(){
   if(panelSlot95)panelSlot95.localPosition=home95;
   panelSlot95=null;
   foreach(var part in panels87.Values)part.Release();
   panels87.Clear();
   foreach(var mesh in foil87.Values)if(mesh)Destroy(mesh);
   foil87.Clear();swatches87.Clear();skipped87.Clear();
   if(inks87!=null)foreach(var ink in inks87)if(ink)Destroy(ink);
   foreach(var r in glass91.Values)if(r){r.SetPropertyBlock(null,0);r.SetPropertyBlock(null,1);}
   glass91.Clear();
   if(panel91)Destroy(panel91);if(stamp91)Destroy(stamp91);
   inks87=null;gold83=null;caseLed88=null;
  }
  void Palette87(Material basis){
   Material Ink(float r,float g,float b,float metal,float smooth,float light){
    var m=new Material(basis);
    foreach(var map in new[]{"_BaseColorMap","_MainTex","_EmissiveColorMap","_MaskMap"})
     if(m.HasProperty(map))m.SetTexture(map,Texture2D.whiteTexture);
    var c=new Color(r,g,b);
    m.SetColor("_BaseColor",c);
    if(m.HasProperty("_Color"))m.SetColor("_Color",c);
    m.SetColor("_EmissiveColor",new Color(r*light,g*light,b*light));
    m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
    if(m.HasProperty("_NormalScale"))m.SetFloat("_NormalScale",0f);
    return m;
   }
   inks87=new[]{
    Ink(.941f,.755f,.382f,.60f,.54f,.16f), // warm foil
    Ink(.994f,.834f,.473f,.47f,.53f,.22f), // active front inlay
    Ink(.302f,.306f,.326f,.70f,.57f,.011f),
    Ink(.641f,.017f,.045f,.36f,.43f,.125f),
    Ink(.094f,.094f,.105f,.55f,.36f,.005f),
    Ink(.44f,.255f,.061f,.75f,.49f,0)
   };
   gold83=inks87[1];
   panel91=Ink(.94f,.73f,.35f,.58f,.54f,0);
   foreach(var r in cas.GetComponentsInChildren<MeshRenderer>(true)){
    if(!r||r.name!="LED_Strip"||!r.sharedMaterial||!r.sharedMaterial.name.StartsWith("MAT_Asus_Strix_Helios_Glow"))continue;
    Destroy(panel91);panel91=new Material(r.sharedMaterial);
    foreach(var map in new[]{"_BaseColorMap","_MainTex","_EmissiveColorMap","_MaskMap"})
     if(panel91.HasProperty(map))panel91.SetTexture(map,Texture2D.whiteTexture);
    self.Log.LogInfo("[Helios93] panel uses Helios LED strip");
    break;
   }
   panel91.EnableKeyword("_EMISSIVE_COLOR_MAP");
   panel91.SetTexture("_EmissiveColorMap",Texture2D.whiteTexture);
   stamp91=Ink(.94f,.73f,.35f,.58f,.54f,0);
  }
  // One mesh per panel. The resource contains only the outlines of the new artwork.
  Mesh Foil87(int part){
   if(foil87.TryGetValue(part,out var existing)&&existing)return existing;
   using var input=new BinaryReader(typeof(Crate).Assembly.GetManifestResourceStream("foil87.bin"));
   var count=input.ReadInt32();
   var xyz=new List<Vector3>();var uv=new List<Vector2>();
   var subs=new List<int>[inks87.Length];
   for(int j=0;j<subs.Length;j++)subs[j]=new List<int>();
   for(int i=0;i<count;i++){
    int id=input.ReadInt32(),ink=input.ReadInt32(),n=input.ReadInt32();
    if(id!=part&&!(part is 8 or 10 && (id==part+1||id==part+4||id==part+5))&&!(part==1&&id>=2&&id<=4)){input.BaseStream.Seek(n*12,SeekOrigin.Current);continue;}
    for(int j=0;j<n;j++){
     subs[ink].Add(xyz.Count);
     xyz.Add(new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle()));
     uv.Add(j%3==0?Vector2.zero:j%3==1?Vector2.up:Vector2.right);
    }
   }
   if(xyz.Count==0||xyz.Count>65535)throw new InvalidDataException("Helios foil "+part);
   var mesh=new Mesh();mesh.name="Edition20Foil_"+part;
   try{
   mesh.vertices=xyz.ToArray();mesh.uv=uv.ToArray();
   var used=Enumerable.Range(0,subs.Length).Where(k=>subs[k].Count>0).ToArray();
   mesh.subMeshCount=used.Length;
   for(int j=0;j<used.Length;j++)mesh.SetTriangles(subs[used[j]].ToArray(),j);
   mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.RecalculateTangents();
   swatches87[part]=used.Select(k=>part==5&&k==1?panel91:part==5&&k==0?stamp91:inks87[k]).ToArray();
   if(part==5){slot92=Array.IndexOf(used,1);next91=0;}
   foil87[part]=mesh;
   return mesh;
   }catch{Destroy(mesh);throw;}
  }
  // Strip the stock printing only on the cloned instance. Keep the case, fabric, slots and colliders.
  static bool Prepare87(Finish87 f,int id){
   var src=f.original;
   if(id is 7 or 8 or 10)return true;
   if(id==0){
    if(src.vertexCount!=4||src.subMeshCount!=1)return false;
    f.wasHidden=f.source.forceRenderingOff;f.front=true;
    return true;
   }
   if(!src.isReadable)return false;
   var mats=f.source.sharedMaterials;
   int slot=id==1?0:1;
   if(src.subMeshCount!=slot+1||mats.Length<=slot||!mats[slot]||
      !mats[slot].name.StartsWith("MAT_Asus_Strix_Helios_TEX",StringComparison.Ordinal))return false;
   var tri=src.GetTriangles(slot);
   int[] keep;
   if(id==1){
    var uv=src.uv;
    if(tri.Length!=1560||uv.Length!=859)return false;
    var rest=new List<int>(1548);
    for(int t=0;t<tri.Length;t+=3){
     if(uv[tri[t]].y<.85f&&uv[tri[t+1]].y<.85f&&uv[tri[t+2]].y<.85f)continue;
     rest.Add(tri[t]);rest.Add(tri[t+1]);rest.Add(tri[t+2]);
    }
    if(rest.Count!=1548)return false;
    keep=rest.ToArray();
   }else{
    if(tri.Length!=(id==6?9:6))return false;
    keep=Array.Empty<int>();
   }
   f.clean=Object.Instantiate(src);f.clean.name=src.name;
   f.clean.SetTriangles(keep,slot);
   return true;
  }
  void Attach87(MeshRenderer r){
   if(r.name.StartsWith("Lid_Left")){Glass91(r);return;}
   int rid=r.GetInstanceID();
   if(panels87.TryGetValue(rid,out var prior)){
    if(prior.source==r&&prior.print&&prior.filter&&prior.filter.sharedMesh==(prior.clean?prior.clean:prior.original)){
     if(prior.front&&!r.forceRenderingOff)r.forceRenderingOff=true;
     return;
    }
    prior.Release();panels87.Remove(rid);
   }
   if(r.name.StartsWith("Edition 20 • Helios ",StringComparison.Ordinal))return;
   var mf=r.GetComponent<MeshFilter>();if(!mf||!mf.sharedMesh)return;
   if(mf.sharedMesh.name.StartsWith("Lid_Left")){Glass91(r);return;}
   int id=Part87(mf.sharedMesh.name.Replace(" Instance","").Replace("(Clone)","").Trim());
   if(id<0)return;
   if(id==5&&(!r.enabled||r.forceRenderingOff||r.GetComponentInParent<Slot>()?.SpawnedPlaceholderForBlocking==true))return;
   var f=new Finish87{source=r,filter=mf,original=mf.sharedMesh};
   try{
    if(!Prepare87(f,id)){
     if(skipped87.Add(rid))self.Log.LogWarning("[Helios87] skipped unexpected mesh or materials "+f.original.name);
     return;
    }
    var mesh=Foil87(id);
    var go=f.print=new GameObject("Edition 20 • Helios "+id);
    go.layer=r.gameObject.layer;go.transform.SetParent(r.transform,false);
    go.AddComponent<MeshFilter>().sharedMesh=mesh;
    var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterials=swatches87[id];
    mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    if(f.clean)mf.sharedMesh=f.clean;
    if(f.front)r.forceRenderingOff=true;
    panels87.Add(rid,f);
    self.Log.LogInfo("[Helios87] "+f.original.name+" foil="+mesh.vertexCount/3);
   }catch{f.Release();throw;}
  }
  LED caseLed88; LEDConfig front89; long next89;
  public void Spawn88(ComponentPC piece){
   if(inks87==null){next84=0;Apply84();}
   if(inks87!=null)foreach(var r in piece.GetComponentsInChildren<MeshRenderer>(true))if(r)Attach87(r);
   scan=0;
  }
  void Front88(bool on,Color? sync){

   Color color=Color.black;
   if(on){
    try{
     var d=sim?.m_LEDDriver;
     if(d!=null&&caseLed88&&now>=next89){
      next89=now+900;front89=null;
      foreach(var cfg in d.GetEffects()){
       if(cfg==null)continue;
       if(d.GetLEDForConfig(cfg)==caseLed88)front89=cfg;
       else{
        var group=d.GetAllLEDForConfig(cfg);
        if(group!=null)foreach(var led in group)if(led==caseLed88){front89=cfg;break;}
       }
       if(front89!=null)break;
      }
     }
     var c=front89;
     if(c!=null&&d!=null)color=!c.m_isEnabled?Color.black:c.m_effect==LEDEffect.STATIC?c.m_colour.Get():c.GetColorAtTime(d.m_time);
     else if(caseLed88&&caseLed88.m_isOn)color=caseLed88.m_lightColor;
     else color=sync??new Color(1,.63f,.2f);
    }catch(Exception e){front89=null;next89=now+2000;Warn(e);}
   }else{front89=null;next89=0;}
   if(panel91)Update92(on,color);
   var tint=color.maxColorComponent>.001f?color*.82f:new Color(.85f,.64f,.28f);
   tint.a=1;
   gold83.SetColor("_BaseColor",tint);
   gold83.SetColor("_Color",tint);
   gold83.SetColor("_EmissiveColor",color*2.35f);
  }
  void Panel90(){
   foreach(var f in panels87.Values){
    if(!f.source||!f.print||!f.original||f.original.name!="Multifuncion")continue;
    bool visible=f.source.enabled&&!f.source.forceRenderingOff&&f.source.gameObject.activeInHierarchy;
    if(f.print.activeSelf!=visible)f.print.SetActive(visible);
   }
  }
  public void Apply84(){
   if(!cas||now<next84||cas.m_computer?.caseID?.m_partId!=Hel83)return;
   next84=now+350;Align95();
   if(!caseLed88){
    var leds=cas.GetComponents<LED>();
    if(leds.Length==7){caseLed88=leds[2];self.Log.LogInfo("[Helios89] front LED 3/7");}
   }
   foreach(var key in panels87.Where(x=>!x.Value.source).Select(x=>x.Key).ToArray()){
    panels87[key].Release();panels87.Remove(key);
   }
   var list=cas.GetComponentsInChildren<MeshRenderer>(true);
   if(inks87==null){
    foreach(var r in list){
     if(!r||!(r.name.StartsWith("PSU_Cover")||r.name.StartsWith("Multifuncion")||r.name.StartsWith("Lid_")))continue;
     var metal=r.sharedMaterials.FirstOrDefault(m=>m&&m.name.StartsWith("MAT_Metal_Black"));
     if(metal){Palette87(metal);break;}
    }
   }
   if(inks87==null)return;
   foreach(var r in list)if(r)try{Attach87(r);}catch(Exception e){Warn(e);}
  }
 }
}

