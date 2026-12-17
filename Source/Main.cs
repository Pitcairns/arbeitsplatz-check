using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Xml.Serialization;
using System.Net;
using System.Text;
using System.IO.Compression;
using System.Management;
[assembly:System.Reflection.AssemblyVersion("5.0.0.0")]
partial class Pro:Form {
 static string stage="Startup";
 static void Log(string message){
  try{File.AppendAllText(Path.Combine(Path.GetTempPath(),"WCP500.log"),DateTime.Now.ToString("s")+"  "+message+Environment.NewLine);}catch{}
 }
 static void Failed(Exception ex){
  Log(stage+" "+ex);Environment.ExitCode=1;
  MessageBox.Show(stage+"\n"+ex.GetBaseException().Message+"\n%TEMP%\\WCP500.log","Workstation Pro - IT Toolbox 5.0.0",MessageBoxButtons.OK,MessageBoxIcon.Error);
 }
 [STAThread] static void Main(){
  try{
   Embed.Register();
   Log("Start 5.0.0");
   Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
   Application.ThreadException+=(sender,e)=>Failed(e.Exception);
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   stage="Window";using(var app=new Pro()){Application.Run(app);}
   Log("Closed");
  }catch(Exception e){Failed(e);}
 }
 string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WorkstationCheckPro",Environment.MachineName);
 string[] pages={"Genel bakış|Übersicht|Overview","Donanım|Hardware|Hardware","Yazılım|Software|Software","Güvenlik|Sicherheit|Security","Ağ|Netzwerk|Network","Bakım|Wartung|Maintenance","Kurum|Organisation|Organization","Raporlar|Berichte|Reports","Ayarlar|Einstellungen|Settings","Tanılama|Diagnose|Diagnostics","Cihaz testleri|Gerätetests|Device tests","Kurulum|Installation|Installer","Yönetim|Verwaltung|Management","Servis kayıtları|Serviceprotokoll|Service history","Performans|Leistung|Performance","Temizlik|Bereinigung|Cleanup","Yedekleme|Sicherung|Backup","Laptop|Laptop|Laptop","IT araçları|IT-Werkzeuge|IT tools","Değerlendirme|Bewertung|Assessment","Servis işleri|Aufträge|Repair jobs","Ağ izleme|Netzmonitor|Network monitor"};
 string[] states={"OK","Uyarı|Prüfen|Review","Hata|Fehler|Error","Bilinmiyor|Unbekannt|Unknown"};
 string[] fields={"Çalışan|Mitarbeiter|Employee","Departman|Abteilung|Department","Envanter no|Inventarnummer|Asset ID"};
 string[] headers={"Kontrol|Prüfung|Check","Değer|Wert|Value","Durum|Status|Status","Öneri|Hinweis|Advice"};
 string L(string v){if(v==null)return "";var a=v.Split('|');return a.Length==3?a[lang]:v;}
 string State(Entry e){return e.State<0?"Info":L(states[e.State]);}
 int lang,page; bool dark,busy,ticking;
 Snapshot current,previous;
 string logo="";
 Panel area,side;
 Label status;
 ProgressBar progress;
 Label[] nums=new Label[4];Panel[] bars=new Panel[4];
 double[] readings={-1,-1,-1,-1};
 Timer timer=new Timer();
 string Pref{get{return Path.Combine(dir,"prefs");}}
 string FileAt(string name){return Path.Combine(dir,name+".xml");}
 Snapshot LoadScan(string name){try{using(var f=File.OpenRead(FileAt(name)))return (Snapshot)new XmlSerializer(typeof(Snapshot)).Deserialize(f);}catch{return null;}}
 void SaveScan(){if(current==null)return;using(var f=File.Create(FileAt("new")))new XmlSerializer(typeof(Snapshot)).Serialize(f,current);if(File.Exists(FileAt("last")))File.Replace(FileAt("new"),FileAt("last"),null);else File.Move(FileAt("new"),FileAt("last"));}
 void Prefs(){File.WriteAllLines(Pref,new[]{lang.ToString(),dark.ToString(),logo});}
 Color C(string v){return ColorTranslator.FromHtml("#"+v);}
 Color Paper{get{return C(dark?"1C2A42":"FFFFFF");}}
 Color Ink{get{return C(dark?"E8EFFB":"142442");}}
 Color Muted{get{return C(dark?"BCCBE1":"526481");}}
 Label LabelAt(Control parent,string text,int x,int y,int w,int h,float size=10,bool bold=false){
  var l=new Label{Text=L(text),ForeColor=Ink,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,BackColor=Color.Transparent};parent.Controls.Add(l);l.SetBounds(x,y,w,h);return l;}
 Panel Box(Control p,int x,int y,int w,int h){var b=new SmoothPanel{BackColor=Paper};p.Controls.Add(b);b.SetBounds(x,y,w,h);return b;}
 Button Btn(Control parent,string name,int x,int y,int w,Action action,bool alt=false){
  var b=new SoftButton{Text=L(name),FlatStyle=FlatStyle.Flat,UseVisualStyleBackColor=false,ForeColor=Color.White,BackColor=alt?C("435678"):Accent,Cursor=Cursors.Hand};
  b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=C("2765DF");b.FlatAppearance.MouseDownBackColor=C("123FA1");
  parent.Controls.Add(b);b.SetBounds(x,y,w,38);b.Click+=(o,e)=>{if(busy)return;try{action();}catch(Exception ex){Error(ex);}};return b;}
 void Error(Exception ex){MessageBox.Show(this,ex.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 bool Ask(string text){return MessageBox.Show(this,text,Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;}
 public Pro(){
  stage="LocalAppData";Directory.CreateDirectory(dir);
  try{var a=File.ReadAllLines(Pref);lang=Math.Max(0,Math.Min(2,int.Parse(a[0])));dark=bool.Parse(a[1]);logo=a[2];}catch{}
  LoadOptions();stage="Layout";DoubleBuffered=true;
  Text="Workstation Pro - IT Toolbox   /   5.0.0";Font=new Font("Segoe UI",10);StartPosition=FormStartPosition.CenterScreen;ShowInTaskbar=true;
  ClientSize=new Size(1110,700);MinimumSize=new Size(1020,665);
  try{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);}catch{}
  LoadHub();SetupTray();KeyPreview=true;KeyDown+=(o,e)=>{if(e.KeyCode==Keys.F11||(e.KeyCode==Keys.Escape&&full)){ToggleFull();e.Handled=true;}};Render();timer.Interval=3000;timer.Tick+=(o,e)=>Live();timer.Start();Shown+=(o,e)=>{stage="Ready";Log("Window shown");BeginInvoke((Action)(()=>{
    if(!busy && current==null){current=LoadScan("last");previous=LoadScan("previous");if(current!=null)Render();}
    Live();
  }));};
  FormClosed+=(o,e)=>{monitor.Dispose();timer.Dispose();if(tray!=null)tray.Dispose();};
  FormClosing+=(o,e)=>{if(busy&&e.CloseReason==CloseReason.UserClosing)e.Cancel=true;};
 }
 // Keep native controls and user state alive across navigation.
 sealed class SmoothPanel:Panel {
  public SmoothPanel(){DoubleBuffered=true;}
 }
 sealed class SmoothGrid:DataGridView {
  public SmoothGrid(){DoubleBuffered=true;}
 }
 readonly Dictionary<int,Panel> views=new Dictionary<int,Panel>();
 readonly Button[] nav=new Button[22];
 Panel host;
 Label title,logoPath;
 Button mode,scanButton;
 ComboBox combo;
 int active=-1,renderedLanguage=-1;
 bool renderedDark;
 Snapshot renderedScan;
 void CreateShell(){
  int w=ClientSize.Width,h=ClientSize.Height;
  side=Box(this,0,0,194,h);side.Anchor=AnchorStyles.Left|AnchorStyles.Top|AnchorStyles.Bottom;side.BackColor=C("101F3A");
  SetupMenu(h);
  
  for(int i=0;i<pages.Length;i++){
   int j=i;
   var b=Btn(menu,"",6,Array.IndexOf(order,i)*36,160,()=>{if(active==j)return;page=j;Render();});
   b.Height=33;b.Image=Glyph(i<14?i:new[]{9,5,11,1,8,3,7,4}[i-14]);b.ImageAlign=ContentAlignment.MiddleLeft;b.TextImageRelation=TextImageRelation.ImageBeforeText;b.Padding=new Padding(8,0,0,0);b.TextAlign=ContentAlignment.MiddleLeft;b.BackColor=side.BackColor;nav[i]=b;
  }
  mode=Btn(side,"",12,h-48,170,()=>{dark=!dark;Render();Prefs();},true);
  mode.Anchor=AnchorStyles.Bottom|AnchorStyles.Left;
  title=LabelAt(this,"",217,14,310,47,19,true);
  combo=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
  combo.Items.AddRange(new[]{"Türkçe","Deutsch","English"});combo.SelectedIndex=lang;
  Controls.Add(combo);combo.SetBounds(w-332,26,123,30);combo.Anchor=AnchorStyles.Top|AnchorStyles.Right;
  combo.SelectedIndexChanged+=(o,e)=>{
   if(combo.SelectedIndex<0||combo.SelectedIndex==lang)return;
   if(busy){combo.SelectedIndex=lang;return;}
   lang=combo.SelectedIndex;Render();Prefs();
  };
  scanButton=Btn(this,"",w-192,19,168,Scan);scanButton.Anchor=AnchorStyles.Top|AnchorStyles.Right;
  status=LabelAt(this,Environment.MachineName,220,63,w-245,25);
  status.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
  progress=new ProgressBar{Maximum=100};Controls.Add(progress);progress.SetBounds(218,94,w-242,5);
  progress.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
  host=Box(this,218,116,w-242,h-139);
  host.Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
 }
 void RefreshPage(int key){
  Panel old;
  if(!views.TryGetValue(key,out old))return;
  views.Remove(key);
  if(old!=area)old.Dispose();
 }
 void Render(){
  bool appearance=renderedLanguage!=lang||renderedDark!=dark;
  bool data=renderedScan!=current;
  if(page!=21)monitor.Stop();
  if(!appearance && !data && active==page && views.ContainsKey(page))return;
  if(host==null){
   SuspendLayout();
   try{CreateShell();}finally{ResumeLayout(true);}
  }
  if(appearance){
   BackColor=C(dark?"101A2D":"EEF3FB");host.BackColor=BackColor;
   status.ForeColor=Muted;title.ForeColor=Ink;
   for(int i=0;i<nav.Length;i++)nav[i].Text="  "+L(pages[i]);
   mode.Text=L(dark?"Açık tema|Hell|Light mode":"Koyu tema|Dunkel|Dark mode");
   scanButton.Text=L("Tam tarama|Vollscan|Full scan");
   if(combo.SelectedIndex!=lang)combo.SelectedIndex=lang;
   renderedLanguage=lang;renderedDark=dark;
  }
  if(appearance)StyleHub();
  if(appearance||data){
   foreach(var key in views.Keys.ToArray())if(appearance||key!=20)RefreshPage(key);
   renderedScan=current;
  }
  var old=area;bool fresh=!views.ContainsKey(page);
  if(!views.TryGetValue(page,out area)){
   area=new SmoothPanel{Visible=false,Size=host.ClientSize,BackColor=BackColor,AutoScroll=true,Dock=DockStyle.Fill};
   area.SuspendLayout();
   try{
    if(page>=14)ExtraPage();else if(page==9)Diagnostics();else if(page==10)Devices();else if(page==11)Installer();else if(page==12)Management();else if(page==13)Records();else if(page==5)Maintenance();else if(page==8)Settings();else if(page==7)Reports();else Results();
    area.ResumeLayout(true);
    host.Controls.Add(area);
    views.Add(page,area);
   }catch{area.Dispose();area=old;page=Math.Max(0,active);throw;}
  }
  if(active>=0&&active!=page)nav[active].BackColor=side.BackColor;
  nav[page].BackColor=Accent;
  title.Text=L(pages[page]);
  status.Text=current==null?Environment.MachineName:current.Host+"   /   "+current.Date;
  area.BringToFront();
  area.Visible=true;
  if(fresh)foreach(var grid in area.Controls.OfType<DataGridView>())grid.ClearSelection();
  if(old!=null && old!=area){
   if(views.ContainsValue(old))old.Visible=false;else old.Dispose();
  }
  active=page;UpdateHub();
  if(page==0 && charts){FitCharts();PaintStats();}
 }
 async void Live(){
  if(ticking||!charts||page!=0||WindowState==FormWindowState.Minimized||busy)return;ticking=true;
  try{await Task.Run(()=>{try{readings[0]=Probe.Cpu();}catch{}try{readings[1]=Probe.Ram();}catch{}try{var d=Probe.Disk();readings[2]=100-100.0*d.AvailableFreeSpace/d.TotalSize;}catch{}try{readings[3]=Gpu();}catch{readings[3]=-1;}});if(!IsDisposed&&charts&&page==0){Remember();PaintStats();}}finally{ticking=false;}
 }
 void PaintStats(){for(int i=0;i<4;i++){double v=readings[i];nums[i].Text=v<0?"—":v.ToString("0")+"%";bars[i].Invalidate();}}
 void Results(){
  int y=0;
  if(page==0){
   if(charts){Dashboard();PaintStats();y=152;}
   HomeBar(y);y+=52;
  }
  if(page==4){Btn(area,pages[21],402,0,180,()=>Jump(21));Btn(area,"Ping × 5",0,0,178,()=>Network(false));Btn(area,"Hız testi|Speedtest|Speed test",190,0,200,()=>Network(true));y=52;}
  if(page==6 && current!=null){
   var v=new[]{current.Employee,current.Department,current.Asset};
   for(int i=0;i<3;i++){int j=i;LabelAt(area,fields[i],i*240,0,225,28);var box=new TextBox{Text=v[i],MaxLength=100};area.Controls.Add(box);box.SetBounds(i*240,32,220,30);box.TextChanged+=(o,e)=>{if(j==0)current.Employee=box.Text;if(j==1)current.Department=box.Text;if(j==2)current.Asset=box.Text;};}
   Btn(area,"Kaydet|Speichern|Save",0,70,160,()=>{SaveScan();Audit("Kurum kaydı|Organisationsdaten|Organization record");status.Text=L("Kaydedildi|Gespeichert|Saved");});y=120;
  }
  if(current==null){LabelAt(area,"İlk rapor için Tam tarama'ya bas.|Für den ersten Bericht Vollscan starten.|Start a full scan for your first report.",0,y+6,740,42,13,true);
   LabelAt(area,"Son iki tarama bu bilgisayarda saklanır. Ağ kontrolü www.microsoft.com adresine bağlanır.|Die letzten zwei Scans bleiben lokal. Netzwerktest über www.microsoft.com.|Last two scans are saved locally. Network checks contact www.microsoft.com.",0,y+55,735,65);return;}
  Grid(current.Rows.Where(e=>page==0?(!issuesOnly||e.State>0):page==e.Group).OrderByDescending(e=>e.State==2?5:e.State==1?4:e.State),y);
 }
 void Grid(IEnumerable<Entry> rows,int y){
  var g=new SmoothGrid{ReadOnly=true,RowHeadersVisible=false,AllowUserToAddRows=false,AllowUserToDeleteRows=false,BorderStyle=BorderStyle.None,BackgroundColor=Paper,GridColor=BackColor,CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,EnableHeadersVisualStyles=false,ColumnHeadersHeight=37,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.None,SelectionMode=DataGridViewSelectionMode.FullRowSelect};
  g.SuspendLayout();g.SetBounds(0,y,area.ClientSize.Width,Math.Max(150,area.ClientSize.Height-y));g.Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
  g.DefaultCellStyle.BackColor=Paper;g.DefaultCellStyle.ForeColor=Ink;g.DefaultCellStyle.Padding=new Padding(5,1,5,1);g.DefaultCellStyle.WrapMode=DataGridViewTriState.True;g.ColumnHeadersDefaultCellStyle.BackColor=C("34496B");g.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;
  for(int i=0;i<4;i++){g.Columns.Add("c"+i,L(headers[i]));g.Columns[i].FillWeight=new[]{22,37,16,25}[i];}
  foreach(var e in rows){int index=g.Rows.Add(L(e.Name),L(e.Value),State(e),e.State>0?L(e.Tip):"");var cell=g.Rows[index].Cells[2];if(e.State>=0){cell.Style.BackColor=C(new[]{"D8F7EA","FFF0AD","FFE0E4","FFF0AD"}[e.State]);cell.Style.ForeColor=C(new[]{"07573F","705200","9B1A32","705200"}[e.State]);}}
  g.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells;
  g.ResumeLayout(true);area.Controls.Add(g);foreach(DataGridViewRow row in g.Rows)row.MinimumHeight=38;g.ClearSelection();
 }
 async void Scan(){
  busy=true;progress.Style=ProgressBarStyle.Marquee;status.Text=L("Taranıyor…|Prüfung läuft…|Scanning…");
  try{var s=await Task.Run(()=>Probe.Run((g,k)=>BeginInvoke((Action)(()=>status.Text=L(pages[g])+"   /   "+L(k)))));
   if(current!=null){SaveScan();File.Copy(FileAt("last"),FileAt("previous"),true);previous=current;s.Asset=current.Asset;}
   current=s;SaveScan();Audit("Tam tarama|Vollscan|Full scan",s.Score());page=0;Render();
  }catch(Exception e){Error(e);}finally{busy=false;progress.Style=ProgressBarStyle.Blocks;progress.Value=100;}
 }
 async void Network(bool speed){
  if(!Ask(speed?L("Cloudflare üzerinden 10 MB indirilsin mi?|10 MB von Cloudflare herunterladen?|Download 10 MB from Cloudflare?"):"Ping www.microsoft.com × 5?"))return;
  busy=true;progress.Style=ProgressBarStyle.Marquee;
  try{string result=await Task.Run(()=>speed?Probe.Speed():Probe.PingTest());status.Text=result;
   if(current!=null){string key=speed?"Cloudflare ↓":"Ping";current.Rows.RemoveAll(x=>x.Name==key);current.Rows.Add(new Entry(4,key,result,-1,""));SaveScan();RefreshPage(4);RefreshPage(0);RefreshPage(7);Render();status.Text=result;}
  }catch(Exception ex){Error(ex);}finally{busy=false;progress.Style=ProgressBarStyle.Blocks;}
 }
}
