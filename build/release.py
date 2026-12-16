"""Local build only. Run with Python 3.9+ on Windows x64."""
import hashlib, os, shutil, subprocess, sys
from pathlib import Path
from zipfile import ZipFile,ZIP_DEFLATED
os.chdir(Path(__file__).resolve().parents[1])
out=Path(sys.argv[1] if len(sys.argv)>1 else 'dist').resolve()
out.mkdir(exist_ok=False,parents=True)
csc=Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
def build(dest,files,*extra):
 subprocess.run([str(csc),'/nologo','/warnaserror+','/langversion:5','/platform:x64','/optimize+','/codepage:65001','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Web.Extensions.dll','/win32manifest:src/app.manifest','/win32icon:assets/logo.ico','/out:'+str(dest),*extra,*map(str,files)],check=True)
def pack(root,files,dest):
 with ZipFile(dest,'x',compression=ZIP_DEFLATED) as z:
  for p in sorted(files):
   if p.is_file():z.write(p,p.relative_to(root).as_posix())
def digest(f):return hashlib.sha256(f.read_bytes()).hexdigest()
stage=out/'portable'
stage.mkdir()
files=sorted(Path('src').glob('*.cs'))
build(stage/'LumaPane.exe',files,'/target:winexe')
for item in ['assets','collections','locales']:shutil.copytree(item,stage/item)
for item in ['LICENSE','NOTICE','THIRD_PARTY_NOTICES.md','QUICKSTART.md']:shutil.copyfile(item,stage/item)
portable=out/'LumaPane-2.1.0-win-x64.zip'
pack(stage,stage.rglob('*'),portable)
pack(stage,list((stage/'assets').rglob('*'))+[stage/'NOTICE',stage/'LICENSE'],out/'LumaPane-Wallpapers-Pack.zip')
shutil.copyfile('collections/LumaPane-Original-Collection.json',out/'LumaPane-Original-Collection.json')
setup=out/'LumaPane-2.1.0-Setup.exe'
build(setup,[Path('build/Setup.cs')],'/target:winexe','/r:System.IO.Compression.dll','/r:Microsoft.CSharp.dll','/resource:'+str(portable)+',portable.zip')
subprocess.run([str(setup),'--verify'],check=True)
def inventory(p):return {f.relative_to(p):digest(f) for f in p.rglob('*') if f.is_file()}
if inventory(stage)!=inventory(out/'extract-test/2.1.0'):raise RuntimeError('Installer mismatch')
work=out/'test'
work.mkdir()
build(work/'Checks.exe',files+sorted(Path('tests').glob('*.cs')),'/target:exe','/main:LumaPane.OverlayProbe')
subprocess.run([str(work/'Checks.exe')]+sys.argv[2:3],check=True,cwd=stage)
(out/'SHA256SUMS.txt').write_text(''.join(digest(f)+'  '+f.name+'\n' for f in sorted(out.iterdir()) if f.is_file()),encoding='ascii')
print('PASS setup extraction matches portable, checksums ready')
