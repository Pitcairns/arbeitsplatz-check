using System.Text;
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Media;
partial class Pro{
 string analysisTime="";
 List<Entry> findings=new List<Entry>();
 void Diagnostics(){
  Btn(area,"Tanılamayı çalıştır|Diagnose starten|Run diagnostics",0,0,240,()=>RunTool(Analyze));
  Btn(area,"Güvenilirlik|Zuverlässigkeit|Reliability",255,0,191,()=>Process.Start(Probe.Sys("perfmon.exe"),"/rel"),true);
  Btn(area,"Görev yöneticisi|Task-Manager|Task Manager",461,0,245,()=>Process.Start(Probe.Sys("Taskmgr.exe")),true);
  LabelAt(area,"Son 7 gün · Günlük başına son 1.500 olay. Anlık yük olası bir ipucudur.|7 Tage · Bis zu 1.500 Ereignisse je Protokoll. Last ist eine Momentaufnahme.|7 days · Last 1,500 events per log. Load is a snapshot.",0,44,728,56);
  if(findings.Count>0)Grid(findings,104);
  else{
   Guide(110,"01    CPU / RAM / Disk","Anlık yükü, boş alanı ve en çok kaynak kullanan uygulamaları incele.|Auslastung, freien Speicher und aktive Prozesse prüfen.|Check current load, free space and the busiest processes.");
   Guide(209,"02    Windows","Mavi ekran, donma ve beklenmedik kapanma kayıtlarını karşılaştır.|Bluescreens, Hänger und unerwartete Abschaltungen prüfen.|Review blue screens, freezes and unexpected shutdowns.");
   Guide(308,"03    Plug and Play","Sürücü ve aygıt hataları için Windows hata kodunu bul.|Windows-Fehlercodes für Geräte und Treiber anzeigen.|Find Windows error codes for devices and drivers.");
  }
 }
 List<Entry> Analyze(){
  var f=new List<Entry>();
  string task="Görev yöneticisinde doğrula|Im Task-Manager prüfen|Check Task Manager";
  string events="Olay kimliğini incele|Ereignis-ID prüfen|Review event ID";
  string drivers="Aygıt yöneticisinde sürücüyü kontrol et|Treiber im Geräte-Manager prüfen|Check driver in Device Manager";
  foreach(string key in new[]{"CPU","RAM","Disk"}){
   try{
    double load=key=="CPU"?Probe.Cpu():key=="RAM"?Probe.Ram():100*(1-Probe.Disk().AvailableFreeSpace/(double)Probe.Disk().TotalSize);
    f.Add(new Entry(9,key,load.ToString("0.#")+"%",load>=(key=="Disk"?90:85)?1:0,key=="Disk"?"Depolama ayarlarını aç|Speicher prüfen|Check storage":task));
   }catch{f.Add(new Entry(9,key,Probe.NA,3,task));}
  }
  try{
   var proc=Probe.W("Win32_PerfFormattedData_PerfProc_Process").Where(o=>Convert.ToInt64(o["IDProcess"])>0).Select(o=>new{n=o["Name"]+" #"+o["IDProcess"],cpu=Convert.ToDouble(o["PercentProcessorTime"])/Environment.ProcessorCount,mem=Convert.ToDouble(o["WorkingSetPrivate"])/1048576}).ToList();
   foreach(var p in proc.OrderByDescending(x=>x.cpu).Take(4).Union(proc.OrderByDescending(x=>x.mem).Take(4)))f.Add(new Entry(9,p.n,"CPU "+p.cpu.ToString("0.#")+"% · RAM "+p.mem.ToString("0")+" MiB",p.cpu>40?1:-1,task));
  }catch{f.Add(new Entry(9,"Process",Probe.NA,3,task));}
  try{
   var devices=Probe.W("Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0");
   foreach(var d in devices.Take(30))f.Add(new Entry(9,"PnP · "+d["ConfigManagerErrorCode"],d["Name"]+" "+d["Manufacturer"],1,drivers));
   if(devices.Count==0)f.Add(new Entry(9,"PnP","0",0,""));
  }catch{f.Add(new Entry(9,"PnP",Probe.NA,3,drivers));}
  foreach(var name in new[]{"System","Application"}){
   try{
    var hits=new Dictionary<string,int>();var last=new Dictionary<string,string>();
    using(var log=new EventLog(name)){
     var entries=log.Entries;int count=entries.Count;
     for(int i=count-1;i>=Math.Max(0,count-1500);i--){
      var e=entries[i];if(e.TimeGenerated<DateTime.Now.AddDays(-7))break;
      int id=(int)(e.InstanceId&65535);
      string key=e.Source+" · "+id;
      if(name=="System"&&id==1001&&(e.Source.Contains("ErrorReporting")||e.Source.Contains("BugCheck")))key="BSOD · "+key;
      else if(name=="System"&&(id==6008||id==41&&e.Source.Contains("Kernel-Power")))key=L("Beklenmedik kapanma|Unerwartetes Herunterfahren|Unexpected shutdown")+" · "+key;
      else if(id==1002&&name=="Application")key=L("Donma|Hänger|Hang")+" · "+key;
      else if(e.EntryType!=EventLogEntryType.Error)continue;
      if(!hits.ContainsKey(key)){hits[key]=0;last[key]=e.TimeGenerated.ToString("yyyy-MM-dd HH:mm");}
      hits[key]++;
     }
    }
    foreach(string key in hits.Keys.OrderByDescending(k=>k.StartsWith("BSOD")).ThenByDescending(k=>hits[k]).Take(25)){
     string tip=key.StartsWith("BSOD")?"Minidump ve sürücüleri incele|Minidump und Treiber prüfen|Review minidump and drivers":
      key.Contains("Kernel-Power")?"Güç ve sıcaklığı kontrol et|Strom und Temperatur prüfen|Check power and temperature":
      key.Contains("1002")?"Uygulama güncellemelerini kontrol et|App-Updates prüfen|Check app updates":events;
     f.Add(new Entry(9,key,hits[key]+" ×   "+last[key],key.StartsWith("BSOD")?2:1,tip));}
    if(hits.Count==0)f.Add(new Entry(9,name,"0",0,""));
   }catch{f.Add(new Entry(9,name,Probe.NA,3,events));}
  }
  return f;
 }
 async void RunTool(Func<List<Entry>> action){
  busy=true;progress.Style=ProgressBarStyle.Marquee;status.Text=L("İnceleniyor…|Prüfung läuft…|Checking…");
  try{
   var list=await Task.Run(action);
   if(page==9){findings=list;analysisTime=DateTime.Now.ToString("yyyy-MM-dd HH:mm");}else deviceRows=list;
   Audit(pages[page],string.Join(" · ",list.Take(3).Select(x=>L(x.Name)+" "+L(x.Value))));
   RefreshPage(page);Render();
  }catch(Exception e){Error(e);}finally{busy=false;progress.Style=ProgressBarStyle.Blocks;}
 }
 List<Entry> deviceRows=new List<Entry>();
 void Guide(int y,string name,string detail){
  var card=Box(area,0,y,728,90);
  LabelAt(card,name,16,6,685,30,11,true);
  LabelAt(card,detail,16,35,685,48).ForeColor=Muted;
 }
 void Devices(){
  string[] names={"Klavye|Tastatur|Keyboard","Fare|Maus|Mouse","Piksel testi|Pixeltest|Pixel test","Kamera|Kamera|Camera","Mikrofon|Mikrofon|Microphone","Sol kanal|Links|Left speaker","Sağ kanal|Rechts|Right speaker","USB","Pil raporu|Akkubericht|Battery report","Disk · 64 MiB"};
  for(int i=0;i<names.Length;i++){int j=i;
   Btn(area,names[i],(i%5)*148,48*(i/5),140,()=>{
    if(j==0)KeyboardTest();else if(j==1)MouseTest();else if(j==2)Pixels();
    else if(j==3)Process.Start("microsoft.windows.camera:");
    else if(j==4)Process.Start(Probe.Sys("control.exe"),"mmsys.cpl,,1");
    else if(j<7)Tone(j==5);
    else if(j==7)RunTool(()=>Probe.W("Win32_PnPEntity WHERE Present=True").Where(x=>Convert.ToString(x["PNPDeviceID"]).StartsWith("USB",StringComparison.OrdinalIgnoreCase)).Select(x=>new Entry(10,"USB",x["Name"]+" · "+x["Status"],-1,"")).DefaultIfEmpty(new Entry(10,"USB","—",-1,"")).ToList());
    else if(j==8)Battery();else DiskBench();
   },i>=5);
  }
  LabelAt(area,"Kamera ve mikrofon Windows'ta açılır. Kayıt sekmesinde seviye çubuğuna bak. Ses testi öncesi sesi kıs.|Kamera und Mikrofon in Windows. Pegel unter Aufnahme prüfen. Lautstärke zuerst senken.|Camera and microphone open in Windows. Watch the recording level meter. Lower volume first.",0,98,740,60);
  if(deviceRows.Count>0)Grid(deviceRows,168);
  else{
   Guide(170,"01    "+L(names[2]),"Renk için sol tık. Çıkmak için Esc veya sağ tık.|Linksklick wechselt die Farbe. Esc oder Rechtsklick beendet.|Click to change color. Esc or right-click exits.");
   Guide(270,"02    USB / "+L(names[8]),"USB aygıtlarını listele veya Windows pil raporunu aç.|USB-Geräte anzeigen oder Windows-Akkubericht öffnen.|List connected USB devices or open the Windows battery report.");
   Guide(370,"03    Disk","Ölçüm için bir klasör seç. Test 64 MiB geçici veri kullanır.|Ordner wählen. Der Test verwendet 64 MiB temporäre Daten.|Choose a folder for a 64 MiB temporary read and write test.");
  }
 }
 Form Dialog(string title){return new Form{Text=L(title),Font=Font,ClientSize=new Size(788,370),BackColor=BackColor,ForeColor=Ink,StartPosition=FormStartPosition.CenterParent,KeyPreview=true};}
 void KeyboardTest(){
  using(var f=Dialog("Klavye · Esc çıkış|Tastatur · Esc schließen|Keyboard · Esc to close")){
   LabelAt(f,"Pencere açıkken bir tuşa bas. Tuşlar kaydedilmez.|Taste drücken. Keine Speicherung.|Press a key in this window. Keys are not saved.",18,10,750,44);
   var keys=new Dictionary<Keys,Label>();
   var lines=new[]{"F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 F12 Delete","Oemtilde D1 D2 D3 D4 D5 D6 D7 D8 D9 D0 Back","Tab Q W E R T Y U I O P OemOpenBrackets OemCloseBrackets","CapsLock A S D F G H J K L Oem1 Return","ShiftKey Z X C V B N M Oemcomma OemPeriod Up","ControlKey Menu Space Left Down Right"};
   for(int row=0;row<lines.Length;row++){
    var items=lines[row].Split(' ');int width=750/items.Length;
    for(int col=0;col<items.Length;col++){
     string name=items[col];Keys key=(Keys)Enum.Parse(typeof(Keys),name);
     var l=LabelAt(f,name.StartsWith("Oem")?"·":name.StartsWith("D")&&name.Length==2?name.Substring(1):name,col*width+17,62+row*41,width-4,36,9,true);
     l.BackColor=Paper;l.TextAlign=ContentAlignment.MiddleCenter;keys[key]=l;
    }
   }
   var msg=LabelAt(f,"…",18,317,740,36,13,true);
   f.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Escape){f.Close();return;}msg.Text=e.KeyCode.ToString();Label l;if(keys.TryGetValue(e.KeyCode,out l)){l.BackColor=Accent;l.ForeColor=Color.White;}e.SuppressKeyPress=true;};
   f.ShowDialog(this);
  }
 }
 void MouseTest(){
  using(var f=Dialog("Fare|Maus|Mouse")){
   int a=0,b=0,c=0,d=0,w=0;
   var pad=Box(f,22,18,735,224);pad.BackColor=Accent;
   var msg=LabelAt(f,"",18,251,753,90,11,true);
   Action show=()=>msg.Text=L("Sol|Links|Left")+" "+a+"     "+L("Sağ|Rechts|Right")+" "+b+"     "+L("Orta|Mitte|Middle")+" "+c+"     "+L("Çift|Doppel|Double")+" "+d+"     "+L("Tekerlek|Rad|Wheel")+" "+w;
   pad.Paint+=(o,e)=>TextRenderer.DrawText(e.Graphics,L("Buraya tıkla|Hier klicken|Click here"),Font,pad.ClientRectangle,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
   pad.MouseDown+=(o,e)=>{if(e.Button==MouseButtons.Left)a++;if(e.Button==MouseButtons.Right)b++;if(e.Button==MouseButtons.Middle)c++;if(e.Clicks==2)d++;show();};
   f.MouseWheel+=(o,e)=>{w+=e.Delta;show();};show();f.ShowDialog(this);
  }
 }
 void Pixels(){
  using(var f=Dialog("Esc")){
   int i=0;var colors=new[]{Color.White,Color.Red,Color.Lime,Color.Blue,Color.Black,Color.Gray};
   f.FormBorderStyle=FormBorderStyle.None;f.StartPosition=FormStartPosition.Manual;f.Bounds=Screen.FromControl(this).Bounds;f.BackColor=colors[0];f.TopMost=true;
   Action next=()=>{if(++i==colors.Length)f.Close();else f.BackColor=colors[i];};
   f.MouseDown+=(o,e)=>{if(e.Button==MouseButtons.Right)f.Close();else next();};
   f.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Escape)f.Close();else next();};f.ShowDialog(this);
  }
 }
 async void Tone(bool left){
  busy=true;
  try{await Task.Run(()=>{
   using(var ms=new MemoryStream())using(var w=new BinaryWriter(ms)){
    int hz=44100,n=hz;
    w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(36+n*4);w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)2);w.Write(hz);w.Write(hz*4);w.Write((short)4);w.Write((short)16);w.Write(Encoding.ASCII.GetBytes("data"));w.Write(n*4);
    for(int i=0;i<n;i++){short value=(short)(3000*Math.Sin(i*2*Math.PI*440/hz)*Math.Min(1,Math.Min(i,n-i)/900.0));w.Write(left?value:(short)0);w.Write(left?(short)0:value);}
    ms.Position=0;using(var player=new SoundPlayer(ms))player.PlaySync();
   }
  });}catch(Exception e){Error(e);}finally{busy=false;}
 }
 async void Battery(){
  busy=true;
  try{string p=PathFor("battery-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".html");await Task.Run(()=>Probe.Cmd("powercfg.exe","/batteryreport /output \""+p+"\""));Process.Start(p);Audit("Battery report","OK");}
  catch(Exception e){Error(e);}finally{busy=false;}
 }
 void DiskBench(){
  using(var pick=new FolderBrowserDialog()){
   if(pick.ShowDialog()!=DialogResult.OK)return;
   string path=pick.SelectedPath;
   if(!Ask(path+"\n"+L("64 MiB geçici dosya yazılıp okunacak ve silinecek. Önbellek sonucu etkileyebilir.|64 MiB temporär schreiben, lesen und löschen. Cache beeinflusst Ergebnis.|Write, read and delete a 64 MiB test file. Cache may affect results.")))return;
   if(page==14)Collect(()=>Bench(path));else RunTool(()=>Bench(path));
  }
 }
 static List<Entry> Bench(string folder){
  var data=new byte[1048576];new Random().NextBytes(data);
  using(var stream=new FileStream(Path.Combine(folder,Guid.NewGuid()+".tmp"),FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,65536,FileOptions.WriteThrough|FileOptions.DeleteOnClose)){
   var t=Stopwatch.StartNew();for(int i=0;i<64;i++)stream.Write(data,0,data.Length);stream.Flush(true);double write=64/t.Elapsed.TotalSeconds;
   stream.Position=0;t.Restart();long count=0;int len;while((len=stream.Read(data,0,data.Length))>0)count+=len;
   if(count!=67108864)throw new IOException();
   return new List<Entry>{new Entry(10,"Yazma|Schreiben|Write",write.ToString("0.#")+" MiB/s",-1,""),new Entry(10,"Okuma|Lesen|Read",(64/t.Elapsed.TotalSeconds).ToString("0.#")+" MiB/s",-1,"")};
  }
 }
}
