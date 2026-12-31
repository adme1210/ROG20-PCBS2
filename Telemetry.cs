using System;
using System.Globalization;

// One reader per virtual PC. Invoke only from PCBS2's update thread.
internal sealed class Telemetry {
 public OS Desktop {get;set;}
 public static readonly string[] Labels={"CPU 温度","CPU 平均频率","CPU 使用率","GPU 温度","GPU 设定频率","GPU 功耗","物理内存占用","风扇平均转速","整机功耗","本地时间","游戏桌面时间"};
 static readonly string[] Tags={"CPU","CPU","CPU","GPU","GPU","GPU","RAM","FAN","SYS","PC","OS"};
 const string NA="--";
 static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
 static string Number(double v,string unit,double max=99999,double min=0) =>
    double.IsFinite(v)&&v>=min&&v<=max?v.ToString("0",Inv)+unit:NA;
 static string Percent(ComputerSim.Dynamic d) {
    if(d==null)return NA;
    double top=d.m_load,v=d.m_current;
    // The denominator comes from this sensor's scale, never from the current reading.
    if(top>=.995&&top<=1.005)return Number(v*100,"%",100.01);
    if(top>1.005&&top<=100.01)return Number(v,"%",100.01);
    return NA;
 }
 static string Processor(ComputerSim s) {
    var cores=s.m_coreFreq;
    if(cores==null||cores.Length==0)return NA;
    int n=Math.Min(s.GetCPUCoreCount(),cores.Length);
    int count=0;double sum=0;
    for(int i=0;i<n;i++){
       if(cores[i]==null)continue;
       float f=s.GetCpuFreq(i);
       if(!float.IsFinite(f)||f<=0)continue;
       sum+=f;count++;
    }
    if(count==0)return NA;
    var average=sum/count;
    if(average<20)return average.ToString("0.00",Inv)+" GHz";
    return Number(average," MHz",20000,20);
 }
 static string Fans(ComputerSim sim) {
    var fans=sim.FansInSim;
    if(fans==null)return NA;
    int n=0;double sum=0;
    for(int i=0;i<fans.Count;i++){
       var f=fans[i];if(!f||!f.IsPowered())continue;
       var speed=f.GetSpeed();
       // Reject normalized or otherwise unscaled channels.
       if(!float.IsFinite(speed)||speed<0||f.GetMaxSpeed()<=1||speed>50000)continue;
       sum+=speed;n++;
    }
    return n==0?NA:Number(sum/n," RPM");
 }
 static PartInstance Match(ComputerSave saved,int pci){
    if(pci < -1||saved==null)return null;
    var slots=saved.pciSlots;if(slots==null)return null;
    if(pci>=0)return pci<slots.Length?slots[pci]:null;
    for(int i=0;i<slots.Length;i++){
       var p=slots[i];if(p!=null&&p.TryCast<GpuPartInstance>()!=null)return p;
    }
    return saved.GetGPU(true);
 }
 static string Graphics(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<ComputerSim.Dynamic> list,PartInstance card,bool temperature){
    if(card==null||list==null)return NA;
    for(int i=0;i<list.Length;i++){
       var d=list[i];
       if(d?.m_instance?.Pointer==card.Pointer)
           return temperature?Number(d.m_current," °C",200,-99):Number(d.m_current," W",20000);
    }
    return NA;
 }
 static string GameTime(OS os, Case c) {
    if(!os||os.GetCase()?.Pointer!=c.Pointer||!os.m_timeDisplay)return NA;
    var t=os.m_timeDisplay.text?.Trim().ToUpperInvariant();
    if(string.IsNullOrEmpty(t)||t.Length>16)return NA;
    var start=t.IndexOf(':');if(start<=0||start+2>=t.Length)return NA;
    string v="";
    foreach(char ch in t)if((ch>='0'&&ch<='9')||ch==':'||ch=='A'||ch=='P'||ch=='M'||ch==' ')v+=ch;
    return v.Trim();
 }
 public string[] Read(Case cas,ComputerSim sim,int pci){
    string[] v=new string[Labels.Length];Array.Fill(v,NA);
    v[9]=DateTime.Now.ToString("HH:mm:ss",Inv);
    if(!cas||!sim||!sim.m_isRunning||sim.m_case?.Pointer!=cas.Pointer)return v;
    // A missing optional sensor must not disable the remaining channels.
    try{v[0]=Number(sim.GetCpuTemp()," °C",200,-99);}catch(Exception){}
    try{v[1]=Processor(sim);}catch(Exception){}
    try{v[2]=Percent(sim.m_cpuUsage);}catch(Exception){}
    PartInstance card=null;
    try{card=Match(cas.m_computer,pci);}catch(Exception){}
    if(card!=null){
       try{v[3]=Graphics(sim.m_gpuTemp,card,true);}catch(Exception){}
       try{var active=card.TryCast<GpuPartInstance>();if(active!=null)v[4]=Number(active.m_GpuClock," MHz",20000,1);}catch(Exception){}
       try{v[5]=Graphics(sim.m_gpuWattage,card,false);}catch(Exception){}
    }
    try{v[6]=Percent(sim.m_memoryUsage);}catch(Exception){}
    try{v[7]=Fans(sim);}catch(Exception){}
    try{v[8]=Number(sim.GetWattage()," W");}catch(Exception){}
    try{v[10]=GameTime(Desktop,cas);}catch(Exception){}
    return v;
 }
 // Bitmap font and stroke compositing. Surfaces are RGBA, little-endian, top-first.
 const string Alphabet="0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-:.%°";
 static readonly byte[][] Glyphs={
    new byte[]{14,17,19,21,25,17,14},new byte[]{4,12,4,4,4,4,14},new byte[]{14,17,1,2,4,8,31},
    new byte[]{30,1,1,14,1,1,30},new byte[]{2,6,10,18,31,2,2},new byte[]{31,16,16,30,1,1,30},
    new byte[]{14,16,16,30,17,17,14},new byte[]{31,1,2,4,8,8,8},new byte[]{14,17,17,14,17,17,14},new byte[]{14,17,17,15,1,1,14},
    new byte[]{14,17,17,31,17,17,17},new byte[]{30,17,17,30,17,17,30},new byte[]{14,17,16,16,16,17,14},
    new byte[]{30,17,17,17,17,17,30},new byte[]{31,16,16,30,16,16,31},new byte[]{31,16,16,30,16,16,16},
    new byte[]{14,17,16,23,17,17,14},new byte[]{17,17,17,31,17,17,17},new byte[]{14,4,4,4,4,4,14},
    new byte[]{7,2,2,2,2,18,12},new byte[]{17,18,20,24,20,18,17},new byte[]{16,16,16,16,16,16,31},
    new byte[]{17,27,21,21,17,17,17},new byte[]{17,25,25,21,19,19,17},new byte[]{14,17,17,17,17,17,14},
    new byte[]{30,17,17,30,16,16,16},new byte[]{14,17,17,17,21,18,13},new byte[]{30,17,17,30,20,18,17},
    new byte[]{15,16,16,14,1,1,30},new byte[]{31,4,4,4,4,4,4},new byte[]{17,17,17,17,17,17,14},
    new byte[]{17,17,17,17,17,10,4},new byte[]{17,17,17,17,21,21,10},new byte[]{17,17,10,4,10,17,17},
    new byte[]{17,17,10,4,4,4,4},new byte[]{31,1,2,4,8,16,31},
    new byte[]{0,0,0,31,0,0,0},new byte[]{0,4,4,0,4,4,0},new byte[]{0,0,0,0,0,0,4},new byte[]{25,26,2,4,8,11,19},new byte[]{6,9,9,6,0,0,0}
 };
 static readonly uint[] Palette={0xfff7f7f7u,0xff72bde5u,0xff4948ffu,0xfff8e254u};
 static void Text(uint[] p,int w,int x,int y,int size,string text,uint ink){
    for(int i=0;i<text.Length;i++){
       int c=Alphabet.IndexOf(char.ToUpperInvariant(text[i]));if(c<0)continue;
       var glyph=Glyphs[c];
       for(int j=0;j<7*size;j++){
          int row=(y+j)*w+x+i*6*size;
          var bits=glyph[j/size];
          for(int k=0;k<5*size;k++)if((bits&(16>>(k/size)))!=0)p[row+k]=ink;
       }
    }
 }
 public static void Draw(uint[] data,int width,int height,string[] values,int mask,float x,float y,int size,int color,bool dials=false){
    if(data==null||values==null||mask==0||width<=0||height<=0||(long)width*height>data.Length)return;
    Span<int> indices=stackalloc int[11];
    int n=0,maxChars=0;
    for(int i=0;i<Math.Min(Tags.Length,values.Length);i++){
       if((mask&(1<<i))==0)continue;
       indices[n++]=i;
       maxChars=Math.Max(maxChars,4+(values[i]?.Length??2));
    }
    if(n==0||maxChars>64)return;
    int scale=0,cols=1,rows=1;
    // Widescreen panels can use two columns when a single column would shrink text.
    for(int c=1;c<=Math.Min(2,n);c++){
       int r=(n+c-1)/c;
       int test=Math.Min(Math.Clamp(size,1,3),Math.Min((width-10)/(c*(maxChars*6+4)),(height-10)/(r*10)));
       if(test>scale){scale=test;cols=c;rows=r;}
    }
    if(scale<=0)return;
    if(width>=500)scale=Math.Min(scale*2,Math.Min((width-10)/(cols*(maxChars*6+4)),(height-10)/(rows*10)));
    int stride=(maxChars*6+4)*scale;
    int boxW=cols*stride+4,boxH=rows*10*scale+4;
    int X=3+(int)Math.Round((width-boxW-6)*Math.Clamp(float.IsFinite(x)?x:0,0,1));
    int Y=3+(int)Math.Round((height-boxH-6)*Math.Clamp(float.IsFinite(y)?y:0,0,1));
    uint ink=Palette[Math.Clamp(color,0,3)];
    for(int r=0;r<boxH;r++){
       int off=(Y+r)*width+X;
       for(int k=0;k<boxW;k++){
          uint c=data[off+k];
          data[off+k]=k<2?ink:0xff000000u|((c&0xfcfcfcu)>>2);
       }
    }
    for(int j=0;j<n;j++){
       int i=indices[j],px=X+3+scale+j/rows*stride,py=Y+2+scale+j%rows*10*scale;
       if(dials&&i<9){
         var token=values[i]??"";
         if(double.TryParse(new string(Array.FindAll(token.ToCharArray(),c=>char.IsDigit(c)||c=='.')),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var v)){
          double max=i switch{1=>token.Contains("GHz")?7:7000,4=>4000,5=>800,7=>4000,8=>1600,_=>100};
          for(int z=0;z<stride-4*scale;z++)data[(py+7*scale)*width+px+z]=z% (3*scale)==0?0xff171719u:z<Math.Min(1,v/max)*(stride-4*scale)?ink:0xff373839u;
         }
       }
       Text(data,width,px,py,scale,Tags[i],0xffc9c6c5u);
       Text(data,width,px+24*scale,py,scale,values[i]??NA,ink);
    }
 }
}
