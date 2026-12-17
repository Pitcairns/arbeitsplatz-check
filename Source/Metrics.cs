using System.Threading.Tasks;
using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Diagnostics;
using System.Management;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Drawing;
using Microsoft.Win32;
using System.Security.Cryptography;
partial class Pro{
 readonly Dictionary<int,List<Entry>> lab=new Dictionary<int,List<Entry>>();
 Timer monitor=new Timer{Interval=3000};
 bool polling;
 Panel netGraph;
 Label netRead;
 List<double> incoming=new List<double>(),outgoing=new List<double>(),wifi=new List<double>();
 DateTime lastRead; long lastIn,lastOut;
 int lost;
 bool? online;
 string trend="";
 void Collect(Func<List<Entry>> run){
  int key=page;List<Entry> results=null;
  BackgroundJob(()=>{results=run();return "OK";},v=>{
   lab[key]=results;RefreshPage(key);Render();Audit(pages[key],results.Count+" "+v);
  });
 }
 void LabGrid(int y,string text){
  if(lab.ContainsKey(page)&&lab[page].Count>0)Grid(lab[page],y);
  else LabelAt(area,text,0,y,737,110,11);
 }
 void Performance(){
  Btn(area,"Sensör ve açılış|Sensoren und Start|Sensors and boot",0,0,226,()=>Collect(Sensors));
  Btn(area,"CPU + RAM",236,0,153,()=>{if(Ask(L("Kısa CPU ve RAM testi başlasın mı?|Kurzen CPU- und RAM-Test starten?|Run short CPU and RAM test?")))Collect(MicroBench);});
  Btn(area,"SSD / HDD",400,0,136,DiskBench,true);Btn(area,"RAM · Top 10",547,0,179,()=>Collect(MemoryTop),true);
  LabelAt(area,"CPU ve RAM · Bu bilgisayardaki son ölçüme göre fark. Yüksek değer daha hızlıdır.|CPU und RAM · Vergleich zum letzten Test, höher ist schneller.|CPU and RAM · Compared with the last run on this PC. Higher is faster.",0,48,729,56);
  LabGrid(111,"Sensörler için çalışan bir LibreHardwareMonitor veya OpenHardwareMonitor WMI sağlayıcısı gerekebilir. Disk testi 64 MiB dosya kullanır.|Sensoren können LibreHardwareMonitor oder OpenHardwareMonitor erfordern. Laufwerkstest mit 64 MiB.|Sensors may need a running LibreHardwareMonitor or OpenHardwareMonitor WMI provider. Storage test uses 64 MiB.");
 }
 List<Entry> MicroBench(){
  var block=new byte[4*1024*1024];var dest=new byte[block.Length];new Random().NextBytes(block);var list=new List<Entry>();
  var prior=Lines("bench.txt");var values=new List<string>();
  using(var sha=SHA256.Create()){
   for(int i=0;i<2;i++){
    var watch=Stopwatch.StartNew();int n=0;
    do{if(i==0)sha.ComputeHash(block);else Buffer.BlockCopy(block,0,dest,0,block.Length);n++;}while(watch.ElapsedMilliseconds<1200);
    int val=(int)(4*n/watch.Elapsed.TotalSeconds);int old;string extra=prior.Length>i&&int.TryParse(prior[i],out old)&&old>0?"  /  "+((val-old)*100.0/old).ToString("+0.0;-0.0;0")+"%":"";
    values.Add(val.ToString());list.Add(new Entry(14,i==0?"CPU · SHA-256":"RAM · 4 MiB copy",val+" MiB/s"+extra,-1,""));
   }
  }File.WriteAllLines(PathFor("bench.txt"),values);return list;
 }
 List<Entry> MemoryTop(){
  var list=new List<Entry>();foreach(var p in Process.GetProcesses())using(p){try{list.Add(new Entry(14,p.ProcessName+" · "+p.Id,(p.WorkingSet64/1048576)+" MiB",-1,""));}catch{}}
  return list.OrderByDescending(x=>long.Parse(x.Value.Split(' ')[0])).Take(10).ToList();
 }
 List<Entry> Sensors(){
  var list=new List<Entry>();
  foreach(string ns in new[]{@"root\LibreHardwareMonitor",@"root\OpenHardwareMonitor"})try{
   foreach(var x in Probe.W("Sensor",ns)){
    var t=Convert.ToString(x["SensorType"]);if(x["Value"]==null||!(t=="Temperature"||t=="Fan"||t=="Voltage"))continue;
    list.Add(new Entry(14,x["Name"]+" · "+x["Identifier"],Convert.ToDouble(x["Value"]).ToString("0.##")+(t=="Temperature"?" °C":t=="Fan"?" RPM":" V"),-1,""));
   }
   if(list.Count>0)break;
  }catch{}
  if(list.Count==0)list.Add(new Entry(14,"CPU / GPU · RPM · V",Probe.NA,3,"LibreHardwareMonitor / OpenHardwareMonitor"));
  if(!list.Any(row=>row.Name.Contains("CPU"))){
   try{foreach(var o in Probe.W("Win32_TemperatureProbe"))if(Convert.ToString(o["Name"]).ToUpperInvariant().Contains("CPU")&&Convert.ToDouble(o["CurrentReading"])>0)list.Add(new Entry(14,"CPU",(Convert.ToDouble(o["CurrentReading"])/10).ToString("0.#")+" °C",-1,""));}catch{}
  }
  string boot="Açılış|Startzeit|Boot";
  try{
   var xml=Probe.Cmd("wevtutil.exe","qe Microsoft-Windows-Diagnostics-Performance/Operational /q:\"*[System[EventID=100]]\" /rd:true /c:1 /f:xml");
   var m=Regex.Match(xml,"Name=['\\\"]BootTime['\\\"]>([0-9]+)");list.Add(new Entry(14,boot,(long.Parse(m.Groups[1].Value)/1000.0).ToString("0.0")+" s",-1,""));
  }catch{list.Add(new Entry(14,boot,Probe.NA,3,"Event 100"));}
  return list;
 }
 void Laptop(){
  Btn(area,"Pil ve adaptör|Akku und Netzteil|Battery and AC",0,0,209,()=>Collect(Power));
  Btn(area,"Bluetooth",219,0,138,()=>Collect(()=>Probe.W("Win32_PnPEntity WHERE PNPClass='Bluetooth'").Select(x=>new Entry(17,"Bluetooth",x["Name"]+" · "+x["Status"],-1,"")).DefaultIfEmpty(new Entry(17,"Bluetooth",Probe.NA,3,"")).ToList()));
  Btn(area,"Dokunmatik|Touch-Test|Touch test",367,0,160,TouchTest,true);
  Btn(area,"Pil geçmişi|Akkuverlauf|Battery history",537,0,189,Battery,true);
  var chart=Box(area,0,54,726,114);
  LabelAt(chart,"Şarj geçmişi %|Ladeverlauf %|Charge history %",12,4,678,26,10,true);
  var line=Box(chart,12,34,697,70);
  line.Paint+=(o,e)=>{var values=Lines("charge.txt").Select(s=>double.Parse(s,System.Globalization.CultureInfo.InvariantCulture)).ToList();Plot(e.Graphics,line,values,100,Accent);};
  LabelAt(area,"Pil kontrolü yaptıkça son 40 ölçüm saklanır.|Letzte 40 Akkumessungen.|Last 40 readings from battery checks.",0,173,730,38);
  LabGrid(216,"Pil ve adaptör ile ölçüm al. Pil geçmişi Windows pil raporunu açar.|Akku und Netzteil prüfen. Akkuverlauf öffnet den Windows-Bericht.|Check battery and AC to add a reading. Battery history opens the Windows report.");
 }
 List<Entry> Power(){
  var list=new List<Entry>();var p=SystemInformation.PowerStatus;
  list.Add(new Entry(17,"AC",p.PowerLineStatus.ToString(),-1,""));
  if(p.BatteryChargeStatus==BatteryChargeStatus.NoSystemBattery||p.BatteryLifePercent<0||p.BatteryLifePercent>1){list.Add(new Entry(17,"Battery",Probe.NA,3,""));return list;}
  int value=(int)Math.Round(p.BatteryLifePercent*100);
  list.Add(new Entry(17,"Şarj|Ladung|Charge",value+"%",-1,""));
  list.Add(new Entry(17,"Kalan süre|Restzeit|Time remaining",p.BatteryLifeRemaining<0?"—":p.BatteryLifeRemaining/60+" min",-1,""));
  var history=Lines("charge.txt").Concat(new[]{value.ToString()}).ToArray();File.WriteAllLines(PathFor("charge.txt"),history.Skip(Math.Max(history.Length-40,0)));
  try{foreach(var d in Probe.W("BatteryStaticData",@"root\wmi")){
   var c=Probe.W("BatteryFullChargedCapacity",@"root\wmi").First(x=>Convert.ToString(x["InstanceName"])==Convert.ToString(d["InstanceName"]));
   double max=Convert.ToDouble(d["DesignedCapacity"]),actual=Convert.ToDouble(c["FullChargedCapacity"]);
   if(max>0&&actual>0)list.Add(new Entry(17,"Aşınma|Verschleiß|Wear",Math.Max(0,100-100*actual/max).ToString("0.#")+"%",-1,""));
  }}catch{}
  try{foreach(var x in Probe.W("BatteryCycleCount",@"root\wmi"))list.Add(new Entry(17,"Döngü|Ladezyklen|Cycles",Convert.ToString(x["CycleCount"]),-1,""));}catch{}
  return list;
 }
 void TouchTest(){
  using(var f=Dialog("Dokunarak kutuları boya|Felder antippen|Tap each tile")){
   int count=0;for(int i=0;i<40;i++){int j=i;
    var b=Btn(f,(j+1).ToString(),10+(i%8)*96,10+(i/8)*70,90,()=>{},true);b.Height=63;
    b.Click+=(o,e)=>{if(b.Tag==null){b.Tag=true;b.Text="✓";b.BackColor=Accent;count++;f.Text=count+" / 40";}};
   }f.ShowDialog(this);
  }
 }
 static void Plot(Graphics g,Control graph,List<double> values,double max,Color color){
  float w=graph.Width-8,h=graph.Height-10;
  using(var pen=new Pen(color,2)){
   for(int i=0;i<values.Count;i++){
    float x=4+w*i/Math.Max(1,values.Count-1);float y=4+h*(float)(1-values[i]/max);
    if(i>0)g.DrawLine(pen,4+w*(i-1)/Math.Max(1,values.Count-1),4+h*(float)(1-values[i-1]/max),x,y);else g.DrawEllipse(pen,x-1,y-1,2,2);
   }
  }
 }
 void Net(){
  Btn(area,"Başlat / Durdur|Start / Stopp|Start / Stop",0,0,176,()=>{
   if(monitor.Enabled){monitor.Stop();netRead.Text=L("Durduruldu|Angehalten|Stopped");return;}
   if(!Ask(L("3 saniyede bir www.microsoft.com:443 erişimi denensin mi?|Alle 3 Sekunden www.microsoft.com:443 testen?|Check www.microsoft.com:443 every 3 seconds?")))return;
   lastRead=DateTime.MinValue;online=null;lost=0;monitor.Tick-=TickNet;monitor.Tick+=TickNet;monitor.Start();TickNet(null,EventArgs.Empty);
  });
  Btn(area,"IP / Proxy / VPN",188,0,180,()=>{if(Ask("Public IP · api.ipify.org?"))Collect(Addresses);});
  Btn(area,"DNS · HTTPS",380,0,163,()=>{if(Ask("DNS over HTTPS · Cloudflare + Google · example.com?"))Collect(DnsSpeed);});
  Btn(area,"Geçmiş|Verlauf|History",555,0,167,()=>{var f=PathFor("net.log");if(File.Exists(f))Process.Start(Probe.Sys("notepad.exe"),"\""+f+"\"");else MessageBox.Show("0");},true);
  netRead=LabelAt(area,trend.Length==0?L("↓ İndirme   ↑ Yükleme   ·   Wi-Fi (%)|↓ Download   ↑ Upload   ·   WLAN (%)|↓ Download   ↑ Upload   ·   Wi-Fi (%)"):trend,0,47,735,42,10,true);
  var graph=netGraph=Box(area,0,94,728,94);
  graph.Paint+=(o,e)=>{double max=Math.Max(1,incoming.Concat(outgoing).DefaultIfEmpty(0).Max());Plot(e.Graphics,graph,incoming,max,C("3475ED"));Plot(e.Graphics,graph,outgoing,max,C("E47638"));Plot(e.Graphics,graph,wifi,100,C("9265E2"));};
  LabelAt(area,"Mavi ↓ · Turuncu ↑ · Mor Wi-Fi. Ekrandan ayrılınca durur.|Blau ↓ · Orange ↑ · Violett WLAN. Stoppt beim Verlassen.|Blue ↓ · Orange ↑ · Purple Wi-Fi. Stops when leaving.",0,191,728,42);
  LabGrid(240,"Tekrarlanan bağlantı hataları net.log dosyasına yazılır. DNS testi HTTPS süresini de içerir.|Verbindungsfehler werden in net.log erfasst. DNS-Test inkl. HTTPS.|Endpoint failures are saved to net.log. DNS timing includes HTTPS.");
 }
 static void Push(List<double> l,double n){l.Add(n);if(l.Count>40)l.RemoveAt(0);}
 async void TickNet(object sender,EventArgs ev){
  if(page!=21||!monitor.Enabled){monitor.Stop();return;}if(polling)return;polling=true;
  try{
   long down=0,up=0;int signal=-1;bool ok=false;
   await Task.Run(()=>{
    foreach(var n in NetworkInterface.GetAllNetworkInterfaces().Where(x=>x.NetworkInterfaceType!=NetworkInterfaceType.Loopback&&x.OperationalStatus==OperationalStatus.Up)){
     try{var stats=n.GetIPv4Statistics();down+=stats.BytesReceived;up+=stats.BytesSent;}catch{}
    }
    try{using(var c=new TcpClient())ok=c.ConnectAsync("www.microsoft.com",443).Wait(2000);}catch{}
    try{var m=Regex.Match(Probe.Cmd("netsh.exe","wlan show interfaces"),@"(\d{1,3})\s*%");if(m.Success)signal=int.Parse(m.Groups[1].Value);}catch{}
   });
   if(IsDisposed||page!=21||!monitor.Enabled)return;
   DateTime now=DateTime.Now;
   if(lastRead!=DateTime.MinValue){double dt=Math.Max(0.1,(now-lastRead).TotalSeconds);
    Push(incoming,Math.Max(0,down-lastIn)*8e-6/dt);Push(outgoing,Math.Max(0,up-lastOut)*8e-6/dt);}
   lastRead=now;lastIn=down;lastOut=up;if(signal>=0)Push(wifi,signal);
   if(online!=ok){if(!ok)lost++;File.AppendAllText(PathFor("net.log"),now.ToString("s")+"  www.microsoft.com:443  "+(ok?"OK":"FAIL")+Environment.NewLine);online=ok;}
   trend="↓ "+incoming.LastOrDefault().ToString("0.00")+" Mbps    ↑ "+outgoing.LastOrDefault().ToString("0.00")+" Mbps     Wi-Fi "+(signal<0?"—":signal+"%")+"     TCP "+(ok?"OK":"×")+"    "+L("Kesinti|Ausfälle|Outages")+" "+lost;
   netRead.Text=trend;netGraph.Invalidate();
  }catch(Exception e){monitor.Stop();if(!IsDisposed)status.Text=e.Message;}finally{polling=false;}
 }
 List<Entry> Addresses(){
  var list=new List<Entry>();
  foreach(var n in NetworkInterface.GetAllNetworkInterfaces().Where(x=>x.OperationalStatus==OperationalStatus.Up&&x.NetworkInterfaceType!=NetworkInterfaceType.Loopback))
   list.Add(new Entry(21,n.Name,n.NetworkInterfaceType+" · "+string.Join(", ",n.GetIPProperties().UnicastAddresses.Select(a=>a.Address.ToString())),-1,""));
  string k=@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Internet Settings";
  list.Add(new Entry(21,"Proxy",Convert.ToString(Registry.GetValue(k,"ProxyEnable",0))=="1"?Probe.On:Probe.Off,-1,""));
  list.Add(new Entry(21,"VPN / Tunnel",string.Join(", ",NetworkInterface.GetAllNetworkInterfaces().Where(x=>Regex.IsMatch(x.Description+" "+x.NetworkInterfaceType,"vpn|wireguard|wintun|TAP-Windows|Tunnel|Ppp",RegexOptions.IgnoreCase)).Select(x=>x.Name+" "+x.OperationalStatus).DefaultIfEmpty("—")),-1,""));
  try{list.Add(new Entry(21,"Public IP",IPAddress.Parse(GetUrl("https://api.ipify.org")).ToString(),-1,""));}catch{list.Add(new Entry(21,"Public IP",Probe.NA,3,Probe.Check));}
  return list;
 }
 static string GetUrl(string url){
  var req=(HttpWebRequest)WebRequest.Create(url);req.Timeout=6000;req.ReadWriteTimeout=6000;req.Accept="application/dns-json, text/plain";req.AllowAutoRedirect=false;
  using(var response=req.GetResponse())using(var text=new StreamReader(response.GetResponseStream()))return text.ReadToEnd().Trim();
 }
 List<Entry> DnsSpeed(){
  var results=new List<Entry>();
  foreach(var server in new[]{"https://cloudflare-dns.com/dns-query","https://dns.google/resolve"}){
   try{var values=new List<long>();
    for(int i=0;i<3;i++){var watch=Stopwatch.StartNew();string reply=GetUrl(server+"?name=example.com&type=A");if(!reply.Contains("Answer"))throw new IOException();values.Add(watch.ElapsedMilliseconds);}
    results.Add(new Entry(21,new Uri(server).Host,values.Average().ToString("0.#")+" ms · 3×",-1,""));
   }catch{results.Add(new Entry(21,server,Probe.NA,3,Probe.Check));}
  }return results;
 }
 void IT(){
  Btn(area,"BIOS / Driver",0,0,165,()=>Collect(Versions));
  Btn(area,"Lisanslar|Lizenzen|Licenses",176,0,160,()=>Collect(Licenses));
  Btn(area,"Etkinleştir|Aktivierung|Activation",348,0,172,()=>Process.Start("ms-settings:activation"),true);
  Btn(area,"Windows Update",532,0,190,()=>Process.Start("ms-settings:troubleshoot"),true);
  Btn(area,"Yazıcı kuyruğu|Druckaufträge|Print queue",0,50,207,PrintQueue,true);
  Btn(area,"SFC · doğrula|SFC · prüfen|SFC · verify",219,50,184,CheckFiles,true);
  Btn(area,"Güvenlik|Sicherheit|Security",415,50,152,()=>Jump(3),true);
  Btn(area,"DISM",579,50,143,()=>Maintain(3,"DISM /RestoreHealth"),true);
  LabelAt(area,"Sürümler yerel son listeyle karşılaştırılır. Lisanslar yalnız Windows lisans hizmetindeki ürünleri kapsar.|Versionen im Vergleich zur letzten Liste. Lizenzen nur vom Windows-Lizenzdienst.|Versions compare with the last local inventory. Only products in the Windows licensing service are included.",0,97,727,66);
  LabGrid(170,"Etkinleştirme ve Windows Update sorun giderme araçlarını Windows Ayarları'nda aç. SFC yalnızca doğrular. DISM onarım yapar.|Problembehandlung über Windows-Einstellungen. SFC prüft, DISM repariert.|Open activation and update troubleshooting in Windows Settings. SFC verifies only. DISM repairs.");
 }
 List<Entry> Versions(){
  var values=new Dictionary<string,string>();
  foreach(var x in Probe.W("Win32_BIOS"))values["BIOS"]=Convert.ToString(x["SMBIOSBIOSVersion"]);
  foreach(var d in Probe.W("Win32_PnPSignedDriver")){
   string key=Convert.ToString(d["DeviceName"]);if(key!=""&&d["DriverVersion"]!=null)values[key]=d["DriverVersion"].ToString();
  }
  var prev=new Dictionary<string,string>();foreach(string row in Lines("drivers.tsv")){var a=row.Split('\t');if(a.Length==2)prev[a[0]]=a[1];}
  var list=new List<Entry>();
  foreach(var pair in values){
   string old;bool changed=prev.TryGetValue(pair.Key,out old)&&old!=pair.Value;
   list.Add(new Entry(18,pair.Key,(changed?old+" → ":"")+pair.Value,changed?1:-1,"Device Manager"));
  }
  File.WriteAllLines(PathFor("drivers.tsv"),values.Select(x=>x.Key+"\t"+x.Value));
  return list.OrderByDescending(x=>x.State).ToList();
 }
 List<Entry> Licenses(){
  var results=new List<Entry>();string[] states={"Unlicensed","Licensed","OOB Grace","OOT Grace","Non-Genuine Grace","Notification","Extended Grace"};
  foreach(var x in Probe.W("SoftwareLicensingProduct WHERE PartialProductKey IS NOT NULL")){
   int i=Convert.ToInt32(x["LicenseStatus"]);results.Add(new Entry(18,Convert.ToString(x["Name"]),i>=0&&i<states.Length?states[i]:i.ToString(),i==1?0:1,"Activation"));
  }return results;
 }
 void PrintQueue(){
  using(var f=Dialog("Yazdırma işleri|Druckaufträge|Print jobs")){
   var list=new CheckedListBox{CheckOnClick=true,HorizontalScrollbar=true};f.Controls.Add(list);list.SetBounds(14,15,747,252);
   var jobs=Probe.W("Win32_PrintJob");
   foreach(var x in jobs)list.Items.Add(x["Name"]+" · "+x["Owner"]+" · "+x["Document"]);
   Btn(f,"Seçilenleri iptal et|Auswahl abbrechen|Cancel selected",14,281,347,()=>{
    var ids=list.CheckedIndices.Cast<int>().ToList();
    if(ids.Count==0||!Ask(string.Join("\n",ids.Select(i=>list.Items[i]))+"\n"+L("Yazdırma iptal edilsin mi?|Druck abbrechen?|Cancel printing?")))return;
    foreach(int i in ids){
     var x=jobs[i];string stamp=x["TimeSubmitted"]+" "+x["Owner"]+" "+x["Document"];x.Get();
     if(stamp!=x["TimeSubmitted"]+" "+x["Owner"]+" "+x["Document"])throw new IOException("Job changed");
     x.Delete();
    }Audit("Print",ids.Count.ToString());f.Close();
   });
   f.ShowDialog(this);
  }
 }
 void CheckFiles(){
  if(!Ask("SFC /verifyonly ?"))return;
  BackgroundJob(()=>{using(var p=Process.Start(new ProcessStartInfo(Probe.Sys("sfc.exe"),"/verifyonly"){UseShellExecute=true,Verb="runas"})){
   p.WaitForExit();return "SFC · Exit "+p.ExitCode+" · %windir%\\Logs\\CBS\\CBS.log";
  }},message=>{status.Text=message;Audit("SFC",message);});
 }
}
