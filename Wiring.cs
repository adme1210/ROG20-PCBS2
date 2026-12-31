using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Il2CppInterop.Runtime;
using V=System.Numerics.Vector3;
public partial class Crate{
 const string Kit="ROG20GOLD";
 static CableApp ordering;
 static void PriceKit(CableApp __instance,ShopEntry __0){
  if(ordering&&ordering.Pointer==__instance.Pointer&&__0!=null&&__0.m_cableBundleName==Kit){
   __0.m_cost=169;self.Log.LogInfo("[Loom] kit cart $169");
  }
 }
 static void Offer(CableApp __instance){
  try{
   var app=__instance;var b=app.AddToCartButton;
   if(!b||b.transform.parent.Find("Edition20Kit"))return;
   var button=UnityEngine.Object.Instantiate(b,b.transform.parent,false);
   button.name="Edition20Kit";var rt=button.GetComponent<RectTransform>();
   rt.anchoredPosition+=Vector2.up*(rt.rect.height+7);
   button.onClick=new Button.ButtonClickedEvent();button.interactable=true;
   var label=button.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
   if(label)label.text="ROG 20   $169";
   button.onClick.AddListener((UnityEngine.Events.UnityAction)(Action)(()=>{
    try{
     app.m_setNameInputField.text=Kit;app.m_setName=Kit;
     foreach(var selector in app.CustomCableSelectors)if(selector&&!selector.isOn)selector.ToggleTick(true);
     ordering=app;app.OnAddToCart();
    }catch(Exception ex){Warn(ex);}finally{ordering=null;}
   }));
  }catch(Exception e){Warn(e);}
 }
 partial class PC{
  string legacyWiring;
  class Cord{
   public Texture2D weave;public bool stockPath,comb,kit,power,gpu,atx;
   public string id;public MeshFilter f;public MeshRenderer r;public Mesh src,mesh;public Material[] old;
   public List<Material> tint=new();public V[] route;
   public CableInstance owner;
   public Vector3[] points,edges;
   public Material[] applied;
   public IntPtr sourceArray;
   sealed class Hit {
    public BoxCollider box,parent;
    public Vector3 oldCenter,oldSize,center,size;
    public bool extra;
    public void Restore(){
     if(!box)return;
     if(extra){box.enabled=false;Destroy(box);}
     else {box.center=oldCenter;box.size=oldSize;}
    }
   }
   readonly List<Hit> hits=new();
   public bool Attach(CableMesh cm,Transform frame){
    var arr=cm.SubTransInfo;if(arr==null)return false;
    var boxes=new List<BoxCollider>();var seen=new HashSet<IntPtr>();
    foreach(var sub in arr){
     var b=sub?.m_boxCollider;if(b&&seen.Add(b.Pointer))boxes.Add(b);
    }
    if(boxes.Count==0)return false;
    sourceArray=arr.Pointer;
    var cumulative=new float[points.Length];
    for(int i=1;i<points.Length;i++)cumulative[i]=cumulative[i-1]+Vector3.Distance(points[i-1],points[i]);
    float length=cumulative[^1];if(!(length>.001f&&length<5))return false;
    int n=Math.Max(boxes.Count,Math.Min(120,Mathf.CeilToInt(length/.007f)));
    int j=1;
    for(int i=0;i<n;i++){
     int baseIndex=i*boxes.Count/n;
     var parent=boxes[baseIndex];
     bool extra=i>0&&(i-1)*boxes.Count/n==baseIndex;
     var box=extra?parent.gameObject.AddComponent<BoxCollider>():parent;
     var h=new Hit{box=box,parent=parent,extra=extra,oldCenter=box.center,oldSize=box.size};
     hits.Add(h);
     if(extra){box.enabled=false;box.isTrigger=parent.isTrigger;}
     var mat=box.transform.worldToLocalMatrix*frame.localToWorldMatrix;
     var lo=Vector3.one*10000;var hi=-lo;
     void Include(Vector3 q,Vector3 side){
      var a=mat.MultiplyPoint3x4(q);var w=mat.MultiplyVector(side);
      lo=Vector3.Min(lo,Vector3.Min(a+w,a-w));hi=Vector3.Max(hi,Vector3.Max(a+w,a-w));
     }
     float from=length*i/n,to=length*(i+1)/n;
     while(j<points.Length-1&&cumulative[j]<from)j++;
     void Sample(float s){
      var t=Mathf.InverseLerp(cumulative[j-1],cumulative[j],s);
      Include(Vector3.Lerp(points[j-1],points[j],t),Vector3.Lerp(edges[j-1],edges[j],t));
     }
     Sample(from);
     while(j<points.Length-1&&cumulative[j]<to){Include(points[j],edges[j]);j++;}
     Sample(to);
     float pad=comb?.0051f:power?(kit?.0043f:.0036f):.0026f;
     Vector3 extent=new Vector3(new Vector3(mat.m00,mat.m01,mat.m02).magnitude,new Vector3(mat.m10,mat.m11,mat.m12).magnitude,new Vector3(mat.m20,mat.m21,mat.m22).magnitude);
     h.center=(lo+hi)*.5f;h.size=hi-lo+extent*(2*pad*units95);
     if(!float.IsFinite(h.center.sqrMagnitude+h.size.sqrMagnitude))return false;
    }
    f.sharedMesh=mesh;r.sharedMaterials=applied;
    if(!Sync())return false;
    self.Log.LogInfo("[LoomHit] "+id+" native="+boxes.Count+" total="+n);
    return true;
   }
   public bool Sync(){
    if(!owner||owner.Uninstalling||owner.IsBeingEdited||owner.m_usingCableLay||!f||!r||!mesh||!owner.m_cableMesh||owner.m_cableMesh.SubTransInfo?.Pointer!=sourceArray)return false;
    if(f.sharedMesh!=mesh)return false;
    foreach(var h in hits){
     if(!h.box||!h.parent)return false;
     if(h.box.center!=h.center)h.box.center=h.center;
     if(h.box.size!=h.size)h.box.size=h.size;
     if(h.extra&&h.box.enabled!=h.parent.enabled)h.box.enabled=h.parent.enabled;
    }
    return true;
   }
   public bool moving,helios94;public float units95=1;
   GameObject visual76;
   MeshRenderer view76;
   bool hidden76;
   public void Release76(){
    if(visual76){visual76.SetActive(false);Destroy(visual76);}
    if(hidden76&&r)r.forceRenderingOff=false;
    hidden76=false;
   }
   Vector3[] basis75,work75;
   float[] start75,end75;
   Vector3 from75,to75,prevA75,prevB75;bool valid75;
   public void Follow75(CableMesh cm,Transform frame){
    if(!f||!r||!mesh)return;
    if(!visual76){
     visual76=new GameObject("ROG20 animated cable");
     visual76.layer=f.gameObject.layer;
     var t=visual76.transform;
     t.SetParent(f.transform,false);
     t.SetParent(frame,true);
     visual76.AddComponent<MeshFilter>().sharedMesh=mesh;
     view76=visual76.AddComponent<MeshRenderer>();view76.sharedMaterials=applied;
     hidden76=!r.forceRenderingOff;
    }
    r.forceRenderingOff=true;
    var ts=cm.m_transforms;if(ts==null)return;
    Transform first=null,last=null;
    foreach(var t in ts)if(t){if(!first)first=t;last=t;}
    if(!first||!last||first==last)return;
    var tr=visual76.transform;
    float motionUnit=helios94?tr.InverseTransformVector(frame.TransformVector(Vector3.right*units95)).magnitude:1f;
    if(basis75==null){
     basis75=mesh.vertices;work75=new Vector3[basis75.Length];
     start75=new float[basis75.Length];end75=new float[basis75.Length];
     from75=tr.InverseTransformPoint(frame.TransformPoint(points[0]));
     to75=tr.InverseTransformPoint(frame.TransformPoint(points[^1]));
     float range=helios94?.028f:Mathf.Clamp((to75-from75).magnitude*.45f,.005f,.074f);
     for(int j=0;j<basis75.Length;j++){
      float Weight(Vector3 center)=>Mathf.SmoothStep(1,0,Mathf.Clamp01(((basis75[j]-center).magnitude/motionUnit-.011f)/range));
      start75[j]=Weight(from75);end75[j]=Weight(to75);
     }
    }
    Vector3 da=tr.InverseTransformPoint(first.position)-from75,db=tr.InverseTransformPoint(last.position)-to75;
    da=Vector3.ClampMagnitude(da,.018f*motionUnit);db=Vector3.ClampMagnitude(db,.018f*motionUnit);
    if(valid75&&prevA75==da&&prevB75==db)return;prevA75=da;prevB75=db;valid75=true;
    for(int j=0;j<work75.Length;j++)work75[j]=basis75[j]+start75[j]*da+end75[j]*db;
    mesh.vertices=work75;mesh.RecalculateBounds();
   }
   public void Reset(){
    Release76();
    foreach(var h in hits)h.Restore();hits.Clear();
    if(f&&mesh&&f.sharedMesh==mesh){f.sharedMesh=src;if(r)r.sharedMaterials=old;}
    Destroy(weave);Destroy(mesh);foreach(var t in tint)Destroy(t);
   }

  }
  static Vector3 U(V p)=>new Vector3(p.X,p.Y,p.Z);
  readonly Dictionary<IntPtr,Cord> fixedLines=new();
  public void EndWires(){foreach(var a in fixedLines.Values)a.Reset();fixedLines.Clear();}
  long nextCheck;
  public void WireTick(){
   Fit74();Open81();
   foreach(var pair in fixedLines){
    var line=pair.Value;
    if(line.owner&&line.moving&&(line.owner.Installing||line.owner.Uninstalling||line.owner.m_cableMesh?.m_isPreview==true))continue;
    if(!line.owner||line.owner.IsBeingEdited||line.owner.m_usingCableLay){
     line.Reset();fixedLines.Remove(pair.Key);break;
    }
   }
   if(now<nextCheck)return;nextCheck=now+600;
   var list=cas.currentCables;if(list==null)return;
   var live=new HashSet<IntPtr>();
   for(int j=0;j<list.Count;j++){
    var cable=list[j];if(!cable)continue;
    if(cable.Installing||cable.Uninstalling||cable.m_cableMesh?.m_isPreview==true){Motion75(cable);live.Add(cable.Pointer);continue;}
    if(fixedLines.TryGetValue(cable.Pointer,out var active)&&active.moving&&cable.m_cableMesh&&
       (!cable.m_cableMesh.meshGenerated||cable.m_cableMesh.SubTransInfo==null)){live.Add(cable.Pointer);continue;}
    if(active!=null&&active.moving&&Target80(active)&&!Ready80(cable)){live.Add(cable.Pointer);continue;}
      if(Build75(cable,false))live.Add(cable.Pointer);
   }
   foreach(var k in fixedLines.Keys.Except(live).ToArray()){
    var a=fixedLines[k];if(a.moving&&a.owner&&(a.owner.Installing||a.owner.Uninstalling||a.owner.m_cableMesh?.m_isPreview==true))continue;
    a.Reset();fixedLines.Remove(k);
   }
  }
  public void Motion75(CableInstance c){
   if(!c||!c.m_cableMesh)return;
   if(fixedLines.TryGetValue(c.Pointer,out var current)&&current.f&&current.f==c.m_cableMesh.m_meshFilter&&current.mesh){
    current.moving=true;current.Follow75(c.m_cableMesh,cas.transform);return;
   }
   Build75(c,true);
  }
  bool Target80(Cord a)=>a.helios94||(a.gpu&&a.comb&&cas.m_computer?.caseID?.m_partId=="Case_ASUS_E20_GR20");
  bool Ready80(CableInstance c){
   var m=c.m_cableMesh;
   if(!m||!m.meshGenerated||m.SubTransInfo==null||!m.m_meshFilter||!m.m_meshRenderer)return false;
   foreach(var s in m.SubTransInfo)if(s?.m_boxCollider)return true;
   return false;
  }
  public void Check80(CableInstance c){
   if(!fixedLines.TryGetValue(c.Pointer,out var a)||!Target80(a)||c.IsBeingEdited||c.m_usingCableLay)return;
   if(a.moving){Finish75(c);return;}
   if(c.m_cableMesh&&c.m_cableMesh.m_meshFilter&&c.m_cableMesh.m_meshFilter.sharedMesh!=a.mesh&&Ready80(c))Build75(c,false);
  }
  public void Finish75(CableInstance c){
   if(fixedLines.TryGetValue(c.Pointer,out var a)&&a.moving&&Target80(a)&&!Ready80(c)){nextCheck=0;return;}
   if(fixedLines.TryGetValue(c.Pointer,out var old)&&old.moving&&c.m_cableMesh&&c.m_cableMesh.meshGenerated&&c.m_cableMesh.SubTransInfo!=null){
    if(!Build75(c,false))nextCheck=0;
   }
  }
  bool Build75(CableInstance c,bool moving){
   bool gr=cas.m_computer?.caseID?.m_partId=="Case_ASUS_E20_GR20";
    if(!c||!c.m_start||!c.m_end||(!moving&&(c.IsBeingEdited||c.m_usingCableLay)))return false;
    var m=c.m_cableMesh;if(!m||(!moving&&(m.m_isPreview||!m.meshGenerated))||!m.m_meshFilter||!m.m_meshRenderer)return false;
    string x=c.m_start.id??"",y=c.m_end.id??"";
    if(x.EndsWith("_SRC")||y.EndsWith("_SRC"))return false;
    string key=x.StartsWith("PSU")&&y.Contains("GPU")?"gpu":y=="006"?"24":y=="013"?"8":x=="PowerButtonStart"?"switch":y=="MB_FAN_CPU"?"fan":"";
    var kind=m.m_desc?.m_toId.ToString()??"";
    if(kind.StartsWith("Gpu")&&(kind.Contains("Pin")||kind.Contains("12v")))key="gpu";
    if(kind.StartsWith("MB24Pin"))key="24";
    if(kind=="MB8PinCPU")key="8";
    bool power=key=="gpu"||key=="24"||key=="8";
    bool kit=power&&c.m_desc?.TryCast<PartDescCable>()?.m_setName==Kit;
    bool comb=false;
    if(key=="gpu"){
     var comp=c.m_end.GetComponentInParent<ComponentPC>();
     var part=comp?.Slot?.part??comp?.GetPartInstance();
     var slots=cas.m_computer?.pciSlots;
     comb=Loom.Match(part?.m_partId,slots==null?Array.Empty<string>():slots.Select(slot=>slot?.m_partId));
    }
    bool pump70=x=="028"&&y=="MB_FAN_CPU"&&cas.m_computer?.cpuCoolerID?.m_partId==CoolID&&cas.m_computer.motherboardID?.m_partId=="Motherboard_ASUS_E20_X870E";
    if(moving&&key=="gpu"&&cas.m_computer?.caseID?.m_partId==Hel83&&cas.m_computer.pciSlots!=null&&Loom.Match(null,cas.m_computer.pciSlots.Select(item=>item?.m_partId)))comb=true;
    if(!gr&&!kit&&!comb&&!pump70)return false;
    var id=c.Pointer;
    if(moving&&gr&&key=="gpu"&&cas.m_computer?.pciSlots!=null&&cas.m_computer.pciSlots.Any(s=>Loom.Anniversary(s?.m_partId)))comb=true;
    if(fixedLines.TryGetValue(id,out var old)){
     if(!moving&&!old.moving&&old.Sync()&&old.f.Pointer==m.m_meshFilter.Pointer&&old.kit==kit&&old.comb==comb){return true;}
     if(!moving&&old.moving&&Target80(old)&&!Ready80(c))return true;
    
    }
    var ts=m.m_transforms;if(ts==null)return false;
    var p=new List<V>();
    foreach(var t in ts)if(t){var q=cas.transform.InverseTransformPoint(t.position);var v=new V(q.x,q.y,q.z);if(p.Count==0||V.Distance(p.Last(),v)>.0005f)p.Add(v);}
    if(p.Count<2)return false;
    if(old!=null){old.Reset();fixedLines.Remove(id);}
    var orig=p.ToArray();var path=gr?(moving?Loom.Animated76(key,p[0],p.Last(),orig):Loom.Fit(key,p[0],p.Last(),orig)):orig;
    bool helios94=false;float units95=1;
    if(key=="gpu"&&comb&&cas.m_computer?.caseID?.m_partId==Hel83&&y.Contains("GPU")){
     var model=cas.transform.Find("Model");
     if(!model){
      var cover=cas.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(h=>h&&h.sharedMesh&&h.sharedMesh.name.StartsWith("PSU_Cover_02"));
      if(cover)model=cover.transform;
     }
     if(model){
      V Local(Vector3 world){var q=cas.transform.InverseTransformPoint(world);return new V(q.x,q.y,q.z);}
      V At(float xx,float yy,float zz)=>Local(model.TransformPoint(new Vector3(xx,yy,zz)));
      var hole=At(.05f,.769f,-.29f);
      var gpu=orig[^1];var psu=orig[0];
      var anchor=Local(c.m_end.transform.position);
      var source=Local(c.m_start.transform.position);
      float scale=Loom.Units95(hole,At(.25f,.769f,-.29f));
      if(scale>.001f&&float.IsFinite(scale)){
       // Use fixed sockets for both states, with motion limited to the plug ends.
       gpu=anchor;
       psu=source;
       var trial=Loom.Helios94(psu/scale,gpu/scale,hole/scale,At(.575f,.769f,-.29f).X/scale,orig);
       if(trial==orig){
        gpu=orig[^1];psu=orig[0];
        trial=Loom.Helios94(psu/scale,gpu/scale,hole/scale,At(.575f,.769f,-.29f).X/scale,orig);
       }
       if(trial!=orig){
        units95=scale;path=trial;
        for(int j=0;j<path.Length;j++)path[j]*=scale;
        if(!moving){
         for(int j=0;j<path.Length;j++){
          var q=path[j];
          float Gain(V center)=>Mathf.SmoothStep(1,0,Mathf.Clamp01((V.Distance(q,center)/scale-.011f)/.028f));
          V Offset(V delta)=>delta.Length()<=.012f*scale?delta:V.Zero;
          path[j]=q+Gain(gpu)*Offset(orig[^1]-gpu)+Gain(psu)*Offset(orig[0]-psu);
         }
        }
       }
      }
      helios94=path!=orig;
      self.Log.LogInfo("[Helios95] units="+units95+" route="+helios94+" moving="+moving+" PSU="+psu+" GPU="+gpu+" hole="+hole);
     }
    }
    if(pump70&&path==orig){
     var start=orig[0];var end=orig[^1];
     float high=Math.Max(start.Y,end.Y)+.034f;
     float depth=end.X+.006f;
     var points=new List<V>{start,start+new V(0,.007f,.005f),new V(start.X-.010f,high-.008f,start.Z+.009f),new V(depth,high,start.Z+.012f),new V(depth,high,end.Z-.008f),new V(depth,high-.004f,end.Z),end};
     for(int j=0;j<2;j++){
      var smooth=new List<V>{start};
      for(int l=1;l<points.Count;l++){smooth.Add(V.Lerp(points[l-1],points[l],.25f));smooth.Add(V.Lerp(points[l-1],points[l],.75f));}
      smooth.Add(end);points=smooth;
     }
     path=points.ToArray();
    }
    bool stock=path==orig;
    if(stock&&!kit&&!comb){
     if(!gr||orig.Length<3)return false;
     // Preserve case-specific native pass-throughs for unmapped hardware.
     var fixedBends=new List<V>{orig[0]};
     for(int k=1;k<orig.Length-1;k++){
      var h=orig[k];
      V Towards(V q)=>V.Lerp(h,q,Math.Min(.18f,.003f/V.Distance(h,q)));
      fixedBends.Add(Towards(orig[k-1]));fixedBends.Add(h*.75f+(Towards(orig[k-1])+Towards(orig[k+1]))*.125f);fixedBends.Add(Towards(orig[k+1]));
     }
     fixedBends.Add(orig.Last());path=fixedBends.ToArray();
    }
    var a=new Cord{units95=units95,helios94=helios94,comb=comb,owner=c,stockPath=stock,kit=kit,power=power,atx=key=="24",gpu=key=="gpu",id=x+"-"+y,f=m.m_meshFilter,r=m.m_meshRenderer,route=path};
    try{
     Paint(a);
     if(a.mesh&&moving){
      a.moving=true;a.Follow75(m,cas.transform);fixedLines[id]=a;
      self.Log.LogInfo("[Motion75] "+a.id);return true;
     }
     if(a.mesh&&a.Attach(m,cas.transform)){fixedLines[id]=a;return true;}
     a.Reset();
    }catch(Exception ex){a.Reset();Warn(ex);}
    return false;
  }
 }
}


