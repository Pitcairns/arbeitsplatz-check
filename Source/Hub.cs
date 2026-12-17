using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using System.Threading.Tasks;
partial class Pro{
 Panel menu;
 Button toggle,star,alerts;
 Label brand;
 TextBox search;
 Label searchHint;
 ToolTip tips=new ToolTip();
 HashSet<int> favorites=new HashSet<int>();
 bool narrow,issuesOnly;
 bool charts=true;
 string product="Workstation Pro";
 void LoadHub(){
  var a=Lines("hub.txt");if(a.Length>=4){
   product=a[0];charts=a[1]!="0";narrow=a[2]=="1";
   foreach(var x in a[3].Split(',')){int i;if(int.TryParse(x,out i)&&i>=0&&i<pages.Length)favorites.Add(i);}
  }
 }
 void SaveHub(){File.WriteAllLines(PathFor("hub.txt"),new[]{product,charts?"1":"0",narrow?"1":"0",string.Join(",",favorites)});}
 void Jump(int i){if(busy)return;search.Clear();page=i;Render();}
 void ExtraPage(){
  switch(page){
   case 14:Performance();break;case 15:Cleanup();break;case 16:Backup();break;case 17:Laptop();break;
   case 18:IT();break;case 19:Assessment();break;case 20:Jobs();break;case 21:Net();break;
  }
 }
 void SetupMenu(int h){
  brand=LabelAt(side,product,9,5,137,38,10,true);brand.ForeColor=Color.White;
  toggle=Btn(side,"☰",146,6,37,()=>{narrow=!narrow;StyleHub();SaveHub();},true);toggle.Height=32;
  search=Input(side,"",10,48,172);search.TextChanged+=(o,e)=>ArrangeMenu();
  searchHint=LabelAt(side,"",14,51,160,20,9);
  searchHint.BringToFront();searchHint.Click+=(o,e)=>search.Focus();
  search.GotFocus+=(o,e)=>searchHint.Hide();
  search.LostFocus+=(o,e)=>searchHint.Visible=!narrow&&search.TextLength==0;
  search.TextChanged+=(o,e)=>searchHint.Visible=!narrow&&!search.Focused&&search.TextLength==0;
  search.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Enter){var n=nav.Where(b=>b.Visible).OrderBy(b=>b.Top).FirstOrDefault();if(n!=null)n.PerformClick();e.SuppressKeyPress=true;}if(e.KeyCode==Keys.Escape)search.Clear();};
  menu=Box(side,0,89,194,h-145);menu.BackColor=side.BackColor;menu.Anchor=AnchorStyles.Left|AnchorStyles.Top|AnchorStyles.Bottom;menu.AutoScroll=true;
  star=Btn(this,"☆",ClientSize.Width-458,20,42,()=>{if(!favorites.Remove(page))favorites.Add(page);SaveHub();ArrangeMenu();UpdateHub();},true);
  alerts=Btn(this,"!",ClientSize.Width-407,20,63,()=>Jump(19),true);
  star.Anchor=alerts.Anchor=AnchorStyles.Top|AnchorStyles.Right;
 }
 void ArrangeMenu(){
  menu.SuspendLayout();menu.AutoScrollPosition=Point.Empty;int y=0;
  foreach(int i in order.OrderByDescending(x=>favorites.Contains(x))){
   var b=nav[i];if(b==null)continue;
   bool visible=narrow||L(pages[i]).IndexOf(search.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0;
   b.Visible=visible;if(!visible)continue;
   b.SetBounds(6,y,narrow?39:162,33);y+=36;b.Text=narrow?"":"  "+L(pages[i]);tips.SetToolTip(b,L(pages[i]));
  }
  menu.AutoScrollMinSize=new Size(0,y);
  menu.ResumeLayout(true);
 }
 void StyleHub(){
  SuspendLayout();
  int w=narrow?70:194,d=w+24;
  side.Width=menu.Width=w;brand.Visible=search.Visible=!narrow;brand.Text=product;Text=product+"  /  IT Toolbox 5.0";
  toggle.Left=narrow?7:146;menu.Top=narrow?50:88;menu.Height=side.Height-menu.Top-56;
  mode.Left=narrow?7:12;mode.Width=narrow?43:170;if(narrow)mode.Text=dark?"☀":"☾";else mode.Text=L(dark?"Açık tema|Hell|Light mode":"Koyu tema|Dunkel|Dark mode");
  foreach(Control c in new Control[]{title,status,progress,host}){c.Left=d;c.Width=c==title?Math.Min(332,star.Left-d-5):ClientSize.Width-d-24;}
  search.BackColor=Paper;search.ForeColor=Ink;
  searchHint.BackColor=Paper;searchHint.ForeColor=Muted;searchHint.Text=L("Ara…|Suchen…|Search…");searchHint.Visible=!narrow&&!search.Focused&&search.TextLength==0;
  tips.SetToolTip(star,L("Favorilere ekle / çıkar|Favorit umschalten|Toggle favorite"));tips.SetToolTip(alerts,L("Bildirimler|Hinweise|Notifications"));tips.SetToolTip(search,L("Menüde ara|Menü durchsuchen|Search menu"));
  ArrangeMenu();ResumeLayout(true);
 }
 void UpdateHub(){
  star.Text=favorites.Contains(page)?"★":"☆";
  alerts.Text="!   "+(current==null?"—":current.Rows.Count(e=>e.State>0).ToString());
  if(nav[page].Visible)menu.ScrollControlIntoView(nav[page]);
 }
 void HubSettings(){
  LabelAt(area,"Uygulama adı|Programmname|App name",0,408,240,26);
  var name=Input(area,product,0,438,225);name.MaxLength=24;
  var cb=new CheckBox{Text=L("Canlı grafikler|Live-Diagramme|Live charts"),Checked=charts,ForeColor=Ink};
  area.Controls.Add(cb);cb.SetBounds(244,431,233,38);
  Btn(area,"Uygula|Anwenden|Apply",488,430,210,()=>{
   product=string.IsNullOrWhiteSpace(name.Text)?"Workstation Pro":name.Text.Trim();charts=cb.Checked;SaveHub();RefreshPage(0);StyleHub();UpdateHub();
  });
  LabelAt(area,"Yıldızla sayfaları üste sabitle. Menüde aramak için sol üst kutuya yaz.|Stern für Favoriten. Suche links oben.|Use the star to pin pages. Search in the top left box.",0,472,721,64);
 }
 void HomeBar(int y){
  Btn(area,pages[19],0,y,175,()=>Jump(19));
  Btn(area,issuesOnly?"Tümü|Alle|All results":"Sorunlar|Hinweise|Issues only",185,y,150,()=>{issuesOnly=!issuesOnly;RefreshPage(0);Render();},true);
  Btn(area,pages[20],345,y,168,()=>Jump(20),true);
  Btn(area,pages[7],523,y,180,()=>Jump(7),true);
 }
 IEnumerable<Entry> Ratings(){
  foreach(int g in new[]{1,3,4,2,14}){
   var r=g==14?current.Rows.Where(x=>x.Name=="RAM"||x.Name.StartsWith("Çalışma")||x.Name.EndsWith(":\\")).ToList():current.Rows.Where(e=>e.Group==g).ToList();
   var valid=r.Where(e=>e.State>=0&&e.State<=2).ToList();int pass=valid.Count(e=>e.State==0);
   yield return new Entry(19,pages[g],valid.Count==0?"—":Math.Round(100.0*pass/valid.Count)+"%   ("+pass+"/"+valid.Count+")",valid.Count==0?3:pass==valid.Count?0:1,"");
  }
 }
 void Assessment(){
  Btn(area,"Çözümler|Lösungen|Solutions",0,0,190,()=>Jump(9));Btn(area,"PDF",203,0,110,()=>{if(current!=null)Export(1);});
  Btn(area,pages[5],327,0,158,()=>Jump(5),true);
  Btn(area,pages[18],497,0,186,()=>Jump(18),true);
  if(current==null){LabelAt(area,"Önce tara|Zuerst scannen|Scan first",0,70,710,38);return;}
  LabelAt(area,"Performans puanı RAM, disk boşluğu ve çalışma süresine dayanır. Bilinmeyenler hariçtir.|Leistung aus RAM, freiem Platz und Laufzeit. Unbekanntes ausgeschlossen.|Performance uses RAM, free disk space and uptime. Unknowns excluded.",0,46,730,56);
  Grid(Ratings().Concat(current.Rows.Where(e=>e.State>0).OrderByDescending(e=>e.State==2)),110);
 }
 void AssessmentReport(StringBuilder b){
  b.Append("<h2>"+L(pages[19])+"</h2>");
  foreach(var e in Ratings())b.Append("<p>"+E(L(e.Name))+" · "+E(e.Value)+"</p>");
 }
 async void BackgroundJob(Func<string> job,Action<string> done){
  if(busy)return;busy=true;progress.Style=ProgressBarStyle.Marquee;status.Text=L("İşleniyor…|In Arbeit…|Working…");
  try{var result=await Task.Run(job);status.Text=L("Tamamlandı|Fertig|Done");done(result);}
  catch(Exception e){status.Text=e.Message;Error(e);}finally{busy=false;progress.Style=ProgressBarStyle.Blocks;}
 }
}
