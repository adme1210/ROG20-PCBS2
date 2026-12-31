using System;
using System.Collections.Generic;
using static System.Math;
internal static class Artwork {
 // White masks are tinted in the Unity UI. All generated artwork is local.
 static uint RGB(int r,int g,int b)=>(uint)(Clamp(r,0,255)|(Clamp(g,0,255)<<8)|(Clamp(b,0,255)<<16))|0xff000000;
 public static uint[] Icon(string key,int w=64){
  uint[] data=new uint[w*w];
  void Line(double x,double y,double x2,double y2,double width=1.6){
   double dx=x2-x,dy=y2-y;
   for(int j=0;j<w;j++)for(int i=0;i<w;i++){
    double vx=24.0*(i+.5)/w-x,vy=24.0*(j+.5)/w-y;
    double t=Clamp((vx*dx+vy*dy)/Max(.00001,dx*dx+dy*dy),0,1);
    double dist=Sqrt(Pow(vx-t*dx,2)+Pow(vy-t*dy,2));
    uint a=(uint)(255*Clamp(.5+(width*.5-dist)*w/24,0,1));
    int p=j*w+i;data[p]=Max(data[p],0xffffffu|(a<<24));
   }
  }
  void P(params int[] p){for(int i=2;i<p.Length;i+=2)Line(p[i-2],p[i-1],p[i],p[i+1]);}
  void Rec(int x,int y,int xx,int yy)=>P(x,y,xx,y,xx,yy,x,yy,x,y);
  void Ring(double x,double y,double r,double start=0,double end=2*PI){
   for(int i=0;i<24;i++){
    double a=start+(end-start)*i/24,b=a+(end-start)/24;
    Line(x+r*Cos(a),y+r*Sin(a),x+r*Cos(b),y+r*Sin(b));
   }
  }
  if(key=="shortcut"){
   var logo=Icon("crate",w);
   for(int j=0;j<w;j++)for(int i=0;i<w;i++){
    int p=j*w+i;
    double x=(i+.5)/w,y=(j+.5)/w;
    double u=Max(0,Abs(x-.5)-.34),v=Max(0,Abs(y-.5)-.34);
    if(u*u+v*v>.024)continue;
    int lit=(int)(25*(1-y)+13*x);
    data[p]=RGB(12+lit,14+lit,22+lit);
    if(x>.13&&x<.87&&y>.13&&y<.87){
     int q=(int)((y-.13)*w/.74)*w+(int)((x-.13)*w/.74);
     int a=(int)(logo[q]>>24);
     int Mix(int b,int f)=>(b*(255-a)+f*a)/255;
     data[p]=RGB(Mix(12+lit,254),Mix(14+lit,(int)(242-185*y)),Mix(22+lit,(int)(245-158*y)));
    }
   }return data;
  }
  if(key=="plus"||key=="minus"){
   Ring(12,12,10);Line(8,12,16,12);if(key=="plus")Line(12,8,12,16);
   for(int i=0;i<data.Length;i++)data[i]=(data[i]&0xff000000u)|0x00c53e12u;
   return data;
  }
  switch(key){
   case "crate": P(12,1,22,7,22,17,12,23,2,17,2,7,12,1);P(6,16,6,9,12,5,18,9,18,12,12,9,9,11,9,14,12,16,18,13,18,16,12,19,9,17); break;
   case "check":Line(4,12,10,18,3);Line(10,18,20,6,3);break;
   case "library":Rec(2,4,22,20);P(2,17,8,11,12,15,16,11,22,17);Ring(15,8,1.2);break;
   case "playlist":P(2,5,18,5);P(2,11,11,11);P(2,17,9,17);P(15,10,22,15,15,20,15,10);break;
   case "display":Rec(2,4,22,17); P(12,17,12,21);P(8,21,16,21);break;
   case "device":Rec(2,3,16,16);P(9,16,9,20);P(5,20,13,20);Rec(18,3,22,20);P(7,7,12,7);break;
   case "pump":Rec(3,3,21,21);Ring(12,12,6);break;
   case "gpu":Rec(2,5,22,17);Ring(8,11,3);Ring(16,11,3);P(6,20,14,20);break;
   case "pulse":P(1,13,6,13,9,4,13,20,17,10,19,13,23,13);break;
   case "settings":Ring(12,12,3);Ring(12,12,8);for(int i=0;i<8;i++){double a=PI*i/4;Line(12+8*Cos(a),12+8*Sin(a),12+10*Cos(a),12+10*Sin(a),2.8);}break;
   case "theme":Ring(12,12,9);P(5,18,18,5);P(12,19,19,12);break;
  }return data;
 }
 public static uint[] Back(int w=422,int h=320){
  var data=new uint[w*h];
  for(int j=0;j<h;j++)for(int i=0;i<w;i++){
   double x=1.0*i/w,y=1.0*j/h;
   double strength=Pow(Abs(x-.5)*2,1.4);
   int n=(int)(10+9*(1-y)+strength*(7*(Sin((x+.57*y)*21)+1)+(i%14==0&&j%14==0?38:0)+((i+j*3/4)%51==0?15:0)));
   data[j*w+i]=RGB(n,n+1,n+5);
  }return data;
 }
 // One moving light front spans the two native screen regions.
 public static uint[] Ribbon(int index,int count,int w,int h){
  var a=new uint[w*h];
  for(int j=0;j<h;j++)for(int i=0;i<w;i++){
   double t=(double)index/count,x=(i+.5)/w,y=(j+.5)/h;
   double peak=0,fog=0,shine=0;
   for(int k=0;k<6;k++){
    double z=y-.5-.17*Sin(6*x-6.283185*t+.23*k)-.04*Sin(16*x+3*k+6.283185*t)-.018*(k-3);
    peak+=Exp(-z*z*11000);fog+=Exp(-z*z*140);
    double d=x-(t*1.45-.22)+k*.008;
    shine+=Exp(-d*d*550-z*z*500);
   }
   double spark=((i*31+j*223+i*j*73)%401==0)?(.5+.45*Sin(t*PI*2+i)):0;
   double e=peak*.86+fog*.093+spark;
   a[(h-1-j)*w+i]=RGB((int)(8+212*e+185*shine),(int)(6+136*e+198*shine),(int)(12+62*e+225*shine));
  }
  return a;
 }
}
