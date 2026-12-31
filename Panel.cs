using System;
using System.Linq;
using System.Collections.Generic;

// Unity and the offline layout tests consume exactly the same panel descriptions.
internal sealed class Panel {
 public const int W=1040,H=660;
 public class Node {
  public string k,txt,c,act,bind; public int x,y,w,h,size,align; public bool bold;
 }
 public readonly List<Node> nodes=new();
 public int quality=1;public bool fanRGB,dials,anniversary,shortGold;
 public int page,mode,filter,slot=19,tier=1,turn,light=100,mask,sz=2,tone,idx,offset,qpage,qactive,seconds=10;
 public bool gold,playList,fill,mirror,flip,random,once,favorite,local,confirm,hasPower;
 public string[] media=Array.Empty<string>(),devices=Array.Empty<string>(),items=Array.Empty<string>(),sensors=Array.Empty<string>(),values=Array.Empty<string>();
 public string hint="",machine="",filename="",gpu="",status="",speed="1",zoom="1",clock="",value="--",queueItem="";
 public bool[] links=Array.Empty<bool>();
 public int selected,devicePage;public int[] picks=Array.Empty<int>();
 const string bg="16171a",rail="111215",bar="0b0c0f",surface="212227",hot="303238",line="393a41",white="f5f5f7",gray="b1b3bd",muted="8d909c";
 string accent=>gold?"e5bd72":"ff354d";
 string active=>gold?"423728":"482329";
 string solid=>gold?"dcb568":"d80f30";
 string ink=>gold?"14110e":white;
 void N(string k,int x,int y,int w,int h,string color,string txt="",string id="",int size=15,int align=0,bool b=false,string bind=""){
  nodes.Add(new Node{k=k,x=x,y=y,w=w,h=h,c=color,txt=txt,act=id,align=align,size=size,bold=b,bind=bind});
 }
 void R(int x,int y,int w,int h,string c,string id="")=>N("box",x,y,w,h,c,"",id);
 void L(int x,int y,int w,string t,int s=15,string c=white,bool bold=false,int align=0,string bind="")=>N("text",x,y,w,26,c,t,"",s,align,bold,bind);
 void I(int x,int y,int size,string icon,string c=white)=>N("icon",x,y,size,size,c,icon);
 void B(int x,int y,int w,string t,string id,bool chosen=false,int h=34,bool primary=false){
  R(x,y,w,h,primary?solid:chosen?active:hot,id);
  if(chosen&&!primary)R(x,y+h-2,w,2,accent);
  N("text",x+3,y,w-6,h,primary?ink:chosen?accent:white,t,"",15,1,primary);
 }
 void Pager(int x,int y,string a,string b){B(x,y,31,"‹",a);B(x+37,y,31,"›",b);}
 void SwitchRow(int y,string text,string value,string id){
  L(558,y+3,110,text,15,gray);B(699,y,34,"−",id+"-");L(742,y+4,96,value,16,white,true,1);B(847,y,34,"+",id+"+");
 }
 void Card(int x,int y,int w,int h,int i,bool library=false){
  bool sel=i==idx;
  R(x,y,w,h,sel?accent:line,"file"+i);
  R(x+2,y+2,w-4,h-4,"111216");
  N("thumb",x+3,y+3,w-6,h-35,white,i.ToString());
  R(x+2,y+h-32,w-4,30,sel?active:hot);
  L(x+6,y+h-30,w-12,media[i],14,sel?accent:white,sel,1);
  if(sel){R(x+w-23,y,23,21,solid);I(x+w-20,y+2,16,"check",ink);}
 }
 public List<Node> Build(){
  nodes.Clear();
  R(0,0,W,H,bg);R(0,0,W,48,bar);I(20,8,33,"crate");
  L(68,10,205,"ARMOURY CRATE",18,white,true);
  R(258,16,1,16,line);L(276,11,182,"ROG  /  EDITION 20",13,accent,true);
  L(659,11,180,clock,14,gray,false,2,"clock");
  R(864,8,82,32,bar,"theme");I(870,14,20,"theme",accent);L(898,11,45,gold?"黑金":"黑红",14);
  R(960,5,36,38,bar,"min");L(960,10,36,"−",20,gray,false,1);
  R(998,5,38,38,bar,"close");L(998,10,38,"×",24,white,false,1);
  R(0,48,84,H-48,rail);R(83,48,1,H-48,"292a2f");
  string[] nav={"设备","媒体库","播放列表","监控","设置"};
  string[] icons={"device","library","playlist","pulse","settings"};
  for(int i=0;i<5;i++){
   int y=i==4?566:64+86*i;
   R(0,y,83,80,page==i?active:rail,"page"+i);
   if(i==page)R(0,y+2,3,76,accent);
   I(28,y+12,28,icons[i],page==i?accent:gray);
   L(2,y+43,79,nav[i],14,page==i?white:gray,false,1);
  }
  L(110,65,200,new[]{"设备","媒体库","播放列表","硬件监控","设置"}[page],23,white,true);
  if(page==0||page==2||page==3){
   int from=devices.Length>3?devicePage:0;
   if(devices.Length>3)Pager(942,62,"dev-","dev+");
   if(devices.Length==0)L(430,67,575,"未检测到支持的屏幕    /    可浏览素材",16,gray,false,2);
   for(int j=from;j<Math.Min(from+3,devices.Length);j++){
    int x=(devices.Length>3?351:425)+(j-from)*196;
    R(x,60,188,40,j==selected?hot:bg,"dev"+j);
    I(x+9,70,20,devices[j].StartsWith("RYU")?"pump":"gpu",j==selected?accent:gray);
    L(x+36,67,mode==0?148:118,devices[j],14,j==selected?white:gray,true);
    if(mode!=0&&j<links.Length){
     R(x+158,68,24,24,links[j]?solid:line,"link"+j);
     if(links[j])I(x+162,72,16,"check",ink);
    }
    if(j==selected)R(x,98,188,2,accent);
   }
  }else L(560,66,448,page==1?"共享媒体库    /    "+media.Length+" 项":"ARMOURY CRATE    /    1.17 RC15.16",15,gray,false,2);
  R(108,108,904,1,line);
  if(page==0)Display();
  if(page==1)Library();
  if(page==2)Playlist();
  if(page==3)Monitor();
  if(page==4)Settings();
  R(84,598,956,62,"111215");R(84,598,956,1,line);
  I(110,617,22,"pulse",accent);
  L(142,616,472,status,14,gray,false,0,"status");
  if(page==1){B(646,611,126,"设为预览","page0");B(784,611,224,"添加到播放列表","add",false,37,true);}
  else if(page==4){B(636,611,140,"返回设备","page0");B(789,611,218,"应用画面与画质","apply",false,37,true);}
  else {B(622,611,112,"恢复默认","default");B(746,611,106,"取消","cancel");B(864,611,144,"应用","apply",false,37,true);}
  return nodes;
 }
 void Preview(int y,int h){
  R(108,y,422,h,"0c0d10");N("back",108,y,422,h,white);
  I(126,y+13,18,"display",gray);L(153,y+9,285,"屏幕预览",14,gray,true);
  L(417,y+9,96,slot==19?"1 : 1":"48 : 19",13,gray,false,2);
  int w=slot==19?Math.Min(h-79,248):378;int hh=slot==19?w:150;
  int px=319-w/2,py=y+(h-hh)/2;
  if(mode!=0&&page==0){
   R(123,y+98,114,114,line);R(239,y+98,277,114,line);
   N(slot==19?"preview":"dual",126,y+101,108,108,white,"",slot==19?"drag":"");
   N(slot==57?"preview":"dual",242,y+101,271,108,white,"",slot==57?"drag":"");
   L(124,y+60,390,"RYUJIN 360     /     RTX 5090",14,accent,true,1);
  }else{
  R(px-6,py-6,w+12,hh+12,"3c3e44");R(px-4,py-4,w+8,hh+8,"08090b");
  N("preview",px,py,w,hh,white,"","drag");
  }
  if(page==0&&mode!=0){
    for(int i=0;i<10;i++)R(126+39*i,y+237,36,12,i==0?accent:line,"seek"+i);
    L(126,y+251,386,"点击时间轴跳转",13,gray,false,1);
  }
  L(121,y+h-34,396,page==3?"在预览中拖动数据位置":filename,14,gray,false,1);
 }
 void Display(){
  Preview(125,315);
  R(544,125,468,315,surface);
  L(562,137,136,"屏幕设置",17,white,true);
  string[] modeNames={"独立","同步","跨屏"};
  for(int i=0;i<3;i++)B(736+i*86,134,80,modeNames[i],"mode"+i,mode==i);
  R(560,179,435,1,line);
  SwitchRow(192,"缩放",zoom+" ×","zoom");B(895,192,100,fill?"填充":"适应","fill",fill);
  SwitchRow(234,"亮度",light+"%","light");B(895,234,100,(turn*90)+"°  旋转","rotate");
  SwitchRow(276,"速度",speed+" ×","speed");B(895,276,100,once?"单次":"循环","loop",!once);
  B(561,320,126,"水平镜像","mirror",mirror);B(699,320,130,"上下翻转","flip",flip);
  B(842,320,153,"居中画面","center");
  B(561,371,206,"硬件数据叠加","page3",mask!=0,41);
  B(780,371,215,playList?"播放列表已启用":"添加到播放列表","add",playList,41);
  L(109,450,190,"图像与动画",17,white,true);
  L(297,450,284,playList?"正在预览播放列表":"可在预览区拖动画面",14,muted);
  B(777,446,146,"＋  导入素材","pick");Pager(944,446,"prev","next");
  for(int i=0;i<6&&i+offset<media.Length;i++)Card(108+i*152,488,144,99,i+offset);
 }
 void Library(){
  string[] filters={"全部","内置","已导入","收藏"};
  for(int i=0;i<4;i++)B(109+i*95,125,90,filters[i],"filter"+i,i==filter);
  B(515,125,104,"打开目录","folder");B(627,125,108,"扫描目录","scan");B(743,125,80,"刷新","refresh");B(832,125,180,"＋  导入素材","pick",false,34,true);
  for(int i=0;i<10&&i+offset<picks.Length;i++)Card(109+i%5*182,174+i/5*146,174,137,picks[i+offset],true);
  if(picks.Length==0)L(169,294,792,"这里还没有素材",20,gray,false,1);
  L(110,472,497,filename,17,white,true);
  L(674,472,252,(picks.Length==0?0:offset/10+1)+" / "+Math.Max(1,(picks.Length+9)/10),15,gray,false,2);Pager(944,468,"prev","next");
  if(confirm){
   L(110,514,666,"移除后使用此素材的屏幕将回退，原文件和缓存都会保留。",15,accent);
   B(753,512,114,"取消","no");B(877,512,135,"确认移除","remove",false,34,true);
  }else {
   B(109,516,130,favorite?"取消收藏":"收藏","fav",favorite);
   B(253,516,133,"恢复已移除","unhide");
   if(local){B(400,516,102,"重命名","rename");B(515,516,94,"移除","remove");}
   L(621,518,391,"GIF   /   PNG   /   JPEG   /   WebP   /   MP4",14,gray,false,2);
  }
  L(109,557,894,hint,14,gray,false,0,"hint");
 }
 void Playlist(){
  Preview(125,343);
  B(108,481,207,"＋  当前素材","add");B(326,481,204,"从媒体库选择","page1");
  B(108,529,207,playList?"使用播放列表":"使用单素材","queue",playList);
  B(326,529,204,random?"随机播放":"顺序播放","random",random);
  R(544,125,468,448,surface);L(563,141,305,"播放列表  /  "+items.Length,17,white,true);Pager(924,137,"qprev","qnext");
  if(items.Length==0)L(557,280,440,"选择素材后添加到列表",16,gray,false,1);
  for(int j=qpage;j<Math.Min(qpage+6,items.Length);j++){
   int y=183+(j-qpage)*46;
   R(560,y,433,40,qactive==j?active:hot,"q"+j);
   L(571,y+7,40,(j+1).ToString("00"),14,accent,true);
   L(610,y+7,260,items[j]);
   B(874,y+3,34,"↑","up"+j);B(914,y+3,34,"↓","down"+j);B(954,y+3,34,"×","del"+j);
  }
  R(562,468,432,1,line);
  SwitchRow(480,"切换间隔",seconds+" 秒","interval");B(894,480,99,"清空","clear");
  L(562,527,425,"到时切换素材，长动画可能会提前结束。",14,gray);
 }
 void Monitor(){
  Preview(125,326);
  L(109,467,220,"文字大小",15,gray);
  for(int i=1;i<=3;i++)B(244+(i-1)*96,463,91,new[]{"小","中","大"}[i-1],"size"+i,i==sz);
  L(109,516,126,"文字颜色",15,gray);
  for(int i=0;i<4;i++)B(244+i*72,513,67,new[]{"白","金","红","青"}[i],"tone"+i,i==tone);
  L(109,560,419,hasPower?"电源屏  /  "+value+" W":"未检测到周年功耗屏",14,gray,false,0,"power");
  R(544,125,468,459,surface);
  L(561,136,236,"叠加监控",17,white,true);
  B(705,133,118,dials?"仪表模式":"文字模式","dial",dials);B(833,133,72,"居中","centerData");B(914,133,80,"清除","none");
  for(int i=0;i<sensors.Length;i++){
   int y=175+i*36;bool on=(mask&(1<<i))!=0;
   R(559,y,435,33,on?active:surface,"metric"+i);R(568,y+8,17,17,on?solid:line);
   if(on)I(569,y+9,15,"check",ink);
   L(599,y+3,207,sensors[i],15,on?white:gray);
   L(808,y+3,172,values[i],15,on?accent:white,true,2,"v"+i);
  }
 }
 void Settings(){
  R(108,125,904,451,surface);
  B(309,141,277,"Language  /  "+Lang78.Label,"lang78");
  L(134,145,166,"应用主题",18,white,true);
  B(614,141,174,"ROG 经典黑红","red",!gold);B(799,141,187,"20 周年黑金","gold",gold);
  R(133,192,851,1,line);
  L(134,210,162,"启动动画",18,white,true);
  B(311,206,150,"默认 ROG","classicIntro",!anniversary);
  B(473,206,180,"20 周年官网","goldIntro",anniversary&&!shortGold);
  B(665,206,156,"黑金短版","shortIntro",anniversary&&shortGold);
  B(833,206,153,"预览动画","introPreview");
  L(134,257,410,"风扇 RGB    /    机箱风扇与周年冷排",16,white,true);
  B(614,250,174,"关闭 · 金色常亮","fanGold",!fanRGB);B(799,250,187,"开启 · 原生灯光","fanRGB",fanRGB);
  
  L(134,292,831,machine+"   ·   "+(fanRGB?"使用游戏原生灯光软件调节颜色与灯效":"通电后金色常亮"),14,gray);
  R(133,331,851,1,line);
  L(134,351,710,"手动配置文件",18,white,true);
  L(134,388,832,"仅保存已应用的设置。读入后立即更新当前电脑的匹配设备。",15,gray);
  for(int i=1;i<=5;i++)B(134+(i-1)*80,432,70,"P"+i,"preset"+i,tier==i);
  B(614,432,175,"保存到 P"+tier,"save");B(799,432,187,"载入 P"+tier,"load",false,34,true);
  L(134,511,374,"屏幕画质    /    高清模式远景自动降档",15,gray);
  for(int i=0;i<3;i++)B(616+i*125,507,118,new[]{"节能","标准","高清"}[i],"quality"+i,quality==i);
 }
}

