using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using F=System.Windows.Forms;
using P=System.IO.Path;
[assembly:System.Reflection.AssemblyTitle("Vice 6")]
[assembly:System.Reflection.AssemblyCompany("DriizzyyB")]
[assembly:System.Reflection.AssemblyVersion("3.1.0.0")]
partial class Vice:Window {
 const string pink="FF9778", muted="A5ACB5", mint="83D9B4", white="F6F4EF",panel="191D23",dark="0D1014";
 string[] names={"LarpCity","Larp AMD","VODKA"}, paths={@"C:\GTA6\Launchers\LarpCity",@"C:\GTA6\Launchers\larp-amd-4.6.1",P.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),@"AppData\Local\VODKA")};
 string game=@"D:\Games\Grand Theft Auto VI\game", gpu="Graphics adapter",mem="",folder=P.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Vice 6");
 int layer=2,page;string[] ratios={"0.5","0.58","0.667","0.333"};string[] houseModes={"Performance","Balanced","Quality","Ultra performance"}; volatile string slow="—";TextBlock tail;bool saved=true,tuned=true,hd=false;int scale=0,detail=0;bool driving=false,gen=false;int stream=1;string[] budgets={"2048","2304","2688","Auto"};
 bool house=false,interpolate=false,overlay=false;int hscale=0;bool House{get{return Tuned&&house;}}bool Drive{get{return Tuned&&driving&&!house;}}
 string OutputSize{get{return Q?outputs[quality]:(Drive||House)?"1280x720":hd?"1920x1080":"1664x936";}}
 bool Tuned{get{return Native&&tuned;}}bool Native{get{return layer==2&&saved;}}
 string[] labels={"Console","Resolution","FPS target","Upscaler","Render mode","Texture detail","Frame generation"};
 string[][] choices={new[]{"Series S","Series X"},new[]{"1280x720","1664x936","1920x1080","2560x1440","3840x2160"},new[]{"30","40","60"},new[]{"DLSS","FSR","Off"},new[]{"Performance","Balanced","Quality"},new[]{"2 levels down","1 level down","Full"},new[]{"Off","FSR 2x"}};
 int[] opt={0,0,0,0,0,0,0};
 bool minimize=true,skip=true,testing;
 string titleFile{get{return P.Combine(game,"game_scarlett_master.exe");}}
 string root{get{return Active(layer);}}
 string bin{get{return layer==2?root:P.Combine(root,"bin");}}
 bool quantum;bool Q{get{return quantum&&House;}}string Runtime{get{return Q?"Quantum":names[layer];}}
 string qdir{get{return Active(3);}}
 void QuantumMode(){layer=2;tuned=saved=house=quantum=true;driving=interpolate=false;opt[0]=0;hscale=0;}
 string exe{get{return Q?P.Combine(qdir,"Quantum.exe"):P.Combine(bin,layer==2?"vodka.exe":"larp.exe");}}
 string dataRoot{get{return layer==2?P.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"app.skuza.vodka"):paths[layer];}}
 string cacheRoot{get{
  if(recovery)return P.Combine(folder,"Recovery","VODKA","cache");
  string dir=null;
  try{dir=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Vice6","ShaderRoot",null) as string;}catch(System.Security.SecurityException){}catch(UnauthorizedAccessException){}
  return String.IsNullOrWhiteSpace(dir)?P.Combine(dataRoot,"cache"):P.Combine(dir,Runtime);
 }}
 string setting{get{return P.Combine(folder,"preferences-v2.txt");}}
 string log{get{return P.Combine(folder,"session.log");}}
 string O(int i){return choices[i][opt[i]];}
 Process proc;DateTime began;string status="No active session",fps="—";object gate=new object();StreamWriter output;
 StackPanel body;Brush coast;TextBlock live,rate;DispatcherTimer timer=new DispatcherTimer();
 static Brush B(string c){return (Brush)new BrushConverter().ConvertFromString("#"+c);}
 static Thickness M(double t){return new Thickness(0,t,0,0);}
 static StackPanel Stack(Panel p,bool row=false){var s=new StackPanel{Orientation=row?Orientation.Horizontal:Orientation.Vertical};p.Children.Add(s);return s;}
 static TextBlock T(Panel p,string s,double size=14,string color=white,bool bold=false,double top=0){
 var t=new TextBlock{Text=s,FontSize=size,Foreground=B(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,Margin=M(top),TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};p.Children.Add(t);return t;}
 static Button Btn(Panel p,string s,Action click,bool primary=false,bool active=false,double w=0){
 var b=new Button{Content=s,Padding=new Thickness(13,9,13,9),Margin=new Thickness(0,0,8,0),Background=B(primary?pink:active?"3B2A27":"252A32"),Foreground=B(primary?dark:active?pink:white),FontWeight=FontWeights.SemiBold,FontSize=14,Cursor=System.Windows.Input.Cursors.Hand,BorderThickness=new Thickness(0)};
 var f=new FrameworkElementFactory(typeof(Border));f.SetValue(Border.CornerRadiusProperty,new CornerRadius(5));f.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));f.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
 var c=new FrameworkElementFactory(typeof(ContentPresenter));c.SetValue(HorizontalAlignmentProperty,HorizontalAlignment.Center);c.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);f.AppendChild(c);b.Template=new ControlTemplate(typeof(Button)){VisualTree=f};
 if(w>0)b.Width=w;b.MouseEnter+=(a,e)=>b.Opacity=.78;b.MouseLeave+=(a,e)=>b.Opacity=1;b.Click+=(a,e)=>{try{click();}catch(Exception err){MessageBox.Show(err.Message,"Vice 6");}};p.Children.Add(b);return b;}
 static StackPanel Card(Panel p,double top=14,Brush bg=null){
 var s=new StackPanel();p.Children.Add(new Border{Child=s,Background=bg??B(panel),Padding=new Thickness(22,17,22,17),CornerRadius=new CornerRadius(8),Margin=M(top)});return s;}
 static UniformGrid Cols(Panel p,int n,double top=0){var g=new UniformGrid{Columns=n,Margin=M(top)};p.Children.Add(g);return g;}
 static void Metric(Panel p,string a,string b){var s=Stack(p);T(s,a,12,muted,true);T(s,b,17,white,true,4);}
 void Save(){if(testing)return;SaveQ();if(Q)return;Directory.CreateDirectory(folder);File.WriteAllLines(setting,new[]{game,paths[0],paths[1],paths[2],layer.ToString(),string.Join(",",opt),skip.ToString(),minimize.ToString(),saved.ToString(),tuned.ToString(),hd.ToString(),scale.ToString(),detail.ToString(),driving.ToString(),gen.ToString(),stream.ToString(),house.ToString(),hscale.ToString(),interpolate.ToString(),overlay.ToString(),"1.4"});}
 void Load(){
 try{using(var k=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Video"))
 foreach(string key in k.GetSubKeyNames())using(var v=k.OpenSubKey(key+@"\0000")){
 if(v==null||v.GetValue("DriverDesc")==null)continue;
 gpu=v.GetValue("DriverDesc").ToString();mem=(Convert.ToInt64(v.GetValue("HardwareInformation.qwMemorySize"))>>30)+" GB";if(gpu.Contains("RTX"))break;}}catch{}
 tuned=gpu.Contains("2060");if(!gpu.Contains("RTX"))opt[3]=1;
 if(File.Exists(setting)){
 var l=File.ReadAllLines(setting);if(l.Length!=9&&l.Length!=13&&l.Length!=16&&l.Length!=18&&l.Length!=20&&l.Length!=21)return;if(l.Length>=20){interpolate=l.Length==21&&bool.Parse(l[18]);overlay=bool.Parse(l[19]);}if(l.Length>=18){house=bool.Parse(l[16]);hscale=Math.Max(0,Math.Min(3,int.Parse(l[17])));}if(l.Length>=16){driving=bool.Parse(l[13]);gen=bool.Parse(l[14]);stream=Math.Max(0,Math.Min(3,int.Parse(l[15])));}if(l.Length>=13){tuned=bool.Parse(l[9]);hd=bool.Parse(l[10]);scale=Math.Max(0,Math.Min(2,int.Parse(l[11])));detail=l[12]=="1"?1:0;}
 var o=l[5].Split(',').Select(int.Parse).ToArray();int j=int.Parse(l[4]);
 if(j<0||j>2||o.Length!=7||o.Where((n,i)=>n<0||n>=choices[i].Length).Any()||l.Take(4).Any(x=>!P.IsPathRooted(x)))return;
 game=l[0];Array.Copy(l,1,paths,0,3);layer=j;opt=o;skip=bool.Parse(l[6]);minimize=bool.Parse(l[7]);saved=bool.Parse(l[8]);
 }}
 static bool Exists(string file){
  try{return File.Exists(file)&&new FileInfo(file).Length>0;}catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
 }
 static string GamePath(string folder){
  foreach(string candidate in new[]{folder,P.Combine(folder,"game")})
   if(Exists(P.Combine(candidate,"game_scarlett_master.exe")))return candidate;
  throw new InvalidDataException("Choose the folder with game_scarlett_master.exe or its parent. Your previous selection was kept.");
 }
 static string LayerPath(int index,string folder){
  if(index<2&&String.Equals(P.GetFileName(folder),"bin",StringComparison.OrdinalIgnoreCase))folder=P.GetDirectoryName(folder);
  string relative=index==2?"vodka.exe":P.Combine("bin","larp.exe");
  if(String.IsNullOrEmpty(folder)||!Exists(P.Combine(folder,relative)))throw new InvalidDataException("Could not find "+relative+" in that folder. Your previous selection was kept.");
  return folder;
 }
 static bool GameCheck(string k){return k=="Game executable"||k.EndsWith(".rpf",StringComparison.OrdinalIgnoreCase);}
 static string NextAction(Dictionary<string,bool> checks){
  if(checks.Any(c=>GameCheck(c.Key)&&!c.Value))return "Choose game";
  if(checks.Any(c=>c.Key.EndsWith(" runtime")&&!c.Value))return "Get runtime";
  return checks.Values.Contains(false)?"Review setup":"Play";
 }
 void ResolveSetup(string step){
  if(step=="Choose game")Pick(-1);
  else if(step=="Get runtime")ShowPage(4);
  else if(step=="Review setup")ShowPage(2);
  else Play();
 }
 void Readiness(Panel target,Dictionary<string,bool> checks){
  var missing=checks.Where(c=>!c.Value).Select(c=>c.Key).ToArray();
  var step=NextAction(checks);
  var card=Card(target,10);var top=Stack(card,true);
  T(top,missing.Length==0?"Ready to launch with "+Runtime:Runtime+" setup   /   "+missing.Length+" missing",18,missing.Length==0?mint:pink,true).Width=505;
  Btn(top,"Recheck",()=>ShowPage(2));
  Btn(top,step=="Review setup"?"Diagnostics":step,()=>{if(step=="Review setup")ShowPage(3);else ResolveSetup(step);},true).IsEnabled=proc==null;
  if(missing.Length==0){T(card,"Required files detected. Graphics compatibility is checked by the runtime at launch.",13,muted,false,5);return;}
  var message=T(card,String.Join("   •   ",missing),14,white,false,6);message.TextWrapping=TextWrapping.Wrap;
  string hint=step=="Choose game"?"Select the game directory or its parent. The executable and five archives must be together.":
    step=="Get runtime"?"Open Updates and check for downloads, or choose an existing installation below.":
    (Q||layer==2)?"Select a configured VODKA folder below. Run VODKA once to create its graphics settings.":"Check the selected layer folder and its graphics libraries in Diagnostics.";
  T(card,hint,13,muted,false,5).TextWrapping=TextWrapping.Wrap;
  var actions=Stack(card,true);actions.Margin=M(10);
  Btn(actions,"Layer updates",()=>ShowPage(4));
  if(Q||layer==2)Btn(actions,"VODKA releases  ↗",()=>Link("skuza-oss/vodka","/releases/latest"));
  if(Q&&quality>0&&missing.Contains("Quantum DLSS")&&Exists(P.Combine(bin,"fsr","amd_fidelityfx_loader_dx12.dll")))
   Btn(actions,"Use Speed (FSR)",()=>{quality=0;SaveQ();ShowPage(2);}).IsEnabled=proc==null;
  Btn(actions,"Get help",()=>ShowPage(6));
 }
 Dictionary<string,bool> Checks(){
 var d=new Dictionary<string,bool>();
 d["Game executable"]=Exists(titleFile);
 foreach(string a in new[]{"common","data","levels","audio","anim"})d[a+".rpf"]=Exists(P.Combine(game,a+".rpf"));
 d[Runtime+" runtime"]=Exists(exe);
 if(Q)d["Quantum shaders"]=Directory.Exists(P.Combine(qdir,"shader-replace"))&&Directory.EnumerateFiles(P.Combine(qdir,"shader-replace"),"*.dxil").Any();d["Direct3D 12 core"]=Exists(P.Combine(Q?qdir:bin,@"D3D12\D3D12Core.dll"));
 if(Native){d["VODKA graphics"]=Exists(P.Combine(dataRoot,@"data\7952987A\settings.ini"));if(!House&&(!Drive||gen))d["MFG module"]=Exists(P.Combine(bin,@"mfg\MFGUnlocker.dll"));d["Streamline"]=Directory.Exists(P.Combine(bin,"streamline"));}if(!House&&(Native||opt[3]==0))d["DLSS upscaler"]=Exists(P.Combine(bin,@"dlss\nvngx_dlss.dll"));
 if(Q&&quality>0)d["Quantum DLSS"]=Exists(P.Combine(bin,@"dlss\nvngx_dlss.dll"));else if(House||!Native&&(opt[3]==1||opt[6]==1))d["FSR loader"]=Exists(P.Combine(bin,@"fsr\amd_fidelityfx_loader_dx12.dll"));
 if(House&&!Q&&interpolate||!Native&&opt[6]==1)d["FSR generation"]=Exists(P.Combine(bin,@"fsr\amd_fidelityfx_framegeneration_dx12.dll"));
 return d;}
 ProcessStartInfo Plan(){
 var q=new ProcessStartInfo(exe,"run \""+titleFile+"\" --execute"+(opt[0]==0?" --console series-s":"")+(Q?" --stream-budget "+QBudget:House?" --stream-budget 2304":Drive&&stream<3?" --stream-budget "+budgets[stream]:"")+(skip?" -- -skipToIIS":"")){WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
 var env=q.EnvironmentVariables;foreach(var key in env.Keys.Cast<string>().Where(k=>k.StartsWith("LARP_")).ToArray())env.Remove(key);
 if(layer==2&&!Q&&root!=paths[2]&&Directory.Exists(P.Combine(paths[2],"mods")))env["LARP_MODS_DIR"]=P.Combine(paths[2],"mods");
 env["LARP_DATA_DIR"]=P.Combine(dataRoot,"data");env["LARP_CACHE_DIR"]=cacheRoot;
 env["LARP_DLSS_PATH"]=P.Combine(bin,"dlss");env["LARP_FSR_PATH"]=P.Combine(bin,"fsr");
 env["RUST_LOG"]="warn,larp_gpu::host=info,larp_gpu::cardmem=info";if(layer==2){env["LARP_STREAMLINE_DIR"]=P.Combine(bin,"streamline");env["LARP_ASYNC_COMPUTE"]="1";env["LARP_ALLOW_TEARING"]="1";env["LARP_VSYNC"]="0";env["LARP_DS_TRIGGERS"]="1";env["LARP_SDL_PATH"]=bin;if(Tuned){
 env["LARP_RESOLUTION"]=OutputSize;env["LARP_FRAME_RATE"]=House?"60":"30";env["LARP_UPSCALER"]=House?"fsr":"dlss";env["LARP_UPSCALER_SCALE"]=ratios[House?hscale:Drive?1:scale];
 if(Q){env["LARP_SHADER_REPLACE"]=P.Combine(qdir,"shader-replace");env["LARP_NO_MODS"]="1";}if(House&&hscale==3)env["LARP_NO_MODS"]="1";if(House&&overlay)env["LARP_PERF_OVERLAY"]="1";env["LARP_FRAME_GENERATION"]=House&&(Q||!interpolate)||Drive&&!gen?"off":"2x";env["LARP_FRAME_GENERATOR"]=House?"fsr":"dlss";env["LARP_REFLEX"]=House?"off":"on";env["LARP_TEXTURE_DETAIL"]=choices[5][House||Drive?0:detail];
 env["LARP_SUBRENDER_WORKERS"]="8";if(Q)ConfigureQuantum(env);
 if(recovery){env.Remove("LARP_MODS_DIR");env["LARP_NO_MODS"]="1";env["LARP_PIPELINE_WORKERS"]="2";env["LARP_CACHE_DIR"]=P.Combine(folder,"Recovery","VODKA","cache");}}
 if(Native){if(!House&&(!Drive||gen))env["LARP_MFG_UNLOCKER"]=P.Combine(bin,@"mfg\MFGUnlocker.dll");return q;}}env["LARP_FRAME_RATE"]=O(2);env["LARP_RESOLUTION"]=O(1);env["LARP_TEXTURE_DETAIL"]=O(5).ToLowerInvariant();
 env["LARP_UPSCALER"]=O(3).ToLowerInvariant();if(opt[3]!=2)env["LARP_UPSCALER_SCALE"]=ratios[opt[4]];
 env["LARP_FRAME_GENERATION"]=opt[6]==1?"2x":"off";if(opt[6]==1)env["LARP_FRAME_GENERATOR"]="fsr";
 env["LARP_NO_MODS"]="1";env["LARP_PROMPTS"]="auto";return q;}
 string runningName;volatile string budget="";
 int hitches;volatile string card="Waiting for session";TextBlock monitor;
 string Metrics(){return "Frames over 100 ms   "+hitches+"      /      Card usage and budget   "+card+budget;}
 void Line(object sender,DataReceivedEventArgs e){if(e.Data==null)return;
 Observe(e.Data);
 if(e.Data.Contains("hitch: frame interval exceeded threshold")){
 var h=Regex.Match(e.Data,@"dt_ms=(\d+)");int ms;
 if(h.Success&&int.TryParse(h.Groups[1].Value,out ms)&&ms>=100)System.Threading.Interlocked.Increment(ref hitches);
 if(!h.Success||!int.TryParse(h.Groups[1].Value,out ms)||ms<100)return;
 }
 if(e.Data.Contains("Quantum budget:")){var m=Regex.Match(e.Data,@"frames=(\d+) over_30fps_budget=(\d+) stalls_100ms=(\d+)");if(m.Success)budget="\nQuantum   /   "+m.Groups[2].Value+" of "+m.Groups[1].Value+" frames over 33.3 ms   /   "+m.Groups[3].Value+" stalls of 100 ms or longer";}
 if(e.Data.Contains("card memory summary")){
 var mc=Regex.Match(e.Data,@"card_mb=(\d+) budget_mb=(\d+)");if(mc.Success)card=mc.Groups[1].Value+" / "+mc.Groups[2].Value+" MB";
 }
 lock(gate){try{if(output!=null)output.WriteLine(e.Data.IndexOf((char)27)<0?e.Data:Regex.Replace(e.Data,@"\x1B\[[0-9;]*m",""));}catch(IOException){}}
 if(e.Data.Contains("times between presents")){var timing=Regex.Match(e.Data,@"95th percentile ([\d.]+),");if(timing.Success)slow=timing.Groups[1].Value+" ms";}
 if(e.Data.Contains(" fps,")){var m=Regex.Match(e.Data,@"(\d+(?:\.\d+)?) fps,");if(m.Success)fps=m.Groups[1].Value+" FPS";}}
 bool recovery;
 void Recover(){
  if(proc!=null)return;
  var old=new[]{quantum,house,driving,tuned,saved,interpolate,overlay};
  int oldLayer=layer,oldScale=hscale,oldConsole=opt[0];
  try{
   recovery=true;quantum=driving=interpolate=overlay=false;layer=2;house=tuned=saved=true;opt[0]=0;hscale=0;
   var missing=Checks().Where(k=>!k.Value).Select(k=>k.Key).ToArray();
   if(missing.Length>0)throw new Exception("Recovery requires "+string.Join(", ",missing));
   Play();
  }finally{
   recovery=false;quantum=old[0];house=old[1];driving=old[2];tuned=old[3];saved=old[4];interpolate=old[5];overlay=old[6];layer=oldLayer;hscale=oldScale;opt[0]=oldConsole;
   ShowPage(page);
  }
 }
 void Play(){
 if(proc!=null)return;
 if(Checks().Values.Contains(false)){ShowPage(3);return;}
 if(!testing && Process.GetProcessesByName("larp").Length+Process.GetProcessesByName("vodka").Length+Process.GetProcessesByName("Quantum").Length>0)throw new Exception("Close the running compatibility layer before starting another session.");
 if(!recovery)Save();Directory.CreateDirectory(folder);var q=Plan();
 foreach(string k in new[]{"LARP_DATA_DIR","LARP_CACHE_DIR"})Directory.CreateDirectory(q.EnvironmentVariables[k]);
 if(Q&&preload){BeginPrep(q);return;}
 StartTitle(q);}
 void StartTitle(ProcessStartInfo q){
 if(File.Exists(log))File.Copy(log,log+".previous",true);
 output=new StreamWriter(log,false){AutoFlush=true};output.WriteLine(DateTime.Now+"  "+q.FileName+" "+q.Arguments);if(recovery)output.WriteLine("VODKA recovery | isolated cache, two pipeline workers, no mods or generated frames");
 try{proc=Process.Start(q);}catch{output.Dispose();output=null;throw;}
 ResetSamples();runningName=recovery?"VODKA recovery":Runtime;budget="";hitches=0;card="Waiting for "+runningName;began=DateTime.Now;slow="—";fps="—";proc.OutputDataReceived+=Line;proc.ErrorDataReceived+=Line;proc.BeginOutputReadLine();proc.BeginErrorReadLine();Tick();if(minimize)WindowState=WindowState.Minimized;
 }
 void Tick(){
 if(preparing){if(proc.HasExited)FinishPrep();else {PaintPrep();live.Text="Preparing Quantum";}return;}
 FinishInstalls();
 if(proc!=null){
 proc.Refresh();if(!proc.HasExited){try{var match=Regex.Match(proc.MainWindowTitle,@"(\d+(?:\.\d+)?) fps",RegexOptions.IgnoreCase);if(match.Success)fps=match.Groups[1].Value+" FPS";}catch(InvalidOperationException){}}var span=DateTime.Now-began;status=runningName+" running   •   "+span.ToString(@"hh\:mm\:ss");
 if(proc.HasExited){proc.WaitForExit();int code=proc.ExitCode;status="Last exit "+code+"   •   "+span.ToString(@"hh\:mm\:ss");proc.Dispose();proc=null;
 lock(gate){output.Dispose();output=null;}if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;ShowPage(code==0?0:3);}}
 PaintSamples();live.Text=status;rate.Text=fps;tail.Text=slow;if(monitor!=null)monitor.Text=Metrics();}

void Pick(int i){
 using(var f=new F.FolderBrowserDialog{SelectedPath=i<0?game:paths[i],Description=i<0?"Choose the folder containing game_scarlett_master.exe":"Choose the "+names[i]+" installation folder"}){
 if(f.ShowDialog()!=F.DialogResult.OK)return;
 var chosen=i<0?GamePath(f.SelectedPath):LayerPath(i,f.SelectedPath);bool returnQ=Q;if(returnQ){quantum=false;Load();}try{if(i<0)game=chosen;else {paths[i]=chosen;pending[i]=null;ReadRuntime(i);Report(i,"Folder changed   /   Check again");}Save();}finally{if(returnQ){QuantumMode();SaveQ();}}ShowPage(page);}}
 void ShowPage(int n){
 if(preparing)n=5;if(n==1&&Q)n=5;page=n;body.Children.Clear();
 DrawMenu();
 var checks=Checks();bool ok=checks.Values.All(a=>a);
 if(page==0){Home(ok,NextAction(checks));
 }else if(page==6){CommunityPage();
 }else if(page==1){
 var p=Card(body,20);T(p,"Graphics profiles",24,white,true);T(p,"Changes apply on the next launch. Higher targets do not guarantee higher frame rates.",14,muted,false,4);
 var presets=Stack(p,true);presets.Margin=M(15);
 if(layer==2){Btn(presets,"House",()=>{house=true;driving=false;tuned=true;saved=true;opt[0]=0;Save();ShowPage(1);},false,House);Btn(presets,"Driving",()=>{house=false;driving=true;tuned=true;saved=true;opt[0]=0;Save();ShowPage(1);},false,Drive);Btn(presets,"RTX 2060",()=>{house=false;driving=false;tuned=true;saved=true;opt[0]=0;Save();ShowPage(1);},false,Tuned&&!Drive&&!House);Btn(presets,"VODKA saved",()=>{tuned=false;saved=true;Save();ShowPage(1);},false,Native&&!Tuned);}string[] titles={"720p","936p","1080p"};
 for(int j=0;j<3;j++){int i=j;Btn(presets,titles[i],()=>{saved=false;opt=new[]{0,i,0,gpu.Contains("RTX")?0:1,i,Math.Min(1,i),0};Save();ShowPage(1);});}
 if(Tuned){
 T(p,House?"House   /   720p   /   Series S   /   60 FPS cap":Drive?"Driving   /   720p   /   DLSS Balanced   /   Series S   /   Reflex on":(hd?"1080p":"936p")+"   /   30 FPS target   /   DLSS 2× generation   /   Reflex on",16,mint,true,20);
 T(p,House?"FSR upscaling with stock lighting and hardware ray tracing.":Drive?"Reduces GPU load and reserves less texture and geometry memory. Distant detail may look softer.":"Hardware ray tracing stays on for correct lighting. Choose 936p for speed or 1080p for sharper output.",14,muted,false,10);
 Action<string,string[],int,Action<int>> select=(label,values,current,apply)=>{var row=Stack(p,true);row.Margin=M(11);T(row,label,14,white,true).Width=174;for(int j=0;j<values.Length;j++){int k=j;Btn(row,values[j],()=>{apply(k);Save();ShowPage(1);},false,k==current);}};
 if(House){
 select("FSR mode",houseModes,hscale,k=>hscale=k);
 if(Q)T(p,"Quantum 0.2   /   Frame generation off   /   Mods disabled",14,mint,true,10);else select("Frame generation",new[]{"Off","FSR 2×"},interpolate?1:0,k=>interpolate=k==1);
 select("Performance HUD",new[]{"Off","On"},overlay?1:0,k=>overlay=k==1);
 T(p,"House uses the existing shader cache and a 2304 MB streaming target.",14,muted,false,16);
 T(p,"Ultra performance lowers internal resolution and skips mods. F9 toggles the FPS panel.",14,muted,false,8);
 }else if(Drive){
 select("Streaming target",new[]{"2048 MB","2304 MB","2688 MB","Auto"},stream,k=>stream=k);
 select("Frame generation",new[]{"Off","DLSS 2×"},gen?1:0,k=>gen=k==1);
 T(p,"Start with generation off for steering response. Try 2× if base frame times are stable.",14,muted,false,18);
 T(p,"If textures keep reloading, try 2688 MB or Auto. Series S and texture detail −2 stay selected.",14,muted,false,8);
 T(p,"Diagnostics tracks frames above 100 ms and GPU memory usage during the session.",14,muted,false,8);
 }else{
 select("DLSS mode",choices[4],scale,k=>scale=k);
 select("Output",new[]{"1664x936","1920x1080"},hd?1:0,k=>hd=k==1);
 select("Texture detail",new[]{"2 levels down","1 level down"},detail,k=>detail=k);
 T(p,"Higher detail uses more VRAM. If textures cycle between blurry and sharp, try 2 levels down.",13,muted,false,12);}
 }else if(Native){T(p,"Using saved VODKA graphics and the MFG module. Choose a preset above to override them.",14,mint,false,22);}for(int j=0;j<(Drive||House?0:Native?1:choices.Length);j++){int i=j;var row=Stack(p,true);row.Margin=M(11);T(row,labels[i],14,white,true).Width=174;
 for(int k=0;k<choices[i].Length;k++){int v=k;Btn(row,choices[i][k],()=>{opt[i]=v;Save();ShowPage(1);},false,opt[i]==v).IsEnabled=i!=4||opt[3]!=2;}}
 if(!Native)T(p,"FSR 2x inserts generated frames. It can increase latency and needs a stable base frame rate.",13,muted,false,15);
 var flags=Stack(p,true);flags.Margin=M(15);
 Btn(flags,(skip?"✓  ":"")+"Skip intro",()=>{skip=!skip;Save();ShowPage(1);},false,skip);
 Btn(flags,(minimize?"✓  ":"")+"Minimize on launch",()=>{minimize=!minimize;Save();ShowPage(1);},false,minimize);
 Btn(flags,"Back to Play",()=>ShowPage(0),true);
 }else if(page==2){
 Readiness(body,checks);var p=Card(body,12);T(p,"Game files and runtimes",21,white,true);
 for(int j=-1;j<3;j++){int i=j;var row=Stack(p,true);row.Margin=M(13);var left=Stack(row);left.Width=585;
 T(left,i<0?"Game files":names[i]+(i==layer?(Q?"   •   Quantum graphics":"   •   Selected"):""),16,i==layer?pink:white,true);var path=i<0?game:Active(i);T(left,Directory.Exists(path)?path:"No folder found",14,muted,false,5).ToolTip=path;
 Btn(row,"Browse",()=>Pick(i)).IsEnabled=proc==null;Btn(row,"Open",()=>Open(path)).IsEnabled=Directory.Exists(path);}
 T(p,"Current data folder",14,white,true,17);T(p,P.Combine(dataRoot,"data"),14,mint,false,4);
 T(p,"Shader cache",14,white,true,12);T(p,cacheRoot,14,mint,false,4).ToolTip=cacheRoot;
 }else if(page==5){QuantumPage();}else if(page==4){UpdatesPage();}else{
 var p=Card(body,20);T(p,Runtime+"   /   File checks",22,white,true);T(p,"Checks for nonempty files only. Integrity and compatibility require separate verification.",14,muted,false,5);
 var g=Cols(p,3,12);foreach(var a in checks)T(g,(a.Value?"✓   ":"Missing    ")+a.Key,14,a.Value?mint:pink,true,8);
 monitor=T(p,Metrics(),14,mint,true,14);T(p,"Session log",17,white,true,12);
 var box=new TextBox{IsReadOnly=true,FontFamily=new FontFamily("Consolas"),FontSize=12,Background=B(dark),Foreground=B("DBD7EF"),Height=150,Padding=new Thickness(10),BorderThickness=new Thickness(0),Margin=M(10),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto};
 box.Text="Launch a game with Vice 6 to capture runtime messages.";
 if(File.Exists(log))using(var f=new FileStream(log,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)){f.Position=Math.Max(0,f.Length-24000);using(var sr=new StreamReader(f))box.Text=sr.ReadToEnd();}
 p.Children.Add(box);box.Loaded+=(a,e)=>box.ScrollToEnd();
 var row=Stack(p,true);row.Margin=M(13);Btn(row,"Refresh",()=>ShowPage(3));Btn(row,"VODKA recovery",Recover).IsEnabled=proc==null;Btn(row,"Show logs",()=>Open(folder)).IsEnabled=Directory.Exists(folder);Btn(row,"Launch details",()=>{var q=Plan();MessageBox.Show(q.FileName+"\n"+q.Arguments+"\n\n"+string.Join("\n",q.EnvironmentVariables.Keys.Cast<string>().Where(k=>k.StartsWith("LARP_")).Select(k=>k+" = "+q.EnvironmentVariables[k])),"Vice 6");});
 }
 var foot=Card(body);var bar=Cols(foot,4);Metric(bar,"GPU   /   "+mem,gpu.Replace("NVIDIA ",""));var a1=Stack(bar);T(a1,"SESSION",12,muted,true);live=T(a1,status,15,white,true,5);
 var a2=Stack(bar);T(a2,"RUNTIME FPS",12,muted,true);rate=T(a2,fps,16,mint,true,4);var a3=Stack(bar);T(a3,"95TH PERCENTILE FRAME TIME",11,muted,true);tail=T(a3,slow,16,mint,true,4);
 T(body,"Independent community project. Game files are supplied separately.",12,muted,false,13);}
 static void Open(string path){if(Directory.Exists(path))Process.Start(new ProcessStartInfo("explorer.exe","\""+path+"\""){UseShellExecute=false});}
 Vice(bool test){
 testing=test;Title="Vice 6   |   Community Launcher";Width=Math.Min(1192,SystemParameters.WorkArea.Width);Height=Math.Min(848,SystemParameters.WorkArea.Height);MinWidth=910;MinHeight=560;WindowStartupLocation=WindowStartupLocation.CenterScreen;Background=B(dark);FontFamily=new FontFamily("Segoe UI");UseLayoutRounding=true;
 if(!testing&&!File.Exists(setting)){if(!Exists(titleFile))game=P.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Games","Grand Theft Auto VI","game");for(int i=0;i<2;i++)if(!Directory.Exists(paths[i]))paths[i]=P.Combine(folder,"Local",names[i]);if(!Exists(P.Combine(paths[2],"vodka.exe")))layer=0;}
 try{if(!testing||Environment.GetCommandLineArgs().Contains("--verify"))Load();if(!testing){for(int i=0;i<4;i++)ReadRuntime(i);
 if(!File.Exists(setting)&&!File.Exists(qSettings)&&Exists(P.Combine(Active(2),"vodka.exe"))&&Exists(P.Combine(qdir,"Quantum.exe"))){
  QuantumMode();if(!gpu.Contains("RTX"))quality=0;
 }
 ReadQ();}}catch(Exception e){status=e.Message;}
 coast=Coast.Draw();body=new StackPanel{Margin=new Thickness(32,25,32,18),MinWidth=886,MaxWidth=1100};
 DrawShell();
 if(!test)Loaded+=(s,e)=>{if(!File.Exists(offFile))CheckLayers();if(!Checks().Values.All(x=>x))ShowPage(2);};ShowPage(0);timer.Interval=TimeSpan.FromSeconds(1);timer.Tick+=(s,e)=>Tick();timer.Start();
 Closing+=(s,e)=>{if(preparing||proc!=null&&!proc.HasExited){e.Cancel=true;WindowState=WindowState.Minimized;}};}
 void Verify(){
 for(int idx=0;idx<4;idx++)ReadRuntime(idx);
 var results=new List<string>();for(int i=0;i<3;i++){layer=i;var q=Plan();results.Add(Runtime+" "+string.Join(", ",Checks().Where(k=>!k.Value).Select(k=>"missing "+k.Key))+" "+q.FileName+" "+q.Arguments);if(!q.Arguments.Contains("series-s")||(Native?(House?q.EnvironmentVariables["LARP_FRAME_GENERATION"]!=(interpolate?"2x":"off"):Drive&&!gen?q.EnvironmentVariables["LARP_FRAME_GENERATION"]!="off":q.EnvironmentVariables["LARP_MFG_UNLOCKER"]==null):q.EnvironmentVariables["LARP_RESOLUTION"]!=O(1)))throw new Exception("Plan mismatch");}
 layer=2;for(int i=0;i<7;i++){ShowPage(i);shell.Measure(new Size(1176,810));shell.Arrange(new Rect(0,0,1176,810));shell.UpdateLayout();
 var img=new RenderTargetBitmap(1176,810,96,96,PixelFormats.Pbgra32);var background=new DrawingVisual();using(var dc=background.RenderOpen())dc.DrawRectangle(B(dark),null,new Rect(0,0,img.PixelWidth,img.PixelHeight));img.Render(background);img.Render(shell);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(img));using(var f=File.Create("page"+i+".png"))png.Save(f);}
 game=Environment.CurrentDirectory;if(Checks()["Game executable"])throw new Exception("Missing game test");File.WriteAllLines("checks.txt",results);}
 [STAThread]static int Main(string[] args){bool test=args.Contains("--verify");try{var app=new Application();var w=new Vice(test);if(args.Contains("--quantum"))w.QuantumMode();if(args.Contains("--house")){w.quantum=false;w.layer=2;w.tuned=w.saved=w.house=true;w.driving=false;w.opt[0]=0;}if(args.Contains("--driving")){w.quantum=false;w.house=false;w.layer=2;w.tuned=w.saved=w.driving=true;w.opt[0]=0;}if(args.Contains("--base")&&w.House){w.interpolate=false;w.overlay=false;w.hscale=0;}if(args.Contains("--hud")){if(w.Q)w.qHud=true;else w.overlay=true;}if(args.Contains("--prepare"))w.preload=true;if(args.Contains("--direct"))w.preload=false;if(args.Contains("--speed"))w.quality=0;if(args.Contains("--clarity"))w.quality=2;if(args.Contains("--balanced"))w.quality=1;if(test)w.Verify();else {if(args.Contains("--play"))w.ContentRendered+=(s,e)=>{if(w.proc==null && w.began==DateTime.MinValue){try{if(args.Contains("--recover"))w.Recover();else w.Play();}catch(Exception err){MessageBox.Show(err.Message,"Vice 6");}}};app.Run(w);}return 0;}catch(Exception e){if(test)File.WriteAllText("failure.txt",e.ToString());else MessageBox.Show(e.Message,"Vice 6");return 1;}}
}









