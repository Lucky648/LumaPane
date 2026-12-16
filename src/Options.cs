using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
namespace LumaPane {
class Options:Form {
 static readonly Color fg=Gallery.C("E5EFF8"),bg=Gallery.C("0D1521"),accent=Gallery.C("83E7D4"),surface=Gallery.C("172536"),muted=Gallery.C("A4B9D2");
 class Toggle : CheckBox {
  public Toggle(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);Cursor=Cursors.Hand;}
  protected override void OnPaint(PaintEventArgs e){
   Graphics g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   int h=(int)(Height*.59),w=h*2,t=(Height-h)/2;
   using(var b=new SolidBrush(Checked?accent:Gallery.C("3D5166"))){
    g.FillEllipse(b,0,t,h,h);g.FillRectangle(b,h/2,t,w-h,h);g.FillEllipse(b,w-h,t,h,h);
   }
   using(var b=new SolidBrush(Checked?bg:fg))g.FillEllipse(b,Checked?w-h+3:3,t+3,h-6,h-6);
   TextRenderer.DrawText(g,Text,Font,new Rectangle(w+9,0,Width-w-9,Height),fg,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine);
   if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
  }
  protected override void OnCheckedChanged(EventArgs e){base.OnCheckedChanged(e);Invalidate();}
 }
 void Add(Control c,int x,int y,int w,int h){if(!(c is NumericUpDown)&&!(c is TextBox))c.Text=I18n.T(c.Text);c.SetBounds(x,y,w,h);Controls.Add(c);}
 void Title(string s,string detail,int y){
  Add(new Label{Text=s,ForeColor=accent,Font=new Font("Microsoft YaHei UI",16,FontStyle.Bold,GraphicsUnit.Pixel)},30,y,112,26);
  Add(new Label{Text=detail,ForeColor=muted},151,y+2,588,25);
 }
 CheckBox Check(string s,bool v,int x,int y){
  var c=new Toggle{Text=s,Checked=v,BackColor=surface,AccessibleName=s};Add(c,x,y,218,34);return c;
 }
 NumericUpDown Number(string s,int x,int y,int v,int min,int max){
  Add(new Label{Text=s,BackColor=surface,TextAlign=ContentAlignment.MiddleLeft},x,y,114,30);
  var n=new NumericUpDown{Minimum=min,Maximum=max,Value=Math.Min(max,Math.Max(min,v)),BackColor=Gallery.C("26394C"),ForeColor=accent,TextAlign=HorizontalAlignment.Center,BorderStyle=BorderStyle.None,AccessibleName=s};
  Add(n,x+112,y+5,76,28);return n;
 }
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);Gallery.Dark(this);}
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  float scale=ClientSize.Width/760f;g.ScaleTransform(scale,scale);
  using(var b=new SolidBrush(surface)){
   foreach(var r in new[]{new Rectangle(26,57,708,109),new Rectangle(26,224,708,105),new Rectangle(26,388,708,109)}){
    using(var path=Gallery.Round(r,13))g.FillPath(b,path);
   }
  }
 }
 public Options(Assistant app){
  var p=app.P;
  AutoScaleMode=AutoScaleMode.None;
  Font=new Font("Microsoft YaHei UI",14,GraphicsUnit.Pixel);BackColor=bg;ForeColor=fg;ClientSize=new Size(760,586);
  Text=I18n.T("播放设置")+"   ·   LumaPane";StartPosition=FormStartPosition.CenterParent;MinimizeBox=MaximizeBox=false;
  FormBorderStyle=FormBorderStyle.FixedDialog;DoubleBuffered=true;
  Title("画面与节奏","开场设为 0 即关闭。下排为输入、阅读和空闲时的背景不透明度。",22);
  var intro=Number("开场 / 秒",49,75,p.Intro,0,10);
  var minutes=Number("换图 / 分钟",281,75,p.Minutes,1,1440);
  var idle=Number("空闲 / 秒",513,75,p.Idle,5,600);
  var typing=Number("输入 / %",49,118,p.Typing,0,35);
  var reading=Number("阅读 / %",281,118,p.Reading,0,35);
  var away=Number("空闲 / %",513,118,p.Away,0,35);
  Title("播放偏好","开启自动加入后，新下载的可用壁纸会直接参与轮播。",189);
  var adaptive=Check("按画面亮度微调",p.Adaptive,49,238);
  var shuffle=Check("随机播放",p.Shuffle,281,238);
  var timed=Check("随机时优先匹配时段",p.Timed,513,238);
  var stars=Check("仅轮播收藏",p.OnlyStars,49,282);
  var auto=Check("新素材自动加入轮播",p.AutoAdd,281,282);
  bool startup=Startup.IsEnabled(Application.ExecutablePath);
  var login=Check("登录时启动 LumaPane",startup,513,282);
  Title("全局快捷键","Ctrl + Shift + 字母或数字，留空禁用。",353);
  var keys=p.Keys.Split(',');var edits=new TextBox[6];
  for(int i=0;i<6;i++){
   int x=49+232*(i%3),y=404+43*(i/3);
   Add(new Label{Text=Assistant.Actions[i],BackColor=surface,TextAlign=ContentAlignment.MiddleLeft},x,y,112,30);
   edits[i]=new TextBox{Text=keys[i],AccessibleName=Assistant.Actions[i],CharacterCasing=CharacterCasing.Upper,MaxLength=1,BackColor=Gallery.C("293B50"),ForeColor=fg,BorderStyle=BorderStyle.None,TextAlign=HorizontalAlignment.Center};
   Add(edits[i],x+112,y+5,76,30);
  }
  Add(new Label{Text="登录启动只运行托盘助手，Codex 保持原来的启动方式。",ForeColor=muted},26,535,450,32);
  var save=new Button{Text="保存设置",FlatStyle=FlatStyle.Flat,BackColor=accent,ForeColor=bg,Cursor=Cursors.Hand};
  save.FlatAppearance.BorderSize=0;
  Add(save,606,523,128,41);AcceptButton=save;
  var cancel=new Button{Text="取消",FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.Cancel,BackColor=surface,Cursor=Cursors.Hand};
  cancel.FlatAppearance.BorderSize=0;
  Add(cancel,487,523,104,41);CancelButton=cancel;
  var area=Screen.FromPoint(Cursor.Position).WorkingArea;
  float scale=Math.Max(.8f,Math.Min(1.2f,Math.Min((area.Width-45)/760f,(area.Height-75)/586f)));
  foreach(Control c in Controls){
   c.SetBounds((int)(c.Left*scale),(int)(c.Top*scale),(int)(c.Width*scale),(int)(c.Height*scale));
   c.Font=new Font(c.Font.FontFamily,c.Font.Size*scale,c.Font.Style,GraphicsUnit.Pixel);
  }
  ClientSize=new Size((int)(760*scale),(int)(586*scale));
  save.Click+=delegate{
   string next=string.Join(",",edits.Select(v=>v.Text.Trim()));
   string failed=app.Bind(next);
   if(failed!=""){app.Bind(p.Keys);MessageBox.Show(this,I18n.T("按键无效、重复或已被占用  ")+failed);return;}
   try{
    if(startup!=login.Checked){
     if(Startup.IsEnabled(Application.ExecutablePath)!=startup)throw new InvalidOperationException("启动项发生变化，请重新打开设置。");
     Startup.SetEnabled(Application.ExecutablePath,login.Checked);
    }
    p.Keys=next;p.Timed=timed.Checked;p.Shuffle=shuffle.Checked;p.Adaptive=adaptive.Checked;
    p.OnlyStars=stars.Checked;p.AutoAdd=auto.Checked;p.Intro=(int)intro.Value;p.Minutes=(int)minutes.Value;
    p.Idle=(int)idle.Value;p.Typing=(int)typing.Value;p.Reading=(int)reading.Value;p.Away=(int)away.Value;
    app.ResetTimer();app.Save();Close();
   }catch(Exception ex){app.Bind(p.Keys);MessageBox.Show(this,ex.Message);}
  };
 }
}
}
