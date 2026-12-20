using System;
using System.IO;
using System.Linq;
using System.Windows;
partial class Vice {
 [STAThread]public static int TestMain(){
 var app=new Application();var w=new Vice(true);
 if(Environment.GetCommandLineArgs().Contains("--updates")){

 int errors=0;
 for(int i=2;i<3;i++)try{w.ReadRuntime(i);var old=w.Active(i);string next=null;
 var result=LayerUpdates.Check(i,old,w.DownloadDir,"",msg=>{},(zip,v,a)=>next=LayerInstall.Prepare(i,old,w.Store(i),zip,v,a));
 if(next!=null){if(LayerInstall.Busy(i))throw new Exception("Game running");w.Activate(i,next);}
 w.ReadRuntime(i);
 Console.WriteLine(LayerUpdates.Names[i]+" "+LayerUpdates.Local(i,old)+" => "+result+" "+w.Plan().FileName);
 if(!File.Exists(w.Plan().FileName))throw new Exception("Missing exe");
 }catch(Exception ex){Console.WriteLine(ex.Message);errors++;}
 return errors;
 }
 UpdateTests.Run();
 var reportDir=Path.GetFullPath("fixture");
 string recorded;
 using(var r=new QuantumReport(reportDir,System.Diagnostics.Process.GetCurrentProcess(),Build,"v0.3","Clarity",60,true,true,false)){
  recorded=r.FileName;
  r.Observe(@"private folder C:\Users\PrivatePerson\secret");
  r.Observe("Quantum scene: fps=25.10 p95_us=48120 p99_us=61345 late=113 stalls=1 limited=true");
  r.Observe("Quantum costs: prep_us=12400 gpu_wait_us=9743 pipeline_wait_us=38 frame_wait_us=100 present_us=221 pressure_frames=110");
  r.Observe("card memory summary pools=Textures 456, Streamed 599 card_mb=4900 budget_mb=5100 min_headroom_mb=-50 level=3");
  r.Observe("27.6 fps, 36.2 ms/frame (10.2 ms preparing), 5034 draws/frame; dropped per frame: 3 without a host pipeline (2 being made)");
  r.Observe("dt_ms=99.7 gpu_wait_ms=20.0 hitch: frame interval exceeded threshold");
  r.Observe("dt_ms=147.8 prep_ms=37.9 thin_wait_ms=72.6 gpu_wait_ms=15.0 hitch: frame interval exceeded threshold");
  r.Observe("times between presents over 115 frames: shortest 15.8 ms, median 43.6, 95th percentile 50.1, 99th 52.2, longest 63.4;");
  r.End(7);
 }
 var rows=File.ReadAllLines(recorded).Select(line=>line.Split(',')).ToArray();
 if(rows.Length!=8||rows.Any(row=>row.Length!=74)||rows[4][61]!="599"||rows[4][62]!="456"||rows[6][72]!="52.2"||rows[7][54]!="72.6"||rows[2][27]!="48.12"||rows[3][32]!="12.4"||rows[4][45]!="-50"||rows[5][41]!="2"||rows[7][46]!="2"||rows[7][47]!="147.8"||rows[7][52]!="7"||File.ReadAllText(recorded).Contains("PrivatePerson"))throw new Exception("Report integrity failed");
 Console.WriteLine("Session CSV, timing units, hitch peaks and privacy checks passed");
 var migrator=new Vice(true);
 migrator.folder=Path.Combine(Path.GetFullPath("fixture"),"migration");Directory.CreateDirectory(migrator.folder);
 foreach(var key in new[]{"0","1","2"}){
  File.WriteAllLines(migrator.setting,new[]{migrator.folder,"","",migrator.folder,key,"0,0,0,0,0,0,0","True","True","False"});
  migrator.Load();
  if(migrator.Runtime!="VODKA"||migrator.vodkaPath!=migrator.folder||migrator.Plan().FileName!=Path.Combine(migrator.folder,"vodka.exe"))throw new Exception("Layer migration");
 }
 Console.WriteLine("Legacy runtime migration passed");
 var testChecks=new System.Collections.Generic.Dictionary<string,bool>{{"Game executable",false},{"Quantum runtime",false},{"Quantum DLSS",false}};
 foreach(var key in new[]{"Game executable","Quantum runtime","Quantum DLSS","done"}){
  var expectedStep=key=="Game executable"?"Choose game":key=="Quantum runtime"?"Get runtime":key=="Quantum DLSS"?"Review setup":"Play";
  if(NextAction(testChecks)!=expectedStep)throw new Exception("Incorrect setup step");
  if(key!="done")testChecks[key]=true;
 }
 var demo=Path.Combine(Path.GetFullPath("fixture"),"detect");
 Directory.CreateDirectory(Path.Combine(demo,"game"));
 File.WriteAllText(Path.Combine(demo,"game","game_scarlett_master.exe"),"fixture");
 if(GamePath(demo)!=Path.Combine(demo,"game"))throw new Exception("Parent game discovery");
 try{LayerPath(2,demo);throw new Exception("Invalid runtime accepted");}catch(InvalidDataException){}
 var installer=new LayerUpdates.Asset{name="Vice-6-Setup-4.1.0.exe",size=1,digest="sha256:"+new string('a',64),browser_download_url="https://github.com/QuantumOfficial2025/Vice-6/releases/download/v4.1.0/Vice-6-Setup-4.1.0.exe"};
 var liveRelease=new LayerUpdates.Release{tag_name="v4.1.0",assets=new[]{installer}};
 if(LayerUpdates.LauncherVersion(liveRelease)!="4.1.0")throw new Exception("Launcher version detection");
 installer.digest=null;
 try{LayerUpdates.LauncherVersion(liveRelease);throw new Exception("Unverified installer accepted");}catch(InvalidDataException){}
 Console.WriteLine("Setup steps, folder discovery and launcher updates passed");
 w.opt=new int[7];w.driving=w.overlay=w.quantum=false;w.gen=false;w.stream=1;
   w.house=true;w.tuned=w.saved=true;w.hscale=0;w.interpolate=true;if(w.Plan().EnvironmentVariables["LARP_FRAME_GENERATOR"]!="fsr"||w.Plan().EnvironmentVariables["LARP_FRAME_GENERATION"]!="2x")throw new Exception("FSR FG regression");w.interpolate=false;
 var plan=w.Plan().EnvironmentVariables;if(plan["LARP_SUBRENDER_WORKERS"]!="8"||plan["LARP_UPSCALER"]!="fsr"||plan["LARP_FRAME_RATE"]!="60"||plan["LARP_FRAME_GENERATION"]!="off"||plan["LARP_UPSCALER_SCALE"]!="0.5"||plan["LARP_MFG_UNLOCKER"]!=null)throw new Exception("House settings failed");
 w.recovery=true;var recovery=w.Plan().EnvironmentVariables;
 if(recovery["LARP_NO_MODS"]!="1"||recovery["LARP_MODS_DIR"]!=null||recovery["LARP_MFG_UNLOCKER"]!=null||recovery["LARP_FRAME_GENERATION"]!="off"||recovery["LARP_PIPELINE_WORKERS"]!="2"||recovery["LARP_CACHE_DIR"]==plan["LARP_CACHE_DIR"]||recovery["LARP_DATA_DIR"]!=plan["LARP_DATA_DIR"])throw new Exception("Recovery isolation");
 w.recovery=false;Console.WriteLine("Recovery isolation passed");w.QuantumMode();var quantum=w.Plan();if(!quantum.FileName.EndsWith("Quantum.exe")||quantum.EnvironmentVariables["LARP_NO_MODS"]!="1"||quantum.EnvironmentVariables["LARP_FRAME_GENERATION"]!="off"||quantum.EnvironmentVariables["LARP_SHADER_REPLACE"]==null)throw new Exception("Quantum isolation");for(int i=0;i<levels.Length;i++){
 w.quality=i;var q=w.Plan();var ev=q.EnvironmentVariables;
 if(ev["LARP_RESOLUTION"]!=outputs[i]||ev["LARP_UPSCALER"]!=(i==0?"fsr":"dlss")||ev["LARP_FRAME_GENERATION"]!="off"||ev["LARP_UPSCALER_SCALE"]!=(i==0?"0.5":i==3?"0.333333":"0.666667")||!q.Arguments.Contains("--stream-budget "+w.QBudget)||ev["QUANTUM_PACING"]!="1")throw new Exception("Quantum quality");
}
foreach(int cap in new[]{30,60}){
 w.target=cap;var capEnv=w.Plan().EnvironmentVariables;
 if(capEnv["LARP_FRAME_RATE"]!=cap.ToString()||capEnv["QUANTUM_TARGET"]!=cap.ToString())throw new Exception("Budget mismatch");
}
w.ResetSamples();w.Observe("60.0 fps, 11 draws/frame; (100 being made)");
w.Observe("Quantum costs: prep_us=12340 gpu_wait_us=250 pipeline_wait_us=0 frame_wait_us=20 present_us=85 pressure_frames=50");
if(w.costs[0]!="12.34 ms"||w.costs[1]!="0.25 ms"||w.costs[5]!="50 / 120")throw new Exception("Frame cost parsing");
w.Observe("Quantum costs: prep_us=20 gpu_wait_us=3 pipeline_wait_us=0 frame_wait_us=20 present_us=85 pressure_frames=121");
if(w.costs[0]!="12.34 ms")throw new Exception("Invalid pressure accepted");
if(w.history.Count!=0)throw new Exception("Menu sample");
w.Observe("Quantum scene: fps=25.10 p95_us=48120 p99_us=61345 late=113 stalls=1 limited=true");
if(w.history.Count!=1||w.qMiss!="113 / 120")throw new Exception("Frame stats");
for(int s=0;s<15;s++)w.KeepSample(30.0,2,1);if(w.recent.Count!=10||w.recent.Sum(x=>x.Item3)!=10)throw new Exception("Frame history");w.ShowPage(5);Console.WriteLine("Quantum quality and frame metrics passed");
w.quantum=false;if(!w.Plan().FileName.EndsWith("vodka.exe"))throw new Exception("VODKA fallback");Console.WriteLine("Quantum and House profiles passed");w.house=false;w.driving=false;w.saved=true;w.tuned=true;w.hd=false;
 foreach(int idx in new[]{0,1,2}){
 w.scale=idx;var env=w.Plan().EnvironmentVariables;
 if(env["LARP_UPSCALER_SCALE"]!=new[]{"0.5","0.58","0.667"}[idx]||env["LARP_RT"]!=null||env["LARP_FRAME_GENERATION"]!="2x"||env["LARP_RESOLUTION"]!="1664x936")throw new Exception("Profile regression");
 }
 w.hd=true;if(w.Plan().EnvironmentVariables["LARP_RESOLUTION"]!="1920x1080")throw new Exception("Hardware RT override");
 w.tuned=false;if(w.Plan().EnvironmentVariables["LARP_UPSCALER_SCALE"]!=null)throw new Exception("Saved profile override");
  w.tuned=true;w.driving=true;w.opt[0]=0;w.gen=false;
 for(int b=0;b<=3;b++){
 w.stream=b;var q=w.Plan();var e=q.EnvironmentVariables;
 if(e["LARP_RESOLUTION"]!="1280x720"||e["LARP_FRAME_GENERATION"]!="off"||e["LARP_MFG_UNLOCKER"]!=null||e["LARP_UPSCALER_SCALE"]!="0.58"||!q.Arguments.Contains("series-s")||(b==3?q.Arguments.Contains("--stream-budget"):!q.Arguments.Contains("--stream-budget "+w.budgets[b])))throw new Exception("Driving regression");}
 w.gen=true;if(w.Plan().EnvironmentVariables["LARP_MFG_UNLOCKER"]==null)throw new Exception("MFG regression");
 w.driving=false;Console.WriteLine("Profile and driving tests passed");
 w.folder=Path.GetFullPath("fixture");w.game=Path.Combine(w.folder,"game with spaces");w.vodkaPath=w.folder;w.saved=false;w.skip=true;w.minimize=false;w.opt=new[]{0,0,0,1,0,0,0};
 Directory.CreateDirectory(w.game);Directory.CreateDirectory(Path.Combine(w.bin,"D3D12"));Directory.CreateDirectory(Path.Combine(w.bin,"fsr"));
 foreach(string f in new[]{"game_scarlett_master.exe","anim.rpf","levels.rpf","data.rpf","audio.rpf","common.rpf"})File.WriteAllText(Path.Combine(w.game,f),"sample");
 File.WriteAllText(Path.Combine(w.bin,@"D3D12\D3D12Core.dll"),"sample");File.WriteAllText(Path.Combine(w.bin,@"fsr\amd_fidelityfx_loader_dx12.dll"),"sample");
 File.Copy("fake.exe",w.exe,true);
 foreach(int i in new[]{1,2}){w.opt[3]=i;w.Play();if(!w.proc.WaitForExit(5000))throw new Exception("timeout");w.Tick();Console.WriteLine(w.status+" "+w.fps);if(w.proc!=null||w.fps!="24.7 FPS"||w.page!=(i==1?0:3))return 1;}
 w.QuantumMode();w.vodkaPath=w.folder;w.active[3]=w.folder;
 File.Copy("fake.exe",w.exe,true);
 foreach(string mode in new[]{"empty","failure","exit","cancel","pass"}){
  Environment.SetEnvironmentVariable("VICE_TEST_PREP",mode);
  var start=w.Plan();
  w.BeginPrep(start);
  if(mode=="cancel")w.StopPrep();
  if(!w.proc.WaitForExit(8000))throw new Exception("preparation timeout");
  w.Tick();
  if(w.preparing||w.afterPrep!=null)throw new Exception("stage not cleared");
  if(mode=="pass"){
   
   if(w.proc!=null){w.proc.WaitForExit();w.Tick();}
   if(w.prep.percent!=100||w.prep.pipelines!=12||!File.ReadLines(w.log).First().Contains("Quantum.exe run ")||!w.status.Contains("Last exit 0"))throw new Exception("automatic launch failed");
  }else if(w.proc!=null||w.prep.percent!=0)throw new Exception("failed pass launched game");
 }
 Environment.SetEnvironmentVariable("VICE_TEST_PREP",null);
 Console.WriteLine("Prelaunch success, cancellation, empty report, failure and nonzero exit passed");
 return 0;}
}
class Test { [STAThread]static int Main(){return Vice.TestMain();} }








class UpdateTests {
 public static void Run(){
  if(LayerUpdates.Parse("1.10")<=LayerUpdates.Parse("1.9.9")||LayerUpdates.Parse("1.2")!=LayerUpdates.Parse("1.2.0"))throw new Exception("Version ordering");
  var latest=LayerUpdates.Newest(2,new[]{new LayerUpdates.Release{tag_name="v0.7.0"},new LayerUpdates.Release{tag_name="v0.8.0",prerelease=true},new LayerUpdates.Release{tag_name="v0.9.0",draft=true},new LayerUpdates.Release{tag_name="v0.7.3"},new LayerUpdates.Release{tag_name="v0.7.1"}});
  if(latest.tag_name!="v0.7.3"||LayerUpdates.Parse("0.7.0")>=LayerUpdates.Parse("0.7.3"))throw new Exception("VODKA stable release regression");
  var a=new LayerUpdates.Asset{name="vodka-win64.zip",size=3,digest="sha256:ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad",browser_download_url="https://github.com/skuza-oss/vodka/releases/download/v1.3.1/vodka-win64.zip"};
  var r=new LayerUpdates.Release{tag_name="v1.3.1",assets=new[]{new LayerUpdates.Asset{name="notes.txt"},a}};
  var qa=new LayerUpdates.Asset{name="Quantum-0.3-win64.zip",size=42,digest="sha256:"+new string('a',64),browser_download_url="https://github.com/QuantumOfficial2025/Vice-6/releases/download/v4.1.0/Quantum-0.3-win64.zip"};
  string qv;
  if(LayerUpdates.Choose(3,"QuantumOfficial2025/Vice-6",new LayerUpdates.Release{tag_name="v4.1.0",assets=new[]{qa}},out qv)!=qa||qv!="0.3")throw new Exception("Quantum version selection failed");
  string v;if(LayerUpdates.Choose(2,"skuza-oss/vodka",r,out v)!=a)throw new Exception("Asset selection");
  r.prerelease=true;
  try{LayerUpdates.Choose(2,"skuza-oss/vodka",r,out v);throw new Exception("Prerelease allowed");}catch(InvalidDataException){}
  r.prerelease=false;a.browser_download_url="https://example.com/file";
  try{LayerUpdates.Choose(2,"skuza-oss/vodka",r,out v);throw new Exception("Bad host allowed");}catch(InvalidDataException){}
  var path=Path.GetTempFileName();
  try{LayerUpdates.Stage(new MemoryStream(new byte[]{97,98,99}),path,a,x=>{});
  foreach(string invalid in new[]{"a","xyz","abcd"}){
   try{LayerUpdates.Stage(new MemoryStream(System.Text.Encoding.ASCII.GetBytes(invalid)),path,a,x=>{});throw new Exception("Corrupt file accepted");}catch(InvalidDataException){}
   if(!LayerUpdates.Valid(path,a))throw new Exception("Damaged cached file");
  }}finally{File.Delete(path);}
  var home=Path.GetFullPath("fixture");
  var original=Path.Combine(home,"original");
  var store=Path.Combine(home,"managed-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(original);
  var next=Path.Combine(store,"0.7.3-0123456789ab");
  Directory.CreateDirectory(next);
  LayerInstall.Switch(store,original,original,next);
  if(LayerInstall.Active(store,original)!=next)throw new Exception("Missing active install");
  try{LayerInstall.Switch(store,original,original,next);throw new Exception("Stale activation accepted");}catch(IOException){}
  LayerInstall.Switch(store,original,next,null);
  if(LayerInstall.Active(store,original)!=original)throw new Exception("Rollback failed");
  foreach(var bad in new[]{"../outside","C:/outside","a/.. /outside","test:stream","NUL.txt","/outside"}){
   using(var zip=new MemoryStream()){
    using(var archive=new System.IO.Compression.ZipArchive(zip,System.IO.Compression.ZipArchiveMode.Create,true))archive.CreateEntry(bad);
    zip.Position=0;
    try{LayerInstall.Unpack(zip,store);throw new Exception("Unsafe entry accepted");}catch(InvalidDataException){}
   }
  }
  Console.WriteLine("Archive, activation, rollback and update verification tests passed");
 }
}
