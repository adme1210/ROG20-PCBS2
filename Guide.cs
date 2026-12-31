using System;
using System.Collections.Generic;
using UnityEngine;
using HarmonyLib;
using PCBS2.Voxels;
using Cells=Il2CppSystem.Collections.Generic.List<UnityEngine.Vector3Int>;
public partial class Crate {
 [ThreadStatic] static bool retrying;
 static int guideMessages;
 static void GuideLog(string s){if(guideMessages++<48)self.Log.LogInfo("[GR20] "+s);}
 static bool Good(Cells line,int wanted){
  if(line==null||line.Count<2)return false;
  bool passed=false;
  for(int i=0;i<line.Count;i++){
   var p=line[i];if(p.y>=58)return false;
   if(p.x==16){
    if(p.y!=54||p.z!=wanted)return false;
    passed=true;
   }
  }
  return passed;
 }
 static readonly byte[][] gr72={Convert.FromBase64String("AACAAAAAIAAAAAgAAAACAACAAAAAAAAAAAAAAAACAACAAAAAIAAAAAgAAAACAAAAAAAAAAAAAAgAAAACAACAAAAAIAAAAAgAAAAAAAAAAAD8/w8A//8DwP//APDfNwD8/w8AAAAAAAAAgP//P+D//w/4//8D/n/fgP//PwAAAAAAAAAA/v//gP//P+D//w/4//8D/v//AAAAAAAAAAD4//8D/v//gP//P+D//w/4//8DAAAAAAAAAOD//w/4//8D/v//gP//P+D//w8AAAAAAAAAwPD/PzD8/w8M//8Dw///wPD/PzAAAAAMAAAAw///wPD/PzD8/w8M//8D////wP//P/D//w8M//8Dw///wPD/PzD8/w/8//8D////wP//////////////////3/7///////////////////////////////9/+//////////////////////////////////9/////////////////////////////////7f/////////////////////////////////3/7/////////////////////w/////D//z8AAQAAQAAAABAAAAAEAAD8//8P////w////wAGAACAAQAAYAAAABgAAPD//z/8//8P////AwwAAAADAADAAAAAMAAAwP////D//z/8//8PGAAAAAYAAIABAABgAAAAPAAAAAoAAIAAAAAgAAAACAAAAAIAAIAAAADwAAAACAAAAAIAAIAAAAAgAAAACAAAAAIAAMADAAAgAAAACAAAAAIAAIAAAAAgAAAACAAAAA=="),Convert.FromBase64String("AACAAAAAIAAAAAgAAAACAACAAAAAAAAAAAAAAAACAACAAPz/PwD//w/A//8DAAAAAAAAAAAAAAgAAAAC8P//APz/PwD//w8AAAAAAAAAAAD8/w8A///D////8P//N/z//w8AAAAAAAAAgP//P+D//w/////D///f8P//PwAAAAAAAAAA/v//gP//P/z//w/////D////AAAAAAAAAAD4//8D/v//8P//P/z//w////8DAAAAAAAAAOD//w/4///D////8P//P/z//w8AAAAAAAAAwPD/PzD8/w8P///Dw///8PD/PzAAAAAMAAAAw///wPD/Pzz8/w8P///D////wP//P/D//w8M//8Dw///8PD/Pzz8/w////8D////wP////////////////////7/////////////////////////////////+//////////////////////////////////v/////////////////////////////////7////////////////////////////////////7/////////////////////w/////D//z/4AQAAfgAAABAAAAAEAAD8//8P////w////+AHAAD4AQAAYAAAABgAAPD//z/8//8P////gw8AAOADAADAAAAAMAAAwP////D//z/8//8PHgAAgAcAAIABAABgAAAAPgAAgAsAAOAAAAA4AAAADgAAAAIAAIAAAAD4AAAADgAAgAMAAOAAAAA4AAAACAAAAAIAAMADAAAgAAAACAAAAAIAAIAAAAAgAAAACAAAAA==")};
 static bool Solid72(Vector3Int b,int lane){
  if(b.x<3||b.x>25||b.y<51||b.y>57||b.z<14||b.z>43)return true;
  int pos=((b.x-3)*7+b.y-51)*30+b.z-14;
  return (gr72[lane==19?0:1][pos/8]&(1<<(pos%8)))!=0;
 }
 static Cells Search71(VoxelGrid grid,Vector3Int start,Vector3Int end,int lane,bool model=false){
  var queue=new Queue<Vector3Int>();
  var prev=new Dictionary<Vector3Int,Vector3Int>();
  queue.Enqueue(start);prev[start]=start;
  var dirs=new[]{Vector3Int.left,Vector3Int.right,Vector3Int.forward,Vector3Int.back,Vector3Int.up,Vector3Int.down};
  while(queue.Count>0 && prev.Count<13000){
   var a=queue.Dequeue();
   if(a==end){
    var path=new List<Vector3Int>();
    for(;;){path.Add(a);if(a==start)break;a=prev[a];}
    var result=new Cells();
    for(int j=path.Count-1;j>=0;j--)result.Add(path[j]);
    return result;
   }
   foreach(var d in dirs){
    var b=a+d;
    if(b.x<1||b.x>29||b.y<46||b.y>=58||b.z<11||b.z>46||prev.ContainsKey(b))continue;
    if(b.x==16&&(b.y!=54||b.z!=lane))continue;
    if(grid.IsCellOutOfBounds(b)||(b!=end&&(model?Solid72(b,lane):grid.GetCellOccupiedCount(b)>0)))continue;
    prev[b]=a;queue.Enqueue(b);
   }
  }
  return null;
 }
 static void Guard(VoxelGrid __instance,Vector3Int __0,Vector3Int __1,ref Cells __result){
  if(retrying)return;
  try{
   var c=__instance.GetComponentInParent<Case>();
   if(c&&c.m_computer?.motherboardID?.m_partId=="Motherboard_ASUS_E20_X870E"&&c.m_computer.caseID?.m_partId!="Case_ASUS_E20_GR20")
    Note55($"{c.m_computer.caseID?.m_partId} {__0} -> {__1} nodes={__result?.Count} outside={__instance.IsCellOutOfBounds(__0)}/{__instance.IsCellOutOfBounds(__1)}");
  }catch(Exception e){Warn(e);}
  if(__result==null||__result.Count<2)return;
  try{
   var g=__instance;
   var h=__0.x>__1.x?__0:__1;var r=__0.x>__1.x?__1:__0;
   if(h.x<20||h.x>26||r.x<2||r.x>10||h.y<49||h.y>56||r.y<50||r.y>56||h.z<15||h.z>20||r.z<33||r.z>44)return;
   var c=g.GetComponentInParent<Case>();
   if(!c||c.m_computer?.caseID?.m_partId!="Case_ASUS_E20_GR20"||Math.Abs(g.m_cellSize-.00914f)>.00001f)return;
   bool cooler=false;
   foreach(var m in c.GetComponentsInChildren<MeshFilter>())if(m.sharedMesh&&m.sharedMesh.name.StartsWith("ROG20_aio_Blockhead")){cooler=true;break;}
   if(!cooler)return;
   int lane=r.z<39?19:22;
   bool ok=Good(__result,lane);
   GuideLog($"native {h} to {r} count={__result.Count} gate={lane} ok={ok}");
   if(ok)return;
   var added=new List<Vector3Int>();
   try{
    retrying=true;
    void Fence(int x,int y,int z){
     var p=new Vector3Int(x,y,z);
     if(g.IsCellOutOfBounds(p)||g.GetCellOccupiedCount(p)!=0)return;
     g.AddToCell(p);added.Add(p);
    }
    for(int x=0;x<39;x++)for(int y=58;y<=59;y++)for(int z=8;z<49;z++)Fence(x,y,z);
    for(int y=48;y<=57;y++)for(int z=10;z<=46;z++)if(y!=54||z!=lane)Fence(16,y,z);
    var trial=g.FindPath(__0,__1);
    if(Good(trial,lane)&&trial[0]==__result[0]&&trial[trial.Count-1]==__result[__result.Count-1]){
     __result=trial;GuideLog("native reroute selected "+lane);
    }else{
     var first=__result[0];var last=__result[__result.Count-1];
     Cells alt=null;
     if((first==h&&last==r)||(first==r&&last==h))alt=Search71(g,first,last,lane);
     if(!Good(alt,lane)&&h==new Vector3Int(23,52,lane==19?16:18)&&r==new Vector3Int(6,54,lane==19?35:41)
       &&c.m_computer.motherboardID?.m_partId=="Motherboard_ASUS_E20_X870E"
       &&((first==h&&last==r)||(first==r&&last==h))){
      alt=Search71(g,r,h,lane,true);
      if(alt!=null&&first==h){var back=new Cells();for(int j=alt.Count-1;j>=0;j--)back.Add(alt[j]);alt=back;}
      if(alt!=null){
       int conflicts=0;
       for(int j=1;j<alt.Count-1;j++)if(g.GetCellOccupiedCount(alt[j])>0){if(conflicts++<3)GuideLog("model divergence "+alt[j]);}
       GuideLog($"model {lane} disputed cells={conflicts}");
      }
     }
     if(Good(alt,lane)&&alt.Count<=55){
      __result=alt;GuideLog("grid recovery "+lane+" nodes="+alt.Count);
     }else GuideLog($"blocked lane={lane} occupancy={g.GetCellOccupiedCount(new Vector3Int(16,54,lane))} endpoints={first}/{last} candidate={alt?.Count}");
    }
   }finally{
    try{for(int i=added.Count-1;i>=0;i--)g.RemoveFromCell(added[i]);}
    finally{retrying=false;}
   }
  }catch(Exception e){Warn(e);}
 }
 static void ObservePipe(WaterPipe __instance,Il2CppSystem.Collections.Generic.List<Vector3> __result){
  try{if(__instance.ParentCase?.m_computer?.caseID?.m_partId!="Case_ASUS_E20_GR20"||__result==null)return;
   float high=-10;for(int i=0;i<__result.Count;i++)high=Math.Max(high,__instance.ParentCase.transform.InverseTransformPoint(__result[i]).y);
   GuideLog("GetPath nodes="+__result.Count+" worldToLocal maxY="+high);
  }catch(Exception e){Warn(e);}
 }
 void AddGuards(){
  try{
   var method=AccessTools.Method(typeof(VoxelGrid),"FindPath",new[]{typeof(Vector3Int),typeof(Vector3Int)});
   patch.Patch(method,postfix:new HarmonyMethod(typeof(Crate),nameof(Guard)));
   patch.Patch(AccessTools.Method(typeof(WaterPipe),"GetPath"),postfix:new HarmonyMethod(typeof(Crate),nameof(ObservePipe)));
   self.Log.LogInfo("[GR20] native path guard loaded");
  }catch(Exception e){Warn(e);}
 }
}

