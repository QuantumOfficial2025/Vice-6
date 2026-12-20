using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

// Only numeric measurements and launcher-defined identifiers reach the report.
// No command lines, window titles, raw messages, device IDs or environment dumps.
internal sealed class QuantumReport : IDisposable {
 readonly Process game;
 readonly Stopwatch clock=Stopwatch.StartNew();
 readonly object sync=new object();
 readonly StreamWriter writer;
 readonly Timer sampler;
 readonly bool sensors;
 bool closed,sampling,initialized;
 internal volatile bool Failed;
 internal readonly string FileName;
 internal static readonly string[] Columns=("elapsed_s,event,app,runtime,profile,cap,adaptive,precompile,logical_cpu,game_cpu_pct,system_cpu_pct,busiest_game_thread_pct,game_working_mb,game_private_mb,available_ram_mb,io_read_mb_s,io_write_mb_s,disk_read_ms,disk_write_ms,gpu_pct,gpu_mem_busy_pct,vram_used_mb,vram_total_mb,gpu_temp_c,gpu_clock_mhz,gpu_watts,scene_fps,p95_ms,p99_ms,late_33ms,stalls_100ms,limited,prep_ms,gpu_wait_ms,pso_wait_ms,frame_wait_ms,present_ms,pressure_frames,host_fps,draws,missing_pipelines,pipelines_building,card_mb,budget_mb,level,min_headroom_mb,hitches,worst_ms,worst_prep_ms,worst_gpu_wait_ms,worst_pso_wait_ms,worst_present_ms,exit_code,worst_pre_prep_ms,worst_thin_wait_ms,worst_frame_wait_ms,worst_heapfeed_ms,worst_copies_ms,worst_copyback_ms,worst_draws,worst_building,streamed_mb,textures_mb,geometry_mb,copies_mb,rt_mb,over_target_samples,at_budget_samples,budget_samples,refused,host_median_ms,host_p95_ms,host_p99_ms,host_longest_ms").Split(',');
 static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
 static string Num(double n){return n.ToString("0.###",Inv);}
 static string Label(string s){return Regex.IsMatch(s??"",@"\A[A-Za-z0-9][A-Za-z0-9. -]{0,32}\z")?s:"unknown";}
 internal static string DirectoryFor(string root){return Path.Combine(root,"Quantum Reports");}
 internal QuantumReport(string root,Process process,string app,string version,string profile,int cap,bool pacing,bool preload,bool enableSensors){
  game=process;sensors=enableSensors;
  var dir=DirectoryFor(root);Directory.CreateDirectory(dir);
  FileName=Path.Combine(dir,"Quantum-"+DateTime.Now.ToString("yyyyMMdd-HHmmss",Inv)+"-"+Guid.NewGuid().ToString("N").Substring(0,6)+".csv");
  writer=new StreamWriter(new FileStream(FileName,FileMode.CreateNew,FileAccess.Write,FileShare.Read),new UTF8Encoding(false));
  try{
   writer.WriteLine(string.Join(",",Columns));
   var r=Row("start");r[2]=Label(app);r[3]=Label(version);r[4]=Label(profile);r[5]=Num(cap);r[6]=pacing?"1":"0";r[7]=preload?"1":"0";r[8]=Num(Environment.ProcessorCount);
   Write(r,true);
   if(sensors)sampler=new Timer(Sample,null,0,2000);
  }catch{writer.Dispose();throw;}
 }
 string[] Row(string kind){
  var a=new string[Columns.Length];a[0]=Num(clock.Elapsed.TotalSeconds);a[1]=kind;return a;
 }
 void Write(string[] row,bool flush){
  if(closed||Failed)return;
  try{writer.WriteLine(string.Join(",",row));if(flush)writer.Flush();}
  catch(IOException){Failed=true;}catch(UnauthorizedAccessException){Failed=true;}
 }
 static readonly Regex Scene=new Regex(@"Quantum scene: fps=([\d.]+) p95_us=(\d+) p99_us=(\d+) late=(\d+) stalls=(\d+) limited=(true|false)");
 static readonly Regex Costs=new Regex(@"Quantum costs: prep_us=(\d+) gpu_wait_us=(\d+) pipeline_wait_us=(\d+) frame_wait_us=(\d+) present_us=(\d+) pressure_frames=(\d+)");
 static readonly Regex Host=new Regex(@"([\d.]+) fps, .*?(\d+) draws/frame; dropped per frame: (\d+) without a host pipeline \((\d+) being made\)");
 static readonly Regex Memory=new Regex(@"card_mb=(\d+) budget_mb=(\d+).*?min_headroom_mb=(-?\d+).*?level=(\d+)");
 static readonly Regex Hitch=new Regex(@"\b(dt_ms|prep_ms|gpu_wait_ms|pso_wait_ms|present_ms|pre_prep_ms|thin_wait_ms|frame_wait_ms|heapfeed_ms|copies_ms|copyback_ms|draws|making)=([0-9.]+)");
 static double Value(string s){double d;return double.TryParse(s,NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,Inv,out d)&&!double.IsInfinity(d)?d:0;}
 static readonly string[] HitchFields={"dt_ms","prep_ms","gpu_wait_ms","pso_wait_ms","present_ms","pre_prep_ms","thin_wait_ms","frame_wait_ms","heapfeed_ms","copies_ms","copyback_ms","draws","making"};
 static readonly string[] Pools={"Streamed","Textures","Geometry","Copies","RayTracing","over_target_samples","at_budget_samples","budget_samples","refused"};
 static readonly Regex PoolField=new Regex(@"\b(Streamed|Textures|Geometry|Copies|RayTracing|over_target_samples|at_budget_samples|budget_samples|refused)[ =](\d+)");
 static readonly Regex PresentTimes=new Regex(@"times between presents over \d+ frames: shortest [\d.]+ ms, median ([\d.]+), 95th percentile ([\d.]+), 99th ([\d.]+), longest ([\d.]+)");
 int hitches;
 double[] worst=new double[HitchFields.Length];
 internal void Observe(string line){
  if(Failed||line==null)return;
  string kind=null;Match m=null;
  if(line.Contains("Quantum scene:")){kind="scene";m=Scene.Match(line);}
  else if(line.Contains("Quantum costs:")){kind="cost";m=Costs.Match(line);}
  else if(line.Contains("times between presents")){kind="present";m=PresentTimes.Match(line);}
  else if(line.Contains("draws/frame; dropped")){kind="host";m=Host.Match(line);}
  else if(line.Contains("card memory summary")){kind="vram";m=Memory.Match(line);}
  else if(line.Contains("hitch: frame interval exceeded threshold")){
   var v=new double[HitchFields.Length];
   foreach(Match hit in Hitch.Matches(line)){
    int k=Array.IndexOf(HitchFields,hit.Groups[1].Value);
    if(k>=0)v[k]=Value(hit.Groups[2].Value);
   }
   lock(sync){if(v[0]>0){hitches++;if(v[0]>worst[0])worst=v;}}
   return;
  }
  if(m==null||!m.Success)return;
  lock(sync){
   var a=Row(kind);
   int start=kind=="scene"?26:kind=="cost"?32:kind=="host"?38:kind=="present"?70:42;
   if(kind=="vram")foreach(Match hit in PoolField.Matches(line)){
    int k=Array.IndexOf(Pools,hit.Groups[1].Value);
    if(k>=0)a[61+k]=Num(Value(hit.Groups[2].Value));
   }
   for(int i=1;i<m.Groups.Count;i++){
    int column=start+i-1;
    if(kind=="vram"&&i>=3)column=i==3?45:44;
    var raw=m.Groups[i].Value;
    var factor=(kind=="cost"&&i<=5||kind=="scene"&&(i==2||i==3))?1000.0:1.0;
    a[column]=raw=="true"?"1":raw=="false"?"0":Num(Value(raw)/factor);
   }
   Write(a,!sensors);
  }
 }
 void FlushHitches(string[] a){
  a[46]=Num(hitches);
  if(hitches>0)for(int i=0;i<worst.Length;i++)a[i<5?47+i:48+i]=Num(worst[i]);
  hitches=0;Array.Clear(worst,0,5);
 }
 [StructLayout(LayoutKind.Sequential)]struct Io {public ulong reads,writes,other,readBytes,writeBytes,otherBytes;}
 [StructLayout(LayoutKind.Sequential)]struct Ram {public uint size,load;public ulong physical,available,paging,freePaging,virtualSize,freeVirtual,extended;}
 [DllImport("kernel32.dll")]static extern bool GetSystemTimes(out ulong idle,out ulong kernel,out ulong user);
 [DllImport("kernel32.dll")]static extern bool GetProcessIoCounters(IntPtr handle,out Io io);
 [DllImport("kernel32.dll")]static extern bool GlobalMemoryStatusEx(ref Ram ram);
 long lastCPU;
 ulong lastIdle,lastTotal;
 double lastSec;
 Io lastIo;
 bool ioReady;
 System.Collections.Generic.Dictionary<int,long> threads=new System.Collections.Generic.Dictionary<int,long>();
 PerformanceCounter readTime,writeTime;
 static PerformanceCounter Disk(string name){
  try{return new PerformanceCounter("PhysicalDisk",name,"_Total",true);}catch{return null;}
 }
 static string DiskSample(PerformanceCounter counter){
  try{return counter==null?null:Num(1000.0*counter.NextValue());}catch{return null;}
 }
 void Cpu(string[] r){
  var now=clock.Elapsed.TotalSeconds;double dt=now-lastSec;
  game.Refresh();
  long cpu=game.TotalProcessorTime.Ticks;
  if(lastSec>0&&dt>0)r[9]=Num((cpu-lastCPU)/100000.0/dt/Environment.ProcessorCount);
  ulong idle,kernel,user;
  if(GetSystemTimes(out idle,out kernel,out user)){
   ulong total=kernel+user;
   if(lastTotal>0&&total>lastTotal)r[10]=Num(100.0*(1.0-(double)(idle-lastIdle)/(total-lastTotal)));
   lastTotal=total;lastIdle=idle;
  }
  var next=new System.Collections.Generic.Dictionary<int,long>();long peak=-1;
  foreach(ProcessThread t in game.Threads){
   try{long ticks=t.TotalProcessorTime.Ticks,old;next[t.Id]=ticks;if(threads.TryGetValue(t.Id,out old))peak=Math.Max(peak,ticks-old);}
   catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}
  }
  threads=next;
  if(peak>=0&&dt>0)r[11]=Num(peak/100000.0/dt);
  r[12]=Num(game.WorkingSet64/1048576.0);r[13]=Num(game.PrivateMemorySize64/1048576.0);
  var ram=new Ram{size=(uint)Marshal.SizeOf(typeof(Ram))};if(GlobalMemoryStatusEx(ref ram))r[14]=Num(ram.available/1048576.0);
  Io io;
  if(GetProcessIoCounters(game.Handle,out io)){
   if(ioReady&&dt>0){
    r[15]=Num((io.readBytes-lastIo.readBytes)/1048576.0/dt);
    r[16]=Num((io.writeBytes-lastIo.writeBytes)/1048576.0/dt);
   }
   lastIo=io;ioReady=true;
  }else ioReady=false;
  lastSec=now;lastCPU=cpu;
 }
 [StructLayout(LayoutKind.Sequential)]struct Util {public uint gpu,memory;}
 [StructLayout(LayoutKind.Sequential)]struct VRam {public ulong total,free,used;}
 const string Lib="nvml.dll";
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)]static extern int nvmlInit_v2();
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)]static extern int nvmlShutdown();
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)]static extern int nvmlDeviceGetHandleByIndex_v2(uint index,out IntPtr device);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)]static extern int nvmlDeviceGetUtilizationRates(IntPtr device,out Util util);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)]static extern int nvmlDeviceGetMemoryInfo(IntPtr device,out VRam info);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)]static extern int nvmlDeviceGetTemperature(IntPtr device,uint sensor,out uint temp);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)]static extern int nvmlDeviceGetClockInfo(IntPtr device,uint domain,out uint mhz);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)]static extern int nvmlDeviceGetPowerUsage(IntPtr device,out uint mw);
 bool nvActive;
 IntPtr device;
 void Sensors(string[] r){
  if(!initialized){
   initialized=true;
   readTime=Disk("Avg. Disk sec/Read");writeTime=Disk("Avg. Disk sec/Write");
   try{nvActive=nvmlInit_v2()==0;if(nvActive&&nvmlDeviceGetHandleByIndex_v2(0,out device)!=0)device=IntPtr.Zero;}catch{device=IntPtr.Zero;}
  }
  r[17]=DiskSample(readTime);r[18]=DiskSample(writeTime);
  if(device==IntPtr.Zero)return;
  Util u;VRam m;uint temp,freq,power;
  if(nvmlDeviceGetUtilizationRates(device,out u)==0){r[19]=Num(u.gpu);r[20]=Num(u.memory);}
  if(nvmlDeviceGetMemoryInfo(device,out m)==0){r[21]=Num(m.used/1048576.0);r[22]=Num(m.total/1048576.0);}
  if(nvmlDeviceGetTemperature(device,0,out temp)==0)r[23]=Num(temp);
  if(nvmlDeviceGetClockInfo(device,0,out freq)==0)r[24]=Num(freq);
  if(nvmlDeviceGetPowerUsage(device,out power)==0)r[25]=Num(power/1000.0);
 }
 void Sample(object unused){
  lock(sync){if(sampling||closed||Failed)return;sampling=true;}
  try{
   var row=Row("system");
   try{Cpu(row);}catch(Exception){}
   try{Sensors(row);}catch(Exception){}
   lock(sync){if(!closed){FlushHitches(row);Write(row,true);}}
  }finally{lock(sync){sampling=false;if(closed)Cleanup();}}
 }
 void Cleanup(){
  try{if(nvActive)nvmlShutdown();}catch{}
  if(readTime!=null)readTime.Dispose();if(writeTime!=null)writeTime.Dispose();
  game.Dispose();
 }
 internal void End(int? code){
  lock(sync){
   if(closed)return;
   if(sampler!=null)sampler.Dispose();
   var row=Row("end");FlushHitches(row);if(code.HasValue)row[52]=Num(code.Value);
   Write(row,true);closed=true;
   try{writer.Dispose();}catch(IOException){Failed=true;}
   if(!sampling)Cleanup();
  }
 }
 public void Dispose(){End(null);}
}