using System.Collections.Generic;
using V=System.Numerics.Vector3;
static class Loom {
 internal static bool Anniversary(string id)=>id=="GPU_ASUS_E20_5090"||id=="GPU_ASUS_E20_5090_32G";
 internal static bool Match(string owner,IEnumerable<string> installed){
  if(owner!=null&&owner.StartsWith("GPU_",System.StringComparison.Ordinal))return Anniversary(owner);
  bool found=false;
  foreach(string id in installed){
   if(id==null||!id.StartsWith("GPU_",System.StringComparison.Ordinal))continue;
   if(!Anniversary(id))return false;
   found=true;
  }
  return found;
 }
 internal static readonly float[] stops={.047f,.080f,.105f};
 internal static Dictionary<string,V[]> map=new(){
{"gpu",new V[]{new V(-0.112728894f,0.2914342f,-0.026690342f),new V(-0.10532816f,0.29340327f,-0.017857267f),new V(-0.10185806f,0.29890213f,-0.008980647f),new V(-0.09837349f,0.2965684f,0.013749494f),new V(-0.09713816f,0.29758137f,0.037354384f),new V(-0.09643984f,0.2997947f,0.06092786f),new V(-.103f,.291f,.031f),new V(-.103f,.19f,.031f),new V(-.103f,.163f,.031f),new V(-.065f,.163f,.031f),new V(.02f,.163f,.03f),new V(0.075f,0.172f,0.025f),new V(0.101f,0.181f,0.025f),new V(0.117f,0.202f,0.028f),new V(0.12f,0.238f,0.028f),new V(0.115f,0.256f,0.028f),new V(0.102f,0.266f,0.028f),new V(0.093f,0.267f,0.028f),new V(0.08287394f,0.26667896f,0.028272057f)}},
{"24",new V[]{new V(-0.15446581f,0.29367003f,-0.11948057f),new V(-0.153f,0.3f,-0.099f),new V(-0.14661914f,0.2989629f,-0.079417974f),new V(-0.14077075f,0.2979719f,-0.05925733f),new V(-0.13433698f,0.29740778f,-0.03925525f),new V(-0.12628977f,0.2971074f,-0.020743469f),new V(-0.118884936f,0.29669112f,-0.0025137635f),new V(-0.11408338f,0.29586396f,0.016484465f),new V(-0.11118239f,0.29536384f,0.03651056f),new V(-0.10941624f,0.29809043f,0.056315303f),new V(-0.10856053f,0.30823186f,0.07108581f),new V(-0.107876465f,0.3263814f,0.07876322f),new V(-0.10513375f,0.34713975f,0.08205906f),new V(-0.09653477f,0.3640423f,0.08330785f),new V(-0.08087027f,0.37439173f,0.083717056f),new V(-0.061800066f,0.38132998f,0.08386001f)}},
{"8",new V[]{new V(-0.15469065f,0.29137635f,-0.06955065f),new V(-0.159f,0.297f,-0.069f),new V(-0.15745312f,0.30839062f,-0.08123437f),new V(-0.15532617f,0.31899023f,-0.09473437f),new V(-0.15400341f,0.33413815f,-0.10499121f),new V(-0.15338598f,0.3550803f,-0.110343754f),new V(-0.15313768f,0.37950292f,-0.11264594f),new V(-0.15304658f,0.40552056f,-0.113529235f),new V(-0.15264015f,0.4317974f,-0.11384368f),new V(-0.1497704f,0.45572704f,-0.11404362f),new V(-0.14103661f,0.47309136f,-0.11494529f),new V(-0.12652484f,0.48263302f,-0.117891796f),new V(-0.11006251f,0.48843756f,-0.12262493f),new V(-0.090339854f,0.4887539f,-0.1295859f),new V(-0.069f,0.489f,-0.135f),new V(-0.061374977f,0.48117107f,-0.13528174f),new V(-0.05499994f,0.47539103f,-0.13564397f)}},
{"switch",new V[]{new V(-0.04251823f,0.27885666f,0.20029165f),new V(-0.0422011f,0.28073025f,0.17550676f),new V(-0.04150419f,0.28319865f,0.15187275f),new V(-0.039020408f,0.28763482f,0.1330641f),new V(-0.03373323f,0.29304725f,0.119965166f),new V(-0.027168144f,0.2979968f,0.10844447f),new V(-0.021f,0.303f,0.096f),new V(-0.024f,0.315f,0.087f),new V(-0.04106253f,0.32069272f,0.08607249f),new V(-0.057000075f,0.328012f,0.08488001f)}},
{"fan",new V[]{new V(0.010607414f,0.412270040f,-0.044644570f),new V(0.006000000f,0.412000000f,-0.031000000f),new V(-0.004000000f,0.414000000f,-0.018000000f),new V(-0.008000000f,0.420000000f,-0.009000000f),new V(-0.008000000f,0.444000000f,-0.007000000f),new V(-0.010000000f,0.467000000f,-0.006000000f),new V(-0.018000000f,0.480000000f,-0.005000000f),new V(-0.032000000f,0.485000000f,0.000000000f),new V(-0.053000000f,0.486000000f,0.010000000f),new V(-0.057000000f,0.487000000f,0.063000000f),new V(-0.057000000f,0.487000000f,0.086000000f),new V(-0.057000000f,0.479000000f,0.089000000f),new V(-0.057000000f,0.457000000f,0.089000000f),new V(-0.062960066f,0.447509970f,0.093240060f)}},
};
 internal static float Units95(V hole,V reference)=>V.Distance(hole,reference)/.040f; // 0.2 Helios mesh units span 40 mm
 internal static V[] Helios94(V psu,V gpu,V hole,float glass,V[] fallback){
  float x=System.MathF.Min(glass-.009f,gpu.X+.037f);
  float y=System.MathF.Max(hole.Y+.014f,gpu.Y-.091f);
  if(x-gpu.X<.012f||gpu.Y-y<.065f||psu.Y>hole.Y-.004f||x-hole.X<.035f)return fallback;
  float z=System.Math.Clamp(gpu.Z,hole.Z-.021f,hole.Z+.021f);
  var r=new List<V>{psu};
  void Add(V q){if(V.DistanceSquared(q,r[^1])>1e-6f)r.Add(q);}
  Add(new V(psu.X,psu.Y,z));
  Add(new V(hole.X,hole.Y-.023f,z));
  Add(new V(hole.X,hole.Y+.007f,z));
  Add(new V(hole.X,y,z));
  Add(new V(hole.X+.018f,y,z));
  Add(new V(x-.025f,y,gpu.Z));
  Add(new V(x-.006f,y+.006f,gpu.Z));
  Add(new V(x,y+.022f,gpu.Z));
  Add(new V(x,gpu.Y-.021f,gpu.Z));
  Add(new V(x-.003f,gpu.Y-.006f,gpu.Z));
  Add(new V(gpu.X+(x-gpu.X)*.55f,gpu.Y,gpu.Z));
  Add(gpu);
  for(int pass=0;pass<3;pass++){
   var smooth=new List<V>{psu};
   for(int j=1;j<r.Count;j++){
    smooth.Add(V.Lerp(r[j-1],r[j],.25f));smooth.Add(V.Lerp(r[j-1],r[j],.75f));
   }
   smooth.Add(gpu);r=smooth;
  }
  return r.ToArray();
 }
 internal static V[] Animated76(string key,V a,V b,V[] fallback){
  if(!map.TryGetValue(key,out var p))return fallback;
  V Limit(V start,V delta){
   float d=delta.Length();
   return start+delta*(d<.018f?1f:.018f/d);
  }
  return Fit(key,Limit(p[0],a-p[0]),Limit(p[^1],b-p[^1]),fallback);
 }
 internal static V[] Fit(string key,V a,V b,V[] original){
 if(!map.TryGetValue(key,out var p))return original;
 var da=a-p[0];var db=b-p[^1];
 if(da.Length()>.06f||db.Length()>.06f)return original;
 var r=new List<V>{a};
 for(int i=1;i<p.Length-1;i++){
 float u=i/(float)(p.Length-1);
 var q=p[i]+da*System.MathF.Pow(1-u,4)+db*System.MathF.Pow(u,4);
 if(V.DistanceSquared(q,r[^1])>1e-6f)r.Add(q);
 }
 r.Add(b);
 for(int n=0;n<2;n++){
 var l=new List<V>{a};
 for(int i=1;i<r.Count;i++){l.Add(V.Lerp(r[i-1],r[i],.25f));l.Add(V.Lerp(r[i-1],r[i],.75f));}
 l.Add(b);r=l;}
 return r.ToArray();
 }
}


