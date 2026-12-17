using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Management;
using System.Net;
using System.Text;
using System.IO.Compression;
using System.Xml.Serialization;
partial class Pro {
 void Maintenance(){
  LabelAt(area,"İşlemler ayrı ayrı onaylanır.|Jede Aktion erfordert Bestätigung.|Confirm each action separately.",0,0,740,35,11,true);
  string[] names={"Geçici dosyaları seç|Temporäre Dateien wählen|Select temporary files","DNS önbelleğini temizle|DNS-Cache leeren|Flush DNS cache","SFC · /scannow","DISM · RestoreHealth","Windows Update","Geri yükleme noktası|Wiederherstellungspunkt|Restore point","WinGet · Tümünü güncelle|WinGet · Alle aktualisieren|WinGet · Upgrade all","Projekte / Scans / Vorlagen"};
  for(int i=0;i<names.Length;i++){int j=i;Btn(area,names[i],i%2*370,44+i/2*50,356,()=>Maintain(j,L(names[j])),true);}
  LabelAt(area,"Eksik uygulamalar · Kurmadan önce doğrula|Fehlende Apps · Vor Installation prüfen|Missing apps · Verify before installing",0,258,740,40,11,true);
  int y=305;
  for(int i=0;i<4;i++){int j=i;if(current!=null && current.Rows.Any(x=>x.Group==2 && x.Name==Probe.Apps[j] && x.State==1)){
   Btn(area,Probe.Apps[i]+"    +",0,y,255,()=>Maintain(8+j,Probe.Ids[j]));LabelAt(area,Probe.Ids[i],275,y,430,38);y+=46;}}
  if(y==305)LabelAt(area,current==null?"Önce tara|Zuerst scannen|Scan first":"—",0,y,720,40);
 }
 async void Maintain(int i,string title){
  string cmd=null,args="";bool admin=false;
  switch(i){
   case 0:cmd="ms-settings:storagesense";break;
   case 1:cmd=Probe.Sys("ipconfig.exe");args="/flushdns";admin=true;break;
   case 2:cmd=Probe.Sys("sfc.exe");args="/scannow";admin=true;break;
   case 3:cmd=Probe.Sys("DISM.exe");args="/Online /Cleanup-Image /RestoreHealth";admin=true;break;
   case 4:cmd="ms-settings:windowsupdate";break;
   case 5:if(!Probe.Elevated()){MessageBox.Show(L(Probe.Admin));return;}break;
   case 7:break;
   default:cmd=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WindowsApps\winget.exe");
    if(!File.Exists(cmd)){MessageBox.Show("Microsoft Store → App Installer");return;}
    args=i==6?"upgrade --all":"install --exact --source winget --id "+Probe.Ids[i-8];break;
  }
  if(!Ask(title+"\n"+cmd+" "+args+"\n"+L("Devam edilsin mi?|Fortfahren?|Continue?")))return;
  busy=true;progress.Style=ProgressBarStyle.Marquee;
  try{
   if(i==7)foreach(string folder in new[]{"Projekte","Scans","Vorlagen"})Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),folder));
   else if(i==5){
    await Task.Run(()=>{using(var cls=new ManagementClass(@"root\default:SystemRestore")){uint rc=Convert.ToUInt32(cls.InvokeMethod("CreateRestorePoint",new object[]{"Workstation Pro - IT Toolbox",12u,100u}));if(rc!=0)throw new IOException("SystemRestore "+rc);}});
    MessageBox.Show(L("İstek kabul edildi. Windows sıklık sınırı nedeniyle listeyi kontrol et.|Anfrage angenommen. Wegen Windows-Zeitlimit Liste prüfen.|Request accepted. Check the list for Windows frequency limits."));
   }else{
    var si=new ProcessStartInfo(cmd,args){UseShellExecute=true};if(admin)si.Verb="runas";
    using(var p=Process.Start(si)){if(i!=0 && i!=4 && p!=null){await Task.Run(()=>p.WaitForExit());if(p.ExitCode!=0)throw new IOException(title+" · Exit "+p.ExitCode);}}
   }
   Audit(title,"✓");status.Text=title+" · "+L("Sonucu doğrulamak için tekrar tara|Erneut prüfen|Rescan to verify");
  }catch(Exception e){Audit(title,"! "+e.Message);Error(e);}finally{busy=false;progress.Style=ProgressBarStyle.Blocks;}
 }
 void Settings(){
  ExtraSettings();
  LabelAt(area,"Rapor logosu · PNG / JPG|Berichtslogo · PNG / JPG|Report logo · PNG / JPG",0,0,720,43,12,true);
  Btn(area,"Logo seç|Logo wählen|Choose logo",0,48,210,()=>{using(var f=new OpenFileDialog{Filter="PNG / JPEG|*.png;*.jpg;*.jpeg"})if(f.ShowDialog()==DialogResult.OK){if(new FileInfo(f.FileName).Length>2000000)throw new IOException("Max. 2 MB");using(var img=System.Drawing.Image.FromFile(f.FileName)){}logo=f.FileName;Prefs();logoPath.Text=logo;}});
  Btn(area,"Kaldır|Entfernen|Remove",224,48,150,()=>{logo="";Prefs();logoPath.Text=logo;},true);
  logoPath=LabelAt(area,logo,0,90,730,40);
  Btn(area,"Yerel klasör|Lokaler Ordner|Local folder",0,144,230,()=>Process.Start(dir));
  LabelAt(area,dir,0,187,730,40);
  LabelAt(area,"Puan = başarılı / ölçülebilen kontroller. Bilgi ve bilinmeyenler hariç. VRAM tahminidir. Windows 11 için PC Health Check ile doğrula. Intune kaydı uyumluluğu kanıtlamaz.|Wert = bestanden / messbar, ohne Info und Unbekannt. VRAM ist geschätzt. Windows 11 mit PC Health Check bestätigen. Intune-Eintrag belegt keine Konformität.|Score = passed / measured, excluding info and unknown. VRAM is estimated. Verify Windows 11 with PC Health Check. Intune evidence does not prove compliance.",0,558,720,108);
  LabelAt(area,"Son iki tarama yerel XML dosyalarında saklanır. Raporları paylaşmadan önce kişisel verileri kontrol et.|Zwei Scans bleiben lokal als XML. Vor Weitergabe persönliche Daten prüfen.|Two scans are stored as local XML files. Review personal data before sharing.",0,668,720,82);
 }
 void Reports(){
  if(current==null){LabelAt(area,"Önce tara|Zuerst scannen|Scan first",0,0,730,40);return;}
  string[] types={"HTML","PDF","TXT","Excel · XLSX","Teslim|Übergabe|Handover","XML"};
  for(int i=0;i<6;i++){int j=i;Btn(area,types[i],i*125,0,117,()=>Export(j));}
  LabelAt(area,"Excel için diğer bilgisayarların XML raporlarını seç. PDF için yazdırma ekranında PDF seç.|Für Excel weitere XML-Berichte wählen. Im Druckdialog PDF wählen.|Choose other XML reports for Excel. Select PDF in the print dialog.",0,47,745,53);
  if(previous==null){LabelAt(area,"İkinci taramadan sonra değişiklikler görünür.|Änderungen erscheinen nach dem zweiten Scan.|Changes appear after the second scan.",0,120,730,60);return;}
  LabelAt(area,previous.Date+"     →     "+current.Date,0,106,730,32,11,true);
  var diff=new List<Entry>();var old=previous.Rows.ToList();
  foreach(var x in current.Rows){var y=old.FirstOrDefault(e=>e.Name==x.Name && e.Group==x.Group);if(y!=null)old.Remove(y);
   if(y==null||x.Value!=y.Value||x.State!=y.State)diff.Add(new Entry(x.Group,x.Name,(y==null?"—":L(y.Value)+" ("+State(y)+")")+" → "+L(x.Value),x.State,x.Tip));}
  foreach(var e in old)diff.Add(new Entry(e.Group,e.Name,L(e.Value)+" → —",3,""));
  if(diff.Count==0)LabelAt(area,"Değişiklik yok|Keine Änderungen|No changes",0,154,720,34);else Grid(diff,150);
 }
 string E(string x){return WebUtility.HtmlEncode(x);}
 List<string[]> Table(Snapshot s){
  var rows=new List<string[]>();foreach(var e in s.Rows)rows.Add(new[]{s.Host,s.Date,s.Asset,s.Employee,s.Department,L(pages[e.Group]),L(e.Name),L(e.Value),State(e),e.State>0?L(e.Tip):""});return rows;}
 string[] Head(){return new[]{"PC",L("Tarih|Datum|Date"),L(fields[2]),L(fields[0]),L(fields[1]),L("Bölüm|Bereich|Section")}.Concat(headers.Select(L)).ToArray();}
 string Html(bool hand,bool print){
  var s=current;var b=new StringBuilder("<!doctype html><meta charset=utf-8><title>Workstation Pro - IT Toolbox</title><style>body{font:14px Segoe UI,sans-serif;color:#142442;max-width:1080px;margin:4% auto}table{width:100%;border-collapse:collapse}td,th{padding:9px;border-bottom:1px solid #dfe7f3;text-align:left;overflow-wrap:anywhere;max-width:265px}th{background:#e5efff}tr{break-inside:avoid}h1{color:#1D54C9}img{max-width:160px;max-height:70px;float:right}button{background:#1D54C9;color:white;padding:10px;border:none}@media print{button{display:none}body{font-size:10pt}td{padding:5px}}</style>");
  if(File.Exists(logo)&&new FileInfo(logo).Length<=2000000)b.Append("<img src='data:image/"+(logo.EndsWith(".png",StringComparison.OrdinalIgnoreCase)?"png":"jpeg")+";base64,"+Convert.ToBase64String(File.ReadAllBytes(logo))+"'>");
  b.Append("<button onclick='print()'>PDF / "+L("Yazdır|Drucken|Print")+"</button><h1>"+(hand?L("Cihaz teslim tutanağı|Geräteübergabe|Device handover"):"Workstation Pro - IT Toolbox · "+s.Score())+"</h1><p>"+E(s.Host)+" · "+E(s.Date)+"</p>");
  Branding(b,s,hand);
  var values=new[]{s.Employee,s.Department,s.Asset};
  for(int i=0;i<3;i++)b.Append("<p>"+L(fields[i])+"  —  "+E(string.IsNullOrEmpty(values[i])?"__________________":values[i])+"</p>");
  b.Append("<table><thead><tr>"+string.Join("",headers.Select(x=>"<th>"+L(x)+"</th>"))+"</tr></thead><tbody>");
  foreach(var e in s.Rows.Where(x=>!hand||x.Group==1&&(x.Name.StartsWith("Bilgisayar")||x.Name.StartsWith("Seri")||x.Name=="CPU"||x.Name=="RAM"||x.Name=="Windows")))
   b.Append("<tr><td>"+E(L(e.Name))+"</td><td>"+E(L(e.Value))+"</td><td style='color:"+(e.State==0?"#06754e":e.State==2?"#b32441":e.State<0?"#405778":"#895000")+"'>"+State(e)+"</td><td>"+(e.State>0?E(L(e.Tip)):"")+"</td></tr>");
  b.Append("</tbody></table>");
  if(!hand && findings.Count>0){
   b.Append("<h2>"+L(pages[9])+" · "+E(analysisTime)+"</h2><table>");
   foreach(var e in findings)b.Append("<tr><td>"+E(L(e.Name))+"</td><td>"+E(L(e.Value))+"</td><td>"+State(e)+"</td><td>"+(e.State>0?E(L(e.Tip)):"")+"</td></tr>");
   b.Append("</table>");
  }
  if(!hand){Comparison(b);AssessmentReport(b);}
  if(hand)b.Append("<p>"+L("Aksesuarlar|Zubehör|Accessories")+" _______________________________________</p><p>"+L("Teslim tarihi|Übergabedatum|Handover date")+" ______________________</p><br><br>"+L("Teslim eden|Übergeben von|Issued by")+" ____________________　"+L("Teslim alan|Empfänger|Received by")+" ____________________");
  if(print)b.Append("<script>window.onload=()=>window.print()</script>");return b.ToString();
 }
 void Export(int i){
  string ext=new[]{"html","html","txt","xlsx","html","xml"}[i];
  var data=new List<string[]>{Head()};data.AddRange(Table(current));
  if(i==3)using(var f=new OpenFileDialog{Filter="Workstation XML|*.xml",Multiselect=true,Title=L("Ek raporlar · Yalnız bu PC için İptal|Weitere Berichte · Abbrechen für diesen PC|Extra reports · Cancel for this PC only")})
   if(f.ShowDialog()==DialogResult.OK)foreach(string path in f.FileNames)using(var reader=System.Xml.XmlReader.Create(path,new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,MaxCharactersInDocument=5000000,XmlResolver=null}))data.AddRange(Table((Snapshot)new XmlSerializer(typeof(Snapshot)).Deserialize(reader)));
  using(var save=new SaveFileDialog{Filter=ext+"|*."+ext,FileName="WCP-"+current.Host+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"."+ext}){
   if(save.ShowDialog()!=DialogResult.OK)return;string path=save.FileName;
   if(!Path.GetExtension(path).Equals("."+ext,StringComparison.OrdinalIgnoreCase))throw new IOException(ext);
   if(i==3)Workbook(path,data);
   else if(i==5){SaveScan();File.Copy(FileAt("last"),path,true);}
   else if(i==2)File.WriteAllLines(path,data.Select(row=>string.Join("\t",row)),Encoding.UTF8);
   else{File.WriteAllText(path,Html(i==4,i==1),Encoding.UTF8);Process.Start(path);}
   Audit("Rapor|Bericht|Report",ext);status.Text=path;
  }
 }
 static void Workbook(string path,List<string[]> rows){
  using(var fs=File.Create(path))using(var z=new ZipArchive(fs,ZipArchiveMode.Create)){
   Action<string,string> put=(n,v)=>{using(var w=new StreamWriter(z.CreateEntry(n).Open()))w.Write(v);};
   string ns="http://schemas.openxmlformats.org/",rel=ns+"officeDocument/2006/relationships",ss=ns+"spreadsheetml/2006/main";
   put("[Content_Types].xml","<Types xmlns='"+ns+"package/2006/content-types'><Default Extension='rels' ContentType='application/vnd.openxmlformats-package.relationships+xml'/><Default Extension='xml' ContentType='application/xml'/><Override PartName='/xl/workbook.xml' ContentType='application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml'/><Override PartName='/xl/worksheets/sheet1.xml' ContentType='application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml'/></Types>");
   string rc="<Relationships xmlns='"+ns+"package/2006/relationships'><Relationship Id='rId1' Type='"+rel+"/";
   put("_rels/.rels",rc+"officeDocument' Target='xl/workbook.xml'/></Relationships>");
   put("xl/_rels/workbook.xml.rels",rc+"worksheet' Target='worksheets/sheet1.xml'/></Relationships>");
   put("xl/workbook.xml","<workbook xmlns='"+ss+"' xmlns:r='"+rel+"'><sheets><sheet name='Workstation' sheetId='1' r:id='rId1'/></sheets></workbook>");
   var sb=new StringBuilder("<worksheet xmlns='"+ss+"'><sheetViews><sheetView workbookViewId='0'><pane ySplit='1' topLeftCell='A2' state='frozen'/></sheetView></sheetViews><cols><col min='1' max='7' width='24' customWidth='1'/><col min='8' max='8' width='64' customWidth='1'/><col min='9' max='10' width='30' customWidth='1'/></cols><sheetData>");
   foreach(var row in rows){sb.Append("<row>");foreach(var x in row)sb.Append("<c t='inlineStr'><is><t>"+System.Security.SecurityElement.Escape(x)+"</t></is></c>");sb.Append("</row>");}
   put("xl/worksheets/sheet1.xml",sb+"</sheetData><autoFilter ref='A1:J"+rows.Count+"'/></worksheet>");
  }
 }
}
