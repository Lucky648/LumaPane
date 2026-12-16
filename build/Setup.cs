using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows.Forms;
[assembly:AssemblyTitle("LumaPane Setup")]
[assembly:AssemblyVersion("2.1.0.0")]
[assembly:AssemblyCompany("Lucky648")]
class Setup {
 [STAThread] static int Main(string[] args){
  bool verify=args.Length==1&&args[0]=="--verify";
  bool cn=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="zh";
  string parent=verify?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"extract-test"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","LumaPane");
  string target=Path.GetFullPath(Path.Combine(parent,"2.1.0"));
  try{
   string prompt=cn?"为当前用户安装 LumaPane 2.1 并创建开始菜单快捷方式？":"Install LumaPane 2.1 for this user and add a Start menu shortcut?";
   if(!verify&&MessageBox.Show(prompt+"\n\n"+target,"LumaPane",MessageBoxButtons.OKCancel)!=DialogResult.OK)return 0;
   if(Directory.Exists(target))throw new IOException((cn?"目录已存在，未覆盖。":"Folder already exists. No files overwritten. ")+target);
   string stage=Path.Combine(parent,"stage-"+Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(stage);
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("portable.zip"))
   using(var zip=new ZipArchive(stream,ZipArchiveMode.Read)){
    foreach(var e in zip.Entries){
     string path=Path.GetFullPath(Path.Combine(stage,e.FullName));
     if(!path.StartsWith(stage+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new IOException();
     Directory.CreateDirectory(Path.GetDirectoryName(path));
     using(var src=e.Open())using(var dst=File.Open(path,FileMode.CreateNew,FileAccess.Write))src.CopyTo(dst);
    }
   }
   if(Directory.GetFiles(Path.Combine(stage,"assets","collection"),"*.jpg").Length!=27||!File.Exists(Path.Combine(stage,"LumaPane.exe")))throw new InvalidDataException();
   Directory.Move(stage,target);
   if(verify)return 0;
   string exe=Path.Combine(target,"LumaPane.exe");
   string link=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"LumaPane 2.1.lnk");
   if(!File.Exists(link)){
    try{
     dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
     dynamic item=shell.CreateShortcut(link);
     item.TargetPath=exe;item.WorkingDirectory=target;item.Save();
    }catch{MessageBox.Show(target,"LumaPane");}
   }
   if(MessageBox.Show(cn?"已安装，打开图库？":"Installed. Open gallery?","LumaPane",MessageBoxButtons.YesNo)==DialogResult.Yes)Process.Start(exe);
   return 0;
  }catch(Exception e){if(!verify)MessageBox.Show(e.Message,"LumaPane");return 1;}
 }
}
