using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Text;
using System.Diagnostics;
using System.Media;
using QRCoder;
partial class Pro{
 readonly int[] order={0,19,14,9,15,16,20,21,17,10,11,18,1,2,3,4,5,12,6,13,7,8};
 readonly string[] colors={"2357CC","6145BA","AA354F","11636D"};
 int choice;
 string company="",contact="";
 NotifyIcon tray;
 bool useTray,full;
 Rectangle priorBounds;
 FormWindowState priorState;
 void ToggleFull(){
  if(!full){
   var monitor=Screen.FromControl(this);
   priorState=WindowState;priorBounds=priorState==FormWindowState.Normal?Bounds:RestoreBounds;
   WindowState=FormWindowState.Normal;FormBorderStyle=FormBorderStyle.None;Bounds=monitor.Bounds;
  }else{
   FormBorderStyle=FormBorderStyle.Sizable;Bounds=priorBounds;WindowState=priorState;
  }
  full=!full;
 }
 Color Accent{get{return C(colors[choice]);}}
 string Options{get{return Path.Combine(dir,"toolbox.txt");}}
 void LoadOptions(){
  try{var lines=File.ReadAllLines(Options);choice=Math.Max(0,Math.Min(3,int.Parse(lines[0])));company=lines[1];contact=lines[2];useTray=lines[3]=="1";}catch{}
 }
 void SaveOptions(){File.WriteAllLines(Options,new[]{choice.ToString(),company,contact,useTray?"1":"0"});}
 void SetupTray(){
  Resize+=(o,e)=>{
   if(WindowState!=FormWindowState.Minimized||!useTray||busy)return;
   try{
    if(tray==null){
     tray=new NotifyIcon{Icon=Icon??SystemIcons.Application,Text="Workstation Pro"};
     tray.Click+=(sender,ev)=>{Show();WindowState=FormWindowState.Normal;Activate();tray.Visible=false;};
    }
    tray.Visible=true;Hide();
   }catch{Show();WindowState=FormWindowState.Normal;}
  };
 }
 sealed class SoftButton:Button{
  bool hover,down;
  public SoftButton(){DoubleBuffered=true;}
  protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
  protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;down=false;Invalidate();}
  protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);down=true;Invalidate();}
  protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);down=false;Invalidate();}
  protected override void OnPaint(PaintEventArgs e){
   if(Width<20||Height<20)return;
   var g=e.Graphics;g.Clear(Parent==null?BackColor:Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var p=new GraphicsPath()){
    int d=16,x=Width-d-1,y=Height-d-1;
    p.AddArc(0,0,d,d,180,90);p.AddArc(x,0,d,d,270,90);p.AddArc(x,y,d,d,0,90);p.AddArc(0,y,d,d,90,90);p.CloseFigure();
    using(var brush=new SolidBrush(down?FlatAppearance.MouseDownBackColor:hover?FlatAppearance.MouseOverBackColor:BackColor))g.FillPath(brush,p);
    if(Focused&&ShowFocusCues)g.DrawPath(Pens.White,p);
   }
   if(Image!=null)g.DrawImageUnscaled(Image,9,(Height-Image.Height)/2);
   var bounds=Image==null?ClientRectangle:new Rectangle(30,0,Width-32,Height);
   TextRenderer.DrawText(g,Text,Font,bounds,Color.White,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|(Image==null?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left));
  }
 }
 Bitmap Glyph(int i){
  var img=new Bitmap(20,20);
  using(var g=Graphics.FromImage(img))using(var p=new Pen(Color.White,1.55f)){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   switch(i){
    case 0:case 2:for(int j=0;j<4;j++)g.DrawRectangle(p,2+j%2*9,2+j/2*9,6,6);if(i==2)g.FillRectangle(Brushes.White,11,11,6,6);break;
    case 1:g.DrawRectangle(p,2,3,16,11);g.DrawLine(p,6,17,14,17);break;
    case 3:g.DrawPolygon(p,new[]{new Point(10,1),new Point(17,4),new Point(16,12),new Point(10,18),new Point(4,12),new Point(3,4)});break;
    case 4:g.DrawEllipse(p,2,2,16,16);g.DrawEllipse(p,7,2,6,16);g.DrawLine(p,2,10,18,10);break;
    case 5:g.DrawEllipse(p,10,2,7,7);g.DrawLine(p,12,8,2,18);break;
    case 6:g.DrawRectangle(p,3,4,14,14);for(int j=0;j<3;j++)g.DrawLine(p,6+4*j,7,6+4*j,14);break;
    case 7:g.DrawRectangle(p,4,2,12,16);for(int j=0;j<3;j++)g.DrawLine(p,7,6+4*j,13,6+4*j);break;
    case 8:g.DrawEllipse(p,3,3,14,14);g.DrawEllipse(p,7,7,6,6);for(int j=0;j<4;j++){g.TranslateTransform(10,10);g.RotateTransform(90);g.TranslateTransform(-10,-10);g.DrawLine(p,10,1,10,4);}break;
    case 9:g.DrawLines(p,new[]{new Point(1,11),new Point(5,11),new Point(8,3),new Point(12,17),new Point(15,9),new Point(19,9)});break;
    case 10:g.DrawRectangle(p,2,4,16,12);g.DrawLine(p,6,13,14,13);for(int j=0;j<4;j++)g.DrawLine(p,5+3*j,7,5+3*j,9);break;
    case 11:g.DrawLine(p,10,2,10,14);g.DrawLine(p,5,9,10,14);g.DrawLine(p,15,9,10,14);g.DrawLine(p,3,17,17,17);break;
    case 12:g.DrawEllipse(p,6,2,8,8);g.DrawArc(p,3,12,14,11,180,180);break;
    case 13:g.DrawEllipse(p,2,2,16,16);g.DrawLine(p,10,10,10,5);g.DrawLine(p,10,10,14,12);break;
   }
  }return img;
 }
 Panel scoreBox;
 Panel[] cards=new Panel[4];
 List<double>[] history={new List<double>(),new List<double>(),new List<double>(),new List<double>()};
 static double Gpu(){
  var list=Probe.W("Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine");
  if(list.Count==0)return -1;
  return Math.Min(100,list.GroupBy(x=>System.Text.RegularExpressions.Regex.Replace(x["Name"].ToString(),@"^pid_\d+_","")).Max(group=>group.Sum(x=>Convert.ToDouble(x["UtilizationPercentage"]))));
 }
 void Remember(){for(int i=0;i<4;i++){history[i].Add(readings[i]);if(history[i].Count>40)history[i].RemoveAt(0);}}
 void Chart(Graphics g,Control graph,int i){
  var data=history[i];int w=graph.Width-2,h=Math.Max(1,graph.Height-5);
  g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var axis=new Pen(Color.FromArgb(42,Muted)))for(int j=0;j<3;j++)g.DrawLine(axis,0,2+j*h/2,w,2+j*h/2);
  using(var pen=new Pen(C(new[]{"3276EB","9B73EC","149995","DD7747"}[i]),2)){
   PointF? prev=null;
   for(int n=0;n<data.Count;n++){
    if(data[n]<0){prev=null;continue;}
    var pt=new PointF(1+w*(39-data.Count+n)/39f,2+h*(float)(1-Math.Min(100,data[n])/100));
    if(prev.HasValue)g.DrawLine(pen,prev.Value,pt);else g.DrawEllipse(pen,pt.X-1,pt.Y-1,2,2);
    prev=pt;
   }
  }
 }
 void FitCharts(){
  if(scoreBox==null||scoreBox.IsDisposed||area!=scoreBox.Parent)return;
  int width=Math.Max(area.ClientSize.Width,740);
  int sw=Math.Max(176,width/5);scoreBox.Width=sw;
  for(int i=0;i<4;i++){
   int cw=(width-sw)/4;
   cards[i].SetBounds(sw+10+i*cw,0,cw-10,134);
   bars[i].Width=cards[i].Width-22;nums[i].Width=cards[i].Width-22;
  }
 }
 void Dashboard(){
  var owner=area;
  scoreBox=Box(area,0,0,180,134);scoreBox.BackColor=Accent;
  LabelAt(scoreBox,"Kontrol puanı|Prüfwert|Check score",12,9,162,25,10,true).ForeColor=Color.White;
  LabelAt(scoreBox,current==null?"—":current.Score(),10,34,158,54,24,true).ForeColor=Color.White;
  LabelAt(scoreBox,current==null?"":string.Join("   ",Enumerable.Range(0,4).Select(i=>new[]{"OK ","! ","× ","? "}[i]+current.Rows.Count(e=>e.State==i))),12,94,163,26,9).ForeColor=Color.White;
  for(int i=0;i<4;i++){
   int j=i;var card=cards[i]=Box(area,188+i*138,0,128,134);
   LabelAt(card,new[]{"CPU","RAM","Disk","GPU"}[i],12,8,106,23,10,true).ForeColor=Muted;
   nums[i]=LabelAt(card,"—",10,30,105,46,19,true);
   var graph=bars[i]=Box(card,11,80,106,43);
   graph.Paint+=(o,e)=>Chart(e.Graphics,graph,j);
  }
  owner.Resize+=(o,e)=>{if(owner==area)FitCharts();};
  FitCharts();
 }
 TextBox Input(Control parent,string text,int x,int y,int width){
  var t=new TextBox{Text=text,MaxLength=120,BackColor=Paper,ForeColor=Ink};parent.Controls.Add(t);t.SetBounds(x,y,width,30);return t;
 }
 void ExtraSettings(){
  HubSettings();
  LabelAt(area,"Firma|Firma|Company",0,226,240,26);LabelAt(area,"İletişim|Kontakt|Contact",258,226,272,26);
  var c=Input(area,company,0,256,245);var d=Input(area,contact,258,256,273);
  Btn(area,"Kaydet|Speichern|Save",546,250,175,()=>{company=c.Text;contact=d.Text;SaveOptions();status.Text=L("Kaydedildi|Gespeichert|Saved");});
  LabelAt(area,"Vurgu rengi|Akzentfarbe|Accent color",0,299,222,38);
  for(int i=0;i<4;i++){int j=i;
   var b=Btn(area,i==choice?"✓":"",227+i*62,300,53,()=>{choice=j;SaveOptions();renderedLanguage=-1;Render();});b.BackColor=C(colors[i]);}
  var ck=new CheckBox{ForeColor=Ink,Text=L("Küçültünce sistem tepsisine gönder|Beim Minimieren im Infobereich anzeigen|Minimize to system tray"),Checked=useTray};area.Controls.Add(ck);ck.SetBounds(0,357,710,34);
  Btn(area,"F11 · Tam ekran|F11 · Vollbild|F11 · Full screen",487,352,237,ToggleFull,true);ck.Width=480;
  ck.CheckedChanged+=(o,e)=>{useTray=ck.Checked;SaveOptions();};
 }
 void Audit(string item,string result=""){
  try{
   var text=(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+"   "+L(item)+"   "+result).Replace("\r"," ").Replace("\n"," ");
   File.AppendAllText(Path.Combine(dir,"service.log"),text+Environment.NewLine);
   if(page!=13)RefreshPage(13);
  }catch(Exception e){status.Text=e.Message;}
 }
 static string CodeImage(string id){
  using(var gen=new QRCodeGenerator())using(var code=gen.CreateQrCode(id,QRCodeGenerator.ECCLevel.M))
  using(var qr=new PngByteQRCode(code))return Convert.ToBase64String(qr.GetGraphic(6));
 }
 void Branding(StringBuilder b,Snapshot s,bool hand){
  b.Append("<style>body{padding:0 12px}h1{border-top:5px solid #2357cc;padding-top:16px}th{color:#193666}tr:nth-child(even){background:#f2f6ff}td{word-break:normal} .tag{float:right;max-height:115px;width:115px} @media print{@page{margin:15mm} body{padding:0}thead{display:table-header-group}}</style>");
  string id=string.IsNullOrWhiteSpace(s.Asset)?s.Host:s.Asset;
  b.Append("<h3>"+E(product)+"</h3>");b.Append("<img class='tag' alt='QR' src='data:image/png;base64,"+CodeImage(id)+"'><strong>"+E(company)+"</strong> "+E(contact));
 }
 void Comparison(StringBuilder b){
  if(previous==null)return;
  b.Append("<h2>"+L("Önce ve sonra|Vorher und nachher|Before and after")+"</h2><p>"+E(previous.Date)+" · "+previous.Score()+" → "+E(current.Date)+" · "+current.Score()+"</p>");
  var old=previous.Rows.ToList();
  foreach(var x in current.Rows){
   var y=old.FirstOrDefault(e=>e.Name==x.Name&&e.Group==x.Group);
   if(y!=null)old.Remove(y);
   if(y==null||y.Value!=x.Value||y.State!=x.State)b.Append("<p>"+E(L(x.Name))+" · "+(y==null?"—":E(L(y.Value))+" ["+State(y)+"]")+" → "+E(L(x.Value))+" ["+State(x)+"]</p>");
  }
  foreach(var y in old)b.Append("<p>"+E(L(y.Name))+" · "+E(L(y.Value))+" → —</p>");
 }
}
