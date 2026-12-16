using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.IO;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Diagnostics;

namespace LumaPane {
partial class Gallery : Form {
 readonly Assistant app;
 Preferences Pref{get{return app.P;}}
 readonly Scene preview=new Scene();
 readonly Timer tick=new Timer{Interval=42};
 readonly Dictionary<string,Bitmap> thumbs=new Dictionary<string,Bitmap>();
 readonly List<Art> filtered=new List<Art>();
 readonly List<KeyValuePair<Rectangle,Action>> hits=new List<KeyValuePair<Rectangle,Action>>();
 readonly TextBox search=new TextBox();
 readonly Stopwatch watch=Stopwatch.StartNew();
 readonly Dictionary<int,Font> type=new Dictionary<int,Font>();
 readonly string[] nav={"精选","我的轮播","已收藏","最近新增","本地导入","视频","场景底图","仅预览","已失效","原版"};
 readonly string[] tags={"全部","自然","城市","插画","国风","旅途","夜色","幻想","经典"};
 readonly string[] sorts={"推荐顺序","按名称","收藏优先"};
 int page,tag,order,row,loading;
 long lastPaint;
 bool playing=true,closed,unavailable;
 Art selected;
 int Dx{get{return Math.Max(0,(int)((ClientSize.Width-1160*ScaleUI)/2));}}
 int Dy{get{return Math.Max(0,(int)((ClientSize.Height-734*ScaleUI)/2));}}
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h,int m,IntPtr a,string text);
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int a,ref int v,int size);
 internal static void Dark(Form f){int v=1;DwmSetWindowAttribute(f.Handle,20,ref v,4);}
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);Dark(this);}
 Point hover=new Point(-1,-1);
 public static Color C(string value){return ColorTranslator.FromHtml("#"+value);}
 public Gallery(Assistant owner){
  app=owner;EnableDrop();Text="LumaPane  ·  2.1";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  BackColor=C(Base);ForeColor=C("E8EFF8");DoubleBuffered=true;ResizeRedraw=true;
  AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterScreen;
  var area=Screen.FromPoint(Cursor.Position).WorkingArea;
  double fit=Math.Min(1.25,Math.Min((area.Width-50)/1160.0,(area.Height-76)/734.0));
  MinimumSize=new Size(Math.Min(870,area.Width),Math.Min(555,area.Height));
  ClientSize=new Size((int)(1160*fit),(int)(734*fit));
  search.BorderStyle=BorderStyle.None;search.BackColor=C("192638");search.ForeColor=ForeColor;
  search.HandleCreated+=delegate{SendMessage(search.Handle,0x1501,new IntPtr(1),I18n.T("搜索壁纸"));};
  search.GotFocus+=delegate{Invalidate();};search.LostFocus+=delegate{Invalidate();};
  search.TextChanged+=delegate{row=0;Reload(false);};Controls.Add(search);
  AlignSearch();
  Reload(false);
  tick.Tick+=delegate{
   if(WindowState==FormWindowState.Minimized||(!ContainsFocus&&Form.ActiveForm!=this&&Visible)){
    if(preview.Art!=null)preview.Dispose();return;
   }
   if(selected!=null&&selected.Playable&&playing&&!unavailable){
    if(preview.Art==null)BeginPreview();
    if(preview.Advance(42,Pref.Intro))Invalidate(Box(568,74,569,242));
    if(preview.Failed){unavailable=true;preview.Dispose();Invalidate();}
   }
   if(watch.ElapsedMilliseconds-lastPaint>650){Invalidate();lastPaint=watch.ElapsedMilliseconds;}
  };
  tick.Start();
 }
 float ScaleUI{get{return Math.Max(.5f,Math.Min(ClientSize.Width/1160f,ClientSize.Height/734f));}}
 Rectangle Box(int x,int y,int w,int h){float t=ScaleUI;return new Rectangle(Dx+(int)(x*t),Dy+(int)(y*t),(int)(w*t)+1,(int)(h*t)+1);}
 void AlignSearch(){
  if(search==null||search.IsDisposed)return;
  search.Bounds=Box(741,26,174,22);
  if(Math.Abs(search.Font.Size-14*ScaleUI)>.01||search.Font.Unit!=GraphicsUnit.Pixel)search.Font=new Font("Microsoft YaHei UI",14*ScaleUI,GraphicsUnit.Pixel);
 }
 protected override void OnResize(EventArgs e){base.OnResize(e);AlignSearch();}
 void BeginPreview(){
  preview.Dispose();unavailable=false;
  if(selected!=null&&selected.Playable&&playing)preview.Start(selected,true,640,360);
 }
 void SelectArt(Art a){
  if(a!=selected){selected=a;playing=a!=null&&(a.Pick||Pref.Queue.Contains(a.Id)||page==4);BeginPreview();Invalidate();}
 }
 IEnumerable<Art> View(){
  IEnumerable<Art> v=app.Items;
  switch(page){
   case 0:v=v.Where(a=>a.Pick);break;
   case 1:v=v.Where(a=>Pref.Queue.Contains(a.Id)).OrderBy(a=>Pref.Queue.IndexOf(a.Id));break;
   case 2:v=v.Where(a=>Pref.Stars.Contains(a.Id)).OrderBy(a=>Pref.Stars.IndexOf(a.Id));break;
   case 3:v=v.Where(a=>Pref.Recent.Contains(a.Id)).OrderBy(a=>Pref.Recent.IndexOf(a.Id));break;
   case 9:break;
   case 4:v=v.Where(a=>a.Group=="本地");break;
   default:v=v.Where(a=>a.Kind==nav[page]);break;
  }
  if(page==0&&tag!=0)v=v.Where(a=>a.Group==tags[tag]);
  if(page==9)v=app.Items.Where(t=>t.Original!="");string key=search.Text.Trim();
  if(key!="")v=v.Where(a=>(a.Name+" "+a.Id).IndexOf(key,StringComparison.CurrentCultureIgnoreCase)>=0);
  if(order==1)v=v.OrderBy(a=>a.Name);if(order==2)v=v.OrderByDescending(a=>Pref.Stars.Contains(a.Id));
  return v;
 }
 public void Reload(bool fresh){
  if(fresh){foreach(var b in thumbs.Values)if(b!=null)b.Dispose();thumbs.Clear();}
  filtered.Clear();filtered.AddRange(View());
  row=Math.Max(0,Math.Min(row,MaxRow()));
  Art a=selected==null?null:filtered.Find(t=>t.Id==selected.Id);
  if(a==null)a=filtered.Skip(row*4).FirstOrDefault();
  SelectArt(a);Invalidate();
 }
 int MaxRow(){return Math.Max(0,(filtered.Count+3)/4-2);}
 void MovePage(int n){
  page=n;row=tag=order=0;search.Clear();Reload(false);
 }
 void CycleOrder(){order=(order+1)%3;row=0;Reload(false);}
 void ShiftItem(int delta){
  int i=Pref.Queue.IndexOf(selected.Id),j=i+delta;
  if(i<0||j<0||j>=Pref.Queue.Count)return;
  Pref.Queue.RemoveAt(i);Pref.Queue.Insert(j,selected.Id);order=0;app.Save();Reload(false);
 }
 void Toggle(List<string> values){
  if(!values.Remove(selected.Id))values.Add(selected.Id);
  app.Save();Reload(false);
 }
 void Import(bool folder){
  if(folder){
   using(var d=new FolderBrowserDialog{Description=I18n.T("选择动态壁纸文件夹，自动发现文件夹第一层的新增素材"),ShowNewFolderButton=false}){
    if(d.ShowDialog(this)!=DialogResult.OK)return;
    if(!Pref.Folders.Contains(d.SelectedPath))Pref.Folders.Add(d.SelectedPath);
   }
  }else using(var d=new OpenFileDialog{Multiselect=true,Filter="Media|*.mp4;*.mov;*.m4v;*.webm;*.avi;*.mkv;*.png;*.jpg;*.jpeg;*.bmp"}){
   if(d.ShowDialog(this)!=DialogResult.OK)return;
   foreach(string path in d.FileNames)if(!Pref.Files.Contains(path))Pref.Files.Add(path);
  }
  app.Save();app.Scan();MovePage(4);
 }
 static Bitmap Thumb(Art a){
  try{
   if(!string.IsNullOrEmpty(a.Preview)&&File.Exists(a.Preview)){
    using(var fs=File.Open(a.Preview,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
    using(var im=Image.FromStream(fs,false,false))return new Bitmap(im,220,Math.Max(1,Math.Min(440,220*im.Height/im.Width)));
   }
   if(a.Playable&&!a.Video)return a.Picture(320);
   if(a.Video)using(var decoder=new Decoder(a,224,126)){
    for(int n=0;n<125&&!decoder.Failed;n++){Bitmap b=decoder.Take();if(b!=null)return b;System.Threading.Thread.Sleep(40);}
   }
  }catch{}
  return null;
 }
 Bitmap Lookup(Art a){
  if(a==null||a.Missing)return null;
  string key=a.Id+"|"+a.Stamp;Bitmap bm;
  if(thumbs.TryGetValue(key,out bm))return bm;
  if(loading>=2||!IsHandleCreated)return null;
  thumbs[key]=null;loading++;
  Task.Run(()=>Thumb(a)).ContinueWith(t=>{
   loading--;
   if(closed||!thumbs.ContainsKey(key)){if(t.Result!=null)t.Result.Dispose();return;}
   if(thumbs[key]!=null)thumbs[key].Dispose();
   thumbs[key]=t.Result;Invalidate();
  },TaskScheduler.FromCurrentSynchronizationContext());
  return null;
 }
 internal static GraphicsPath Round(Rectangle r,int radius){
  var p=new GraphicsPath();int d=2*radius;
  p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);
  p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
 }
 void Fill(Graphics g,Rectangle r,string color,int radius){
  using(var b=new SolidBrush(C(color)))using(var path=Round(r,radius))g.FillPath(b,path);
 }
 void TextAt(Graphics g,string s,int x,int y,int w,int h,int size,string color,bool center=false){
  s=I18n.T(s);
  if(I18n.English&&size<=16&&s.Length>6&&s.Length*size*.55>w)size=Math.Max(11,size-2);
  int key=size;
  if(!type.ContainsKey(key))type[key]=new Font("Microsoft YaHei UI",size,size>=17?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
  using(var f=new StringFormat{LineAlignment=StringAlignment.Center,Alignment=center?StringAlignment.Center:StringAlignment.Near,
    Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})
  using(var br=new SolidBrush(C(color)))g.DrawString(s,type[key],br,new Rectangle(x,y,w,h),f);
 }
 void Hit(Rectangle r,Action act){hits.Add(new KeyValuePair<Rectangle,Action>(r,act));}
 const string White="F4F7FF",Muted="99ABBF",Mint="84E6D0",Panel="141F2E",Base="0D1521";
 readonly string[] symbols={"\uE734","\uE8FD","\uEB51","\uE81C","\uE8B7","\uE714","\uEB9F","\uE7B3","\uE823"};
 void Glyph(Graphics g,string code,int x,int y,int w,int h,int size,string color){
  if(!type.ContainsKey(-size))type[-size]=new Font("Segoe Fluent Icons",size,FontStyle.Regular,GraphicsUnit.Pixel);
  using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
  using(var b=new SolidBrush(C(color)))g.DrawString(code,type[-size],b,new Rectangle(x,y,w,h),fmt);
 }
 void Stroke(Graphics g,Rectangle r,int radius,string color,float width=1){
  using(var pen=new Pen(C(color),width))using(var path=Round(r,radius))g.DrawPath(pen,path);
 }
 void ActionAt(Graphics g,string icon,string name,int x,int y,int w,int h,Action click,int kind=0){
  var r=new Rectangle(x,y,w,h);bool over=r.Contains(hover);
  string color=kind==2?"0D2830":kind==1?Mint:over?White:"D3DEEB";
  if(kind!=3||over)Fill(g,r,kind==2?(over?"AEF3E4":Mint):over?"314155":kind==1?"203D43":"233145",name==""?h/2:9);
  if(icon!="")Glyph(g,icon,x+(name==""?0:6),y,name==""?w:30,h,name==""?17:15,color);
  if(name!="")TextAt(g,name,x+(icon==""?0:26),y,w-(icon==""?0:31),h,14,color,true);
  Hit(r,click);
 }
 void Rail(Graphics g){
  using(var bg=new LinearGradientBrush(new Rectangle(0,0,183,659),C("192A3D"),C("101B29"),94f))g.FillRectangle(bg,0,0,183,659);
  using(var line=new Pen(C("223143")))g.DrawLine(line,183,0,183,659);
  g.DrawImage(logo,new Rectangle(14,14,44,44));
  TextAt(g,"LumaPane",62,15,120,28,18,White);
  TextAt(g,I18n.English?"W I N D O W S":"流 光 窗 境",64,42,110,16,10,Muted);
  TextAt(g,"我的空间",24,82,110,21,12,Muted);
  TextAt(g,"素材库",24,292,106,24,12,Muted);
  int[] counts={app.Items.Count(a=>a.Pick),Pref.Queue.Count,Pref.Stars.Count,Pref.Recent.Count,app.Items.Count(a=>a.Group=="本地"),0,0,0,0};
  for(int i=0;i<9;i++){
   int id=i,y=112+42*i+(i>=4?45:0);bool active=page==i;
   var r=new Rectangle(12,y,159,38);
   if(active||r.Contains(hover))Fill(g,r,active?"234349":"233246",9);
   var col=active?Mint:"C7D4E4";
   Glyph(g,symbols[i],18,y,33,38,16,col);
   TextAt(g,nav[i],55,y,78,38,14,col);
   int count=i>=5?app.Items.Count(a=>a.Kind==nav[id]):counts[i];
   TextAt(g,count.ToString(),127,y,40,38,12,active?Mint:Muted,true);
   Hit(r,()=>MovePage(id));
  }
  using(var pen=new Pen(C("2B3949")))g.DrawLine(pen,22,541,160,541);
  ActionAt(g,"\uE898","导入文件",14,552,152,31,()=>Import(false),3);
  ActionAt(g,"\uE8F4","添加文件夹",14,586,152,31,()=>Import(true),3);
  ActionAt(g,"\uE713","播放设置",14,620,152,31,()=>{using(var o=new Options(app))o.ShowDialog(this);Reload(false);},3);
 }
 void Hero(Graphics g){
  var r=new Rectangle(207,75,929,239);
  var a=selected;
  var state=g.Save();
  using(var p=Round(r,17))g.SetClip(p,CombineMode.Intersect);
  using(var b=new LinearGradientBrush(r,C("1A3443"),C("1D233D"),44f))g.FillRectangle(b,r);
  if(a!=null){
   var photo=new Rectangle(569,75,567,239);
   if(preview.Ready)preview.Paint(g,photo,Pref.Intro);
   else {var image=Lookup(a);if(image!=null)Scene.Cover(g,image,photo,1,1);}
   using(var shade=new LinearGradientBrush(new Rectangle(206,75,540,240),C("152A3A"),Color.Transparent,0f)){
    shade.InterpolationColors=new ColorBlend{Positions=new float[]{0,.55f,.69f,1},Colors=new Color[]{Blend(a.Accent),C("182D3E"),C("182C3C"),Color.FromArgb(0,24,44,60)}};
    g.FillRectangle(shade,207,75,538,239);
   }
   using(var pen=new Pen(Color.FromArgb(27,141,216,214),1)){
    for(int n=0;n<4;n++)g.DrawEllipse(pen,85-n*28,190-n*13,570+n*24,274+n*13);
   }
   var dots=new Random(19);
   for(int k=0;k<46;k++){
    int x=dots.Next(210,579),y=dots.Next(76,310);
    using(var b=new SolidBrush(Color.FromArgb(dots.Next(25,133),187,226,231)))g.FillEllipse(b,x,y,1.5f,1.5f);
   }
   string status=unavailable?"无法读取":a.Missing?"已失效":(a.Video||a.Pick)&&playing?"动态预览":"壁纸预览";
   using(var b=new SolidBrush(C(Mint)))g.FillEllipse(b,237,107,7,7);
   TextAt(g,status,253,97,110,26,13,Mint);
   TextAt(g,a.Name,233,128,363,51,a.Name.Length>14?22:32,White);
   
   TextAt(g,I18n.T(a.Group)+"    /    "+I18n.T(a.Kind)+(a.Video?I18n.T("    /    静音"): ""),235,181,325,27,14,"B5C9D6");
   if(a.Playable){
    ActionAt(g,"\uE9E9","",1080,92,38,38,()=>Extras.Edit(this,app,a),0);
    bool favorite=Pref.Stars.Contains(a.Id),queued=Pref.Queue.Contains(a.Id);
    ActionAt(g,"\uE7F4","应用到 Codex",236,232,150,43,()=>{app.Clean=false;app.Set(a);Invalidate();},2);
    ActionAt(g,favorite?"\uEB52":"\uEB51",favorite?"已收藏":"收藏",396,232,99,43,()=>Toggle(Pref.Stars),favorite?1:0);
    ActionAt(g,queued?"\uE73E":"\uE710",queued?"移出轮播":"加入轮播",505,232,118,43,()=>Toggle(Pref.Queue),queued?1:0);
    if(a.Video||a.Pick)ActionAt(g,playing?"\uE769":"\uE768",playing?"停止预览":"开始预览",877,263,113,34,()=>{playing=!playing;BeginPreview();Invalidate();});
    ActionAt(g,"\uE72C","重播开场",999,263,118,34,()=>{playing=true;BeginPreview();Invalidate();});
   }else if(a.Missing)ActionAt(g,"\uE74D","清除失效记录",236,232,158,42,()=>{
    Pref.Queue.Remove(a.Id);Pref.Stars.Remove(a.Id);Pref.Known.Remove(a.Id);Pref.Recent.Remove(a.Id);app.Items.Remove(a);app.Save();Reload(false);
   });
  }else{
   TextAt(g,app.Scanning?"正在整理壁纸…":"这里还没有作品",240,135,820,45,25,White,true);
   TextAt(g,search.Text!=""?"试试其他关键词":page==2?"在精选中点「收藏」，喜欢的壁纸就会出现在这里。":page==3?"下次下载壁纸后，会自动显示在这里。":"选择其他分类，或从左侧导入本地作品。",240,188,820,32,15,Muted,true);
  }
  g.Restore(state);Stroke(g,r,17,"2A4152");
 }
 void Tile(Graphics g,Art a,int x,int y){
  var box=new Rectangle(x,y,221,126);bool sel=a==selected;
  var state=g.Save();
  using(var path=Round(box,11))g.SetClip(path,CombineMode.Intersect);
  var b=Lookup(a);
  if(b!=null)Scene.Cover(g,b,box,1,1);else{Fill(g,box,Panel,11);Glyph(g,"\uEB9F",x,y+14,221,68,24,Muted);}
  using(var fade=new LinearGradientBrush(new Rectangle(x,y+47,221,82),Color.FromArgb(0,7,13,24),Color.FromArgb(232,7,13,24),90f))
    g.FillRectangle(fade,x,y+48,221,78);
  TextAt(g,a.Name,x+10,y+89,177,31,14,White);
  if(Pref.Stars.Contains(a.Id))Glyph(g,"\uEB52",x+184,y+89,28,30,16,"FFD395");
  if(sel||Pref.Queue.Contains(a.Id)){
   var pill=new Rectangle(x+10,y+10,sel?61:28,23);
   using(var brush=new SolidBrush(Color.FromArgb(192,12,27,38)))using(var p=Round(pill,7))g.FillPath(brush,p);
   Glyph(g,sel?"\uE73E":"\uE8FD",x+11,y+10,26,23,13,sel?Mint:White);
   if(sel)TextAt(g,"预览",x+35,y+10,38,23,11,Mint);
  }
  g.Restore(state);
  if(sel||box.Contains(hover))Stroke(g,box,11,sel?Mint:"C2CEDC",sel?2.3f:1.5f);
  Hit(box,()=>SelectArt(a));
 }
 void Player(Graphics g){
  using(var b=new SolidBrush(C("162333")))g.FillRectangle(b,0,659,1160,75);
  using(var p=new Pen(C("2D3C4D")))g.DrawLine(p,0,659,1160,659);
  if(app.Current!=null){
   var thumb=Lookup(app.Current);
   var pic=new Rectangle(20,673,82,47);
   var save=g.Save();using(var path=Round(pic,8))g.SetClip(path,CombineMode.Intersect);
   if(thumb!=null)Scene.Cover(g,thumb,pic,1,1);
   g.Restore(save);
  }
  string s=app.Legacy?"旧版运行中，当前仅预览":app.Clean?"纯净模式":app.Paused?"已暂停":"当前背景";
  TextAt(g,s,115,672,252,21,12,Mint);
  TextAt(g,app.Current==null?"载入中":app.Current.Name,114,690,318,28,16,White);
  ActionAt(g,"\uE892","",498,677,38,38,()=>app.Command(0),3);
  ActionAt(g,app.Paused?"\uE768":"\uE769","",555,673,46,46,()=>app.Command(3),2);
  ActionAt(g,"\uE893","",620,677,38,38,()=>app.Command(1),3);
  TextAt(g,I18n.T(Pref.OnlyStars?"收藏":"轮播")+"   ·   "+I18n.T(Pref.Shuffle?"随机":"顺序")+"   ·   "+Pref.Minutes+I18n.T(" 分钟"),700,677,193,38,13,Muted,true);
  ActionAt(g,Pref.Locked?"\uE72E":"\uE785",Pref.Locked?"解锁":"锁定",900,678,95,37,()=>app.Command(4),Pref.Locked?1:3);
  ActionAt(g,"\uE890",app.Clean?"恢复背景":"纯净模式",1009,678,127,37,()=>app.Command(5),app.Clean?1:0);
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);
  var g=e.Graphics;g.TranslateTransform(Dx,Dy);g.ScaleTransform(ScaleUI,ScaleUI);
  g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;hits.Clear();
  Rail(g);
  TextAt(g,page==0?"精选壁纸":nav[page],205,15,175,43,23,White);
  string notice=app.Error!=""?app.Error:app.Legacy?"退出旧版后将自动接管背景":app.Scanning?"正在刷新图库…":"";
  if(notice!="") TextAt(g,notice,350,21,293,34,13,"F9C991");
  Fill(g,new Rectangle(700,18,228,38),"192638",10);
  if(search.Focused)Stroke(g,new Rectangle(700,18,228,38),10,"4E998F");
  Glyph(g,"\uE721",704,18,34,38,15,Muted);
  Hit(new Rectangle(700,18,228,38),()=>search.Focus());
  ActionAt(g,"\uE8CB",sorts[order],940,18,125,38,CycleOrder,3);
  ActionAt(g,"\uE72C","",1091,18,38,38,()=>app.Scan(),3);
  ActionAt(g,"\uE712","",651,18,38,38,More,0);
  Hero(g);
  if(page==0){
   for(int i=0;i<tags.Length;i++){
    int id=i;var r=new Rectangle(207+67*i,330,57,29);
    if(tag==i||r.Contains(hover))Fill(g,r,tag==i?"224044":"1D2C3E",14);
    TextAt(g,tags[i],r.X,r.Y,r.Width,r.Height,14,tag==i?Mint:"B5C2D3",true);
    Hit(r,()=>{tag=id;row=0;Reload(false);});
   }
  }else if(page==1&&selected!=null){
   ActionAt(g,"\uE74A","向前移",207,329,111,32,()=>ShiftItem(-1));
   ActionAt(g,"\uE74B","向后移",327,329,111,32,()=>ShiftItem(1));
   TextAt(g,"顺序播放时按列表次序切换",453,330,340,30,13,Muted);
  }else TextAt(g,page==3?"下载的壁纸会自动出现在这里，选中后可加入轮播。":page==5||page==6?"本机素材，未经筛选":page==7?"仅展示原壁纸预览图，不参加轮播。":I18n.T("共 ")+filtered.Count+I18n.T(" 项"),207,330,630,30,13,Muted);
  TextAt(g,(filtered.Count==0?"0":(row*4+1)+" – "+Math.Min(row*4+8,filtered.Count))+"   /   "+filtered.Count,922,330,126,30,13,Muted,true);
  ActionAt(g,"\uE76B","",1053,328,34,34,()=>ScrollRows(-2),3);ActionAt(g,"\uE76C","",1102,328,34,34,()=>ScrollRows(2),3);
  for(int i=0;i<8&&i+row*4<filtered.Count;i++)Tile(g,filtered[i+row*4],207+i%4*236,375+i/4*140);
  Player(g);
 }
 void ScrollRows(int n){row=Math.Max(0,Math.Min(MaxRow(),row+n));Invalidate();}
 protected override void OnMouseWheel(MouseEventArgs e){ScrollRows(e.Delta>0?-1:1);}
 Point Logical(Point p){return new Point((int)((p.X-Dx)/ScaleUI),(int)((p.Y-Dy)/ScaleUI));}
 protected override void OnMouseMove(MouseEventArgs e){
  var next=Logical(e.Location);
  var item=hits.Find(x=>x.Key.Contains(next));Cursor=item.Value==null?Cursors.Default:Cursors.Hand;
  if((item.Value!=null&&!item.Key.Contains(hover))||(item.Value==null&&hits.Any(x=>x.Key.Contains(hover))))Invalidate();hover=next;
 }
 protected override void OnMouseDown(MouseEventArgs e){
  Focus();if(e.Button!=MouseButtons.Left)return;
  var hit=hits.Find(x=>x.Key.Contains(Logical(e.Location)));if(hit.Value!=null)hit.Value();
 }
 protected override void Dispose(bool disposing){
  if(disposing&&!closed){
   closed=true;logo.Dispose();tick.Dispose();preview.Dispose();
   foreach(var b in thumbs.Values)if(b!=null)b.Dispose();
   foreach(var f in type.Values)f.Dispose();
  }base.Dispose(disposing);
 }
}
}
