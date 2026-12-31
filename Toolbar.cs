using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Il2CppInterop.Runtime;
using V=System.Numerics.Vector3;
using J=System.Text.Json.JsonSerializer;
public partial class Crate{
 partial class PC{
  void Paint(Cord a){
   if(!a.r.sharedMaterial||a.route.Length<2)return;
   var path=a.route;
   var verts=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
   var indices=new List<int[]>();var mats=new List<Material>();
   Vector3[] ps=Array.ConvertAll(path,U);
   var tr=a.f.transform;var m=tr.worldToLocalMatrix*cas.transform.localToWorldMatrix;
   if(a.helios94){for(int i=0;i<ps.Length;i++)ps[i]/=a.units95;m=m*Matrix4x4.Scale(Vector3.one*a.units95);}
   var tang=new Vector3[ps.Length];var side=new Vector3[ps.Length];float length=0;
   for(int i=0;i<ps.Length;i++){
    var t=tang[i]=(ps[Math.Min(ps.Length-1,i+1)]-ps[Math.Max(0,i-1)]).normalized;
    if(t.sqrMagnitude<.1f)return;
    var b=i==0?(a.gpu?Vector3.forward:Vector3.up):side[i-1];
    if(a.helios94&&ps[i].x>ps[^1].x-.018f||!a.helios94&&a.gpu&&ps[i].y<.2f)b=Vector3.forward;var ax=Vector3.Cross(t,b);
    if(ax.sqrMagnitude<.01f)ax=Vector3.Cross(t,Math.Abs(t.x)<.8f?Vector3.right:Vector3.forward);
    side[i]=Vector3.Cross(ax,t).normalized;
    if(i>0)length+=Vector3.Distance(ps[i-1],ps[i]);
   }
   Texture2D weave=null;
   if(a.kit){
    weave=a.weave=new Texture2D(32,32,TextureFormat.RGBA32,true);
    for(int i=0;i<32;i++)for(int j=0;j<32;j++){
     float q=(((i+j)/8+(i-j+32)/8)&1)==0?i+j:i-j;
     float v=.85f+.14f*Mathf.Cos(q*.78539816f);
     weave.SetPixel(i,j,new Color(v,v,v,1));
    }
    weave.Apply();
   }
   Material Mat(string hex){
    var mat=new Material(a.r.sharedMaterial);a.tint.Add(mat);
    mat.SetColor("_BaseColor",Tint(hex));mat.SetColor("_Color",Tint(hex));
    mat.SetTexture("_BaseColorMap",weave??Texture2D.whiteTexture);mat.SetTexture("_MainTex",weave??Texture2D.whiteTexture);
    mat.SetFloat("_Metallic",.14f);mat.SetFloat("_Smoothness",.31f);return mat;
   }
   void Ring(Vector3 center,Vector3 t,Vector3 x,float radius,float distance,bool link){
    var y=Vector3.Cross(t,x).normalized;int first=verts.Count;
    for(int j=0;j<10;j++){
     var n=Mathf.Cos(j*.62831853f)*x+Mathf.Sin(j*.62831853f)*y;
     verts.Add(m.MultiplyPoint3x4(center+n*radius));normals.Add(m.MultiplyVector(n).normalized);uv.Add(new Vector2(j*.1f,distance*85));
     if(link){int q=first+j,r=first+(j+1)%10;tri.AddRange(new[]{q-10,r-10,q,r-10,r,q});}
    }
   }
   int count=a.power?(a.gpu?6:a.atx?12:4):1;
   float Spread(Vector3 q)=>a.stockPath||!a.power?1:Mathf.Clamp01((q.x+.07f)/.02f);
   if(!a.stockPath&&a.power){
    float d=0;
    for(int i=0;i<ps.Length;i++){
     if(i>0)d+=Vector3.Distance(ps[i],ps[i-1]);
     Ring(ps[i],tang[i],side[i],.00335f*(1-Spread(ps[i])),d,i>0);
    }
    indices.Add(tri.ToArray());tri.Clear();mats.Add(a.kit?Mat("19191c"):a.r.sharedMaterial);
   }
   for(int row=0;row<(a.comb?2:1);row++)for(int strand=0;strand<count;strand++){
    float d=0;
    for(int j=0;j<ps.Length;j++){
     if(j>0)d+=Vector3.Distance(ps[j-1],ps[j]);
     float off=count==1?0:(strand-(count-1)*.5f)*.00318f;
     float spread=Spread(ps[j]);
     var rowOffset=a.comb?Vector3.Cross(tang[j],side[j])*(row==0?-.00155f:.00155f):Vector3.zero;
     Ring(ps[j]+(side[j]*off+rowOffset)*spread,tang[j],side[j],count==1?.0017f:.00146f*spread,d,j>0);
    }
    indices.Add(tri.ToArray());tri.Clear();
    var stock=a.r.sharedMaterials;
    mats.Add(a.kit?Mat(strand==1||strand==count-2?"e0b265":"19191c"):stock[strand%stock.Length]);
   }
   if(a.comb){
    // Traverse from GPU plug. Local X is right on the face, Y follows the cable up.
    float d=0;int n=0;float factor=Mathf.Min(1f,length/.126f);
    for(int j=ps.Length-1;j>0&&n<3;j--){
     float step=Vector3.Distance(ps[j],ps[j-1]);
     while(n<3&&d+step>=factor*Loom.stops[n]&&step>1e-7f){
      float u=(factor*Loom.stops[n]-d)/step;
      var c=Vector3.Lerp(ps[j],ps[j-1],u);
      var up=Vector3.Lerp(tang[j],tang[j-1],u).normalized;
      var right=Vector3.Lerp(side[j],side[j-1],u).normalized;
      var front=Vector3.Cross(up,right).normalized;
      if(!a.stockPath&&front.x<0){right=-right;front=-front;}
      right=Vector3.Cross(front,up).normalized;
      void Block(float xx,float yy,float zz,float w,float h,float depth){
       var mid=c+(right*xx+up*yy+front*zz)*.001f;
       var X=right*w*.0005f;var Y=up*h*.0005f;var Z=front*depth*.0005f;
       void Face(Vector3 normal,Vector3 b,Vector3 e){
        int start=verts.Count;
        var center=mid+normal;
        var norm=m.MultiplyVector(normal).normalized;
        if(Vector3.Dot(Vector3.Cross(b,e),normal)<0)b=-b;
        foreach(var q in new[]{center-b-e,center+b-e,center+b+e,center-b+e}){
         verts.Add(m.MultiplyPoint3x4(q));normals.Add(norm);uv.Add(Vector2.zero);
        }
        tri.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
       }
       Face(X,Y,Z);Face(-X,Y,Z);Face(Y,Z,X);Face(-Y,Z,X);Face(Z,X,Y);Face(-Z,X,Y);
      }
      foreach(int sign in new[]{-1,1}){
       Block(0,0,sign*3.85f,21,5,1.3f);
       Block(sign*10,0,0,1,5,6.5f);
      }
      indices.Add(tri.ToArray());tri.Clear();mats.Add(Mat("222226"));
      foreach(int sign in new[]{-1,1})Block(sign*8.3f,0,4.56f,.6f,4,.16f);
      // Continuous strokes for the lettering, raised above the face.
      void Stroke(float x,float y,float w,float h)=>Block(x,y,4.59f,w,h,.14f);
      Stroke(-3.53f,0,.29f,2.25f);Stroke(-2.77f,1,1.65f,.27f);
      Stroke(-2.77f,0,1.65f,.27f);Stroke(-1.94f,.5f,.28f,.92f);
      for(int k=0;k<5;k++)Stroke(-2.59f+.16f*k,-.21f-.18f*k,.36f,.3f);
      foreach(int sign in new[]{-1,1}){
       Stroke(sign*.9f,0,.29f,1.85f);Stroke(0,sign,1.75f,.27f);
       Stroke(2.73f,sign,1.72f,.27f);
      }
      Stroke(1.84f,0,.28f,1.9f);Stroke(3.54f,-.45f,.29f,1.1f);Stroke(3.14f,0,1,.28f);
      indices.Add(tri.ToArray());tri.Clear();mats.Add(Mat("f3cd83"));
      n++;
     }
     d+=step;
    }
    self.Log.LogInfo("[Loom] GPU rows=2 combs="+n);
   }

   else if(a.kit){
    int n=0;float d=0;
    for(int j=ps.Length-1;j>0;j--){
     float step=Vector3.Distance(ps[j],ps[j-1]);
     float target=a.gpu?(n==0?.046f:n==1?.079f:.105f):.055f+n*.115f;
     if(n<(a.gpu?3:2)&&d<=target&&target<d+step&&target<length-.019f){
      var t=(ps[j-1]-ps[j]).normalized;var x=side[j];var c=Vector3.Lerp(ps[j],ps[j-1],(target-d)/step);
      for(int k=-1;k<=1;k++){
       float w=k==0?.0023f:.00036f;
       var h=c+t*(k*.00265f);
       int start=verts.Count;
       Ring(h-t*w,t,x,.0038f,0,false);Ring(h+t*w,t,x,.0038f,.005f,true);
       var axis=m.MultiplyVector(x).normalized;
       for(int z=start;z<verts.Count;z++)verts[z]+=axis*Vector3.Dot(verts[z]-m.MultiplyPoint3x4(h),axis)*(Mathf.Lerp(1,count*.46f,Spread(c))-1);
       indices.Add(tri.ToArray());tri.Clear();mats.Add(Mat(k==0?"17181b":"d8b061"));
      }
      n++;
     }
     d+=step;
    }
   }
   if(verts.Count>=65000){a.Reset();return;}
   a.src=a.f.sharedMesh;a.old=a.r.sharedMaterials;
   var mesh=a.mesh=new Mesh();mesh.name="Wire17 "+a.id;
   mesh.vertices=verts.ToArray();mesh.normals=normals.ToArray();mesh.uv=uv.ToArray();mesh.subMeshCount=indices.Count;
   for(int i=0;i<indices.Count;i++)mesh.SetTriangles(indices[i],i);
   mesh.RecalculateBounds();a.points=ps;a.edges=new Vector3[ps.Length];
   for(int i=0;i<ps.Length;i++)a.edges[i]=side[i]*((count-1)*.00159f*Spread(ps[i]));
   if(a.helios94)for(int i=0;i<ps.Length;i++){a.points[i]*=a.units95;a.edges[i]*=a.units95;}
   a.applied=mats.ToArray();
  }
 }
}
