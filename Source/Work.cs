using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading.Tasks;
partial class Pro{
 string PathFor(string file){return Path.Combine(dir,file);}
 string[] Lines(string file){return File.Exists(PathFor(file))?File.ReadAllLines(PathFor(file)):new string[0];}
 string[] packages={"Google.Chrome","Mozilla.Firefox","Microsoft.Office","Microsoft.Teams","Adobe.Acrobat.Reader.64-bit","7zip.7zip","VideoLAN.VLC","Notepad++.Notepad++","Microsoft.VisualStudioCode","Zoom.Zoom","TheDocumentFoundation.LibreOffice","Microsoft.PowerToys"};
 static bool ValidId(string id){return id.Length<=110 && Regex.IsMatch(id,@"\A[A-Za-z0-9][A-Za-z0-9_+.-]*\.[A-Za-z0-9_+-]+\z");}
 ListBox ListAt(int x,int y,int w,int h,bool checks=false){
  ListBox list=checks?(ListBox)new CheckedListBox{CheckOnClick=true}:new ListBox();
  list.BackColor=Paper;list.ForeColor=Ink;list.IntegralHeight=false;list.HorizontalScrollbar=true;
  area.Controls.Add(list);list.SetBounds(x,y,w,h);return list;
 }
 void Records(){
  LabelAt(area,"Müşteri ve cihaz kaydı|Kunden- und Gerätedaten|Customer and device record",0,0,720,32,12,true);
  LabelAt(area,"Müşteri|Kunde|Customer",0,36,230,25);
  LabelAt(area,"Cihaz / envanter|Gerät / Inventar|Device / asset",247,36,235,25);
  LabelAt(area,"Servis notu|Servicenotiz|Service note",494,36,225,25);
  var person=Input(area,current==null?"":current.Employee,0,66,235);
  var pc=Input(area,current==null||current.Asset==""?Environment.MachineName:current.Asset,247,66,235);
  var note=Input(area,"",494,66,235);
  var entries=ListAt(0,164,730,270);entries.Anchor=AnchorStyles.Left|AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Right;
  var search=Input(area,"",247,111,235);
  Action reload=()=>{
   entries.BeginUpdate();entries.Items.Clear();
   foreach(string item in Lines("service.log").Reverse().Where(x=>x.IndexOf(search.Text,StringComparison.CurrentCultureIgnoreCase)>=0))entries.Items.Add(item);
   entries.EndUpdate();
  };
  Btn(area,"Kayıt ekle|Eintrag hinzufügen|Add record",0,104,235,()=>{
   if(pc.Text.Trim()==""||person.Text.Trim()=="")throw new Exception(L("Müşteri ve cihaz gir.|Kunde und Gerät eingeben.|Enter customer and device."));
   Audit("Servis|Service|Service",person.Text+"  /  "+pc.Text+"  /  "+note.Text);note.Clear();search.Clear();reload();});
  LabelAt(area,"← Geçmişte ara|← Verlauf durchsuchen|← Search history",492,106,237,33);
  search.TextChanged+=(o,e)=>reload();reload();
  LabelAt(area,"Kayıtlar bu kullanıcıda service.log dosyasına yazılır.|Lokale Einträge in service.log.|Records are saved locally in service.log.",0,445,720,35).Anchor=AnchorStyles.Bottom|AnchorStyles.Left;
 }
 void Installer(){
  LabelAt(area,"WinGet paketleri|WinGet-Pakete|WinGet packages",0,0,360,35,12,true);
  var choices=(CheckedListBox)ListAt(0,44,353,315,true);
  string[] extras=Lines("packages.txt").Where(ValidId).ToArray();
  foreach(var id in packages.Concat(extras).Distinct(StringComparer.OrdinalIgnoreCase))choices.Items.Add(id);
  var extra=Input(area,"",0,376,225);
  Btn(area,"Ekle|Hinzufügen|Add",234,370,119,()=>{
   string id=extra.Text.Trim();
   if(!ValidId(id))throw new Exception("WinGet ID · Microsoft.PowerToys");
   if(!choices.Items.Cast<string>().Contains(id,StringComparer.OrdinalIgnoreCase)){File.AppendAllText(PathFor("packages.txt"),id+Environment.NewLine);choices.Items.Add(id,true);}
   extra.Clear();
  });
  LabelAt(area,"Özel WinGet kimliği · Örn. Git.Git|Eigene WinGet-ID · z. B. Git.Git|Custom WinGet ID · e.g. Git.Git",0,411,355,51);
  LabelAt(area,"Hazırlama profili|Einrichtungsprofil|Setup profile",382,0,348,35,12,true);
  var profiles=new ComboBox{DropDownStyle=ComboBoxStyle.DropDown};area.Controls.Add(profiles);profiles.SetBounds(382,44,345,30);
  string profilesDir=PathFor("Profiles");Directory.CreateDirectory(profilesDir);
  foreach(var f in Directory.GetFiles(profilesDir,"*.plan"))profiles.Items.Add(Path.GetFileNameWithoutExtension(f));
  profiles.Text=L("Yeni personel|Neue Mitarbeiter|New employee");
  Func<string> name=()=>{
   string n=profiles.Text.Trim();if(!Regex.IsMatch(n,@"\A[\p{L}\p{N} _-]{1,48}\z"))throw new Exception(L("Profil adını kontrol et.|Profilnamen prüfen.|Check profile name."));
   return Path.Combine(profilesDir,n+".plan");};
  var steps=(CheckedListBox)ListAt(382,130,345,125,true);
  foreach(var x in new[]{"Ön tarama|Vorprüfung|Initial scan","Windows Update ekranı|Windows Update öffnen|Open Windows Update","Projekte / Scans / Vorlagen","Son tarama ve güvenlik|Abschlussprüfung|Final security scan","Teslim belgesi|Übergabebeleg|Handover form"})steps.Items.Add(L(x));
  Func<string[]> plan=()=>steps.CheckedIndices.Cast<int>().Select(i=>"#"+i).Concat(choices.CheckedItems.Cast<string>()).ToArray();
  Btn(area,"Kaydet|Speichern|Save",382,82,165,()=>{
   string path=name();if(File.Exists(path)&&!Ask(L("Profil değiştirilsin mi?|Profil ersetzen?|Replace profile?")))return;
   File.WriteAllLines(path,plan());if(!profiles.Items.Contains(profiles.Text.Trim()))profiles.Items.Add(profiles.Text.Trim());status.Text=L("Kaydedildi|Gespeichert|Saved");},true);
  Btn(area,"Yükle|Laden|Load",558,82,169,()=>{
   var data=File.ReadAllLines(name());
   foreach(var list in new[]{steps,choices})for(int i=0;i<list.Items.Count;i++)list.SetItemChecked(i,data.Contains(list==steps?"#"+i:list.Items[i].ToString()));
  },true);
  LabelAt(area,"Klasörler kullanıcı profilinde açılır. Belge için son tarama çalışır. WinGet lisans onayı isteyebilir.|Ordner im Benutzerprofil. Beleg löst Abschlussprüfung aus. Lizenzabfragen möglich.|Folders go in your user profile. Handover runs a final scan. WinGet may prompt for licenses.",382,255,345,101);
  Btn(area,"Seçimi uygula|Auswahl ausführen|Run selection",382,370,345,()=>{
   string[] ids=choices.CheckedItems.Cast<string>().ToArray();
   int[] tasks=steps.CheckedIndices.Cast<int>().ToArray();
   if(ids.Length+tasks.Length==0)throw new Exception(L("Seçim yap.|Auswahl treffen.|Select an action."));
   var summary=string.Join("\n",steps.CheckedItems.Cast<string>().Concat(ids));
   if(Ask(summary+"\n\n"+L("Paketleri ve adımları doğruladın mı?|Pakete und Schritte bestätigt?|Confirm packages and actions?")))ExecutePlan(ids,tasks);
  });
 }
 async Task<Snapshot> ReadPC(){
  return await Task.Run(()=>Probe.Run((g,k)=>BeginInvoke((Action)(()=>status.Text=L(pages[g])+"   /   "+L(k)))));
 }
 void Store(Snapshot s){
  if(current!=null){SaveScan();File.Copy(FileAt("last"),FileAt("previous"),true);previous=current;s.Asset=current.Asset;s.Employee=current.Employee;s.Department=current.Department;}
  current=s;SaveScan();Audit("Tarama|Prüfung|Scan",s.Score());
 }
 async void ExecutePlan(string[] ids,int[] tasks){
  busy=true;progress.Style=ProgressBarStyle.Marquee;
  var result=new List<string>();
  try{
   var exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WindowsApps\winget.exe");
   if(ids.Any(id=>!ValidId(id)))throw new Exception("WinGet ID");
   if(ids.Length>0&&!File.Exists(exe))throw new Exception("Microsoft Store → App Installer (WinGet)");
   if(tasks.Contains(0))Store(await ReadPC());
   if(tasks.Contains(1))Process.Start("ms-settings:windowsupdate");
   if(tasks.Contains(2)){
    foreach(var n in new[]{"Projekte","Scans","Vorlagen"})Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),n));
    Audit("Projekte / Scans / Vorlagen","OK");}
   foreach(var id in ids){
    status.Text="WinGet  /  "+id;
    using(var p=Process.Start(new ProcessStartInfo(exe,"install --exact --source winget --id "+id){UseShellExecute=true})){
     await Task.Run(()=>p.WaitForExit());string outcome=id+"   "+(p.ExitCode==0?"OK":"Exit "+p.ExitCode);result.Add(outcome);Audit("WinGet",outcome);}
   }
   if(tasks.Contains(3)||tasks.Contains(4))Store(await ReadPC());
   if(tasks.Contains(4))Export(4);
   if(result.Count>0)MessageBox.Show(this,string.Join("\n",result),"WinGet");
  }catch(Exception e){Error(e);}finally{busy=false;progress.Style=ProgressBarStyle.Blocks;if(renderedScan!=current)Render();}
 }
 void Management(){
  LabelAt(area,"Windows yönetim araçları|Windows-Verwaltung|Windows management",0,0,720,38,12,true);
  string[] items={"Bilgisayar adını değiştir|PC umbenennen|Rename PC","Kullanıcı hesapları|Benutzerkonten|User accounts","Paylaşımlar|Freigaben|Shared folders","Yazıcılar|Drucker|Printers","Hizmetler|Dienste|Services","Başlangıç uygulamaları|Autostart|Startup apps","Uygulama kaldır|Apps deinstallieren|Uninstall apps","Windows lisansı|Aktivierung|Activation","Aygıt yöneticisi|Geräte-Manager|Device Manager","Olay görüntüleyici|Ereignisanzeige|Event Viewer"};
  string[] paths={"ms-settings:about","ms-settings:otherusers","fsmgmt.msc","ms-settings:printers","services.msc","ms-settings:startupapps","ms-settings:appsfeatures","ms-settings:activation","devmgmt.msc","eventvwr.msc"};
  for(int i=0;i<items.Length;i++){int j=i;Btn(area,items[i],i%2*370,55+56*(i/2),355,()=>{
   var path=paths[j];if(path.EndsWith(".msc"))Process.Start(Probe.Sys("mmc.exe"),"\""+Probe.Sys(path)+"\"");else Process.Start(path);
  });}
  LabelAt(area,"Değişiklikleri Windows ekranında onayla. Bazı araçlar Windows sürümüne göre değişir.|Änderungen in Windows bestätigen. Verfügbarkeit je nach Edition.|Confirm changes in Windows. Available tools vary by edition.",0,353,730,76);
 }
}
