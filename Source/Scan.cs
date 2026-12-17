using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Diagnostics;
using System.Security.Principal;
using System.Text.RegularExpressions;
using Microsoft.Win32;

public class Entry {
 public int Group,State;
 public string Name,Value,Tip;
 public Entry(){}
 public Entry(int g,string k,string v,int s,string t){Group=g;Name=k;Value=v;State=s;Tip=t;}
}
public class Snapshot {
 public string Host=Environment.MachineName, Date=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), Employee="",Department="",Asset="";
 public List<Entry> Rows=new List<Entry>();
 public string Score(){var tested=Rows.Where(x=>x.State>=0 && x.State<3).ToList();return tested.Count==0?"—":Math.Round(100.0*tested.Count(x=>x.State==0)/tested.Count)+"%";}
}
static class Probe {
 public const string NA="Okunamadı|Nicht verfügbar|Unavailable", On="Açık|Aktiv|On", Off="Kapalı|Inaktiv|Off", Admin="Yönetici yetkisi gerekli|Administratorrechte erforderlich|Administrator rights required", Check="Ayarları doğrula|Einstellungen prüfen|Review settings";
 public static readonly string[] Apps={"Microsoft 365","Google Chrome","7-Zip","Adobe Acrobat"};
 public static readonly string[] Ids={"Microsoft.Office","Google.Chrome","7zip.7zip","Adobe.Acrobat.Reader.64-bit"};
 public static bool Elevated(){return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);}
 public static string Sys(string name){return Path.Combine(Environment.SystemDirectory,name);}
 public static string Cmd(string name,string args){
  var si=new ProcessStartInfo(Sys(name),args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};
  using(var p=Process.Start(si)){var t=p.StandardOutput.ReadToEndAsync();if(!p.WaitForExit(12000)){p.Kill();throw new TimeoutException();}if(p.ExitCode!=0)throw new IOException();return t.Result;}
 }
 public static List<ManagementObject> W(string cls,string ns=@"root\cimv2"){
  using(var q=new ManagementObjectSearcher(ns,"SELECT * FROM "+cls)){q.Options.Timeout=TimeSpan.FromSeconds(12);using(var r=q.Get())return r.Cast<ManagementObject>().ToList();}
 }
 static string V(ManagementObject o,string key){return Convert.ToString(o[key]).Trim();}
 static double N(ManagementObject o,string key){return double.Parse(V(o,key));}
 public static double Cpu(){return N(W("Win32_PerfFormattedData_PerfOS_Processor WHERE Name='_Total'").First(),"PercentProcessorTime");}
 public static double Ram(){var o=W("Win32_OperatingSystem").First();return 100-100*N(o,"FreePhysicalMemory")/N(o,"TotalVisibleMemorySize");}
 public static DriveInfo Disk(){return new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));}
 public static string Speed(){
  var req=(HttpWebRequest)WebRequest.Create("https://speed.cloudflare.com/__down?bytes=10000000");
  req.Timeout=20000;req.ReadWriteTimeout=15000;req.AllowAutoRedirect=false;
  using(var res=req.GetResponse())using(var stream=res.GetResponseStream()){
   var watch=Stopwatch.StartNew();byte[] b=new byte[65536];int n,total=0;
   while(total<10000000 && (n=stream.Read(b,0,Math.Min(b.Length,10000000-total)))>0)total+=n;
   if(total!=10000000)throw new IOException();
   return (total*8.0/Math.Max(1,watch.ElapsedMilliseconds)/1000).ToString("0.0")+" Mbps";
  }
 }
 public static string PingTest(){
  var times=new List<long>();
  using(var p=new Ping())for(int i=0;i<5;i++){var r=p.Send("www.microsoft.com",1400);if(r.Status==IPStatus.Success)times.Add(r.RoundtripTime);System.Threading.Thread.Sleep(180);}
  return times.Count+"/5  "+(times.Count>0?times.Average().ToString("0")+" ms  ["+times.Min()+"–"+times.Max()+"]":"ICMP —");
 }
 static object Reg(string key,string val){return Registry.GetValue(@"HKEY_LOCAL_MACHINE\"+key,val,null);}
 static bool Has(string path){using(var k=Registry.LocalMachine.OpenSubKey(path))return k!=null;}
 public static Snapshot Run(Action<int,string> progress){
  var s=new Snapshot();var r=s.Rows;
  Action<int,string,string,int,string> add=(g,k,v,c,t)=>r.Add(new Entry(g,k,string.IsNullOrWhiteSpace(v)?NA:v,string.IsNullOrWhiteSpace(v)?3:c,t));
  Action<int,string,Action> test=(g,k,a)=>{
   progress(g,k);int start=r.Count;
   try{a();}catch(UnauthorizedAccessException){add(g,k,Admin,3,Check);return;}catch(Exception){if(r.Count>start)add(g,k,NA,3,Check);}
   if(start==r.Count)add(g,k,NA,3,Check);
  };
  Action<string,string> hw=(k,v)=>add(1,k,v,-1,"");
  string machine="Bilgisayar|Computer|Computer", serial="Seri no|Seriennummer|Serial", board="Anakart|Mainboard|Motherboard";
  test(1,machine,()=>{var pc=W("Win32_ComputerSystem").First();hw(machine,s.Host+" · "+V(pc,"Manufacturer")+" "+V(pc,"Model")+" · "+Environment.UserName);add(6,"Domain / AD",V(pc,"Domain")+" · "+V(pc,"PartOfDomain"),-1,"");});
  test(1,"Windows",()=>{var o=W("Win32_OperatingSystem").First();hw("Windows",V(o,"Caption")+" · "+V(o,"BuildNumber"));int d=(DateTime.Now-ManagementDateTimeConverter.ToDateTime(V(o,"LastBootUpTime"))).Days;add(1,"Çalışma (gün)|Laufzeit (Tage)|Uptime (days)",d.ToString(),d>=14?1:0,d>=14?"Yeniden başlat|Neu starten|Restart":"");});
  test(1,board,()=>{var o=W("Win32_BaseBoard").First();hw(board,V(o,"Manufacturer")+" "+V(o,"Product"));});
  test(1,"BIOS",()=>{var o=W("Win32_BIOS").First();hw("BIOS",V(o,"SMBIOSBIOSVersion"));hw(serial,V(o,"SerialNumber"));});
  test(1,"CPU",()=>{foreach(var o in W("Win32_Processor"))hw("CPU",V(o,"Name")+" · "+V(o,"NumberOfCores")+"C / "+V(o,"NumberOfLogicalProcessors")+"T");});
  test(1,"GPU / VRAM",()=>{foreach(var o in W("Win32_VideoController")){
   string v=V(o,"Name"), mem=V(o,"AdapterRAM"); try{
   foreach(var key in Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}").GetSubKeyNames().Where(x=>Regex.IsMatch(x,"^[0-9]{4}$"))){
    string path=@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}\"+key;
    if(Convert.ToString(Reg(path,"DriverDesc"))==v && Reg(path,"HardwareInformation.qwMemorySize")!=null)mem=Reg(path,"HardwareInformation.qwMemorySize").ToString();
   }
   }catch{} double size;hw("GPU / VRAM",v+" · "+(double.TryParse(mem,out size)&&size>0?(size/1048576).ToString("0")+" MiB*":"—")+" · "+V(o,"CurrentHorizontalResolution")+"×"+V(o,"CurrentVerticalResolution"));
  }});
  test(1,"RAM",()=>{var modules=W("Win32_PhysicalMemory");double gb=modules.Sum(o=>N(o,"Capacity"))/1073741824;
   if(gb>0)add(1,"RAM",gb.ToString("0.#")+" GB",gb>=8?0:1,gb>=8?"":"≥ 8 GB");
   foreach(var o in modules)hw("RAM · "+V(o,"DeviceLocator"),(N(o,"Capacity")/1073741824)+" GB · "+V(o,"ConfiguredClockSpeed")+" MT/s");
   hw("RAM · DIMM",modules.Count+" / "+W("Win32_PhysicalMemoryArray").Sum(o=>N(o,"MemoryDevices")));});
  test(1,"Disk",()=>{foreach(var d in DriveInfo.GetDrives().Where(x=>x.DriveType==DriveType.Fixed && x.IsReady)){
   long free=d.AvailableFreeSpace/1073741824;add(1,d.Name,free+" / "+d.TotalSize/1073741824+" GB "+ "("+Math.Round(100.0*free/(d.TotalSize/1073741824.0))+"% "+ "free)",free<20?1:0,free<20?"≥ 20 GB":"");}});
  string storage=@"root\Microsoft\Windows\Storage";
  test(1,"SSD / HDD",()=>{foreach(var o in W("MSFT_PhysicalDisk",storage)){
   int h=(int)N(o,"HealthStatus");string id=V(o,"DeviceId");
   add(1,"Disk "+id,V(o,"FriendlyName")+" · "+(V(o,"MediaType")=="4"?"SSD":V(o,"MediaType")=="3"?"HDD":"Disk")+" · HealthStatus "+h,h==0?0:h==1?1:h==2?2:3,h==0?"":"Yedek al ve test et|Sichern und testen|Back up and test");
   test(1,"Wear "+id,()=>{ManagementBaseObject o2=null;
    try{var reply=o.InvokeMethod("GetReliabilityCounters",null,null);o2=reply["StorageReliabilityCounter"] as ManagementBaseObject;}catch{}
    if(o2==null)o2=W("MSFT_StorageReliabilityCounter",storage).First(x=>V(x,"DeviceId")==id);hw("Wear "+id,double.Parse(Convert.ToString(o2["Wear"]))+"% · "+Convert.ToString(o2["PowerOnHours"])+" h");});
  }});
  test(1,"Battery",()=>{foreach(var o in W("BatteryStaticData",@"root\wmi")){
   var c=W("BatteryFullChargedCapacity",@"root\wmi").First(x=>V(x,"InstanceName")==V(o,"InstanceName"));
   double cap=100*N(c,"FullChargedCapacity")/N(o,"DesignedCapacity");if(cap>0 && cap<200)add(1,"Pil / Kayıp|Akku / Verlust|Battery / Loss",cap.ToString("0")+"% / "+Math.Max(0,100-cap).ToString("0")+"%",cap<80?1:0,cap<80?Check:"");}});
  test(1,"CPU °C",()=>{
   foreach(string ns in new[]{@"root\LibreHardwareMonitor",@"root\OpenHardwareMonitor"}){
    try{var sensor=W("Sensor WHERE SensorType='Temperature'",ns).FirstOrDefault(o=>Regex.IsMatch(V(o,"Name"),"CPU Package|CPU Core|CPU Die",RegexOptions.IgnoreCase));if(sensor!=null){hw("CPU °C",N(sensor,"Value").ToString("0.0")+" °C");return;}}catch{}
   }
   foreach(var o in W("Win32_TemperatureProbe"))if(V(o,"Name").ToUpperInvariant().Contains("CPU") && N(o,"CurrentReading")>0)hw("CPU °C",(N(o,"CurrentReading")/10).ToString("0.0")+" °C");});
  test(1,"ACPI",()=>{foreach(var o in W("MSAcpi_ThermalZoneTemperature",@"root\wmi"))hw("ACPI · "+V(o,"InstanceName"),(N(o,"CurrentTemperature")/10-273.15).ToString("0.0")+" °C");});
  test(1,"Monitor",()=>{foreach(var o in W("WmiMonitorID WHERE Active=True",@"root\wmi"))hw("Monitor",new string(((ushort[])o["UserFriendlyName"]).Select(x=>(char)x).ToArray()).TrimEnd('\0')+" "+V(o,"InstanceName"));});
  foreach(var sc in System.Windows.Forms.Screen.AllScreens)hw(sc.DeviceName,sc.Bounds.Width+" × "+sc.Bounds.Height);
  test(2,"Apps",()=>{
   var names=new List<string>();
   foreach(var root in new[]{Registry.LocalMachine,Registry.CurrentUser})foreach(string sub in new[]{@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",@"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"})
    using(var key=root.OpenSubKey(sub))if(key!=null)foreach(string n in key.GetSubKeyNames())using(var k=key.OpenSubKey(n))if(k!=null && k.GetValue("DisplayName")!=null)names.Add(k.GetValue("DisplayName").ToString());
   if(names.Count>0)foreach(string app in Apps){string found=names.FirstOrDefault(x=>x.IndexOf(app,StringComparison.OrdinalIgnoreCase)>=0);add(2,app,found??"Bulunamadı|Nicht gefunden|Not detected",found==null?1:0,found==null?"Bakım menüsünü aç|Wartung öffnen|Open maintenance":"");}
  });
  test(2,"Windows Update",()=>{var d=W("Win32_QuickFixEngineering").Select(x=>{DateTime date;DateTime.TryParse(V(x,"InstalledOn"),out date);return date;}).Max();if(d.Year>1990)add(2,"Hotfix",d.ToString("yyyy-MM-dd"),d<DateTime.Today.AddDays(-30)?1:0,"Windows Update");});
  test(2,"Windows Update · Cache",()=>{dynamic session=Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.Session"));dynamic search=session.CreateUpdateSearcher();search.Online=false;dynamic result=search.Search("IsInstalled=0 AND IsHidden=0 AND Type='Software'");if((int)result.ResultCode==2){int count=result.Updates.Count;add(2,"Windows Update · Cache",count.ToString(),count==0?0:1,"Windows Update");}});
  test(3,"Windows",()=>{var l=W("SoftwareLicensingProduct WHERE ApplicationID='55c92734-d682-4d71-983e-d6ec3f16059f' AND PartialProductKey IS NOT NULL");if(l.Count>0){bool ok=l.Any(o=>V(o,"LicenseStatus")=="1");add(3,"Windows · License",ok?On:Off,ok?0:1,"Activation");}});
  test(3,"TPM 2.0",()=>{var t=W("Win32_Tpm",@"root\cimv2\Security\MicrosoftTpm").First();string spec=V(t,"SpecVersion");add(3,"TPM 2.0",spec+" · "+V(t,"IsEnabled_InitialValue"),spec.StartsWith("2.")&&(bool)t["IsEnabled_InitialValue"]?0:1,"UEFI / TPM");});
  test(3,"Secure Boot",()=>{var v=Reg(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State","UEFISecureBootEnabled");if(v!=null)add(3,"Secure Boot",v.ToString()=="1"?On:Off,v.ToString()=="1"?0:1,"UEFI");});
  test(3,"Windows 11",()=>{var cpu=W("Win32_Processor").First();bool ok=N(cpu,"NumberOfCores")>=2 && N(cpu,"MaxClockSpeed")>=1000 && N(cpu,"DataWidth")==64 && N(W("Win32_ComputerSystem").First(),"TotalPhysicalMemory")>=3.8*1073741824 && Disk().TotalSize>=64000000000 && r.Count(x=>(x.Name=="TPM 2.0"||x.Name=="Secure Boot")&&x.State==0)==2;
   add(3,"Windows 11",ok?"Ön kontrol geçti|Vorprüfung bestanden|Pre-check passed":"Doğrulanamadı|Nicht bestätigt|Unconfirmed",ok?-1:3,"CPU / GPU → Microsoft PC Health Check");});
  test(3,"BitLocker",()=>{if(!Elevated()){add(3,"BitLocker",Admin,3,Check);return;}var o=W("Win32_EncryptableVolume WHERE DriveLetter='"+Disk().Name.Substring(0,2)+"'",@"root\cimv2\Security\MicrosoftVolumeEncryption").First();string v=V(o,"ProtectionStatus");add(3,"BitLocker",v=="1"?On:v=="0"?Off:NA,v=="1"?0:v=="0"?1:3,Check);});
  test(3,"Defender",()=>{var o=W("MSFT_MpComputerStatus",@"root\Microsoft\Windows\Defender").First();double age=N(o,"AntivirusSignatureAge");add(3,"Defender",V(o,"RealTimeProtectionEnabled")+" · "+age+" d",(bool)o["AntivirusEnabled"]&&(bool)o["RealTimeProtectionEnabled"]&&age<=3?0:1,"Windows Security");});
  test(3,"Antivirus",()=>{foreach(var o in W("AntiVirusProduct",@"root\SecurityCenter2"))add(3,"Antivirus",V(o,"displayName"),-1,"");});
  test(3,"Firewall",()=>{dynamic f=Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FwPolicy2"));foreach(int i in new[]{1,2,4}){bool enabled=f.FirewallEnabled[i];add(3,"Firewall · "+(i==1?"Domain":i==2?"Private":"Public"),enabled?On:Off,enabled?0:2,"Windows Security");}});
  test(3,"RDP",()=>{object v=Reg(@"SYSTEM\CurrentControlSet\Control\Terminal Server","fDenyTSConnections");if(v!=null)add(3,"RDP",v.ToString()=="0"?On:Off,-1,"");});
  test(3,"Administrators",()=>{var group=W("Win32_Group WHERE LocalAccount=True AND SID='S-1-5-32-544'").First();var members=group.GetRelated("Win32_Account","Win32_GroupUser",null,null,null,null,false,null);add(3,"Administrators",string.Join(", ",members.Cast<ManagementObject>().Select(x=>V(x,"Domain")+"\\"+V(x,"Name"))),-1,"");});
  test(3,"Reboot",()=>{bool pending=Has(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending")||Has(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired")||Reg(@"SYSTEM\CurrentControlSet\Control\Session Manager","PendingFileRenameOperations")!=null;add(3,"Yeniden başlatma|Neustart|Restart",pending?"Bekliyor|Ausstehend|Pending":"—",pending?1:0,pending?"Restart":"");});
  test(4,"IP / DNS",()=>{foreach(var o in W("Win32_NetworkAdapterConfiguration WHERE IPEnabled=True")){
   var ip=(string[])o["IPAddress"]??new string[0];var dns=(string[])o["DNSServerSearchOrder"]??new string[0];var gw=(string[])o["DefaultIPGateway"]??new string[0];
   add(4,V(o,"Description"),string.Join(", ",ip)+" · MAC "+V(o,"MACAddress")+" · GW "+string.Join(", ",gw)+" · DHCP "+V(o,"DHCPEnabled")+" · DNS "+string.Join(", ",dns),-1,"");}});
  test(4,"Wi-Fi",()=>{foreach(Match m in Regex.Matches(Cmd("netsh.exe","wlan show interfaces"),@"\b\d{1,3}\s*%"))add(4,"Wi-Fi",m.Value,-1,"");});
  test(4,"VPN",()=>{var n=NetworkInterface.GetAllNetworkInterfaces().Where(x=>x.NetworkInterfaceType==NetworkInterfaceType.Ppp || x.NetworkInterfaceType==NetworkInterfaceType.Tunnel || Regex.IsMatch(x.Description,"vpn|wireguard|wintun|tap-windows",RegexOptions.IgnoreCase));add(4,"VPN / Tunnel",string.Join(", ",n.Select(x=>x.Name+" · "+x.OperationalStatus)),-1,"");});
  test(4,"Printer",()=>{foreach(var o in W("Win32_Printer"))add(4,"Printer",V(o,"Name")+" · "+V(o,"PortName"),-1,"");});
  test(4,"DNS / HTTPS",()=>{using(var tcp=new TcpClient()){bool ok=tcp.ConnectAsync("www.microsoft.com",443).Wait(4500);add(4,"DNS / TCP 443","www.microsoft.com",ok?0:1,Check);}});
  test(6,"Entra ID",()=>{foreach(Match m in Regex.Matches(Cmd("dsregcmd.exe","/status"),@"(AzureAdJoined|WorkplaceJoined|DomainJoined)\s*:\s*(YES|NO)"))add(6,m.Groups[1].Value,m.Groups[2].Value,-1,"");});
  test(6,"Intune",()=>{using(var k=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Enrollments")){
   bool found=k.GetSubKeyNames().Any(x=>{using(var sub=k.OpenSubKey(x))return sub!=null && Convert.ToString(sub.GetValue("EnrollmentState"))=="1" && Regex.IsMatch(Convert.ToString(sub.GetValue("DiscoveryServiceFullURL")),@"\.manage\.microsoft\.(com|us)(/|$)",RegexOptions.IgnoreCase);});
   add(6,"Intune",found?"Yerel kayıt izi|Lokaler Hinweis|Local evidence":NA,found?-1:3,"Company Portal");}});
  return s;
 }
}
