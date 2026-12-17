using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Xml.Serialization;
using System.Text;
using System.Diagnostics;
using System.Drawing;
public class Job{
 public string Id,Customer,Phone,Device,Serial,Fault,Parts,In,Out,Warranty,Notes,Currency;
 public decimal Material,Labor;
 public int Stage;
 public decimal Total{get{return Material+Labor;}}
 public override string ToString(){return Id+"   "+Customer+" / "+Device;}
}
partial class Pro{
 readonly string[] jobNames={"Müşteri|Kunde|Customer","İletişim|Kontakt|Contact","Cihaz|Gerät|Device","Seri no|Seriennr.|Serial","Arıza|Fehler|Fault","Parçalar|Ersatzteile|Parts","Giriş|Eingang|Intake","Çıkış|Ausgang|Release","Garanti sonu|Garantie bis|Warranty until","İşlem|Arbeiten|Service","Birim|Währung|Currency","Parça + gider|Material|Expenses","İşçilik|Arbeit|Labor","Durum|Status|Status"};
 readonly string[] stages={"Bekliyor|Offen|Waiting","İşlemde|In Arbeit|In progress","Hazır|Fertig|Ready","Teslim edildi|Übergeben|Delivered"};
 string JobsDir{get{return Path.Combine(dir,"Jobs");}}
 List<Job> ReadJobs(){
  Directory.CreateDirectory(JobsDir);
  var all=new List<Job>();var xml=new XmlSerializer(typeof(Job));
  foreach(var path in Directory.GetFiles(JobsDir,"*.xml").OrderByDescending(x=>x))using(var f=File.OpenRead(path)){
   var j=(Job)xml.Deserialize(f);if(j.Id!=Path.GetFileNameWithoutExtension(path)||j.Stage<0||j.Stage>=4)throw new IOException(path);all.Add(j);
  }return all;
 }
 void WriteJob(Job item){
  Directory.CreateDirectory(JobsDir);
  if(!System.Text.RegularExpressions.Regex.IsMatch(item.Id,"^IT[0-9]+$"))throw new InvalidDataException();
  var path=Path.Combine(JobsDir,item.Id+".xml");var temp=path+Guid.NewGuid().ToString("N")+".tmp";
  using(var f=File.Open(temp,FileMode.CreateNew))new XmlSerializer(typeof(Job)).Serialize(f,item);
  if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
 }
 string[] Values(Job j){return new[]{j.Customer,j.Phone,j.Device,j.Serial,j.Fault,j.Parts,j.In,j.Out,j.Warranty,j.Notes,j.Currency,j.Material.ToString("N2"),j.Labor.ToString("N2"),L(stages[j.Stage])};}
 static string Barcode(string number){
  string letters="0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%*";
  int[] patterns={0x034,0x121,0x061,0x160,0x031,0x130,0x070,0x025,0x124,0x064,0x109,0x049,0x148,0x019,0x118,0x058,0x00d,0x10c,0x04c,0x01c,0x103,0x043,0x142,0x013,0x112,0x052,0x007,0x106,0x046,0x016,0x181,0x0c1,0x1c0,0x091,0x190,0x0d0,0x085,0x184,0x0c4,0x0a8,0x0a2,0x08a,0x02a,0x094};
  int x=14;var lines=new StringBuilder();
  foreach(char c in "*"+number+"*"){
   int code=patterns[letters.IndexOf(c)];
   for(int i=0;i<9;i++){
    int w=(code&(1<<(8-i)))!=0?3:1;
    if(i%2==0)lines.Append("<rect x='"+x+"' width='"+w+"' height='38'/>");x+=w;
   }x++;
  }
  return "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 "+(x+14)+" 38' style='width:100%;display:block'>"+lines+"</svg>";
 }
 string JobDoc(Job j,bool sticker){
  var b=new StringBuilder("<!doctype html><meta charset=utf-8><title>"+E(j.Id)+"</title><style>body{font:15px Segoe UI,sans-serif;max-width:780px;margin:28px auto;color:#112745}section{border:1px solid #234;padding:3mm;width:85mm;break-inside:avoid;color:black}img{float:right;width:23mm}td{padding:7px;border-bottom:1px solid #ccd7e4;overflow-wrap:anywhere;max-width:500px}table{width:100%;margin-bottom:20px}button{padding:9px;color:white;background:#2357cc;border:0;margin-bottom:15px}@media print{body{margin:0}button{display:none}}</style><button onclick='print()'>PDF / "+L("Yazdır|Drucken|Print")+"</button>");
  if(!sticker){
   if(File.Exists(logo)&&new FileInfo(logo).Length<2000000)b.Append("<img src='data:image/"+(logo.EndsWith(".png",StringComparison.OrdinalIgnoreCase)?"png":"jpeg")+";base64,"+Convert.ToBase64String(File.ReadAllBytes(logo))+"'>");
   b.Append("<h1>"+E(company)+" · "+E(j.Id)+"</h1><p>"+E(contact)+"</p><table>");
   var fields=Values(j);
   for(int i=0;i<fields.Length;i++)b.Append("<tr><td>"+L(jobNames[i])+"</td><td>"+E(fields[i])+"</td></tr>");
   b.Append("</table><h2>"+L("Toplam|Gesamt|Total")+"  "+j.Total.ToString("N2")+" "+E(j.Currency)+"</h2><p>"+L("İmza|Unterschrift|Signature")+" _________________________________</p>");
  }
  b.Append("<section><img src='data:image/png;base64,"+CodeImage(j.Id)+"'><b>"+E(company)+"<br>"+E(j.Id)+"</b><br>"+E(j.Device)+"<br>"+E(j.Serial)+"<div style='clear:both'></div>"+Barcode(j.Id)+"</section><script>window.onload=()=>window.print()</script>");
  return b.ToString();
 }
 string DefaultCurrency(){try{return System.Globalization.RegionInfo.CurrentRegion.ISOCurrencySymbol;}catch{return "EUR";}}
 void Jobs(){
  var jobs=ReadJobs();var query=Input(area,"",0,6,216);var list=ListAt(0,49,222,345);
  var inputs=new TextBox[13];var note=LabelAt(area,"",0,402,220,48,10,true);
  for(int i=0;i<13;i++){int x=238+i%3*170,y=i/3*70;
   LabelAt(area,jobNames[i],x,y,165,25);inputs[i]=Input(area,"",x,y+27,162);}
  var who=inputs[0];who.AutoCompleteMode=AutoCompleteMode.SuggestAppend;who.AutoCompleteSource=AutoCompleteSource.CustomSource;
  who.AutoCompleteCustomSource.AddRange(jobs.Select(x=>x.Customer).Distinct().ToArray());
  LabelAt(area,jobNames[13],408,280,160,25);
  var st=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};st.Items.AddRange(stages.Select(L).ToArray());area.Controls.Add(st);st.SetBounds(408,307,162,28);
  var total=LabelAt(area,"",576,298,174,53,11,true);
  var dates=LabelAt(area,"",238,350,499,52);
  Job selected=null;
  Action sum=()=>{decimal a,b;if(decimal.TryParse(inputs[11].Text,out a)&&decimal.TryParse(inputs[12].Text,out b)&&a>=0&&b>=0&&a<1000000000&&b<1000000000)total.Text=(a+b).ToString("N2")+" "+inputs[10].Text;else total.Text="—";};
  foreach(int i in new[]{10,11,12})inputs[i].TextChanged+=(o,e)=>sum();
  Action<Job> load=j=>{
   selected=j;
   var data=Values(j??new Job{In=DateTime.Today.ToString("yyyy-MM-dd"),Currency=DefaultCurrency()});
   for(int i=0;i<13;i++)inputs[i].Text=data[i]??"";
   st.SelectedIndex=j==null?0:j.Stage;
   note.Text=j==null?L("Yeni kayıt|Neuer Auftrag|New ticket"):j.Id+" · "+L(stages[j.Stage]);
   DateTime dt;dates.Text="yyyy-MM-dd";
   if(j!=null&&DateTime.TryParse(j.Warranty,out dt))dates.Text+="   /   "+L(jobNames[8])+"  "+(dt.Date-DateTime.Today).Days+" d";
   sum();
  };
  Action update=()=>{list.Items.Clear();foreach(var j in jobs.Where(x=>(x.ToString()+" "+x.Phone+" "+x.Serial+" "+L(stages[x.Stage])).IndexOf(query.Text,StringComparison.CurrentCultureIgnoreCase)>=0))list.Items.Add(j);};
  query.TextChanged+=(o,e)=>update();tips.SetToolTip(query,L("Kayıt ara|Suche|Search jobs"));
  list.SelectedIndexChanged+=(o,e)=>{if(list.SelectedItem!=null)load((Job)list.SelectedItem);};
  update();load(null);
  Func<Job> save=()=>{
   var v=inputs.Select(t=>t.Text.Trim()).ToArray();
   if(v[0]==""||v[2]==""||v[6]==""||total.Text=="—"||v[10]=="")throw new IOException(L("Müşteri, cihaz, tarih ve tutarları doğrula.|Kunde, Gerät, Datum und Beträge prüfen.|Check customer, device, dates and amounts."));
   foreach(var i in new[]{6,7,8}){DateTime dt;if(v[i]!=""&&!DateTime.TryParseExact(v[i],"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out dt))throw new IOException("yyyy-MM-dd");}
   if(st.SelectedIndex==3&&v[7]=="")v[7]=DateTime.Today.ToString("yyyy-MM-dd");
   if(v[7]!=""&&string.CompareOrdinal(v[7],v[6])<0)throw new IOException(v[7]+" < "+v[6]);
   var j=new Job{Id=selected==null?"IT"+DateTime.UtcNow.ToString("yyMMddHHmmssfff"):selected.Id,Customer=v[0],Phone=v[1],Device=v[2],Serial=v[3],Fault=v[4],Parts=v[5],In=v[6],Out=v[7],Warranty=v[8],Notes=v[9],Currency=v[10],Material=decimal.Parse(v[11]),Labor=decimal.Parse(v[12]),Stage=st.SelectedIndex};
   WriteJob(j);jobs=ReadJobs();query.Clear();update();load(j);Audit(j.Id,L(stages[j.Stage]));status.Text=j.Id+" ✓";return j;
  };
  Action<bool> print=label=>{
   using(var dlg=new SaveFileDialog{Filter="HTML|*.html",FileName=(selected==null?"Service":selected.Id)+(label?"-Label":"")+".html"}){
    if(dlg.ShowDialog()!=DialogResult.OK)return;
    if(!Path.GetExtension(dlg.FileName).Equals(".html",StringComparison.OrdinalIgnoreCase))throw new IOException(".html");
    var j=save();File.WriteAllText(dlg.FileName,JobDoc(j,label),Encoding.UTF8);Process.Start(dlg.FileName);
   }
  };
  Btn(area,"Yeni|Neu|New",238,408,98,()=>{list.ClearSelected();load(null);},true);
  Btn(area,"Kaydet|Speichern|Save",346,408,116,()=>save());
  Btn(area,"PDF",473,408,112,()=>print(false));Btn(area,"Etiket|Etikett|Label",596,408,144,()=>print(true),true);
  LabelAt(area,"Listede ara · PDF ve etiket kaydı da günceller. Tutarları yerel sayı biçiminde gir.|Liste durchsuchen · PDF und Etikett speichern den Auftrag.|Search at left · PDF and label also save the ticket.",0,458,742,52);
 }
}
