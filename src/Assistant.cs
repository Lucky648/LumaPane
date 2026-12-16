using System;
using System.Windows.Forms;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace LumaPane {
static class Program {
 [STAThread] static void Main(string[] args){
  bool first;
  using(var mutex=new System.Threading.Mutex(true,@"Local\LumaPane.UI",out first)){
   if(!first){
    var receiver=Native.FindWindow(null,"LumaPane.Dispatch");
    if(receiver!=IntPtr.Zero&&!args.Contains("--startup"))Native.PostMessage(receiver,Native.Open,IntPtr.Zero,IntPtr.Zero);
    return;
   }
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   try{using(var app=new Assistant(args.Contains("--startup")))Application.Run(app);}
   catch(Exception e){if(!args.Contains("--startup"))MessageBox.Show(e.Message,"LumaPane");}
  }
 }
}
static class Native {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string kind,string title);
 [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
 [DllImport("user32.dll")] static extern int RegisterWindowMessage(string name);
 public static readonly int Open=RegisterWindowMessage("LumaPane_ShowGallery_87ED2AC0");
 [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h,int id);
 [StructLayout(LayoutKind.Sequential)] struct Input { public uint cb,tick; }
 [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref Input data);
 public static uint Last(){var i=new Input{cb=8};return GetLastInputInfo(ref i)?i.tick:(uint)Environment.TickCount;}
 public static bool Legacy(){
  using(var self=Process.GetCurrentProcess()){
   foreach(var other in Process.GetProcessesByName("StarlightAssistant").Concat(Process.GetProcessesByName("StarlightTwo"))){
    using(other){try{if(other.SessionId==self.SessionId&&!other.HasExited)return true;}
      catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){return true;}}
   }
  }
  try{using(var m=System.Threading.Mutex.OpenExisting(@"Local\CodexStarlightAssistant-7A31-"+System.Security.Principal.WindowsIdentity.GetCurrent().User.Value))return true;}
  catch(System.Threading.WaitHandleCannotBeOpenedException){return false;}
  catch(UnauthorizedAccessException){return true;}
 }
}
sealed class Dispatch : NativeWindow,IDisposable{
 public Action<int> Command;
 static readonly int BaseId=2710;
 public Dispatch(){CreateHandle(new CreateParams{Caption="LumaPane.Dispatch",ExStyle=0x08000080});}
 public string Bind(string value){
  for(int i=0;i<6;i++)Native.UnregisterHotKey(Handle,i+BaseId);
  string bad="";
  int j=0;
  foreach(var k in value.Split(',')){
   if(k.Length!=0&&(!((k[0]>='A'&&k[0]<='Z')||(k[0]>='0'&&k[0]<='9'))||!Native.RegisterHotKey(Handle,j+BaseId,0x4006,k[0])))bad+=k+" ";
   j++;
  }
  return bad;
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==Native.Open){if(Command!=null)Command(-1);return;}
  if(m.Msg==0x312){int i=m.WParam.ToInt32()-BaseId;if(Command!=null&&i>=0&&i<6)Command(i);return;}
  base.WndProc(ref m);
 }
 public void Dispose(){Bind("");DestroyHandle();}
}
class Assistant : ApplicationContext {
 public static readonly string[] Actions={"上一张","下一张","收藏当前","暂停播放","锁定当前","纯净模式"};
 public Preferences P;
 public List<Art> Items=new List<Art>();
 public Art Current;
 public bool Scanning,Legacy,Paused,Clean;
 public string Error="";
 readonly HashSet<string> bad=new HashSet<string>();
 readonly Scene scene=new Scene();
 readonly Rotation rotation=new Rotation();
 readonly ForegroundCodex finder=new ForegroundCodex(0);
 readonly Stopwatch clock=Stopwatch.StartNew();
 OverlayForm layer;
 Dispatch host;
 Timer timer;
 NotifyIcon tray;
 ContextMenuStrip menu;
 Gallery ui;
 long nextCheck,rotateAt,nextLegacy,instance,typingUntil,lastDraw;
 readonly long launch=DateTime.UtcNow.ToFileTimeUtc();
 Rectangle lastBounds;
 double strength;
 bool scanningAgain,closed,visible,opening;
 double sourceRatio;
 Point mouse;
 uint lastInput;
 public Assistant(Preferences prefs,List<Art> all){P=prefs;Items=all;Current=all.Find(a=>a.Pick);}
 public Assistant(bool startup,bool isolated=false){
  P=Storage.Load();I18n.Init(P.Language);
  host=new Dispatch();host.Command=Command;
  if(host.Bind(P.Keys)!="")Error="部分快捷键已被占用，请到设置更换。";
  layer=new OverlayForm();
  Legacy=Native.Legacy();
  menu=new ContextMenuStrip();
  menu.Items.Add("LumaPane     ·     打开图库",null,delegate{ShowGallery();});
  menu.Items.Add(new ToolStripSeparator());
  for(int i=0;i<6;i++){int id=i;menu.Items.Add(Actions[i],null,delegate{Command(id);});}
  menu.Opening+=delegate{
   ((ToolStripMenuItem)menu.Items[4]).Checked=Current!=null&&P.Stars.Contains(Current.Id);
   ((ToolStripMenuItem)menu.Items[5]).Checked=Paused;
   ((ToolStripMenuItem)menu.Items[6]).Checked=P.Locked;
   ((ToolStripMenuItem)menu.Items[7]).Checked=Clean;
  };
  menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add("退出 LumaPane",null,delegate{ExitThread();});
  foreach(ToolStripItem item in menu.Items)item.Text=I18n.T(item.Text);
  tray=new NotifyIcon{Text="LumaPane",Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath),ContextMenuStrip=menu,Visible=!isolated};
  tray.DoubleClick+=delegate{ShowGallery();};
  timer=new Timer{Interval=100};timer.Tick+=Tick;timer.Start();
  if(!startup)ShowGallery();
  if(P.Welcome&&!isolated&&!startup){P.Welcome=false;Save();Extras.Welcome(ui);}
 }
 public void SetLanguage(string language){
  P.Language=language;Save();I18n.Init(language);
  string[] labels={"LumaPane     ·     打开图库","",Actions[0],Actions[1],Actions[2],Actions[3],Actions[4],Actions[5],"","退出 LumaPane"};
  if(menu!=null)for(int i=0;i<menu.Items.Count;i++)menu.Items[i].Text=I18n.T(labels[i]);
  Scan();
 }
 public void ShowGallery(){
  HideLayer();
  if(ui==null||ui.IsDisposed){ui=new Gallery(this);ui.FormClosed+=delegate{ui=null;};ui.Show();}
  else {ui.WindowState=FormWindowState.Normal;ui.Activate();}
 }
 public void Save(){
  try{Storage.Save(P);}catch(Exception e){Error=e.Message;Clean=true;if(layer!=null)HideLayer();}
 }
 public string Bind(string keys){return host==null?"":host.Bind(keys);}
 public void Scan(){
  if(Scanning){scanningAgain=true;return;}
  if(bad.Count>0&&Error.StartsWith("无法播放"))Error="";bad.Clear();
  Scanning=true;nextCheck=clock.ElapsedMilliseconds+60000;
  var files=P.Files.ToArray();var dirs=P.Folders.ToArray();
  Task.Run(()=>Library.Scan(files,dirs)).ContinueWith(t=>{
   if(closed)return;
   Scanning=false;
   if(t.IsFaulted){Error=t.Exception.GetBaseException().Message;return;}
   var list=t.Result;
   Library.Merge(P,list);
   bool changed=list.Count!=Items.Count||!list.Zip(Items,(x,y)=>x.Id==y.Id&&x.Stamp==y.Stamp&&x.Name==y.Name).All(z=>z);
   Items=list;
   var entry=Items.Find(a=>a.Id==(Current==null?P.Current:Current.Id)&&a.Playable);
   if(Current==null||entry==null){
    Set(P.Locked&&entry!=null?entry:Next(0));
   }else if(entry.Name!=Current.Name||entry.Stamp!=Current.Stamp){bad.Remove(entry.Id);Set(entry);}
   Save();
   if(ui!=null&&changed)ui.Reload(true);
   if(scanningAgain){scanningAgain=false;Scan();}
  },TaskScheduler.FromCurrentSynchronizationContext());
 }
 Art Next(int step){
  return rotation.Next(Items.Where(a=>!bad.Contains(a.Id)).ToList(),P,Current==null?"":Current.Id,step,DateTime.Now.Hour);
 }
 public void Set(Art a){
  if(a==null)return;
  Current=a;P.Current=a.Id;Paused=false;
  ResetTimer();
  if(visible)Start(false,lastBounds);
  Save();
 }
 public void ResetTimer(){rotateAt=clock.ElapsedMilliseconds+60000L*P.Minutes;}
 public void Command(int i){
  if(i<0){ShowGallery();return;}
  if(i==5){Clean=!Clean;if(Clean)HideLayer();}
  if(Current==null)return;
  switch(i){
   case 0:case 1:Set(Next(i==0?-1:1));break;
   case 2:if(!P.Stars.Remove(Current.Id))P.Stars.Add(Current.Id);break;
   case 3:Paused=!Paused;ResetTimer();if(Paused)HideLayer();break;
   case 4:P.Locked=!P.Locked;ResetTimer();break;
  }
  Save();if(ui!=null)ui.Reload(false);
 }
 void HideLayer(){
  if(layer!=null)layer.Withdraw();
  scene.Dispose();visible=false;opening=false;strength=0;
 }
 void Start(bool intro,Rectangle box){
  double ratio=sourceRatio=(double)box.Width/box.Height;
  int w=ratio>=1?1280:Math.Max(320,(int)(960*ratio)/2*2);
  int h=ratio>=1?Math.Max(320,(int)(1280/ratio)/2*2):960;
  scene.Start(Current,intro,w,h);visible=true;lastBounds=box;lastDraw=-1000;
  opening=intro;
 }
 void Tick(object sender,EventArgs args){
  try{
   long now=clock.ElapsedMilliseconds;
   if(now>=nextCheck&&!Scanning)Scan();
   if(now>=nextLegacy){Legacy=Native.Legacy();nextLegacy=now+1000;}
   long id;IntPtr win;Rectangle box;
   if(Legacy||Clean||Paused||Current==null||!finder.TryGet(out id,out win,out box)){
    if(visible)HideLayer();timer.Interval=120;return;
   }
   timer.Interval=32;
   uint stamp=Native.Last();Point pos=Cursor.Position;
   bool activity=stamp!=lastInput;
   if(!visible||instance!=id){
    bool intro=instance!=id&&id>launch&&P.Intro>0;
    instance=id;Start(intro,box);activity=false;
   }else if(!P.Locked&&now>=rotateAt){var next=Next(0);if(next!=null&&next.Id!=Current.Id)Set(next);else ResetTimer();}
   else if(Math.Abs(((double)box.Width/box.Height)/sourceRatio-1)>.18&&now-lastDraw>20){
    Start(false,box);
   }
   if(activity&&pos==mouse)typingUntil=now+1450;
   if(activity&&opening){scene.Skip();opening=false;layer.Withdraw();lastDraw=-1000;}
   lastInput=stamp;mouse=pos;
   bool rest=unchecked((uint)Environment.TickCount-stamp)>=(uint)(P.Idle*1000);
   bool typing=now<typingUntil;
   double goal=Math.Min(.35,(rest?P.Away:typing?P.Typing:P.Reading)*.0001*Current.Style.Opacity);
   double oldStrength=strength;strength+=(goal-strength)*(goal<strength?.23:.095);
   if(Math.Abs(goal-strength)<.001)strength=goal;
   if(scene.Intro(P.Intro)>=1)opening=false;
   bool change=scene.Advance(P.Eco?165:opening||rest?42:typing?166:100,P.Intro);
   if(scene.Failed){
    bad.Add(Current.Id);Error="无法播放，已跳过 "+Current.Name;
    if(Current.Id=="classic"){Clean=true;HideLayer();return;}
    Set(Next(0));return;
   }
   if(!scene.Ready&&lastBounds!=box)layer.Withdraw();
   if(!scene.Ready||(!change&&strength==oldStrength&&box==lastBounds&&now-lastDraw<750))return;
   lastBounds=box;lastDraw=now;
   if(!ForegroundCodex.IsUsable(win)){HideLayer();return;}
   layer.Present(box,scene.Alpha(strength,P.Intro,P.Adaptive),g=>scene.Paint(g,new Rectangle(Point.Empty,box.Size),P.Intro));
   if(!ForegroundCodex.IsUsable(win))HideLayer();
  }catch(Exception e){Clean=true;Error=e.Message;HideLayer();}
 }
 protected override void Dispose(bool disposing){
  if(disposing&&!closed){
   closed=true;if(timer!=null)timer.Dispose();HideLayer();
   if(ui!=null)ui.Close();
   if(layer!=null)layer.Dispose();
   if(host!=null)host.Dispose();
   if(tray!=null){tray.Visible=false;tray.Dispose();}
   if(menu!=null)menu.Dispose();
  }
  base.Dispose(disposing);
 }
}
}
