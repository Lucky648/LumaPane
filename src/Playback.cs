using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace LumaPane {
sealed class Decoder : IDisposable {
 readonly object gate=new object();
 readonly Art source;
 readonly int width;

 volatile bool cancelled;
 public volatile bool Failed;
 public volatile int Delay=42;
 Bitmap last;
 public Decoder(Art art,int w,int h){
  source=art;width=w;
  new Thread(Read){IsBackground=true,Priority=ThreadPriority.BelowNormal}.Start();
 }
 public Bitmap Take(){lock(gate){var b=last;last=null;return b;}}
 void Push(Bitmap b){
  lock(gate){if(cancelled){b.Dispose();return;}if(last!=null)last.Dispose();last=b;}
 }
 void Read(){
  try{
   if(!source.Video){Push(source.Picture(2200));return;}
   if(!File.Exists(source.PathName)||source.PathName.Contains("\""))throw new IOException();
   bool first=true;
   WindowsVideo.Play(source.PathName,()=>cancelled,(view,elapsed)=>{
    if(cancelled)return;
    var tick=Stopwatch.StartNew();
    double scale=Math.Min(1,width/(double)Math.Max(view.Width,view.Height));
    int w=Math.Max(2,(int)(scale*view.Width)),h=Math.Max(2,(int)(scale*view.Height));
    var img=new Bitmap(w,h,PixelFormat.Format32bppRgb);
    using(var g=Graphics.FromImage(img)){g.InterpolationMode=InterpolationMode.Low;g.DrawImage(view,0,0,w,h);}
    Push(img);
    if(width<=240){cancelled=true;return;}
    int ms=(int)(elapsed*Delay/42.0-tick.ElapsedMilliseconds);
    if(!first&&ms>0)Thread.Sleep(Math.Min(400,ms));first=false;
   });
  }catch{Failed=!cancelled;}
 }
 public void Dispose(){
  lock(gate){cancelled=true;if(last!=null)last.Dispose();last=null;}
 }
}
sealed class Scene : IDisposable {
 public const double ColorComplete=4.6;
 public static double Ease(double t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
 readonly Stopwatch clock=Stopwatch.StartNew();
 Decoder player;
 Bitmap frame,old,ink;
 PortraitArt classic;
 public Art Art;
 public double Light=.4;
 public int FrameCount;
 double start,wait,fade,nextFrame,phase;
 bool pending,opening;
 public bool Ready{get{return frame!=null;}}
 public bool Failed{get{return player!=null&&(player.Failed||((pending||Art.Video)&&clock.Elapsed.TotalSeconds-wait>12));}}
 public bool Changing{get{return pending||old!=null||opening;}}
 public void Start(Art art,bool intro,int w,int h){
  if(player!=null)player.Dispose();
  if(!intro&&old!=null&&frame!=null&&fade<1){
   using(var g=Graphics.FromImage(old))Cover(g,frame,new Rectangle(0,0,old.Width,old.Height),1,fade);
   frame.Dispose();frame=null;
  }
  if(old!=null&&frame!=null)old.Dispose();
  if(frame!=null)old=frame;
  if(classic!=null){classic.Dispose();classic=null;ink.Dispose();ink=null;}
  frame=null;Art=art;opening=intro;pending=true;FrameCount=0;
  wait=clock.Elapsed.TotalSeconds;
  player=new Decoder(art,w,h);
 }
 public bool Advance(int ms,int intro){
  if(player==null)return false;
  player.Delay=(int)Math.Max(12,ms*100.0/Math.Max(25,Art.Style.Speed));
  bool motion=Art.Pick&&clock.Elapsed.TotalSeconds>=nextFrame;
  if(motion){nextFrame=clock.Elapsed.TotalSeconds+Math.Max(42,ms)/1000.0;phase+=.042*Art.Style.Speed/100.0;}
  var b=player.Take();
  double now=clock.Elapsed.TotalSeconds;
  if(b!=null){
   if(frame!=null)frame.Dispose();
   frame=b;FrameCount++;
   wait=now;
   if(pending){
    pending=false;start=now;
    if(Art.Id=="classic"&&opening){
     ink=new Bitmap(Storage.Asset("ink.jpg"));classic=new PortraitArt(frame,ink);
    }
   }
   if(FrameCount%12==1){
    double v=0;
    for(int i=1;i<=7;i++)for(int j=1;j<=5;j++){
     var c=b.GetPixel(i*b.Width/8,j*b.Height/6);
     v+=(c.R*.2126+c.G*.7152+c.B*.0722)/8925;
    }
    Light=FrameCount==1?v:Light*.8+.2*v;
   }
  }
  bool lastTransition=Changing;
  if(!pending){
   fade=Ease((now-start)/3);
   if(old!=null&&fade>=1){old.Dispose();old=null;}
   if(now-start>=intro)opening=false;
  }
  return b!=null||Changing||lastTransition||motion;
 }
 public void Skip(){opening=false;}
 public double Intro(int seconds){return opening?(pending?0:Math.Min(1,(clock.Elapsed.TotalSeconds-start)/Math.Max(1,seconds))):1;}
 public double Alpha(double amount,int seconds,bool adapt){
  double t=Intro(seconds);
  double a=amount*(adapt?Math.Min(1.12,Math.Max(.55,1.16-Light*.82)):1);
  return Ease(t/.13)*(1-(1-a)*Ease((t-.52)/.48));
 }
 public static void Cover(Graphics g,Image image,Rectangle box,double zoom,double alpha,int fx=50,int fy=50){
  if(image==null||alpha<=0||box.Width<1||box.Height<1)return;
  double ratio=Math.Min((double)image.Width/box.Width,(double)image.Height/box.Height)/zoom;
  int w=Math.Max(1,(int)(ratio*box.Width)),h=Math.Max(1,(int)(ratio*box.Height));
  int x=(image.Width-w)*fx/100,y=(image.Height-h)*fy/100;
  if(alpha>=1){g.DrawImage(image,box,x,y,w,h,GraphicsUnit.Pixel);return;}
  using(var attrib=new ImageAttributes()){
   attrib.SetColorMatrix(new ColorMatrix{Matrix33=(float)alpha});
   g.DrawImage(image,box,x,y,w,h,GraphicsUnit.Pixel,attrib);
  }
 }
 public void Paint(Graphics g,Rectangle area,int seconds){
  g.Clear(Color.FromArgb(13,18,29));
  g.InterpolationMode=InterpolationMode.Low;
  if(old!=null)Cover(g,old,area,1,1);
  if(frame==null)return;
  double t=Intro(seconds),e=1-Ease(t);
  Image im=classic!=null?classic.Frame(t*6):frame;
  double zoom=Art.Group=="旅途"||Art.Group=="城市"?1+.085*e:1+.024*e;
  Cover(g,im,area,zoom*Art.Style.Zoom/100.0,old!=null?fade:1,Art.Style.X,Art.Style.Y);
  if(Art.Pick)Motion.Paint(g,area,Art.Motif,phase,old!=null?fade:1);
  if(t<1&&Art.Id!="classic"&&Art.Group!="旅途"&&Art.Group!="城市"){
   bool warm=Art.Slot==2||Art.Slot==0;
   using(var brush=new LinearGradientBrush(area,Color.FromArgb((int)(165*e),warm?Color.Bisque:Color.MidnightBlue),Color.Transparent,warm?35f:110f))g.FillRectangle(brush,area);
  }
 }
 public void Dispose(){
  if(player!=null)player.Dispose();player=null;
  if(classic!=null)classic.Dispose();classic=null;
  if(ink!=null)ink.Dispose();ink=null;
  if(frame!=null)frame.Dispose();frame=null;
  if(old!=null)old.Dispose();old=null;Art=null;
  pending=false;opening=false;
 }
}
}
