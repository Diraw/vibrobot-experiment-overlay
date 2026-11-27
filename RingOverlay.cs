using System;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;
using System.Text;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Native {
 [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr l);
 public delegate IntPtr MouseProc(int code,IntPtr kind,IntPtr data);
 [StructLayout(LayoutKind.Sequential)] public struct MouseInfo {public Point Point;public uint Data,Flags,Time;public UIntPtr Extra;}
 [DllImport("user32.dll",SetLastError=true)] public static extern IntPtr SetWindowsHookEx(int type,MouseProc callback,IntPtr module,uint tid);
 [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr hook);
 [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr kind,IntPtr data);
 [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string name);
 [DllImport("user32.dll")] public static extern bool IsWindowEnabled(IntPtr h);
 [DllImport("user32.dll")] public static extern void mouse_event(uint flags,uint dx,uint dy,uint data,UIntPtr extra);
 public const int Style=-20, Transparent=0x20, Layered=0x80000, NoActivate=0x08000000;
 [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr x);
 [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
 [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h,int i);
 [DllImport("user32.dll",SetLastError=true)] public static extern int SetWindowLong(IntPtr h,int i,int x);
 [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h,IntPtr prev,int a,int b,int c,int d,uint flags);
 [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
 [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(Point p);
}
sealed class Rings : Form {
 static readonly Color Key=Color.FromArgb(255,0,255);
 public Point CenterPx {get;set;}
 public double RadiusPx;
 public Preset Spec=Preset.Default();
 public double VesselMm {get {return Spec.VesselMm;}}

 public bool Locked;
 public Action Changed;
 Point grab,saved;
 Control dragSurface;
 readonly RingInput input;
 int wheelPending;
 internal IntPtr InputHandle {get{return input.Handle;}}
 public Rings(Point c,double r) {
  CenterPx=c; RadiusPx=r;
  AutoScaleMode=AutoScaleMode.None; FormBorderStyle=FormBorderStyle.None;
  ShowInTaskbar=false; TopMost=true; StartPosition=FormStartPosition.Manual;
  BackColor=Key; TransparencyKey=Key; DoubleBuffered=true;
  Opacity=1;input=new RingInput(this);UpdateGeometry();
 }
 protected override bool ShowWithoutActivation { get { return true; } }
 public static double RingRadius(double outer,double vessel,double mm) { return outer*2*mm/vessel; }
 public void UpdateGeometry() {
  int half=(int)Math.Ceiling(RadiusPx)+25;
  Bounds=new Rectangle(CenterPx.X-half,CenterPx.Y-half,2*half+1,2*half+1);
  input.Follow(this);
  Invalidate();
 }
 void SyncInput(){
  if(input==null||input.IsDisposed)return;
  if(Visible&&!Locked){if(!input.Visible)input.Show(this);}
  else{EndDrag();input.Hide();}
 }
 protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);SyncInput();}
 protected override void Dispose(bool disposing){
  if(disposing&&input!=null&&!input.IsDisposed)input.Dispose();
  base.Dispose(disposing);
 }
 public void Lock(bool value) {
  Locked=value;wheelPending=0;SyncInput();
  int x=Native.GetWindowLong(Handle,Native.Style);
  x=Locked?(x|Native.Transparent|Native.Layered|Native.NoActivate):(x&~(Native.Transparent|Native.NoActivate));
  Native.SetWindowLong(Handle,Native.Style,x);
  Native.SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x37);
  Invalidate();
 }
 protected override void WndProc(ref Message m) {
  if(m.Msg==0x84 && Locked){m.Result=new IntPtr(-1);return;}
  if(m.Msg==0x02E0){UpdateGeometry();m.Result=IntPtr.Zero;return;}
  base.WndProc(ref m);
 }
 protected override void OnPaint(PaintEventArgs e) {
  base.OnPaint(e);
  Graphics g=e.Graphics; g.SmoothingMode=SmoothingMode.None;
  float x=ClientSize.Width/2f-.5f,y=ClientSize.Height/2f-.5f;
  using(Pen dark=new Pen(Color.FromArgb(20,26,34),4)) {
   if(!Locked || Spec.Outline) Stroke(g,x,y,(float)RadiusPx,Color.FromArgb(88,234,255),dark);
   if(Spec.Inner) for(int n=0;n<Spec.Rings.Count;n++) {
    var item=Spec.Rings[n];
    float r=(float)Spec.ReferenceRadiusPx(RadiusPx,item);
    if(r>=RadiusPx-.5 || r<2) continue;
    Color color=Palette.Parse(item.Color);
    Stroke(g,x,y,r,color,dark);
    if(Spec.Labels && r>21) {
     float a=(float)(-.98+(n%7)*.19);
     float tx=x+r*(float)Math.Cos(a)+2,ty=y+r*(float)Math.Sin(a)-8;
     string label=item.Label.Length>0?item.Label:item.Value.ToString("0.###",CultureInfo.InvariantCulture)+item.Unit;
     TextRenderer.DrawText(g,label,Font,new Point((int)tx,(int)ty),color,Color.FromArgb(20,26,34),TextFormatFlags.NoPadding|TextFormatFlags.SingleLine);
    }
   }
  }
  if(!Locked) {
   using(Pen p=new Pen(Color.FromArgb(88,234,255),2)) {
    g.DrawLine(p,x-9,y,x+9,y);g.DrawLine(p,x,y-9,x,y+9);
    g.DrawEllipse(p,x-4,y-4,8,8);
   }
  }
 }
 static void Stroke(Graphics g,float x,float y,float r,Color c,Pen dark) {
  g.DrawEllipse(dark,x-r,y-r,2*r,2*r);
  using(Pen pp=new Pen(c,2))g.DrawEllipse(pp,x-r,y-r,2*r,2*r);
 }
 internal void BeginDrag(Control surface,Point screen){
  if(Locked||!Visible)return;
  grab=screen;saved=CenterPx;dragSurface=surface;surface.Capture=true;
 }
 internal void DragFrom(Control surface,Point screen){
  if(dragSurface!=surface||!surface.Capture||Locked)return;
  CenterPx=new Point(Math.Max(-50000,Math.Min(50000,saved.X+screen.X-grab.X)),
                     Math.Max(-50000,Math.Min(50000,saved.Y+screen.Y-grab.Y)));
  UpdateGeometry();if(Changed!=null)Changed();
 }
 internal void EndDrag(){
  var surface=dragSurface;dragSurface=null;
  if(surface!=null&&surface.Capture)surface.Capture=false;
 }
 internal void LostCapture(Control surface){if(dragSurface==surface&&!surface.Capture)dragSurface=null;}
 protected override void OnMouseDown(MouseEventArgs e){
  if(e.Button==MouseButtons.Left){Activate();BeginDrag(this,PointToScreen(e.Location));}
 }
 protected override void OnMouseMove(MouseEventArgs e){DragFrom(this,PointToScreen(e.Location));}
 protected override void OnMouseUp(MouseEventArgs e){if(e.Button==MouseButtons.Left)EndDrag();}
 protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);LostCapture(this);}
 internal bool AcceptsWheelAt(Point p){
  if(Locked||!Visible||!IsHandleCreated)return false;
  IntPtr hit=Native.WindowFromPoint(p);
  return hit==Handle||(input.Visible&&hit==input.Handle);
 }
 internal bool Nudge(Keys keyData) {
  if(Locked||!Visible)return false;
  Keys mods=keyData&Keys.Modifiers;
  if(mods!=Keys.None&&mods!=Keys.Shift)return false;
  int step=mods==Keys.Shift?1:5,dx=0,dy=0;
  switch(keyData&Keys.KeyCode){
   case Keys.Left:dx=-step;break;case Keys.Right:dx=step;break;
   case Keys.Up:dy=-step;break;case Keys.Down:dy=step;break;
   default:return false;
  }
  CenterPx=new Point(Math.Max(-50000,Math.Min(50000,CenterPx.X+dx)),Math.Max(-50000,Math.Min(50000,CenterPx.Y+dy)));
  UpdateGeometry();if(Changed!=null)Changed();return true;
 }
 protected override bool ProcessCmdKey(ref Message msg,Keys keyData){
  return Nudge(keyData)||base.ProcessCmdKey(ref msg,keyData);
 }
 internal bool ResizeFromWheel(int delta,bool fine){
  if(Locked||!Visible||delta==0)return false;
  wheelPending+=delta;int notches=wheelPending/120;wheelPending%=120;
  if(notches!=0){
   RadiusPx=Math.Max(35,Math.Min(4800,RadiusPx+notches*(fine?1:5)));
   UpdateGeometry();if(Changed!=null)Changed();
  }
  return true;
 }
 protected override void OnMouseWheel(MouseEventArgs e){ResizeFromWheel(e.Delta,(ModifierKeys&Keys.Shift)!=0);}
}
// A faint, circular input surface catches otherwise transparent pixels only while editing.
sealed class RingInput : Form {
 readonly Rings rings;
 double lastRadius=-1;
 public RingInput(Rings owner){
  rings=owner;AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;
  ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;TopMost=true;
  BackColor=Color.Black;Opacity=.015;Cursor=Cursors.SizeAll;
 }
 protected override bool ShowWithoutActivation {get{return true;}}
 public void Follow(Rings owner){
  int r=(int)Math.Ceiling(owner.RadiusPx);
  Bounds=new Rectangle(owner.CenterPx.X-r,owner.CenterPx.Y-r,2*r+1,2*r+1);
  if(lastRadius==owner.RadiusPx)return;
  lastRadius=owner.RadiusPx;
  float offset=(float)(r-owner.RadiusPx),d=(float)(2*owner.RadiusPx+1);
  var previous=Region;
  using(var circle=new GraphicsPath()){
   circle.AddEllipse(offset,offset,d,d);Region=new Region(circle);
  }
  if(previous!=null)previous.Dispose();
 }
 protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left)rings.BeginDrag(this,PointToScreen(e.Location));}
 protected override void OnMouseMove(MouseEventArgs e){rings.DragFrom(this,PointToScreen(e.Location));}
 protected override void OnMouseUp(MouseEventArgs e){if(e.Button==MouseButtons.Left)rings.EndDrag();}
 protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);rings.LostCapture(this);}
 protected override void OnMouseWheel(MouseEventArgs e){rings.ResizeFromWheel(e.Delta,(ModifierKeys&Keys.Shift)!=0);}
 protected override bool ProcessCmdKey(ref Message m,Keys key){return rings.Nudge(key)||base.ProcessCmdKey(ref m,key);}
 protected override void WndProc(ref Message m){if(m.Msg==0x02E0){m.Result=IntPtr.Zero;return;}base.WndProc(ref m);}
}

static class Palette {
 public static readonly string[] Colors={"#FEE05E","#4BEAA9","#FF9758","#CF9FFF","#7DBDFF","#F3AABC"};
 public static Color Parse(string s){
  int rgb;
  if(s==null||s.Length!=7||s[0]!='#'||!int.TryParse(s.Substring(1),NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out rgb)||rgb==0xff00ff)
   throw new FormatException("颜色须为 #RRGGBB，不能使用透明键色 #FF00FF。");
  return Color.FromArgb((rgb>>16)&255,(rgb>>8)&255,rgb&255);
 }
}
public sealed class RingItem {
 public double Value {get;set;}
 public string Unit {get;set;}
 public string Label {get;set;}
 public string Color {get;set;}
 public double Mm(double particle){return Value*(Unit=="d"?particle:1);}
}
public sealed class Preset {
 public int Version {get;set;}
 public double VesselMm {get;set;}
 public double ParticleMm {get;set;}
 public double ParticlePx {get;set;}
 // Version 1 is a physical preset. Version 2 depends on the preview scale.
 internal bool UsesPixelDiameter {get{return Version==2;}}
 internal double ReferenceRadiusPx(double outer,RingItem ring){
  if(ring.Unit=="d"&&UsesPixelDiameter)return ring.Value*ParticlePx;
  return 2*outer*ring.Mm(ParticleMm)/VesselMm;
 }
 public bool Outline {get;set;}
 public bool Labels {get;set;}
 public bool Inner {get;set;}
 public List<RingItem> Rings {get;set;}
 public static Preset Default(){
  var p=new Preset{Version=1,VesselMm=400,ParticleMm=14,Outline=true,Labels=true,Inner=true,Rings=new List<RingItem>()};
  for(int i=0;i<4;i++)p.Rings.Add(new RingItem{Value=i+3,Unit="d",Label="",Color=Palette.Colors[i]});
  return p;
 }
 public void Validate() {
  if((Version!=1&&Version!=2)||(Version==2&&!(ParticlePx>=.01&&ParticlePx<=9600))||!(VesselMm>=1&&VesselMm<=5000)||!(ParticleMm>=0.01&&ParticleMm<=500)||Rings==null||Rings.Count>16)
   throw new FormatException("预设版本或尺寸不支持，最多 16 条参考圈。");
  foreach(var r in Rings) {
   if(r==null||!(r.Unit=="d"||r.Unit=="mm")||!(r.Value>0&&r.Value<=5000)||r.Label==null||r.Label.Length>24||r.Label.Any(char.IsControl))
    throw new FormatException("参考圈的半径必须大于 0，单位用 d 或 mm，标签最多 24 字。");
   Palette.Parse(r.Color);
  }
 }
 static JavaScriptSerializer Serializer(){return new JavaScriptSerializer{MaxJsonLength=65536,RecursionLimit=20};}
 public static Preset LoadFile(string file) {
  using(var fs=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read))
  using(var reader=new StreamReader(fs,new UTF8Encoding(false,true),true)) {
   if(fs.Length>65536)throw new FormatException("预设文件过大。");
   var p=Serializer().Deserialize<Preset>(reader.ReadToEnd());if(p==null)throw new FormatException("预设为空。");
   p.Validate();return p;
  }
 }
 public void SaveFile(string file){Validate();File.WriteAllText(file,Serializer().Serialize(this),new UTF8Encoding(false));}
}
sealed class CircleFit {
 public double X,Y,R,Rms,Max;
 public static bool Try(IList<Point> pts,out CircleFit result,out string error){
  result=null;error="";
  if(pts.Count<4){error="至少点 4 个不同位置，尽量分布在一整圈。";return false;}
  double mx=pts.Average(p=>(double)p.X),my=pts.Average(p=>(double)p.Y);
  double xx=0,yy=0,xy=0,bx=0,by=0;
  foreach(var p in pts){double x=p.X-mx,y=p.Y-my,q=x*x+y*y;xx+=x*x;yy+=y*y;xy+=x*y;bx+=x*q/2;by+=y*q/2;}
  double det=xx*yy-xy*xy;
  if(!(det>1e-5*(xx+yy)*(xx+yy))){error="选点太集中，请沿内壁四周取点。";return false;}
  double cx=mx+(bx*yy-by*xy)/det,cy=my+(by*xx-bx*xy)/det;
  var distances=pts.Select(p=>Math.Sqrt((p.X-cx)*(p.X-cx)+(p.Y-cy)*(p.Y-cy))).ToArray();
  double r=distances.Average();
  var angles=pts.Select(p=>Math.Atan2(p.Y-cy,p.X-cx)).OrderBy(v=>v).ToArray();
  double gap=angles[0]+2*Math.PI-angles[angles.Length-1];
  for(int i=1;i<angles.Length;i++)gap=Math.Max(gap,angles[i]-angles[i-1]);
  if(gap>Math.PI*.98){error="选点没有覆盖圆的四周。补点，或右键撤销后重选。";return false;}
  if(!(r>=35&&r<=4800)){error="拟合圆太小或太大，检查画面缩放和内壁选点。";return false;}
  double rms=Math.Sqrt(distances.Average(d=>(d-r)*(d-r))),max=distances.Max(d=>Math.Abs(d-r));
  if(rms>Math.Max(2.5,r*.012)||max>Math.Max(5,r*.025)){
   error=String.Format("这些点对不上同一个圆（平均偏差约 {0:0.0} px）。请核对内壁、透视和预览拉伸。",rms);return false;
  }
  result=new CircleFit{X=cx,Y=cy,R=r,Rms=rms,Max=max};return true;
 }
}
sealed class FitWindow:Form {
 readonly List<Point> points=new List<Point>();
 readonly Label help;
 public CircleFit Fit;
 public FitWindow(Rectangle bounds){
  FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;Bounds=bounds;
  ShowInTaskbar=false;TopMost=true;Opacity=.22;BackColor=Color.FromArgb(8,14,21);DoubleBuffered=true;
  Cursor=Cursors.Cross;KeyPreview=true;
  help=new Label{Location=new Point(18,18),AutoSize=true,ForeColor=Color.White,Font=new Font("Microsoft YaHei UI",16,FontStyle.Bold)};
  Controls.Add(help);UpdateHint("");
 }
 void UpdateHint(string issue){
  help.Text="沿容器内壁分散点选 4–12 点   •   Enter 拟合   •   右键撤销   •   Esc 取消\n"
   +"已选 "+points.Count+" 点。"+issue;Invalidate();
 }
 internal void SelectPoint(Point point) {
  if(points.Count>=12){UpdateHint("已达到 12 点。");return;}
  if(points.Any(p=>Math.Abs(p.X-point.X)<4&&Math.Abs(p.Y-point.Y)<4)){UpdateHint("请选不同位置。");return;}
  points.Add(point);UpdateHint("");
 }
 internal void ConfirmFit(){
  string issue;CircleFit fit;
  if(!CircleFit.Try(points,out fit,out issue)){UpdateHint(issue);return;}
  Fit=fit;DialogResult=DialogResult.OK;Close();
 }
 protected override void OnMouseDown(MouseEventArgs e){
  if(e.Button==MouseButtons.Left)SelectPoint(PointToScreen(e.Location));
  if(e.Button==MouseButtons.Right&&points.Count>0){points.RemoveAt(points.Count-1);UpdateHint("");}
  base.OnMouseDown(e);
 }
 protected override bool ProcessCmdKey(ref Message m,Keys key){
  if(key==Keys.Escape){DialogResult=DialogResult.Cancel;Close();return true;}
  if(key==Keys.Enter){ConfirmFit();return true;}
  return base.ProcessCmdKey(ref m,key);
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);
  foreach(var p in points){Point q=PointToClient(p);using(var pen=new Pen(Color.White,3)){e.Graphics.DrawEllipse(pen,q.X-7,q.Y-7,14,14);e.Graphics.DrawLine(pen,q.X-12,q.Y,q.X+12,q.Y);e.Graphics.DrawLine(pen,q.X,q.Y-12,q.X,q.Y+12);}}
 }
}
sealed class RingEditor:Form {
 readonly DataGridView grid;
 public List<RingItem> Output;
 internal DataGridView Grid {get{return grid;}}
 public RingEditor(Preset p){
  Text="编辑参考圈";StartPosition=FormStartPosition.CenterParent;MinimumSize=new Size(485,310);ClientSize=new Size(545,360);
  AutoScaleMode=AutoScaleMode.Dpi;Font=new Font("Microsoft YaHei UI",9);
  grid=new DataGridView{Dock=DockStyle.Fill,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,RowHeadersVisible=false};
  grid.Columns.Add("radius","半径");
  var unit=new DataGridViewComboBoxColumn{HeaderText="单位"};unit.Items.AddRange("d","mm");grid.Columns.Add(unit);
  grid.Columns.Add("label","标签（选填）");grid.Columns.Add("color","颜色");
  float[] weights={19,17,31,33};
  for(int i=0;i<4;i++)grid.Columns[i].FillWeight=weights[i];
  grid.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.AutoSize;
  grid.ColumnHeadersDefaultCellStyle.WrapMode=DataGridViewTriState.True;
  foreach(DataGridViewColumn col in grid.Columns)col.SortMode=DataGridViewColumnSortMode.NotSortable;
  grid.Columns[3].HeaderCell.ToolTipText="双击颜色格打开选色，也可直接输入 #RRGGBB。";
  foreach(var r in p.Rings)grid.Rows.Add(r.Value,r.Unit,r.Label,r.Color);
  grid.CellDoubleClick+=delegate(object sender,DataGridViewCellEventArgs e){
   if(e.RowIndex<0||e.ColumnIndex!=3)return;
   var cell=grid.Rows[e.RowIndex].Cells[3];grid.CancelEdit();
   using(var picker=new ColorDialog{FullOpen=true}) {
    try{picker.Color=Palette.Parse(Convert.ToString(cell.Value));}catch(FormatException){}
    if(picker.ShowDialog(this)==DialogResult.OK)cell.Value=String.Format("#{0:X2}{1:X2}{2:X2}",picker.Color.R,picker.Color.G,picker.Color.B);
   }
  };
  var actions=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=44,Padding=new Padding(5),WrapContents=false};
  var add=new Button{Text="添加参考圈",AutoSize=true};var remove=new Button{Text="删除当前行",AutoSize=true};
  var ok=new Button{Text="应用",AutoSize=true};var cancel=new Button{Text="取消",AutoSize=true,DialogResult=DialogResult.Cancel};
  add.Click+=delegate{if(grid.Rows.Count<16){int i=grid.Rows.Add(1,"d","",Palette.Colors[grid.Rows.Count%Palette.Colors.Length]);grid.CurrentCell=grid.Rows[i].Cells[0];}};
  remove.Click+=delegate{if(grid.CurrentCell!=null)grid.Rows.RemoveAt(grid.CurrentCell.RowIndex);};
  ok.Click+=delegate{
   grid.EndEdit();
   try{
    var items=new List<RingItem>();
    foreach(DataGridViewRow row in grid.Rows){
     double v;string raw=Convert.ToString(row.Cells[0].Value);
     if(!Double.TryParse(raw,NumberStyles.Float,CultureInfo.CurrentCulture,out v)&&!Double.TryParse(raw,NumberStyles.Float,CultureInfo.InvariantCulture,out v))
      throw new FormatException("第 "+(row.Index+1)+" 行的半径不是数字。");
     items.Add(new RingItem{Value=v,Unit=Convert.ToString(row.Cells[1].Value),Label=Convert.ToString(row.Cells[2].Value).Trim(),Color=Convert.ToString(row.Cells[3].Value).Trim()});
    }
    var test=Preset.Default();test.Rings=items;test.Validate();Output=items;DialogResult=DialogResult.OK;Close();
   }catch(FormatException ex){MessageBox.Show(this,ex.Message,"无法应用",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
  };
  actions.Controls.AddRange(new Control[]{add,remove,ok,cancel});
  var colorHint=new Label{Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(8,6,8,6),Text="双击颜色格选色，也可直接输入 #RRGGBB。"};
  Controls.Add(grid);Controls.Add(actions);Controls.Add(colorHint);CancelButton=cancel;
 }
}
sealed class PanelForm : Form {
 internal readonly Rings rings;
 readonly NumericUpDown vessel,particle, particlePx,diameter,cx,cy;
 readonly RadioButton unitMm,unitPx;
 readonly Label particleLabel;
 bool pixelDraft;
 readonly CheckBox outer,labels,inner;
 readonly Label hint,state;
 internal readonly Panel scroll;
 internal readonly TableLayoutPanel stack;
 readonly Button lockButton,toggle,fitButton;
 bool reading,hot1,hot2,fitting;
 IntPtr wheelHook;
 readonly Native.MouseProc wheelProc;
 string fitNote="";
 NumericUpDown Number(decimal value,decimal min,decimal max,int decimals){
  return new NumericUpDown{Minimum=min,Maximum=max,Value=value,DecimalPlaces=decimals,Increment=decimals==0?1:.1m,Width=112,TextAlign=HorizontalAlignment.Right};
 }
 Label Row(TableLayoutPanel t,string name,Control value){
  int row=t.RowCount++;t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
  var label=new Label{Text=name,AutoSize=true,Anchor=AnchorStyles.Left,Margin=new Padding(4,4,8,4)};
  t.Controls.Add(label,0,row);
  t.Controls.Add(value,1,row);
  return label;
 }
 void FullRow(TableLayoutPanel t,Control c){int i=t.RowCount++;t.RowStyles.Add(new RowStyle(SizeType.AutoSize));t.Controls.Add(c,0,i);t.SetColumnSpan(c,2);}
 Button ButtonFor(string label,Action call){var b=new Button{Text=label,AutoSize=true};b.Click+=delegate{call();};return b;}
 FlowLayoutPanel Buttons(params Control[] controls){var p=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill,WrapContents=false};p.Controls.AddRange(controls);return p;}
 public PanelForm(){
  Text="实验画面标尺 · 2.3.1";AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new SizeF(96,96);
  Font=new Font("Microsoft YaHei UI",9f);ClientSize=new Size(515,528);
  MinimumSize=new Size(445,445);StartPosition=FormStartPosition.Manual;
  var wa=Screen.FromPoint(Cursor.Position).WorkingArea;
  Location=new Point(wa.Left+18,wa.Top+22);
  rings=new Rings(new Point(wa.Left+wa.Width*2/3,wa.Top+wa.Height/2),Math.Min(300,wa.Height*.34));
  vessel=Number(400,1,5000,3);particle=Number(14,.01m,500,3);
  particlePx=Number(42,.01m,9600,2);particlePx.Visible=false;
  particlePx.Name="particlePixels";
  particlePx.AccessibleName="当前预览上的颗粒直径（屏幕像素）";
  particle.Location=particlePx.Location=Point.Empty;
  var particleInputs=new Panel{Width=particle.Width,Height=Math.Max(particle.Height,particlePx.Height)+2,Anchor=AnchorStyles.Left};
  particleInputs.Controls.Add(particle);particleInputs.Controls.Add(particlePx);
  unitMm=new RadioButton{Text="毫米",Name="particleUnitMm",AutoSize=true,Checked=true,Anchor=AnchorStyles.Left};
  unitPx=new RadioButton{Text="像素",Name="particleUnitPx",AutoSize=true,Anchor=AnchorStyles.Left};
  unitMm.AccessibleName="按真实毫米粒径";
  unitPx.AccessibleName="按屏幕像素粒径";
  var unitOptions=new TableLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,
   ColumnCount=2,RowCount=1,Anchor=AnchorStyles.Left,Margin=new Padding(0)};
  unitOptions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
  unitOptions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
  unitOptions.Controls.Add(unitMm,0,0);unitOptions.Controls.Add(unitPx,1,0);
  diameter=Number(Math.Round((decimal)rings.RadiusPx*2,1),70,9600,1);
  cx=Number(rings.CenterPx.X,-50000,50000,0);cy=Number(rings.CenterPx.Y,-50000,50000,0);
  outer=new CheckBox{Text="显示外圈",Checked=true,AutoSize=true};
  inner=new CheckBox{Text="显示参考圈",Checked=true,AutoSize=true};
  labels=new CheckBox{Text="显示标签",Checked=true,AutoSize=true};
  scroll=new Panel{Dock=DockStyle.Fill,AutoScroll=true};
  stack=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,
   ColumnCount=2,Padding=new Padding(12,8,12,8),GrowStyle=TableLayoutPanelGrowStyle.AddRows};
  stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,62));stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,38));
  Row(stack,"容器真实内径 (mm)",vessel);Row(stack,"粒径单位",unitOptions);
  particleLabel=Row(stack,"参考粒径 d (mm)",particleInputs);
  Row(stack,"外圈屏幕直径 (px)",diameter);Row(stack,"圆心屏幕 X (px)",cx);Row(stack,"圆心屏幕 Y (px)",cy);
  FullRow(stack,Buttons(outer,inner,labels));
  fitButton=ButtonFor("点选拟合",FitOverlay);lockButton=ButtonFor("锁定并点穿",delegate{SetLock(!rings.Locked);});
  toggle=ButtonFor("隐藏叠圈",Toggle);
  FullRow(stack,Buttons(fitButton,lockButton,toggle));
  FullRow(stack,Buttons(ButtonFor("编辑参考圈",EditRings),ButtonFor("导入预设",ImportPreset),ButtonFor("导出预设",ExportPreset)));
  state=new Label{AutoSize=true,ForeColor=Color.FromArgb(0,83,101),Margin=new Padding(4,7,4,4),MaximumSize=new Size(428,0)};
  hint=new Label{Text="方向键移动 5 px；Shift + 方向键微调 1 px。\n叠圈内可拖动；滚轮缩放，Shift + 滚轮微调。\n预览移动或缩放后，请重新对齐。",AutoSize=true,Margin=new Padding(4,6,4,4)};
  FullRow(stack,state);FullRow(stack,hint);scroll.Controls.Add(stack);Controls.Add(scroll);
  scroll.SizeChanged+=delegate{WrapText();};
  scroll.Layout+=delegate{WrapText();};
  rings.Changed=delegate{fitNote="";ReadGeometry();};
  wheelProc=MouseWheelHook;
  rings.VisibleChanged+=delegate{SyncWheel();};
  EnabledChanged+=delegate{SyncWheel();};
  foreach(var n in new[]{vessel,particle,particlePx})n.ValueChanged+=delegate{Apply();};
  unitPx.CheckedChanged+=delegate{
   if(reading)return;
   bool pixels=unitPx.Checked;
   reading=true;
   if(pixels&&!pixelDraft){
    decimal initial=Math.Round((decimal)(2*rings.RadiusPx*(double)particle.Value/(double)vessel.Value),2);
    particlePx.Value=Math.Min(particlePx.Maximum,Math.Max(particlePx.Minimum,initial));
    pixelDraft=true;
   }
   SetDiameterControls(pixels);reading=false;Apply();
  };
  foreach(var n in new[]{diameter,cx,cy})n.ValueChanged+=delegate{if(!reading)fitNote="";Apply();};
  foreach(var c in new[]{outer,inner,labels})c.CheckedChanged+=delegate{Apply();};
 }
 bool wrapping;
 void WrapText(){
  if(wrapping)return;
  int w=Math.Max(245,scroll.ClientSize.Width-stack.Padding.Horizontal-SystemInformation.VerticalScrollBarWidth-12);
  if(state.MaximumSize.Width==w&&hint.MaximumSize.Width==w)return;
  wrapping=true;
  try{state.MaximumSize=hint.MaximumSize=new Size(w,0);}finally{wrapping=false;}
 }
 protected override bool ProcessCmdKey(ref Message msg,Keys keyData){
  if(rings!=null&&!fitting&&rings.Nudge(keyData))return true;
  return base.ProcessCmdKey(ref msg,keyData);
 }
 protected override void OnShown(EventArgs e){
  base.OnShown(e);WrapText();rings.Show();Activate();
  hot1=Native.RegisterHotKey(Handle,71,3|0x4000,0x77);hot2=Native.RegisterHotKey(Handle,72,3|0x4000,0x78);State();
 }
 void SyncWheel(){
  bool active=Enabled&&!fitting&&rings.Visible&&!rings.Locked;
  if(active&&wheelHook==IntPtr.Zero)
   wheelHook=Native.SetWindowsHookEx(14,wheelProc,Native.GetModuleHandle(null),0);
  else if(!active)StopWheel();
 }
 void StopWheel(){
  if(wheelHook!=IntPtr.Zero){Native.UnhookWindowsHookEx(wheelHook);wheelHook=IntPtr.Zero;}
 }
 internal bool RouteWheel(Point pt,IntPtr foreground){
  return Enabled&&Native.IsWindowEnabled(Handle)&&!fitting&&rings.Visible&&!rings.Locked&&
   (foreground==Handle||rings.AcceptsWheelAt(pt));
 }
 IntPtr MouseWheelHook(int code,IntPtr kind,IntPtr data){
  if(code>=0&&kind.ToInt64()==0x20A){
   var m=(Native.MouseInfo)Marshal.PtrToStructure(data,typeof(Native.MouseInfo));
   if(RouteWheel(m.Point,Native.GetForegroundWindow())){
    int delta=(short)(m.Data>>16);bool fine=(ModifierKeys&Keys.Shift)!=0;
    if(delta!=0){BeginInvoke(new Action(delegate{if(Enabled&&!fitting)rings.ResizeFromWheel(delta,fine);}));return new IntPtr(1);}
   }
  }
  return Native.CallNextHookEx(wheelHook,code,kind,data);
 }
 protected override void OnMouseWheel(MouseEventArgs e){
  if(!fitting&&Enabled&&rings.ResizeFromWheel(e.Delta,(ModifierKeys&Keys.Shift)!=0))return;
  base.OnMouseWheel(e);
 }
 void ReadGeometry(){
  reading=true;diameter.Value=Math.Round((decimal)(2*rings.RadiusPx),1);
  cx.Value=rings.CenterPx.X;cy.Value=rings.CenterPx.Y;reading=false;State();
 }
 void SetDiameterControls(bool pixels){
  particle.Visible=!pixels;particlePx.Visible=pixels;
  particleLabel.Text=pixels?"参考粒径 d (px)":"参考粒径 d (mm)";
 }
 void Apply(){
  if(reading)return;
  rings.Spec.VesselMm=(double)vessel.Value;rings.Spec.ParticleMm=(double)particle.Value;
  rings.Spec.Version=unitPx.Checked?2:1;
  rings.Spec.ParticlePx=rings.Spec.UsesPixelDiameter?(double)particlePx.Value:0.0;
  rings.Spec.Outline=outer.Checked;rings.Spec.Labels=labels.Checked;rings.Spec.Inner=inner.Checked;
  double r=(double)diameter.Value/2;var c=new Point((int)cx.Value,(int)cy.Value);
  if(c!=rings.CenterPx||Math.Abs(r-rings.RadiusPx)>.026){rings.RadiusPx=r;rings.CenterPx=c;rings.UpdateGeometry();}else rings.Invalidate();
  State();
 }
 void State(){
  bool px=rings.Spec.UsesPixelDiameter;
  state.Text=String.Format("{0:0.00} px/mm · {1} 条参考圈",2*rings.RadiusPx/rings.VesselMm,rings.Spec.Rings.Count)
   +(px?String.Format(" · d = {0:0.##} px",rings.Spec.ParticlePx):"")
   +(hot1&&hot2?"\nCtrl+Alt+F8 锁定 / F9 显隐":"\n热键不可用时请用按钮");
  if(fitNote.Length>0)state.Text+="\n"+fitNote;
  hint.Text="可拖动叠圈、方向键移动、滚轮缩放；Shift 微调。\n"+(px?"预览缩放后，请重新对齐、重测 d。":"预览移动或缩放后，请重新对齐。");

  int outside=rings.Spec.Rings.Count(r=>rings.Spec.ReferenceRadiusPx(rings.RadiusPx,r)>=rings.RadiusPx-.5);
  if(outside>0)state.Text+="\n"+outside+" 条参考圈达到或超过容器半径，未显示。";
 }
 internal void SetLock(bool value){
  if(fitting)return;
  rings.Lock(value);SyncWheel();
  foreach(var n in new[]{diameter,cx,cy})n.Enabled=!value;
  fitButton.Enabled=!value;
  lockButton.Text=value?"解锁以调整":"锁定并点穿";
 }
 void Toggle(){if(fitting)return;if(rings.Visible){rings.Hide();toggle.Text="显示叠圈";}else{rings.Show();toggle.Text="隐藏叠圈";}}
 internal void SetPreset(Preset p){
  p.Validate();reading=true;rings.Spec=p;
  vessel.Value=(decimal)p.VesselMm;particle.Value=(decimal)p.ParticleMm;
  pixelDraft=p.UsesPixelDiameter;
  if(pixelDraft)particlePx.Value=(decimal)p.ParticlePx;
  if(pixelDraft)unitPx.Checked=true;else unitMm.Checked=true;
  SetDiameterControls(pixelDraft);
  outer.Checked=p.Outline;inner.Checked=p.Inner;labels.Checked=p.Labels;
  reading=false;
  if(rings.Locked)SetLock(false);
  fitNote=p.UsesPixelDiameter?"已导入像素预设；请重新对齐外圈并核对预览上的 d。":"已导入物理参数；请重新对齐外圈。";rings.Invalidate();State();
 }
 void EditRings(){
  using(var dialog=new RingEditor(rings.Spec))if(dialog.ShowDialog(this)==DialogResult.OK){rings.Spec.Rings=dialog.Output;rings.Invalidate();State();}
 }
 void ImportPreset(){
  using(var d=new OpenFileDialog{Filter="标尺预设 (*.json)|*.json",CheckFileExists=true,RestoreDirectory=true})
   if(d.ShowDialog(this)==DialogResult.OK)try{SetPreset(Preset.LoadFile(d.FileName));}catch(Exception ex){ShowError("无法导入预设",ex);}
 }
 void ExportPreset(){
  using(var d=new SaveFileDialog{Filter="标尺预设 (*.json)|*.json",FileName="Overlay-preset.json",DefaultExt="json",RestoreDirectory=true})
   if(d.ShowDialog(this)==DialogResult.OK)try{rings.Spec.SaveFile(d.FileName);}catch(Exception ex){ShowError("无法导出预设",ex);}
 }
 void ShowError(string title,Exception ex){MessageBox.Show(this,ex.Message,title,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 void FitOverlay(){
  if(rings.Locked||fitting)return;
  var screen=Screen.FromPoint(rings.CenterPx);bool visible=rings.Visible;
  fitting=true;rings.Hide();
  try{
   using(var picker=new FitWindow(screen.Bounds)){
    if(picker.ShowDialog(this)==DialogResult.OK)ApplyFit(picker.Fit);
   }
  }finally{fitting=false;if(visible)rings.Show();}
 }
 internal void ApplyFit(CircleFit f){
  rings.CenterPx=new Point((int)Math.Round(f.X),(int)Math.Round(f.Y));rings.RadiusPx=f.R;rings.UpdateGeometry();
  fitNote=String.Format("拟合偏差（RMS）{0:0.0} px，请目视检查外圈后锁定。",f.Rms);ReadGeometry();
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0x312&&rings!=null){if(m.WParam.ToInt32()==71)SetLock(!rings.Locked);if(m.WParam.ToInt32()==72)Toggle();return;}
  base.WndProc(ref m);
 }
 protected override void OnFormClosed(FormClosedEventArgs e){
  StopWheel();
  if(hot1)Native.UnregisterHotKey(Handle,71);if(hot2)Native.UnregisterHotKey(Handle,72);
  rings.Dispose();base.OnFormClosed(e);
 }
}
static class Program {
 static void Need(bool p,string s){if(!p)throw new Exception(s);}
 [STAThread] static int Main(string[] args){
  try{if(!Native.SetProcessDpiAwarenessContext(new IntPtr(-4)))Native.SetProcessDPIAware();}catch(EntryPointNotFoundException){Native.SetProcessDPIAware();}
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  if(args.Length==4&&args[0]=="--test-static")try{Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);Test(args[1],args[2],args[3]);return 0;}catch(Exception ex){File.WriteAllText(args[3],ex.ToString());return 1;}
  Application.Run(new PanelForm());return 0;
 }
 static Point[] Sample(Point mid,double w,double h,int count){
  return Enumerable.Range(0,count).Select(i=>new Point(mid.X+(int)Math.Round(w*Math.Cos(2*Math.PI*i/count)),mid.Y+(int)Math.Round(h*Math.Sin(2*Math.PI*i/count)))).ToArray();
 }
 static void WaitForWheel(Func<bool> done){
  for(int i=0;i<30&&!done();i++){Application.DoEvents();System.Threading.Thread.Sleep(10);}
 }
 static void Test(string image,string config,string log){
  bool liveDesktop=Environment.GetEnvironmentVariable("OVERLAY_TEST_LAYOUT_ONLY")!="1";
  Point c=new Point(-500,200);CircleFit f;string why;
  Need(CircleFit.Try(Sample(c,260,260,8),out f,out why)&&Math.Abs(f.R-260)<.5&&Math.Abs(f.X-c.X)<.01,"fit exact with negative monitor coordinate");
  Need(!CircleFit.Try(Sample(c,260,205,8),out f,out why),"reject stretched image");
  Need(!CircleFit.Try(new[]{c,new Point(-470,200),new Point(-440,200),new Point(-400,200)},out f,out why),"reject collinear picks");
  Need(!CircleFit.Try(new[]{new Point(-497,100),new Point(-494,103),new Point(-493,110)},out f,out why),"reject too few picks");
  var p=Preset.LoadFile(config);
  Need(p.VesselMm==400&&p.ParticleMm==14,"actual preset physical dimensions");
  Need(p.Rings.Select(x=>x.Mm(p.ParticleMm)).SequenceEqual(new double[]{42,56,70,84}),"four exact physical radii");
  string temp=Path.GetTempFileName();
  try{
   p.Rings.Add(new RingItem{Value=50,Unit="mm",Label="test",Color="#12AB87"});
   p.SaveFile(temp);string raw=File.ReadAllText(temp);
   var pixel=Preset.LoadFile(temp);pixel.Version=2;pixel.ParticlePx=70;
   pixel.SaveFile(temp);pixel=Preset.LoadFile(temp);
   Need(pixel.UsesPixelDiameter&&pixel.ParticlePx==70,"pixel preset round trip");
   Need(pixel.ReferenceRadiusPx(320,pixel.Rings[1])==280&&pixel.ReferenceRadiusPx(450,pixel.Rings[1])==280,"4d fixed at 280 px despite resize");
   Need(pixel.ReferenceRadiusPx(320,pixel.Rings[4])==80,"mm circle uses vessel scale in pixel mode");
   pixel.ParticlePx=0;bool badPixel=false;try{pixel.Validate();}catch(FormatException){badPixel=true;}
   Need(badPixel,"reject zero pixel diameter");
   File.WriteAllText(temp,raw);
   Need(!raw.Contains("Center")&&!raw.Contains("RadiusPx"),"no screen coordinates");
   p=Preset.LoadFile(temp);Need(p.Rings[4].Mm(17)==50&&p.Rings[4].Color=="#12AB87","mm ignores particle size and color round-trip");
   File.WriteAllText(temp,raw.Replace("#12AB87","#FF00FF"));
   bool rejected=false;try{Preset.LoadFile(temp);}catch(FormatException){rejected=true;}Need(rejected,"bad color rejected");
  }finally{File.Delete(temp);}
  using(var bmp=new Bitmap(image))
  using(var bg=new Form{FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(620,620)})
  using(var img=new PictureBox{Dock=DockStyle.Fill,Image=bmp,SizeMode=PictureBoxSizeMode.StretchImage})
  using(var panel=new PanelForm()){
   bg.Controls.Add(img);bg.Show();panel.Show();Application.DoEvents();
   var mid=bg.PointToScreen(new Point(310,310));
   var ring=panel.rings;
   Point oldCenter=ring.CenterPx;double oldRadius=ring.RadiusPx;
   panel.SetPreset(p);
   Need(ring.CenterPx==oldCenter&&ring.RadiusPx==oldRadius,"import preserves screen placement");
   using(var ed=new RingEditor(p)){
    ed.Shown+=delegate{
     var bar=ed.Controls.OfType<FlowLayoutPanel>().Single();
     var buttons=bar.Controls.OfType<Button>().ToArray();
     buttons[0].PerformClick();Need(ed.Grid.Rows.Count==6,"editor adds row");
     ed.Grid.Rows[5].Cells[0].Value="62.5";ed.Grid.Rows[5].Cells[1].Value="mm";
     ed.Grid.CurrentCell=ed.Grid.Rows[4].Cells[0];buttons[1].PerformClick();
     buttons[2].PerformClick();
    };
    Need(ed.ShowDialog(panel)==DialogResult.OK&&ed.Output.Count==5&&ed.Output[4].Mm(14)==62.5,"editor remove, edit and apply");
   }
   panel.rings.Hide();
   using(var pick=new FitWindow(Screen.FromPoint(mid).Bounds)){
    pick.Shown+=delegate{
     var sample=Sample(mid,258,258,8);
     var client=pick.PointToClient(sample[0]);
     var packed=new IntPtr((client.X&65535)|((client.Y&65535)<<16));
     if(liveDesktop)Need(Native.WindowFromPoint(sample[0])==pick.Handle,"fitting overlay intercepts a click");
     Native.SendMessage(pick.Handle,0x201,new IntPtr(1),packed);
     Native.SendMessage(pick.Handle,0x204,new IntPtr(2),packed);
     foreach(var point in sample){
      client=pick.PointToClient(point);
      packed=new IntPtr((client.X&65535)|((client.Y&65535)<<16));
      Native.SendMessage(pick.Handle,0x201,new IntPtr(1),packed);
     }
     pick.ConfirmFit();
    };
    Need(pick.ShowDialog(panel)==DialogResult.OK,"fit overlay live dialog");
    panel.ApplyFit(pick.Fit);
   }
   ring.Show();Application.DoEvents();
   Need(ring.TopMost&&ring.TransparencyKey==ring.BackColor,"transparent topmost");
   Need(ring.CenterPx==mid&&Math.Abs(ring.RadiusPx-258)<.6,"fit applied to actual overlay");
   var unit=(RadioButton)panel.Controls.Find("particleUnitPx",true).Single();
   var mm=(RadioButton)panel.Controls.Find("particleUnitMm",true).Single();
   Need(mm.Checked&&!unit.Checked&&unit.Right<=unit.Parent.ClientSize.Width,"radio options readable by default");
   var pixels=(NumericUpDown)panel.Controls.Find("particlePixels",true).Single();
   Need(!ring.Spec.UsesPixelDiameter&&!pixels.Visible,"old preset defaults to mm");
   unit.PerformClick();pixels.Value=70;
   Need(unit.Checked&&!mm.Checked,"pixel radio selects exclusively");
   Need(pixels.Visible&&pixels.Right<=pixels.Parent.ClientSize.Width&&ring.Spec.UsesPixelDiameter&&ring.Spec.ReferenceRadiusPx(300,ring.Spec.Rings[1])==280,"UI selects pixel diameter");
   Need(panel.stack.Controls.OfType<Label>().Last().Bottom<panel.scroll.ClientSize.Height,"pixel mode warning and footer fit default layout");
   mm.PerformClick();
   Need(!pixels.Visible&&!ring.Spec.UsesPixelDiameter&&ring.Spec.ParticleMm==14,"millimetre radio switches back and preserves mm");
   var panelKey=Message.Create(panel.Handle,0x100,new IntPtr((int)Keys.Right),IntPtr.Zero);
   Need(panel.PreProcessMessage(ref panelKey)&&ring.CenterPx==new Point(mid.X+5,mid.Y),"right arrow from panel");
   var ringKey=Message.Create(ring.Handle,0x100,new IntPtr((int)Keys.Left),IntPtr.Zero);
   Need(ring.PreProcessMessage(ref ringKey)&&ring.CenterPx==mid,"left arrow from overlay");
   Need(ring.Nudge(Keys.Shift|Keys.Down)&&ring.CenterPx==new Point(mid.X,mid.Y+1),"shift down one pixel");
   Need(ring.Nudge(Keys.Shift|Keys.Up)&&ring.CenterPx==mid,"shift up one pixel");
   var footer=panel.stack.Controls.OfType<Label>().Last();
   Need(footer.Bottom<panel.scroll.ClientSize.Height,"default window footer fits");
   Size original=panel.ClientSize;panel.Size=panel.MinimumSize;Application.DoEvents();
   panel.scroll.AutoScrollPosition=new Point(0,10000);Application.DoEvents();
   var footerBottom=panel.scroll.PointToClient(footer.PointToScreen(new Point(0,footer.Height))).Y;
   Need(footerBottom<=panel.scroll.ClientSize.Height,"compact window scroll exposes the full footer");
   panel.ClientSize=original;Application.DoEvents();
   if(liveDesktop){
   var pt=new Point(mid.X+(int)Math.Round(ring.RadiusPx),mid.Y);
   Need((Native.WindowFromPoint(pt)==ring.Handle||Native.WindowFromPoint(pt)==ring.InputHandle),"unlocked ring receives hit");
   Point inside=new Point(mid.X+110,mid.Y+99), outside=new Point(mid.X+220,mid.Y+220);
   Need(Native.WindowFromPoint(inside)==ring.InputHandle,"blank interior receives input");
   Need(!ring.AcceptsWheelAt(outside),"square corners do not intercept input");
   Need(panel.RouteWheel(inside,bg.Handle)&&panel.RouteWheel(outside,panel.Handle)&&!panel.RouteWheel(outside,bg.Handle),"wheel scoped to hover or settings focus");
   var ip=Control.FromHandle(ring.InputHandle).PointToClient(inside);
   var press=new IntPtr((ip.X&65535)|((ip.Y&65535)<<16));
   var move=new IntPtr(((ip.X+13)&65535)|(((ip.Y-11)&65535)<<16));
   Native.SendMessage(ring.InputHandle,0x201,new IntPtr(1),press);
   Native.SendMessage(ring.InputHandle,0x200,new IntPtr(1),move);
   Native.SendMessage(ring.InputHandle,0x202,IntPtr.Zero,press);
   Need(ring.CenterPx==new Point(mid.X+13,mid.Y-11),"drag from blank interior");
   ring.CenterPx=mid;ring.UpdateGeometry();
   double oldR=ring.RadiusPx;
   Need(ring.ResizeFromWheel(60,false)&&ring.RadiusPx==oldR,"partial wheel detent");
   Need(ring.ResizeFromWheel(60,false)&&ring.RadiusPx==oldR+5,"complete detent resizes");
   Need(ring.ResizeFromWheel(-120,true)&&ring.RadiusPx==oldR+4,"shift wheel refines");
   ring.RadiusPx=oldR;ring.UpdateGeometry();
   var originalCursor=Cursor.Position;
   try{
    bg.Activate();Application.DoEvents();
    Need(Native.GetForegroundWindow()==bg.Handle,"background view focused for hover wheel test");
    Cursor.Position=inside;Application.DoEvents();
    Native.mouse_event(0x0800,0,0,120,UIntPtr.Zero);
    WaitForWheel(delegate{return ring.RadiusPx==oldR+5;});
    Need(ring.RadiusPx==oldR+5,"real wheel over blank interior without overlay focus");
    panel.Activate();Application.DoEvents();
    Need(Native.GetForegroundWindow()==panel.Handle,"settings focused for wheel test");
    Cursor.Position=outside;Application.DoEvents();
    Native.mouse_event(0x0800,0,0,unchecked((uint)-120),UIntPtr.Zero);
    WaitForWheel(delegate{return ring.RadiusPx==oldR;});
    Need(ring.RadiusPx==oldR,"real wheel with settings focused and cursor outside overlay");
   }finally{Cursor.Position=originalCursor;}
   panel.SetLock(true);Application.DoEvents();
   Need(Native.WindowFromPoint(inside)!=ring.InputHandle&&!panel.RouteWheel(inside,panel.Handle),"locked interior click and wheel pass through");
   Need(Native.WindowFromPoint(pt)!=ring.Handle,"locked stroke click-through");
   Need(!ring.Nudge(Keys.Right)&&ring.CenterPx==mid,"keyboard cannot move a locked overlay");
   Need(Math.Abs(Rings.RingRadius(ring.RadiusPx,400,84)-ring.RadiusPx*.42)<1e-8,"calibrated ring pixels");
   panel.SetLock(false);Application.DoEvents();
   Need((Native.WindowFromPoint(pt)==ring.Handle||Native.WindowFromPoint(pt)==ring.InputHandle),"unlock restores hit");
   }
   panel.Close();bg.Close();
  }
  if(!liveDesktop){File.WriteAllText(log,"PASS: layout, presets, reference units, calibration, keyboard movement, and compact scroll; OS hit-testing and real mouse wheel not exercised.");return;}
  File.WriteAllText(log,"PASS: old and pixel presets, fixed px diameter, mixed d/mm, malformed color, UI editor add/edit/remove/apply, fit exact and invalid inputs, mouse events in live dialog and calibrated overlay, default and scrolled footer, keyboard 5px/1px, blank disk mouse input, real wheel hover and focus, wheel scope and step, locking and click-through.");
 }
}
