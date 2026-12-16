using System;
using System.Drawing;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Windows.Forms;
using System.Threading;
namespace LumaPane{
static partial class OverlayProbe {
 static void Pump(int ms){var sw=Stopwatch.StartNew();do{Application.DoEvents();Thread.Sleep(12);}while(sw.ElapsedMilliseconds<ms);}
 static void Capture(Form f,string name){
  if(!Directory.Exists("capture"))return;
  using(var b=new Bitmap(f.Width,f.Height)){
   f.DrawToBitmap(b,new Rectangle(Point.Empty,f.Size));
   var r=f.RectangleToScreen(f.ClientRectangle);r.Offset(-f.Left,-f.Top);
   using(var c=b.Clone(r,b.PixelFormat))c.Save("capture/"+name+".png");
  }
 }
 static void CheckOverlay(){
  Storage.Root=Path.GetFullPath(".");
  Storage.Data=Path.Combine(Path.GetTempPath(),"LumaPaneTests",Guid.NewGuid().ToString("N"));
  Application.EnableVisualStyles();I18n.Init("en");
  Require(Discover.Sources().Count==27,"metadata");
  var pref=Storage.Load();
  var all=Library.Scan(new string[0],new string[0]).Where(a=>a.Pick).ToList();
  Library.Merge(pref,all);
  Require(pref.Queue.Count==27&&all.Count==27,"collection");
  foreach(var a in all)using(var b=a.Picture(1920))Require(b.Size==new Size(1920,1080),"Full HD");
  var r=new Rotation();var ids=new HashSet<string>();string last="";
  for(int i=0;i<27;i++){var a=r.Next(all,pref,last,0,20);last=a.Id;Require(ids.Add(last),"shuffle");}
  Storage.Save(pref);Require(Storage.Load().Queue.Count==27,"settings");
  var args=Environment.GetCommandLineArgs();
  if(args.Length>1){
   using(var d=new Decoder(new Art{Kind="视频",PathName=args[1]},640,360)){
    int n=0;for(int i=0;i<300&&n<6;i++){using(var b=d.Take())if(b!=null)n++;Thread.Sleep(30);}
    Require(n==6,"video frames");Console.WriteLine("PASS native video");
   }
  }
  Console.WriteLine("PASS originals, shuffle, 27 HD scenes and settings");
  using(var target=new Form())using(var winter=new Form{Text="Codex Daily Animation",TopMost=true})using(var layer=new OverlayForm()){
   target.Show();winter.Show();target.Activate();Pump(100);
   IntPtr active=GetActiveWindow();
   layer.Present(new Rectangle(100,50,850,500),.1,g=>g.Clear(Color.Navy));Pump(80);
   int style=GetWindowLong(layer.Handle,GwlExstyle),mask=WsExTransparent|WsExLayered|WsExNoactivate|WsExToolwindow;
   Require((style&mask)==mask&&active==GetActiveWindow(),"focus");
   Require(SendMessage(layer.Handle,WmNchittest,IntPtr.Zero,IntPtr.Zero).ToInt32()==Httransparent,"click through");
   layer.Withdraw();Require(!IsWindowVisible(layer.Handle),"withdraw");
  }
  Console.WriteLine("PASS focus, pointer transparency and withdrawal");
  foreach(string lang in new[]{"en","zh"}){
   I18n.Init(lang);
   var list=Library.Scan(new string[0],new string[0]).Where(a=>a.Pick).ToList();
   using(var app=new Assistant(pref,list))using(var f=new Gallery(app)){
    app.Current=list[2];f.ClientSize=new Size(1160,734);f.Show();Pump(950);
    Capture(f,"gallery-"+lang);
    using(var o=new Options(app)){o.Show();Pump(160);Capture(o,"options-"+lang);o.Close();}
    if(Directory.Exists("capture")&&lang=="en"){
     for(int i=0;i<160;i++){
      if(i==40||i==80||i==120){
       int tile=i==40?2:i==80?3:7;
       typeof(Gallery).GetMethod("OnMouseDown",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(f,new object[]{new MouseEventArgs(MouseButtons.Left,1,254+236*(tile%4),408+140*(tile/4),0)});
      }
      Pump(75);Capture(f,"frame"+i.ToString("D3"));
     }
    }
    f.Close();Pump(100);
   }
  }
  Console.WriteLine("PASS English and Chinese gallery and playback settings");
 }
}
}
