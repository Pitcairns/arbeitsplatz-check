using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
partial class Pro{
 static string SizeOf(long n){return n>1073741824?(n/1073741824.0).ToString("0.00")+" GiB":n>1048576?(n/1048576.0).ToString("0.0")+" MiB":n+" B";}
 static string Folder(){using(var f=new FolderBrowserDialog{ShowNewFolderButton=true})return f.ShowDialog()==DialogResult.OK?f.SelectedPath:null;}
 static string RootOf(string path){return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;}
 static void CheckPath(string path){
  string p=Path.GetFullPath(path);
  while(p!=null){
   if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new IOException("Link: "+p);
   p=Path.GetDirectoryName(p);
  }
 }
 static string Child(string root,string relative){
  if(string.IsNullOrWhiteSpace(relative)||relative.IndexOfAny(new[]{':','\0'})>=0||Path.IsPathRooted(relative)||relative.Split('/','\\').Any(x=>x==""||x.EndsWith(".")||x.EndsWith(" ")))throw new IOException("Path: "+relative);
  string target=Path.GetFullPath(Path.Combine(root,relative));
  if(!target.StartsWith(RootOf(root),StringComparison.OrdinalIgnoreCase))throw new IOException(target);
  return target;
 }
 static string HashFile(string path){using(var h=SHA256.Create())using(var stream=File.OpenRead(path))return BitConverter.ToString(h.ComputeHash(stream)).Replace("-","");}
 static List<FileInfo> Walk(string root,out int skipped){
  CheckPath(root);var output=new List<FileInfo>();var stack=new Stack<DirectoryInfo>();stack.Push(new DirectoryInfo(root));skipped=0;
  while(stack.Count>0){
   var d=stack.Pop();try{
    if((d.Attributes&FileAttributes.ReparsePoint)!=0){skipped++;continue;}
    foreach(var item in d.GetFileSystemInfos()){
     if((item.Attributes&FileAttributes.ReparsePoint)!=0){skipped++;continue;}
     if(item is DirectoryInfo)stack.Push((DirectoryInfo)item);else output.Add((FileInfo)item);
    }
   }catch(IOException){skipped++;}catch(UnauthorizedAccessException){skipped++;}
  }return output;
 }
 static string Transfer(string source,string destination,bool backup,bool verify){
  string root=RootOf(source);CheckPath(root);
  if(verify)backup=false;
  if(!verify){
   CheckPath(destination);
   if(RootOf(destination).StartsWith(root,StringComparison.OrdinalIgnoreCase))throw new IOException("Source / target");
  }
  string target=verify?null:Path.Combine(destination,(backup?"WCP-":"Restore-")+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,8));
  var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);int omitted=0;
  if(backup){
   foreach(var f in Walk(root,out omitted))map.Add(f.FullName.Substring(root.Length),null);
  }else{
   var manifest=Child(root,"SHA256.txt");CheckPath(manifest);
   foreach(string line in File.ReadLines(manifest)){
    if(line.Length<67||line[64]!=' ')throw new InvalidDataException("SHA256.txt");
    string rel=Encoding.UTF8.GetString(Convert.FromBase64String(line.Substring(65)));
    Child(root,rel);map.Add(rel,line.Substring(0,64));
   }
   root=RootOf(Child(root,"Data"));
  }
  if(map.Count==0)throw new IOException("0 files");
  if(!verify){if(Directory.Exists(target))throw new IOException(target);Directory.CreateDirectory(target);}
  var lines=new List<string>();long bytes=0;
  foreach(var pair in map){
   string src=Child(root,pair.Key);CheckPath(src);string digest=HashFile(src);
   if(!backup && digest!=pair.Value)throw new IOException("SHA-256: "+pair.Key);
   if(!verify){
    string dest=Child(backup?Path.Combine(target,"Data"):target,pair.Key);
    Directory.CreateDirectory(Path.GetDirectoryName(dest));CheckPath(Path.GetDirectoryName(dest));
    using(var input=File.OpenRead(src))using(var output=new FileStream(dest,FileMode.CreateNew,FileAccess.Write))input.CopyTo(output);
    if(HashFile(dest)!=digest)throw new IOException("SHA-256: "+pair.Key);
    File.SetLastWriteTimeUtc(dest,File.GetLastWriteTimeUtc(src));
    lines.Add(digest+" "+Convert.ToBase64String(Encoding.UTF8.GetBytes(pair.Key)));
   }
   bytes+=new FileInfo(src).Length;
  }
  if(backup){
   string manifest=Path.Combine(target,"SHA256.txt");
   using(var output=new FileStream(manifest+".partial",FileMode.CreateNew,FileAccess.Write))
   using(var w=new StreamWriter(output))foreach(string line in lines)w.WriteLine(line);
   File.Move(manifest+".partial",manifest);
  }
  return (target??source)+"\r\nSHA-256 ✓  "+map.Count+"  ·  "+SizeOf(bytes)+"\r\n"+omitted;
 }
 void ChooseTransfer(string source,bool backup,bool verify){
  if(source==null)return;
  string dest=verify?null:Folder();if(!verify&&dest==null)return;
  if(!verify&&!Ask(source+"\n→ "+dest+"\n"+L("Yeni klasöre kopyalansın mı? Dosyalar şifrelenmez.|In neuen Ordner kopieren? Ohne Verschlüsselung.|Copy into a new folder? Files are not encrypted.")))return;
  BackgroundJob(()=>Transfer(source,dest,backup,verify),result=>{
   var label=L("Atlanan bağlantı veya erişilemeyen öğe|Übersprungene Links oder Einträge|Skipped links or inaccessible items");
   var parts=result.Split('\n');var msg=parts[0]+"\n"+parts[1]+"\n"+label+"  "+parts[2];
   Audit(pages[16],parts[1]+" "+label+" "+parts[2]);MessageBox.Show(this,msg,L(pages[16]));});
 }
 void AppsFile(bool export){
  string path;
  using(FileDialog f=export?(FileDialog)new SaveFileDialog():new OpenFileDialog()){
   f.Filter="WinGet JSON|*.json";if(f.ShowDialog()!=DialogResult.OK)return;path=f.FileName;
  }
  if(!Ask(path+"\n"+L("Yalnız güvenilir WinGet listelerini kullan. Devam edilsin mi?|Nur vertrauenswürdige WinGet-Listen verwenden. Fortfahren?|Use trusted WinGet lists only. Continue?")))return;
  BackgroundJob(()=>{
   var exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WindowsApps\winget.exe");
   using(var p=Process.Start(new ProcessStartInfo(exe,(export?"export -o ":"import -i ")+"\""+path+"\""){UseShellExecute=true})){
    p.WaitForExit();if(p.ExitCode!=0)throw new IOException("WinGet "+p.ExitCode);
   }return path;
  },v=>{Audit("WinGet JSON","OK");status.Text=v;});
 }
 void Backup(){
  LabelAt(area,"1    Kaynağı seç, ardından hedef klasörü seç|Quelle wählen, dann Zielordner|Choose source, then destination folder",0,0,730,40,12,true);
  Btn(area,"Masaüstü|Desktop|Desktop",0,49,220,()=>ChooseTransfer(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),true,false));
  Btn(area,"Belgeler|Dokumente|Documents",235,49,220,()=>ChooseTransfer(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),true,false));
  Btn(area,"Klasör seç|Ordner wählen|Choose folder",470,49,250,()=>ChooseTransfer(Folder(),true,false));
  LabelAt(area,"2    SHA256.txt içeren yedek klasörünü seç|Sicherungsordner mit SHA256.txt wählen|Select backup folder containing SHA256.txt",0,109,735,51,11,true);
  Btn(area,"Bütünlüğü doğrula|Integrität prüfen|Verify backup",0,166,337,()=>ChooseTransfer(Folder(),false,true),true);
  Btn(area,"Yeni klasöre geri yükle|In neuen Ordner wiederherstellen|Restore to new folder",350,166,370,()=>ChooseTransfer(Folder(),false,false));
  LabelAt(area,"3    WinGet · Programları taşı|WinGet · Programme übertragen|WinGet · Transfer applications",0,228,730,41,12,true);
  Btn(area,"Program listesini kaydet|App-Liste exportieren|Export applications",0,279,337,()=>AppsFile(true),true);
  Btn(area,"Listeden kur|Aus Liste installieren|Install from list",350,279,370,()=>AppsFile(false),true);
  LabelAt(area,"Şifrelenmemiş dosya kopyasıdır. Bağlantılar ve erişilemeyen öğeler atlanır. Kaynağı silmeden önce sayıları kontrol et. Geri yükleme mevcut dosyaları değiştirmez.|Unverschlüsselte Kopie. Links und gesperrte Pfade werden übersprungen. Anzahl prüfen. Keine Dateien werden ersetzt.|Unencrypted file copy. Links and inaccessible paths are skipped. Check totals before removing originals. Restore never replaces existing files.",0,343,719,110);
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct ShellDelete{public IntPtr window;public uint action;[MarshalAs(UnmanagedType.LPWStr)]public string from;public IntPtr to;public ushort flags;[MarshalAs(UnmanagedType.Bool)]public bool canceled;public IntPtr mappings,title;}
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern int SHFileOperation(ref ShellDelete op);
 static bool OldTemp(FileInfo f){
  return f.DirectoryName!=null && RootOf(f.DirectoryName).Equals(RootOf(Path.GetTempPath()),StringComparison.OrdinalIgnoreCase)&&f.Extension.Equals(".tmp",StringComparison.OrdinalIgnoreCase)&&f.LastWriteTimeUtc<DateTime.UtcNow.AddDays(-7)&&(f.Attributes&(FileAttributes.ReadOnly|FileAttributes.System|FileAttributes.ReparsePoint))==0;
 }
 void Cleanup(){
  var list=(CheckedListBox)ListAt(0,181,735,255,true);
  list.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Bottom;
  var summary=LabelAt(area,"Dosya ve klasörler · İlk 100|Dateien und Ordner · Top 100|Files and folders · Top 100",0,50,728,39);
  var map=Box(area,0,95,729,70);var labels=new List<string>();var files=new List<FileInfo>();
  List<KeyValuePair<string,long>> groups=new List<KeyValuePair<string,long>>();
  map.Paint+=(o,e)=>{
   double total=groups.Sum(x=>(double)x.Value);if(total<=0)return;int left=0,j=0;
   foreach(var group in groups){int w=(int)(map.Width*group.Value/total);
    using(var brush=new SolidBrush(C(colors[j++%4])))e.Graphics.FillRectangle(brush,left,0,w,70);
    if(w>55)TextRenderer.DrawText(e.Graphics,group.Key+"\n"+SizeOf(group.Value),Font,new Rectangle(left+4,7,w-7,59),Color.White,TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);left+=w;
   }
  };
  Action<int> run=kind=>{
   var folder=kind==0?Path.GetTempPath():Folder();if(folder==null)return;
   var candidates=new List<FileInfo>();var detail=new List<string>();var totals=new List<KeyValuePair<string,long>>();
   BackgroundJob(()=>{
    int skip=0;string root=RootOf(folder);
    var all=kind==0?new DirectoryInfo(folder).GetFiles("*.tmp").Where(OldTemp).ToList():Walk(folder,out skip);
    var sizes=all.GroupBy(f=>f.FullName.Substring(root.Length).Split(Path.DirectorySeparatorChar).First()).Select(g=>new KeyValuePair<string,long>(g.Key,g.Sum(x=>x.Length))).OrderByDescending(k=>k.Value).ToList();
    totals=sizes.Take(8).ToList();if(sizes.Count>8)totals.Add(new KeyValuePair<string,long>("+",sizes.Skip(8).Sum(x=>x.Value)));
    if(kind==1){
     detail.AddRange(sizes.Take(100).Select(x=>SizeOf(x.Value)+"   "+x.Key));
     detail.AddRange(all.OrderByDescending(x=>x.Length).Take(100).Select(x=>SizeOf(x.Length)+"   "+x.FullName));
    }else if(kind==2){
     int i=0;
     foreach(var set in all.Where(x=>x.Length>0).GroupBy(x=>x.Length).Where(x=>x.Count()>1)){
      var hashes=new Dictionary<string,List<FileInfo>>();
      foreach(var f in set)try{var hash=HashFile(f.FullName);if(!hashes.ContainsKey(hash))hashes.Add(hash,new List<FileInfo>());hashes[hash].Add(f);}catch{skip++;}
      foreach(var matches in hashes.Values.Where(x=>x.Count>1)){i++;detail.AddRange(matches.Select(f=>"#"+i+"  "+SizeOf(f.Length)+"  "+f.FullName));}
     }
    }else{candidates=all;detail.AddRange(all.Select(f=>SizeOf(f.Length)+"  "+f.FullName));}
    return (kind==2?L("Eşleşen dosya|Gleiche Dateien|Matching files")+" "+detail.Count:all.Count+" · "+SizeOf(all.Sum(x=>x.Length)))+"  /  "+L("Atlanan|Übersprungen|Skipped")+" "+skip;
   },s=>{
    labels=detail;files=candidates;summary.Text=s;groups=totals;map.Invalidate();
    list.BeginUpdate();list.Items.Clear();list.Items.AddRange(labels.Cast<object>().ToArray());list.EndUpdate();list.CheckOnClick=kind==0;
   });
  };
  Btn(area,"Geçici · 7+ gün|Temporär · 7+ Tage|Temp · 7+ days",0,0,220,()=>run(0));
  Btn(area,"Boyut haritası|Speicherkarte|Space map",232,0,220,()=>run(1));
  Btn(area,"Yinelenenleri bul|Duplikate finden|Find duplicates",464,0,262,()=>run(2));
  list.ItemCheck+=(o,e)=>{if(files.Count==0)e.NewValue=CheckState.Unchecked;};
  var del=Btn(area,"Seçili .tmp dosyalarını kaldır|Ausgewählte .tmp entfernen|Remove selected .tmp files",0,452,356,()=>{
   var chosen=list.CheckedIndices.Cast<int>().Select(i=>files[i]).ToList();if(chosen.Count==0)return;
   foreach(var f in chosen){var fresh=new FileInfo(f.FullName);CheckPath(f.FullName);if(!OldTemp(fresh)||fresh.Length!=f.Length||fresh.LastWriteTimeUtc!=f.LastWriteTimeUtc)throw new IOException(f.Name);}
   if(!Ask(chosen.Count+" · "+SizeOf(chosen.Sum(f=>f.Length))+"\n"+L("Windows geri dönüşüm kutusunu kullanamazsa kalıcı silme isteyebilir. Devam?|Windows kann endgültiges Löschen anfragen. Weiter?|Windows may ask to delete permanently if recycling is unavailable. Continue?")))return;
   var op=new ShellDelete{window=Handle,action=3,flags=0x40,from=string.Join("\0",chosen.Select(x=>x.FullName))+"\0\0"};
   int code=SHFileOperation(ref op);if(code!=0||op.canceled)MessageBox.Show("Windows · "+code);else Audit(pages[15],chosen.Count+" .tmp");run(0);
  },true);del.Anchor=AnchorStyles.Bottom|AnchorStyles.Left;
  LabelAt(area,"Sadece geçici .tmp listesi seçilebilir.|Nur temporäre .tmp auswählbar.|Only temporary .tmp items selectable.",366,441,360,61).Anchor=AnchorStyles.Bottom|AnchorStyles.Left;
 }
}
