using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Diagnostics;
using P=System.IO.Path;

partial class Vice {
 bool recordReports=true;
 volatile QuantumReport recorder;
 TextBlock reportLabel;
 string reportNotice="";
 void StartReport(){
  if(!Q||!recordReports)return;
  Process handle=null;
  try{
   handle=testing?Process.GetCurrentProcess():Process.GetProcessById(proc.Id);
   recorder=new QuantumReport(folder,handle,Build,VersionAt(3),levels[quality],target,qPacing,preload,!testing);
   reportNotice="Recording locally every 2 seconds";
  }catch(Exception){
   if(handle!=null)handle.Dispose();
   reportNotice="Could not create a report. Check folder access and disk space.";
  }
 }
 void EndReport(int exitCode){
  var done=recorder;recorder=null;
  if(done==null)return;
  try{
   done.End(exitCode);
   reportNotice=done.Failed?"Recording interrupted. Check disk space.":"Saved   "+P.GetFileName(done.FileName);
  }catch(Exception){reportNotice="Could not finish the report. Check the reports folder.";}
 }
 void UpdateReportLabel(){
  if(reportLabel==null)return;
  var active=recorder;
  reportLabel.Text=active!=null&&active.Failed?"Recording interrupted. Check disk space.":
    reportNotice!=""?reportNotice:recordReports?"Local CSV per Quantum session. Nothing is uploaded.":"Recording is off.";
 }
 void ReportControls(Panel parent){
  var row=Stack(parent,true);row.Margin=M(12);
  Btn(row,recordReports?"✓  Record performance":"Record performance",()=>{
   recordReports=!recordReports;reportNotice="";SaveQ();ShowPage(page);
  },false,recordReports).IsEnabled=proc==null;
  Btn(row,"Open reports",()=>{var dir=QuantumReport.DirectoryFor(folder);Directory.CreateDirectory(dir);Open(dir);});
  reportLabel=T(row,"",13,muted);reportLabel.Width=480;
  UpdateReportLabel();
 }
 int quality=1,target=60;
 bool qPacing=true,qHud=false;
 static readonly string[] levels={"Speed","Balanced","Clarity","Sprint"};
 static readonly string[] modes={"FSR Performance","DLSS Quality","DLSS Quality","DLSS Ultra Performance"};
 static readonly string[] outputs={"1280x720","1280x720","1664x936","1664x936"};
 static readonly string[] descriptions={"Lower pixel load and texture detail. Uses the original Quantum render scale.",
  "Sharper reconstruction and one more texture level at 720p. Requires a compatible NVIDIA GPU and DLSS.",
  "Higher output resolution and more texture memory for distant detail. Heavier scenes can slow down.",
  "DLSS Ultra Performance renders at one-third scale. Fine detail may shimmer. Try Balanced for a sharper picture."};
 int QBudget{get{return new[]{2304,2432,2688,2304}[quality];}}
 string qSettings{get{return P.Combine(folder,"quantum-v2.txt");}}
 void SaveQ(){
  if(testing)return;
  Directory.CreateDirectory(folder);
  File.WriteAllLines(qSettings,new[]{quality.ToString(),qPacing.ToString(),qHud.ToString(),Q.ToString(),preload.ToString(),target.ToString(),recordReports.ToString()});
 }
 void ReadQ(){
  if(!File.Exists(qSettings))return;
  var a=File.ReadAllLines(qSettings);int v;
  if(a.Length<4||!int.TryParse(a[0],out v)||v<0||v>=levels.Length)return;
  recordReports=a.Length<7||a[6]!="False";
  target=a.Length>5&&a[5]=="30"?30:60;
  preload=a.Length<5||a[4]!="False";quality=v;qPacing=a[1]!="False";qHud=a[2]=="True";if(a[3]=="True")QuantumMode();
 }
 void ConfigureQuantum(System.Collections.Specialized.StringDictionary env){
  env["QUANTUM_TARGET"]=env["LARP_FRAME_RATE"]=target.ToString();
  env["QUANTUM_PACING"]=qPacing?"1":"0";
  env["LARP_UPSCALER"]=quality==0?"fsr":"dlss";
  env["LARP_UPSCALER_SCALE"]=quality==0?"0.5":quality==3?"0.333333":"0.666667";
  env["LARP_TEXTURE_DETAIL"]=choices[5][quality==0||quality==3?0:1];
  env["LARP_FRAME_GENERATION"]="off";
  env["LARP_IN_WORLD_PIPELINE_WORKERS"]="2";
  env["LARP_SUBRENDER_WORKERS"]="8";
  if(qHud)env["LARP_PERF_OVERLAY"]="1";else env.Remove("LARP_PERF_OVERLAY");
 }
 static readonly Regex costPattern=new Regex(@"Quantum costs: prep_us=(\d+) gpu_wait_us=(\d+) pipeline_wait_us=(\d+) frame_wait_us=(\d+) present_us=(\d+) pressure_frames=(\d+)");
 static readonly string[] costLabels={"CPU PREP","GPU WAIT","PIPELINE WAIT","FRAME WAIT","PRESENT","PRESSURE"};
 readonly TextBlock[] costTiles=new TextBlock[6];
 volatile string[] costs=new[]{"—","—","—","—","—","—"};
 void CostPanel(Panel parent){
  var line=Cols(parent,costLabels.Length,15);
  for(int i=0;i<costLabels.Length;i++){
   var column=Stack(line);
   T(column,costLabels[i],11,muted,true);
   costTiles[i]=T(column,costs[i],16,white,true,4);
  }
  T(parent,"Average time per sampled frame. Timings may overlap. Pressure counts frames with reduced streaming detail.",12,muted,false,7).TextWrapping=TextWrapping.Wrap;
 }
 void ReadCosts(string line){
  var m=costPattern.Match(line);
  if(!m.Success)return;
  var fields=new string[6];
  for(int i=0;i<6;i++){
   long n;
   if(!long.TryParse(m.Groups[i+1].Value,out n)||n<0||(i==5&&n>120))return;
   fields[i]=i==5?n+" / 120":(n/1000.0).ToString("0.00",CultureInfo.InvariantCulture)+" ms";
  }
  costs=fields;
 }
 static readonly Regex scenePattern=new Regex(@"Quantum scene: fps=([\d.]+) p95_us=(\d+) p99_us=(\d+) late=(\d+) stalls=(\d+) limited=(true|false)");
 static readonly Regex queuePattern=new Regex(@"(\d+) draws/frame.*\((\d+) being made\)");
 readonly object sampleLock=new object();
 readonly List<double> history=new List<double>();
 volatile string qPhase="Waiting for Quantum",qStats="No scene samples yet",qLatest="—",qTails="—",qMiss="—",qStalls="—";
 TextBlock phaseText,sceneInfo,sceneRate,sceneTail,sceneMiss,sceneStalls;
 System.Windows.Controls.Primitives.UniformGrid plot;
 int sampleNumber,plotted=-1;
 string profileName;
 readonly Queue<Tuple<double,int,int>> recent=new Queue<Tuple<double,int,int>>();
 TextBlock[] previous=new TextBlock[levels.Length];
 int runQuality,runCap=60;
 string ResultsFile(int index){return P.Combine(folder,"quantum-03-"+target+"-"+(qPacing?"adaptive-":"stock-")+index+".txt");}
 string Results(int index){
  try{
   var path=ResultsFile(index);
   if(File.Exists(path)){
    var fields=File.ReadAllLines(path);
    if(fields.Length==3)return fields[0]+" FPS   •   "+fields[1]+"% late   •   "+fields[2]+" stalls";
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}
  return "Awaiting 1,200 scene frames";
 }
 void KeepSample(double rate,int late,int stalls){
  if(rate<=0)return;
  recent.Enqueue(Tuple.Create(rate,late,stalls));
  if(recent.Count>10)recent.Dequeue();
  if(recent.Count<10)return;
  var avg=10.0/recent.Sum(x=>1.0/x.Item1);
  var missed=recent.Sum(x=>x.Item2)/12.0;
  var total=recent.Sum(x=>x.Item3);
  if(testing)return;
  try{
   var path=ResultsFile(runQuality);
   File.WriteAllLines(path+".tmp",new[]{avg.ToString("F1",CultureInfo.InvariantCulture),missed.ToString("F1",CultureInfo.InvariantCulture),total.ToString()});
   if(File.Exists(path))File.Replace(path+".tmp",path,null);else File.Move(path+".tmp",path);
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void ResetSamples(){
  lock(sampleLock){recent.Clear();runQuality=quality;runCap=target;history.Clear();sampleNumber=0;plotted=-1;}
  costs=new[]{"—","—","—","—","—","—"};
  profileName=Q?levels[quality]:"";
  qPhase=Q?"Starting Quantum":"Launch Quantum to measure frames";
  qStats="No scene samples yet";qLatest=qTails=qMiss=qStalls="—";
 }
 void Observe(string line){
  if(string.IsNullOrEmpty(profileName))return;
  if(line.Contains("Quantum costs:")){ReadCosts(line);return;}
  if(line.Contains("draws/frame")){
   var a=queuePattern.Match(line);if(a.Success){
    int draws,count;
    if(int.TryParse(a.Groups[1].Value,out draws)&&int.TryParse(a.Groups[2].Value,out count))
     qPhase=profileName+"   /   "+(draws<1000?"Menu or loading":"Complex scene")+"   /   "+count.ToString("N0")+" pipelines pending";
   }
  }
  if(!line.Contains("Quantum scene:"))return;
  var m=scenePattern.Match(line);if(!m.Success)return;
  double value;int p95,p99,miss,stalls;
  if(!double.TryParse(m.Groups[1].Value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out value)||
     !int.TryParse(m.Groups[2].Value,out p95)||!int.TryParse(m.Groups[3].Value,out p99)||
     !int.TryParse(m.Groups[4].Value,out miss)||!int.TryParse(m.Groups[5].Value,out stalls))return;
  KeepSample(value,miss,stalls);
  lock(sampleLock){
   if(history.Count==48)history.RemoveAt(0);history.Add(value);sampleNumber++;
   qLatest=value.ToString("0.0")+" FPS";qTails=(p95/1000.0).ToString("0.0")+" ms";
   qMiss=miss+" / 120";qStalls=stalls.ToString();
   qStats="P99   "+(p99/1000.0).ToString("0.0")+" ms      /      Background work   "+(m.Groups[6].Value=="true"?"limited":"normal")+"      /      "+sampleNumber+" samples";
  }
 }
 void PaintSamples(){
  if(page!=5||plot==null)return;
  phaseText.Text=qPhase;
  var data=costs;
  for(int j=0;j<6;j++)if(costTiles[j]!=null)costTiles[j].Text=data[j];
  lock(sampleLock){
   if(plotted==sampleNumber)return;
   if(sampleNumber>=10&&previous[runQuality]!=null)previous[runQuality].Text=Results(runQuality);
   plotted=sampleNumber;sceneInfo.Text=qStats;sceneRate.Text=qLatest;sceneTail.Text=qTails;sceneMiss.Text=qMiss;sceneStalls.Text=qStalls;
   plot.Children.Clear();
   for(int i=0;i<48;i++){
    double v=i<history.Count?history[i]:0;
    plot.Children.Add(new Border{Height=Math.Max(3,Math.Min(60,v)),Margin=new Thickness(0,0,3,0),VerticalAlignment=VerticalAlignment.Bottom,CornerRadius=new CornerRadius(2),Background=B(i>=history.Count?"413D58":v>=runCap*.98?mint:pink),ToolTip=i<history.Count?v.ToString("0.00")+" FPS":null});
   }
  }
 }
 TextBlock QTile(Panel parent,string label){
  var s=Stack(parent);T(s,label,12,muted,true);return T(s,"—",22,white,true,4);
 }
 void QuantumPage(){
  var h=Stack(body,true);
  T(h,"Quantum   "+VersionAt(3),26,white,true).Width=540;
  if(!preparing)Btn(h,"Diagnostics",()=>ShowPage(3));
  Btn(h,preparing?"Preparing…":proc!=null?"Running":"▶   Launch Quantum",()=>{QuantumMode();SaveQ();ShowPage(5);Play();},true).IsEnabled=proc==null;
  T(body,"Series S    /    Hardware ray tracing    /    Frame generation off    /    Mods off",14,mint,true,6);
  var cards=Cols(body,4,15);
  for(int j=0;j<levels.Length;j++){
   int i=j;
   var option=Btn(cards,"",()=>{quality=i;SaveQ();ShowPage(5);},false,quality==i);
   option.IsEnabled=proc==null;
   option.Padding=new Thickness(6,14,6,14);
   var col=new StackPanel{Width=187};option.Content=col;
   T(col,(quality==i?"●  ":"")+levels[i],17,quality==i?pink:white,true);
   T(col,outputs[i]+"   /   "+modes[i].Replace("Ultra Performance","Ultra Perf.").Replace("Performance","Perf."),12,white,true,6);
   previous[i]=T(col,Results(i),12,muted,false,6);
   option.ToolTip=modes[i]+" — "+descriptions[i];
   System.Windows.Automation.AutomationProperties.SetName(option,levels[i]);
  }
  T(body,descriptions[quality],14,white,false,12).TextWrapping=TextWrapping.Wrap;
  T(body,"Results cover 1,200 sampled frames per profile, cap and scheduling mode. Compare runs on the same route.",13,muted,false,5);
  var p=Card(body,14);
  var controls=Stack(p,true);
  T(controls,"FPS cap",14,white,true).Width=77;
  foreach(int cap in new[]{30,60}){
   int k=cap;
   Btn(controls,k.ToString(),()=>{target=k;SaveQ();ShowPage(5);},false,target==k,62).IsEnabled=proc==null;
  }
  Btn(controls,qPacing?"Adaptive scheduling on":"Adaptive scheduling off",()=>{qPacing=!qPacing;SaveQ();ShowPage(5);},false,qPacing).IsEnabled=proc==null;
  Btn(controls,qHud?"HUD on":"HUD off",()=>{qHud=!qHud;SaveQ();ShowPage(5);},false,qHud).IsEnabled=proc==null;
  T(controls,"   Streaming target   "+QBudget+" MB",14,white,true);
  PrepControls(p);
  ReportControls(p);
  var livePanel=Card(body,12);phaseText=T(livePanel,"",16,mint,true);
  var grid=Cols(livePanel,4,13);
  sceneRate=QTile(grid,"RENDERED FPS");sceneTail=QTile(grid,"P95 FRAME TIME");sceneMiss=QTile(grid,"OVER 33.3 MS");sceneStalls=QTile(grid,"STALLS ≥ 100 MS");
  CostPanel(livePanel);
  plot=Cols(livePanel,48);plot.Height=62;plot.Margin=M(10);
  sceneInfo=T(livePanel,"",14,white,true,8);
  T(livePanel,"Each bar covers 120 consecutive frames with at least 1,000 draws each. Pink means below 98% of the run’s cap.",13,muted,false,6);
  plotted=-1;PaintSamples();
 }
}
