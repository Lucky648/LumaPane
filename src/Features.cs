using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using Microsoft.Win32;
using System.Reflection;
[assembly:AssemblyTitle("LumaPane")]
[assembly:AssemblyVersion("2.1.0.0")]
[assembly:AssemblyCompany("Lucky648")]
[assembly:AssemblyCopyright("Copyright 2026 Lucky648")]
namespace LumaPane {
public class Tuning {public int Zoom=100,X=50,Y=50,Speed=100,Opacity=100;}
public class SourceItem {public string id,label,title,author,url;public int slot;}
static class Discover {
 public static Dictionary<string,SourceItem> Sources(){
  return new JavaScriptSerializer().Deserialize<SourceItem[]>(File.ReadAllText(Path.Combine(Storage.Root,"collections","LumaPane-Original-Collection.json"))).ToDictionary(x=>x.id);
 }
 public static string[] Roots(){
  var libraries=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  string standard=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam");
  libraries.Add(standard);
  foreach(string key in new[]{@"HKEY_CURRENT_USER\Software\Valve\Steam",@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam"}){
   try{string s=Registry.GetValue(key,key.Contains("CURRENT")?"SteamPath":"InstallPath",null) as string;
    if(!String.IsNullOrWhiteSpace(s))libraries.Add(Path.GetFullPath(s));}catch{}
  }
  foreach(var root in libraries.ToArray()){
   try{
    foreach(string row in File.ReadLines(Path.Combine(root,"steamapps","libraryfolders.vdf"))){
     var parts=row.Split('"');
     if(parts.Length>=5&&parts[1]=="path")libraries.Add(Path.GetFullPath(parts[3].Replace(@"\\",@"\")));
    }
   }catch(IOException){}catch(UnauthorizedAccessException){}
  }
  return libraries.SelectMany(d=>new[]{Path.Combine(d,@"steamapps\workshop\content\431960"),Path.Combine(d,@"steamapps\common\wallpaper_engine\projects\myprojects")}).Where(Directory.Exists).ToArray();
 }
}
static class I18n {
 public static volatile bool English;
 static Dictionary<string,string> data;
 public static void Init(string code){
  if(data==null)data=new JavaScriptSerializer().Deserialize<Dictionary<string,string>>(File.ReadAllText(Path.Combine(Storage.Root,"locales","en.json")));
  English=code=="en"||(code=="auto"&&System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName!="zh");
 }
 public static string T(string s){string v;return English&&s!=null&&data.TryGetValue(s,out v)?v:s;}
 public static string L(string cn,string en){return English?en:cn;}
}
static class Motion {
 public static void Paint(Graphics g, Rectangle box,string k,double t,double opacity){
  var state=g.Save();g.SetClip(box,System.Drawing.Drawing2D.CombineMode.Intersect);
  g.TranslateTransform(box.X,box.Y);g.ScaleTransform(box.Width/1920f,box.Height/1080f);
  bool rain=k=="rain"||k=="window",water=k=="ocean"||k=="beacon"||k=="sail"||k=="whale";
  var rng=new Random(372);
  using(var pen=new Pen(Color.White,2))using(var brush=new SolidBrush(Color.White)){
   for(int i=0;i<(rain?275:138);i++){
    double x=rng.Next(1960),y=rng.Next(1160),z=rng.NextDouble(),phase=i*2.32+t*(1.4+z);
    var col=Color.FromArgb((int)(opacity*(90+74*Math.Sin(phase))),255,244,205);
    pen.Color=brush.Color=col;
    if(rain){y=(y+t*(610+z*950))%1160-70;x=(x-y*.13+1960)%1960;g.DrawLine(pen,(float)x,(float)y,(float)x-5,(float)y+38);}
    else if(water&&i%4!=0){
     float line=(float)(725+y*.29);float px=(float)(x+16*Math.Sin(phase));
     g.DrawLine(pen,px,line,px+(float)(11+z*70),line);
    }else{
     bool sky=k=="aurora"||k=="planet"||water;
     float py=sky?(float)(y*.52):(float)((y+1160-(t*(18+z*60))%1160)%1160);
     float px=(float)(x+Math.Sin(t*.6+i)*(sky?3:35));
     float r=(float)(1+z*(sky?3:6));g.FillEllipse(brush,px,py,r,r);
    }
   }
   if(k=="aurora"||k=="planet"||k=="hiker"){
    double elapsed=t%8;
    if(elapsed<2)for(int n=0;n<48;n++){
     float x=(float)(1470-620*elapsed+5*n),y=(float)(80+242*elapsed-2*n);
     pen.Color=Color.FromArgb((int)(opacity*210*Math.Sin(elapsed*Math.PI/2)*(48-n)/48),229,246,255);g.DrawLine(pen,x,y,x+6,y-2);
    }
   }
  }
  g.Restore(state);
 }
}
partial class Gallery {
 readonly Bitmap logo=new Bitmap(Storage.Asset("logo.png"));
 Color Blend(string v){Color a=C(v);return Color.FromArgb(12+a.R/11,26+a.G/9,43+a.B/9);}
 void EnableDrop(){
  AllowDrop=true;
  DragEnter+=(s,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
  DragDrop+=(s,e)=>{string[] list=e.Data.GetData(DataFormats.FileDrop) as string[];if(list!=null)ImportPaths(list);};
 }
 internal void ImportPaths(IEnumerable<string> list){
  foreach(string f in list){
   if(Directory.Exists(f)){if(!Pref.Folders.Contains(f))Pref.Folders.Add(f);}
   else if(File.Exists(f)&&Library.Format(f)!="仅预览"&&!Pref.Files.Contains(f))Pref.Files.Add(f);
  }
  app.Save();app.Scan();MovePage(4);
 }
 void More(){
  var m=new ContextMenuStrip();
  Action<string,string,Action> add=(cn,en,doIt)=>m.Items.Add(I18n.L(cn,en),null,delegate{try{doIt();}catch(Exception ex){MessageBox.Show(this,ex.Message,"LumaPane");}});
  add("English / 简体中文","简体中文 / English",()=>{
   app.SetLanguage(I18n.English?"zh":"en");
   SendMessage(search.Handle,0x1501,new IntPtr(1),I18n.T("搜索壁纸"));Invalidate();
  });
  add("原版收藏 · 已下载","Originals on this device",()=>MovePage(9));
  add("查看原版 27 项来源","Browse 27 original credits",()=>Extras.Originals(this));
  add("导出收藏清单","Export favorites",()=>Exchange(false));
  add("导入收藏清单","Import favorites",()=>Exchange(true));
  add((Pref.Eco?"✓ ":"")+"低功耗模式",(Pref.Eco?"✓ ":"")+"Power saver",()=>{Pref.Eco=!Pref.Eco;app.Save();});
  using(var process=Process.GetCurrentProcess())m.Items.Add(I18n.L("内存占用  ","Memory  ")+(process.WorkingSet64/1048576)+" MB").Enabled=false;
  add("使用指南","Quick start",()=>Extras.Welcome(this));
  add("检查更新 · GitHub","Check releases on GitHub",()=>Process.Start(Extras.Home+"/releases/latest"));
  add("关于流光窗境","About LumaPane",()=>MessageBox.Show(this,"LumaPane  2.1.0   ·   流光窗境\n\n© 2026 Lucky648   ·   GPL-3.0-only\n星夜领航员 / Starlight Assistant   ·   2026-11-18\nDeveloped with OpenAI Codex\n\n"+Extras.Home,"LumaPane"));
  m.Closed+=delegate{BeginInvoke(new Action(m.Dispose));};m.Show(Cursor.Position);
 }
 internal static string SharedId(Art a){return a.Group=="本地"?"local:"+Path.GetFileName(a.PathName):a.Id;}
 void Exchange(bool import){
  using(FileDialog f=import?(FileDialog)new OpenFileDialog():new SaveFileDialog{FileName="LumaPane-favorites.json"}){
   f.Filter="JSON|*.json";if(f.ShowDialog(this)!=DialogResult.OK)return;
   var json=new JavaScriptSerializer();
   if(!import){File.WriteAllText(f.FileName,json.Serialize(app.Items.Where(a=>a.Playable&&Pref.Stars.Contains(a.Id)).Select(SharedId).ToArray()));return;}
   if(new FileInfo(f.FileName).Length>1048576)throw new IOException("1 MiB limit");
   var ids=json.Deserialize<string[]>(File.ReadAllText(f.FileName));
   int count=0;
   foreach(var id in ids.Distinct()){
    var matches=app.Items.Where(a=>a.Playable&&SharedId(a)==id).ToList();
    if(matches.Count==1){count++;if(!Pref.Stars.Contains(matches[0].Id))Pref.Stars.Add(matches[0].Id);}
   }
   app.Save();MovePage(2);MessageBox.Show(this,I18n.L("匹配到本机素材  ","Matched local items  ")+count+" / "+ids.Length);
  }
 }
}
static class Extras{
 public const string Home="https://github.com/Lucky648/LumaPane";
 public static void Welcome(Form f){
  MessageBox.Show(f,I18n.L("1. 选择一张壁纸，点击「应用到 Codex」，再切回 Codex。\\n2. 拖入本地图片、视频或文件夹。右上角的 … 菜单可以切换语言和管理收藏。\\n3. 关闭图库后助手留在托盘。右键托盘图标可隐藏背景或退出。","1. Select a scene, click Apply, then switch to Codex.\\n2. Drop files or folders into the gallery. Open … for language and collections.\\n3. Close the gallery to keep playing. Right-click the tray icon to hide or exit.").Replace("\\n","\n"),"LumaPane   ·   Lucky648");
 }
 public static void Originals(Form owner){
  using(var f=new Form{Text=I18n.L("原版收藏 · 双击访问原作","Originals · Double-click to open the source"),ClientSize=new Size(685,467),StartPosition=FormStartPosition.CenterParent}){
   var list=new ListBox{Dock=DockStyle.Fill,BackColor=Gallery.C("152334"),ForeColor=Color.White,Font=new Font("Microsoft YaHei UI",11),HorizontalScrollbar=true};
   var sources=Discover.Sources().Values.ToList();
   foreach(var a in sources)list.Items.Add(a.label+"   ·   "+(a.author??I18n.L("作者待核","Unconfirmed"))+"    /    "+a.title);
   list.DoubleClick+=delegate{if(list.SelectedIndex<0)return;
    var a=sources[list.SelectedIndex];
    if(Regex.IsMatch(a.id,@"^\d+$"))Process.Start("https://steamcommunity.com/sharedfiles/filedetails/?id="+a.id);
    else if(a.url.StartsWith("https://pixabay.com/"))Process.Start(a.url);};
   f.Controls.Add(list);Gallery.Dark(f);f.ShowDialog(owner);
  }
 }
 public static void Edit(Form owner,Assistant app,Art a){
  using(var f=new Form{ClientSize=new Size(417,335),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,Text=a.Name,StartPosition=FormStartPosition.CenterParent,BackColor=Gallery.C("142334"),ForeColor=Color.White,Font=new Font("Microsoft YaHei UI",10)}){
   var v=a.Style;int[] values={v.Zoom,v.X,v.Y,v.Speed,v.Opacity},min={100,0,0,25,0},max={200,100,100,200,250};
   string[] labels=I18n.English?new[]{"Zoom","Horizontal focus","Vertical focus","Motion speed","Opacity multiplier"}:new[]{"画面缩放","横向焦点","纵向焦点","动态速度","不透明度倍率"};
   var fields=new NumericUpDown[5];
   for(int i=0;i<5;i++){
    fields[i]=new NumericUpDown{Left=259,Top=22+i*48,Width=117,Minimum=min[i],Maximum=max[i],Value=values[i]};
    f.Controls.Add(fields[i]);f.Controls.Add(new Label{Left=24,Top=24+i*48,Width=218,Text=labels[i]+"   %"});
   }
   var save=new Button{Left=229,Top=272,Height=40,Width=147,BackColor=Gallery.C("83E7D4"),ForeColor=Color.Black,Text=I18n.L("保存并预览","Save"),DialogResult=DialogResult.OK};
   f.Controls.Add(save);Gallery.Dark(f);
   if(f.ShowDialog(owner)!=DialogResult.OK)return;
   v.Zoom=(int)fields[0].Value;v.X=(int)fields[1].Value;v.Y=(int)fields[2].Value;v.Speed=(int)fields[3].Value;v.Opacity=(int)fields[4].Value;
   app.P.Styles[a.Id]=v;app.Save();owner.Invalidate();
  }
 }
}
}
