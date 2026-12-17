using System.Windows;
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
using System.Windows.Controls;
using P=System.IO.Path;

internal static class LayerUpdates {
 internal static readonly string[] Names={"LarpCity","Larp AMD","VODKA","Quantum"};
 internal static readonly string[] Repos={"larpcity/larp","iceboerg00/larp-amd","skuza-oss/vodka"};
 internal sealed class Asset { public string name{get;set;} public long size{get;set;} public string digest{get;set;} public string browser_download_url{get;set;} }
 internal sealed class Release { public bool draft{get;set;} public bool prerelease{get;set;} public string tag_name{get;set;} public Asset[] assets{get;set;} }
 internal static Version Parse(string s){
  Version v;
  if(!Regex.IsMatch(s??"",@"^\d{1,6}\.\d{1,6}(\.\d{1,6}){0,2}$")||!Version.TryParse(s,out v))throw new InvalidDataException("Unknown version");
  return new Version(v.Major,v.Minor,Math.Max(0,v.Build),Math.Max(0,v.Revision));
 }
 internal static string Local(int i,string root){
  if(!File.Exists(P.Combine(root,new[]{@"bin\larp.exe",@"bin\larp.exe","vodka.exe","Quantum.exe"}[i])))return "Missing";
  var file=P.Combine(root,new[]{"BUILD.txt","BUILD.txt","CHANGELOG.md","NOTICE.txt"}[i]);
  if(!File.Exists(file))return "Unknown";
  var match=Regex.Match(string.Join("\n",File.ReadLines(file).Take(6)),new[]{@"^LarpCity v([\d.]+)",@"tag amd-([\d.]+)",@"^## v?([\d.]+)",@"^Quantum ([\d.]+)"}[i],RegexOptions.Multiline);
  return match.Success?match.Groups[1].Value:"Unknown";
 }
 internal static string Repo(string s){
  s=s.Trim();
  if(!Regex.IsMatch(s,@"\A[A-Za-z0-9][A-Za-z0-9-]{0,38}/[A-Za-z0-9_][A-Za-z0-9_.-]{0,99}\z"))throw new InvalidDataException("Enter owner/repository");
  return s;
 }
 static HttpWebResponse Get(string url){
  for(int hop=0;hop<5;hop++){
   var u=new Uri(url);
   if(u.Scheme!="https"||!u.IsDefaultPort||u.UserInfo!=""||!new[]{"api.github.com","github.com","release-assets.githubusercontent.com","objects.githubusercontent.com"}.Contains(u.Host))throw new InvalidDataException("Unexpected download host");
   var q=(HttpWebRequest)WebRequest.Create(u);q.UserAgent="Vice6-Updater/3.1.0";q.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);q.Headers["Cache-Control"]="no-cache";q.AllowAutoRedirect=false;q.Timeout=20000;q.ReadWriteTimeout=30000;
   var r=(HttpWebResponse)q.GetResponse();
   if(r.StatusCode==HttpStatusCode.OK)return r;
   using(r){if((int)r.StatusCode<300||(int)r.StatusCode>=400||r.Headers["Location"]==null)throw new InvalidDataException("Unexpected HTTP response");url=new Uri(u,r.Headers["Location"]).AbsoluteUri;}
  }
  throw new InvalidDataException("Too many redirects");
 }
 internal static Asset Choose(int i,string repo,Release r,out string version){
  if(r==null||r.draft||r.prerelease||r.tag_name==null)throw new InvalidDataException("No stable release");
  version=Regex.Replace(r.tag_name,i==1?"^amd-":"^v","");
  Parse(version);
  var expected=new[]{"larp-v"+version+"-windows-FULL.zip","larp-amd-"+version+".zip","vodka-win64.zip","Quantum-win64.zip"}[i];
  if(i==3&&repo.Equals("QuantumOfficial2025/Vice-6",StringComparison.OrdinalIgnoreCase)){
   var matches=(r.assets??new Asset[0]).Where(x=>x!=null&&Regex.IsMatch(x.name??"",@"\AQuantum-\d+\.\d+(?:\.\d+)?-win64\.zip\z")).ToArray();
   if(matches.Length!=1)throw new InvalidDataException("Expected one versioned Quantum package");
   expected=matches[0].name;version=expected.Split('-')[1];Parse(version);
  }
  var a=(r.assets??new Asset[0]).SingleOrDefault(x=>x.name==expected);
  if(a==null)throw new InvalidDataException("Windows package unavailable");
  if(a.browser_download_url!="https://github.com/"+repo+"/releases/download/"+r.tag_name+"/"+expected||a.size<1||a.size>1073741824||!Regex.IsMatch(a.digest??"",@"\Asha256:[0-9a-fA-F]{64}\z"))throw new InvalidDataException("Missing checksum or invalid package");
  return a;
 }
 internal static bool Valid(string path,Asset a){
  if(!File.Exists(path)||new FileInfo(path).Length!=a.size)return false;
  using(var hash=SHA256.Create())using(var f=File.OpenRead(path))return ("sha256:"+BitConverter.ToString(hash.ComputeHash(f)).Replace("-","")).Equals(a.digest,StringComparison.OrdinalIgnoreCase);
 }
 internal static void Stage(Stream input,string dest,Asset a,Action<string> report){
  var tmp=dest+"."+Guid.NewGuid().ToString("N")+".part";
  try{
   using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
    var buf=new byte[131072];int n,last=-1;long total=0;
    while((n=input.Read(buf,0,buf.Length))>0){
     total+=n;if(total>a.size)throw new InvalidDataException("Oversized download");
     output.Write(buf,0,n);int pct=(int)(100*total/a.size);
     if(pct!=last){report("Downloading "+pct+"%");last=pct;}
    }
   }
   if(!Valid(tmp,a))throw new InvalidDataException("Checksum or size mismatch");
   if(File.Exists(dest))File.Replace(tmp,dest,null);else File.Move(tmp,dest);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 internal static Release Newest(int i,Release[] releases){
  Release best=null;Version highest=null;
  foreach(var r in releases??new Release[0]){
   if(r==null||r.draft||r.prerelease||r.tag_name==null)continue;
   if(i==1&&!r.tag_name.StartsWith("amd-"))continue;
   var tag=Regex.Replace(r.tag_name,i==1?"^amd-":"^v","");
   Version number;
   try{number=Parse(tag);}catch(InvalidDataException){continue;}
   if(highest==null||number>highest){highest=number;best=r;}
  }
  if(best==null)throw new InvalidDataException("No stable release found");
  return best;
 }
 internal static Release Latest(int i,string repo){
  ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  Release release;
  using(var response=Get("https://api.github.com/repos/"+repo+"/releases?per_page=20"))
  using(var reader=new StreamReader(response.GetResponseStream())){
   var buf=new char[1048576];int n=reader.ReadBlock(buf,0,buf.Length);
   if(n==buf.Length)throw new InvalidDataException("Oversized release metadata");
   release=Newest(i,new JavaScriptSerializer().Deserialize<Release[]>(new string(buf,0,n)));
  }
  return release;
 }
 internal static string LauncherVersion(Release release){
  var ver=Regex.Replace(release.tag_name,"^v","");Parse(ver);
  var name="Vice-6-Setup-"+ver+".exe";
  if(!(release.assets??new Asset[0]).Any(x=>x!=null&&x.name==name&&x.size>0&&x.browser_download_url=="https://github.com/QuantumOfficial2025/Vice-6/releases/download/"+release.tag_name+"/"+name&&Regex.IsMatch(x.digest??"",@"\Asha256:[a-fA-F0-9]{64}\z")))throw new InvalidDataException("No verified installer listing");
  return ver;
 }
 internal static string Check(int i,string root,string dir,string custom,Action<string> report,Action<string,string,Asset> install,Release known=null){
  var repo=i==3?Repo(custom):Repos[i];
  var local=Local(i,root);
  var release=known??Latest(i,repo);
  string v;var a=Choose(i,repo,release,out v);
    if(local!="Unknown"&&local!="Missing"&&Parse(local)>=Parse(v)){
   var store=P.Combine(dir,Names[i]);
   if(Directory.Exists(store))foreach(string child in Directory.GetDirectories(store)){
    Version cached;
    if(Version.TryParse(P.GetFileName(child),out cached)&&cached>Parse(local)&&Directory.GetFiles(child,"*.zip").Length>0)
     return "Newer ZIP found   /   Recheck feed";
   }
   return Parse(local)==Parse(v)?v+"   /   Installed":v+"   /   Local version newer";
  }
  var folder=P.Combine(dir,Names[i],v);Directory.CreateDirectory(folder);
  var dest=P.Combine(folder,a.name);
  if(!Valid(dest,a))using(var response=Get(a.browser_download_url))using(var input=response.GetResponseStream())Stage(input,dest,a,report);
  report("Installing "+v+"…");install(dest,v,a);return v+"   /   Installed";
 }
}

partial class Vice {
 string DownloadDir{get{return P.Combine(folder,"Updates");}}
 string offFile{get{return P.Combine(folder,"auto-updates.off");}}
 string repoFile{get{return P.Combine(folder,"quantum-repo.txt");}}
 string QuantumRepo(){return File.Exists(repoFile)?File.ReadAllText(repoFile).Trim():"QuantumOfficial2025/Vice-6";}
 readonly string[] active=new string[4],pending=new string[4];
 string Original(int i){return i==3?P.Combine(AppDomain.CurrentDomain.BaseDirectory,"Quantum"):paths[i];}
 string Store(int i){return LayerInstall.Store(folder,i,Original(i));}
 string Active(int i){return active[i]??Original(i);}
 void ReadRuntime(int i){active[i]=LayerInstall.Active(Store(i),Original(i));}
 void Activate(int i,string next){
  active[i]=LayerInstall.Switch(Store(i),Original(i),Active(i),next);
  pending[i]=null;
  var v=LayerUpdates.Local(i,Active(i));
  Report(i,v+(next==null?"   /   Restored":"   /   Installed"));
  if(installedLabels[i]!=null)installedLabels[i].Text=v;
  if(!testing&&page!=4)ShowPage(page);
 }
 void FinishInstalls(){
  if(proc!=null||!pending.Any(x=>x!=null))return;
  for(int i=0;i<4;i++)if(pending[i]!=null&&!LayerInstall.Busy(i)){
   try{Activate(i,pending[i]);}catch(Exception e){pending[i]=null;Report(i,"Activation failed   /   "+e.Message);}
  }
 }
 void Restore(int i){
  if(checking||proc!=null||LayerInstall.Busy(i))throw new Exception("Wait for checks and games to finish.");
  File.WriteAllText(offFile,"off");
  Activate(i,null);ShowPage(4);
 }
 const string Official="QuantumOfficial2025/Vice-6";
 string launcherStatus="Not checked yet";
 bool newLauncher;
 TextBlock launcherLabel;
 void LatestLauncher(){Link(Official,"/releases/latest");}
 bool checking;
 TextBlock[] installedLabels=new TextBlock[4];
 string[] updateState={"Waiting","Waiting","Waiting","Waiting"};
 TextBlock[] updateLabels=new TextBlock[4];
 void Report(int i,string text){updateState[i]=text;if(updateLabels[i]!=null){updateLabels[i].Text=text;updateLabels[i].ToolTip=text;}}
 async void CheckLayers(){
  if(checking||testing)return;
  checking=true;
  try{
   LayerUpdates.Release official=null;
   launcherStatus="Checking GitHub…";if(launcherLabel!=null)launcherLabel.Text=launcherStatus;
   try{
    official=await Task.Run(()=>LayerUpdates.Latest(3,Official));
    var remote=LayerUpdates.LauncherVersion(official);
    newLauncher=LayerUpdates.Parse(remote)>LayerUpdates.Parse(Build);
    launcherStatus=newLauncher?"Vice 6 "+remote+" is available":LayerUpdates.Parse(remote)==LayerUpdates.Parse(Build)?"Up to date":"Local build is newer";
   }catch(Exception){launcherStatus="Could not check GitHub. Try again later.";newLauncher=false;}
   if(launcherLabel!=null)launcherLabel.Text=launcherStatus;
   if(page==0&&!preparing)ShowPage(0);
   var roots=Enumerable.Range(0,4).Select(Active).ToArray();
   for(int j=0;j<4;j++){
    int i=j;
    try{
     if(pending[i]!=null)continue;
     string custom=i==3?QuantumRepo():"";
     if(i==3&&custom==""){Report(i,"Local build   /   No release feed");continue;}
     Report(i,"Checking release…");
     string next=null,store=Store(i);
     var result=await Task.Run(()=>LayerUpdates.Check(i,roots[i],DownloadDir,custom,msg=>Dispatcher.BeginInvoke(new Action(()=>Report(i,msg))),
      (zip,version,asset)=>next=LayerInstall.Prepare(i,roots[i],store,zip,version,asset),i==3&&custom==Official?official:null));
     if(roots[i]!=Active(i)||store!=Store(i))Report(i,"Folder changed   /   Check again");
     else if(next==null)Report(i,result);
     else if(proc!=null||LayerInstall.Busy(i)){pending[i]=next;Report(i,"Ready   /   Waiting for game exit");}
     else Activate(i,next);
     if(installedLabels[i]!=null)installedLabels[i].Text=LayerUpdates.Local(i,Active(i));
    }catch(Exception e){Report(i,"Check failed   /   "+e.Message);}
   }
  }finally{checking=false;if(page==4)ShowPage(4);}
 }
 void UpdatesPage(){
  var launcher=Card(body,10);var line1=Stack(launcher,true);
  T(line1,"Vice 6   /   "+Build,18,white,true).Width=210;
  launcherLabel=T(line1,launcherStatus,14,newLauncher?mint:muted,true);launcherLabel.Width=390;
  Btn(line1,"Latest release  ↗",LatestLauncher,true);
  T(launcher,"Close Vice 6 before running a new installer. Your games and shader cache stay in place.",13,muted,false,6);
  var p=Card(body,12);T(p,"Layer updates",22,white,true);
  T(p,"Vice 6 verifies, extracts and installs updates automatically. Active games finish before the switch.",14,muted,false,8);
  var row=Stack(p,true);row.Margin=M(16);
  Btn(row,checking?"Checking…":"Check for updates",CheckLayers,true).IsEnabled=!checking;
  Btn(row,File.Exists(offFile)?"Auto-update off":"Auto-update on",()=>{Directory.CreateDirectory(folder);if(File.Exists(offFile)){File.Delete(offFile);CheckLayers();}else File.WriteAllText(offFile,"off");ShowPage(4);},false,!File.Exists(offFile));
  Btn(row,"Open downloads",()=>{Directory.CreateDirectory(DownloadDir);Open(DownloadDir);});
  var head=Cols(p,3,21);foreach(var h in new[]{"LAYER","INSTALLED","AVAILABLE VERSION   /   STATUS"})T(head,h,12,muted,true);
  for(int i=0;i<4;i++){
   var line=Cols(p,3,15);T(line,LayerUpdates.Names[i],16,white,true);
   string version;try{version=LayerUpdates.Local(i,Active(i));}catch{version="Unreadable";}
   installedLabels[i]=T(line,version,15,white);updateLabels[i]=T(line,updateState[i],14,mint);updateLabels[i].ToolTip=updateState[i];
  }
  var restore=Stack(p,true);restore.Margin=M(16);T(restore,"Restore previous",14,muted,true).Width=160;
  for(int j=0;j<4;j++){int idx=j;Btn(restore,LayerUpdates.Names[idx],()=>Restore(idx)).IsEnabled=File.Exists(P.Combine(Store(idx),"active.txt"));}
  T(p,"Restoring a version turns off startup updates. Your original folders are preserved.",13,muted,false,6);
  T(p,"Quantum release repository",16,white,true,24);
  T(p,"Vice 6 releases include Quantum. Custom feeds must publish Quantum-win64.zip. Clear to disconnect.",14,muted,false,6);
  var fields=Stack(p,true);fields.Margin=M(10);
  var input=new TextBox{Text=QuantumRepo(),Width=360,FontSize=15,Padding=new Thickness(9),Background=B(dark),Foreground=B(white),Margin=new Thickness(0,0,10,0)};fields.Children.Add(input);
  Btn(fields,"Save feed",()=>{if(checking)throw new Exception("Wait for the current check to finish.");var value=input.Text.Trim();Directory.CreateDirectory(folder);File.WriteAllText(repoFile,value==""?"":LayerUpdates.Repo(value));CheckLayers();});
  T(p,"Automatic checks run when Vice 6 opens. Keep the launcher open until downloads finish.",13,muted,false,14);
 }
}

