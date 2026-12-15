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
 int quality=1;
 bool qPacing=true,qHud=false;
 static readonly string[] levels={"Speed","Balanced","Clarity"};
 static readonly string[] modes={"FSR Performance","DLSS Quality","DLSS Quality"};
 static readonly string[] outputs={"1280x720","1280x720","1664x936"};
 static readonly string[] descriptions={"Lower pixel load and texture detail. Uses the original Quantum render scale.",
  "Sharper reconstruction and one more texture level at 720p. Recommended starting point for your RTX 2060.",
  "Higher output resolution and more texture memory for distant detail. Heavier scenes can slow down."};
 int QBudget{get{return new[]{2304,2432,2688}[quality];}}
 string qSettings{get{return P.Combine(folder,"quantum-v2.txt");}}
 void SaveQ(){
  if(testing)return;
  Directory.CreateDirectory(folder);
  File.WriteAllLines(qSettings,new[]{quality.ToString(),qPacing.ToString(),qHud.ToString(),Q.ToString(),preload.ToString()});
 }
 void ReadQ(){
  if(!File.Exists(qSettings))return;
  var a=File.ReadAllLines(qSettings);int v;
  if(a.Length<4||!int.TryParse(a[0],out v)||v<0||v>2)return;
  preload=a.Length<5||a[4]!="False";quality=v;qPacing=a[1]!="False";qHud=a[2]=="True";if(a[3]=="True")QuantumMode();
 }
 void ConfigureQuantum(System.Collections.Specialized.StringDictionary env){
  env["QUANTUM_PACING"]=qPacing?"1":"0";
  env["LARP_UPSCALER"]=quality==0?"fsr":"dlss";
  env["LARP_UPSCALER_SCALE"]=quality==0?"0.5":"0.667";
  env["LARP_TEXTURE_DETAIL"]=choices[5][quality==0?0:1];
  env["LARP_FRAME_GENERATION"]="off";
  env["LARP_IN_WORLD_PIPELINE_WORKERS"]="2";
  env["LARP_SUBRENDER_WORKERS"]="8";
  if(qHud)env["LARP_PERF_OVERLAY"]="1";else env.Remove("LARP_PERF_OVERLAY");
 }
 static readonly Regex scenePattern=new Regex(@"Quantum scene: fps=([\d.]+) p95_us=(\d+) p99_us=(\d+) late=(\d+) stalls=(\d+) limited=(true|false)");
 static readonly Regex queuePattern=new Regex(@"(\d+) draws/frame.*\((\d+) being made\)");
 readonly object sampleLock=new object();
 readonly List<double> history=new List<double>();
 volatile string qPhase="Waiting for Quantum",qStats="No scene samples yet",qLatest="—",qTails="—",qMiss="—",qStalls="—";
 TextBlock phaseText,sceneInfo,sceneRate,sceneTail,sceneMiss,sceneStalls;
 StackPanel plot;
 int sampleNumber,plotted=-1;
 string profileName;
 readonly Queue<Tuple<double,int,int>> recent=new Queue<Tuple<double,int,int>>();
 TextBlock[] previous=new TextBlock[3];
 int runQuality;
 string ResultsFile(int index){return P.Combine(folder,"quantum-02-"+index+".txt");}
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
  lock(sampleLock){recent.Clear();runQuality=quality;history.Clear();sampleNumber=0;plotted=-1;}
  profileName=Q?levels[quality]:"";
  qPhase=Q?"Starting Quantum":"Launch Quantum to measure frames";
  qStats="No scene samples yet";qLatest=qTails=qMiss=qStalls="—";
 }
 void Observe(string line){
  if(string.IsNullOrEmpty(profileName))return;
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
  lock(sampleLock){
   if(plotted==sampleNumber)return;
   if(sampleNumber>=10&&previous[runQuality]!=null)previous[runQuality].Text=Results(runQuality);
   plotted=sampleNumber;sceneInfo.Text=qStats;sceneRate.Text=qLatest;sceneTail.Text=qTails;sceneMiss.Text=qMiss;sceneStalls.Text=qStalls;
   plot.Children.Clear();
   for(int i=0;i<48;i++){
    double v=i<history.Count?history[i]:0;
    plot.Children.Add(new Border{Width=14,Height=Math.Max(3,Math.Min(60,v)),Margin=new Thickness(0,0,3,0),VerticalAlignment=VerticalAlignment.Bottom,CornerRadius=new CornerRadius(2),Background=B(i>=history.Count?"413D58":v>=30?mint:pink),ToolTip=i<history.Count?v.ToString("0.00")+" FPS":null});
   }
  }
 }
 TextBlock QTile(Panel parent,string label){
  var s=Stack(parent);T(s,label,12,muted,true);return T(s,"—",22,white,true,4);
 }
 void QuantumPage(){
  var p=Card(body,16);
  var h=Stack(p,true);T(h,"Quantum   /   0.2",24,white,true).Width=320;
  Btn(h,"Use Quantum",()=>{QuantumMode();SaveQ();ShowPage(0);}).IsEnabled=proc==null;
  Btn(h,"Launch Quantum",()=>{QuantumMode();SaveQ();ShowPage(5);Play();},true).IsEnabled=proc==null;
  if(!preparing)Btn(h,"View log",()=>ShowPage(3));
  T(p,"Series S    /    Hardware ray tracing    /    60 FPS cap    /    Frame generation off    /    Mods off",14,mint,true,8);
  var cards=Cols(p,3,15);
  for(int j=0;j<3;j++){
   int i=j;var col=Stack(cards);
   Btn(col,levels[i],()=>{quality=i;SaveQ();ShowPage(5);},false,quality==i).IsEnabled=proc==null;
   T(col,outputs[i]+"   •   "+modes[i],14,white,true,7);
   previous[i]=T(col,Results(i),13,muted,false,5);
  }
  T(p,descriptions[quality],14,muted,false,10);
  T(p,"Each result covers the last 1,200 sampled frames for that profile. Compare the same route and weather.",13,muted,false,4);
  var controls=Stack(p,true);controls.Margin=M(14);
  Btn(controls,qPacing?"Adaptive scheduling on":"Adaptive scheduling off",()=>{qPacing=!qPacing;SaveQ();ShowPage(5);},false,qPacing).IsEnabled=proc==null;
  Btn(controls,qHud?"HUD on":"HUD off",()=>{qHud=!qHud;SaveQ();ShowPage(5);},false,qHud).IsEnabled=proc==null;
  T(controls,"   Streaming target   "+QBudget+" MB",14,white,true);
  PrepControls(p);
  var livePanel=Card(body,12);phaseText=T(livePanel,"",16,mint,true);
  var grid=Cols(livePanel,4,13);
  sceneRate=QTile(grid,"RENDERED FPS");sceneTail=QTile(grid,"P95 FRAME TIME");sceneMiss=QTile(grid,"OVER 33.3 MS");sceneStalls=QTile(grid,"STALLS ≥ 100 MS");
  plot=Stack(livePanel,true);plot.Height=62;plot.Margin=M(10);
  sceneInfo=T(livePanel,"",14,white,true,8);
  T(livePanel,"Each bar covers 120 consecutive frames with at least 1,000 draws each. Pink indicates an average under 30 FPS.",13,muted,false,6);
  plotted=-1;PaintSamples();
 }
}
