using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace LumaPane {
public class Preferences {
 public string Language="auto";
 public bool Eco=false, Welcome=true;
 public Dictionary<string,Tuning> Styles=new Dictionary<string,Tuning>();
 public int Intro=5, Minutes=30, Idle=30, Typing=5, Reading=10, Away=22;
 public bool Timed=true, Shuffle=true, AutoAdd=false, Adaptive=true, OnlyStars=false;
 public string Current="", Keys=",,,,,", Filter="";
 public bool Locked=false;
 public List<string> Queue=new List<string>(), Stars=new List<string>(), Files=new List<string>(), Folders=new List<string>();
 public Dictionary<string,string> Known=new Dictionary<string,string>();
 public List<string> Recent=new List<string>();
 public bool Indexed=false;
}
static class Storage {
 public static string Root=AppDomain.CurrentDomain.BaseDirectory;
 public static string Asset(string name){return Path.Combine(Root,"assets",name);}
 public static string Data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LumaPane");
 static string Last;
 static string Config {get{return Path.Combine(Data,"settings.json");}}
 public static Preferences Load(){
  Last=File.Exists(Config)?File.ReadAllText(Config):null;
  var p=Last==null?new Preferences():new JavaScriptSerializer().Deserialize<Preferences>(Last);
  if(p==null||p.Known==null||p.Queue==null||p.Keys.Split(',').Length!=6)throw new IOException("设置文件损坏，请从 settings.bak 恢复。");
  return p;
 }
 public static void Save(Preferences p){
  string data=new JavaScriptSerializer().Serialize(p);
  if(data==Last)return;
  Directory.CreateDirectory(Data);
  PersistenceLock.Run("preferences",delegate{
   string tmp=Config+"."+Guid.NewGuid().ToString("N");
   try{
    File.WriteAllText(tmp,data,new UTF8Encoding(false));
    if((File.Exists(Config)?File.ReadAllText(Config):null)!=Last)throw new IOException("设置已被外部修改，请重新打开助手。");
    if(Last!=null)File.Replace(tmp,Config,Path.Combine(Data,"settings.bak"));else File.Move(tmp,Config);
    Last=data;
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
  });
 }
}
class Art {
 public string Id,Name,Kind,Group,PathName,Preview,Stamp;
 public int Slot=-1;
 public string Motif="",Accent="84E6D0",Original="";
 public Tuning Style=new Tuning();
 public bool Pick,Missing;
 public long Offset;
 public int Length;
 public bool Playable {get{return !Missing && Kind!="仅预览";}}
 public bool Video {get{return Kind=="视频";}}
 public Stream Open(){
  if(Length==0)return File.Open(PathName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
  using(var f=File.OpenRead(PathName)){
   f.Position=Offset;
   var b=new BinaryReader(f).ReadBytes(Length);
   if(b.Length!=Length)throw new IOException();
   return new MemoryStream(b);
  }
 }
 public Bitmap Picture(int limit){
  using(var s=Open())using(var im=Image.FromStream(s,false,false)){
   double scale=Math.Min(1,limit/(double)Math.Max(im.Width,im.Height));
   return new Bitmap(im,Math.Max(1,(int)(im.Width*scale)),Math.Max(1,(int)(im.Height*scale)));
  }
 }
}
static class Library {
 public static string[] Roots {get{return Discover.Roots();}}
 public static string Format(string path){
  switch(Path.GetExtension(path).ToLowerInvariant()){
   case ".mp4":case ".m4v":case ".mov":case ".mkv":case ".webm":case ".avi":return "视频";
   case ".png":case ".bmp":case ".jpg":case ".jpeg":return "图片";
   default:return "仅预览";
  }
 }
 static string Within(string dir,string rel){
  if(string.IsNullOrWhiteSpace(rel)||Path.IsPathRooted(rel)||rel.Contains(":"))return "";
  var path=Path.GetFullPath(Path.Combine(dir,rel));
  return path.StartsWith(dir+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)&&File.Exists(path)?path:"";
 }
 static string Str(Dictionary<string,object> o,string k){
  object val;return o.TryGetValue(k,out val)&&val is string?(string)val:"";
 }
 static string Field(BinaryReader r){
  int n=r.ReadInt32(); if(n<0||n>1024)throw new InvalidDataException();
  return Encoding.UTF8.GetString(r.ReadBytes(n));
 }
 // Only read bounded, uncompressed JPEG/PNG base images. Never run scene or web code.
 static bool Scene(Art a){
  try{
   using(var f=File.OpenRead(a.PathName))using(var r=new BinaryReader(f)){
    if(!Field(r).StartsWith("PKGV"))return false;
    int n=r.ReadInt32();if(n<=0||n>20000)return false;
    var list=new List<Tuple<uint,uint>>();
    for(int i=0;i<n;i++){
     string file=Field(r);uint offset=r.ReadUInt32(),size=r.ReadUInt32();
     if(file.EndsWith(".tex",StringComparison.OrdinalIgnoreCase)&&size>10000)list.Add(Tuple.Create(offset,size));
    }
    long start=f.Position,best=0;
    foreach(var e in list){
     long pos=start+e.Item1;if(pos+e.Item2>f.Length)continue;
     f.Position=pos;
     var h=r.ReadBytes(94);
     if(h.Length!=94||Encoding.ASCII.GetString(h,0,8)!="TEXV0005"||Encoding.ASCII.GetString(h,46,8)!="TEXB0003")continue;
     int w=BitConverter.ToInt32(h,67),height=BitConverter.ToInt32(h,71),size=BitConverter.ToInt32(h,83);
     if(w<960||height<540||w>8192||height>8192||size<1000||size>33554432||size+87>e.Item2||w*height<=best)continue;
     if(!(h[87]==255&&h[88]==216&&h[89]==255)&&!(h[87]==137&&h[88]==80&&h[89]==78&&h[90]==71))continue;
     best=w*height;a.Offset=pos+87;a.Length=size;
    }
    return best>0;
   }
  }catch{return false;}
 }
 static string[] Entries(string d,bool dirs){
  try{return dirs?Directory.GetDirectories(d):Directory.GetFiles(d);}catch{return new string[0];}
 }
 static string Stamp(string p){
  if(!File.Exists(p))return "-";
  var f=new FileInfo(p);return f.Length+"@"+f.LastWriteTimeUtc.Ticks;
 }
 public static List<Art> Scan(string[] files,string[] folders){
  var originals=Discover.Sources();
  var result=new List<Art>();
  var json=new JavaScriptSerializer();
  foreach(string root in Roots)foreach(string d in Entries(root,true)){
   try{
    string meta=Path.Combine(d,"project.json");
    if(!File.Exists(meta)||new FileInfo(meta).Length>2097152)continue;
    var o=json.Deserialize<Dictionary<string,object>>(File.ReadAllText(meta));
    string id=Path.GetFileName(d),file=Within(d,Str(o,"file")),preview=Within(d,Str(o,"preview"));
    string type=Str(o,"type").ToLowerInvariant();
    if(type=="scene")file=Within(d,"scene.pkg");
    if(file==""&&type=="video")continue;
    if(file!=""&&new FileInfo(file).Length==0)continue;
    var a=new Art{Id=id,Name=Str(o,"title").Trim(),PathName=file,Preview=preview,Group="创意工坊",Kind=Format(file), Stamp=Stamp(meta)+Stamp(file)+Stamp(preview)};
    if(a.Name=="")a.Name=id;
    if(type=="scene"&&Scene(a))a.Kind="场景底图";
    if(a.Kind=="仅预览"&&preview=="")continue;
    SourceItem reference;
    if(originals.TryGetValue(id,out reference)){a.Original=reference.url;a.Slot=reference.slot;}
    result.Add(a);
   }catch(Exception){continue;}
  }
  foreach(string f in files.Concat(folders.SelectMany(d=>Entries(d,false))).Distinct(StringComparer.OrdinalIgnoreCase)){
   try{
    if(!File.Exists(f)||Format(f)=="仅预览"||new FileInfo(f).Length==0)continue;
    result.Add(new Art{Id=f,Name=Path.GetFileNameWithoutExtension(f),PathName=f,Stamp=Stamp(f),Group="本地",Kind=Format(f)});
   }catch(IOException){}
  }
  foreach(var line in File.ReadAllLines(Storage.Asset("scenes.txt"))){
   var v=line.Split('|');if(v.Length!=7)continue;
   string file=Storage.Asset("collection/"+v[0]+".jpg");
   if(!File.Exists(file))throw new IOException("Missing LumaPane assets");
   result.Add(new Art{Id=v[0]=="27"?"classic":"lp-"+v[0],Name=I18n.English?v[2]:v[1],Kind="动态",Group=v[3],Slot=int.Parse(v[4]),Motif=v[5],Accent=v[6],PathName=file,Stamp=Stamp(file),Pick=true});
  }
  return result.OrderBy(a=>!a.Pick).GroupBy(a=>a.Id).Select(g=>g.First()).ToList();
 }
 public static void Merge(Preferences p,List<Art> list){
  var live=new HashSet<string>();
  foreach(var a in list){
   live.Add(a.Id);Tuning style;if(p.Styles.TryGetValue(a.Id,out style))a.Style=style;
   bool added=!p.Known.ContainsKey(a.Id);
   if(added){
    if(p.Indexed)p.Recent.Insert(0,a.Id);
    if((!p.Indexed&&a.Pick)||(p.Indexed&&p.AutoAdd&&a.Playable))
     if(!p.Queue.Contains(a.Id))p.Queue.Add(a.Id);
   }
   p.Known[a.Id]=a.Name;
  }
  foreach(var x in p.Known.Where(x=>!live.Contains(x.Key)))
   list.Add(new Art{Id=x.Key,Name=x.Value,Kind="已失效",Missing=true,Group="失效",Stamp="-"});
  p.Indexed=true;
 }
}
class Rotation {
 readonly Random random=new Random();
 readonly HashSet<string> played=new HashSet<string>();
 public static int Period(int h){return h<6?4:h<10?0:h<17?1:h<19?2:h<23?3:4;}
 public Art Next(List<Art> all,Preferences p,string current,int step,int hour){
  var ids=p.OnlyStars?p.Stars:p.Queue;
  var choices=all.Where(a=>a.Playable&&ids.Contains(a.Id)).OrderBy(a=>ids.IndexOf(a.Id)).ToList();
  if(choices.Count==0)return all.Find(a=>a.Id=="classic");
  if(step!=0||!p.Shuffle){
   int i=choices.FindIndex(a=>a.Id==current);
   return choices[i<0?0:(i+(step<0?-1:1)+choices.Count)%choices.Count];
  }
  if(current!="")played.Add(current);
  var free=choices.Where(a=>!played.Contains(a.Id)).ToList();
  if(free.Count==0){played.Clear();free=choices.Where(a=>a.Id!=current).ToList();}
  if(free.Count==0)return choices[0];
  var timed=free.Where(a=>a.Slot==Period(hour)).ToList();
  if(p.Timed&&timed.Count>0)free=timed;
  var selected=free[random.Next(free.Count)];played.Add(selected.Id);return selected;
 }
}
}
