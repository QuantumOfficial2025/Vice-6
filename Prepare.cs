using System;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using P=System.IO.Path;

partial class Vice {
 bool preload=true,preparing,cancelled;
 ProcessStartInfo afterPrep;
 TextBlock prepStatus;
 ProgressBar prepBar;
 string prepLog{get{return P.Combine(folder,"quantum-preparation.log");}}
 sealed class Preparation {
  public volatile string message="Scanning the game for shaders…";
  public volatile int percent=-1;
  public string error;
  public int prepared,total,pipelines,skipped;
  public void Read(string s){
   Match m=Regex.Match(s,@"files scanned: (\d+), unique shaders: (\d+), processed: (\d+)");
   if(m.Success){message="Scanning   /   "+m.Groups[1].Value+" files   /   "+m.Groups[2].Value+" shaders found   /   "+m.Groups[3].Value+" processed";return;}
   m=Regex.Match(s,@"^PROGRESS (\d+)/(\d+)");
   int done,count;
   if(m.Success&&int.TryParse(m.Groups[1].Value,out done)&&int.TryParse(m.Groups[2].Value,out count)&&count>0&&done<=count){
    percent=(int)(100L*done/count);message="Preparing shaders and pipelines   /   "+done.ToString("N0")+" of "+count.ToString("N0")+"   /   "+percent+"%";return;
   }
   if(Regex.IsMatch(s,@"^Shader preparation: [1-9]\d* (shader cache errors|pipeline checks failed|mesh pipeline checks unsupported)"))error=s;
   if(!s.StartsWith("prepared "))return;
   m=Regex.Match(s,@"^prepared\s+(\d+)/(\d+) shaders \(\d+ cached, \d+ newly translated, (\d+) pipelines, (\d+) skipped\)$");
   if(!m.Success||!int.TryParse(m.Groups[1].Value,out prepared)||!int.TryParse(m.Groups[2].Value,out total)||!int.TryParse(m.Groups[3].Value,out pipelines)||!int.TryParse(m.Groups[4].Value,out skipped))error="Invalid or empty preparation report.";
  }
  public bool Complete(int code){
   return code==0&&error==null&&prepared>0&&pipelines>0&&prepared+(long)skipped==total;
  }
 }
 Preparation prep=new Preparation();
 ProcessStartInfo PreparePlan(){
  var q=Plan();
  q.Arguments="prepare-shaders \""+game.TrimEnd('\\','/')+"\" --prepare-mode full --jobs "+Math.Max(1,Math.Min(4,Environment.ProcessorCount/2));
  return q;
 }
 void BeginPrep(ProcessStartInfo launch){
  prep=new Preparation();cancelled=false;afterPrep=launch;
  output=new StreamWriter(prepLog,false){AutoFlush=true};
  try{proc=Process.Start(PreparePlan());}catch{output.Dispose();output=null;afterPrep=null;throw;}
  preparing=true;began=DateTime.Now;status="Preparing Quantum";fps=slow="—";
  proc.OutputDataReceived+=PrepLine;proc.ErrorDataReceived+=PrepLine;
  proc.BeginOutputReadLine();proc.BeginErrorReadLine();
  ShowPage(5);PaintPrep();
 }
 void PrepLine(object sender,DataReceivedEventArgs e){
  if(e.Data==null)return;
  lock(gate){
   prep.Read(e.Data);
   try{if(output!=null)output.WriteLine(e.Data);}catch(IOException){prep.error="Cannot write the preparation log.";}
  }
 }
 void StopPrep(){
  if(!preparing||proc==null)return;
  cancelled=true;
  if(!proc.HasExited)proc.Kill();
 }
 void FinishPrep(){
  proc.WaitForExit();int code=proc.ExitCode;proc.Dispose();proc=null;
  lock(gate){output.Dispose();output=null;}
  preparing=false;var launch=afterPrep;afterPrep=null;
  if(cancelled||!prep.Complete(code)){
   prep.message=cancelled?"Cancelled. The game was not started.":(prep.error??("Preparation incomplete (exit "+code+"). See the preparation log."));
   prep.percent=0;status=cancelled?"Cancelled":"Preparation failed";ShowPage(5);return;
  }
  prep.percent=100;prep.message="Prepared "+prep.prepared.ToString("N0")+" shaders and "+prep.pipelines.ToString("N0")+" pipelines   /   "+prep.skipped+" skipped";
  try{
   if(!testing&&LayerInstall.Busy(3))throw new Exception("Another Quantum process is active.");
   StartTitle(launch);
  }catch(Exception e){status="Launch failed";prep.message=e.Message;}
  ShowPage(5);
 }
 void PaintPrep(){
  if(page!=5||prepBar==null)return;
  prepStatus.Text=prep.message;prepStatus.ToolTip=prep.message;
  prepBar.IsIndeterminate=preparing&&prep.percent<0;
  prepBar.Value=Math.Max(0,prep.percent);
 }
 void PrepControls(StackPanel p){
  var row=Stack(p,true);row.Margin=M(10);
  Btn(row,preload?"✓  Precompile before launch":"Precompile before launch",()=>{preload=!preload;SaveQ();ShowPage(5);},false,preload).IsEnabled=proc==null;
  if(preparing)Btn(row,"Cancel preparation",StopPrep);
  Btn(row,"Preparation log",()=>Open(folder)).IsEnabled=preparing||File.Exists(prepLog);
  if(preparing||prep.percent>=0){
   prepStatus=T(p,"",14,mint,true,8);
   prepBar=new ProgressBar{Height=7,Foreground=B(mint),Background=B(dark),BorderThickness=new Thickness(0),Margin=M(6),Maximum=100};
   p.Children.Add(prepBar);PaintPrep();
  }else{
   prepBar=null;T(p,preload?"Full offline pass, then automatic launch. Some scene-specific pipelines still compile in game.":"Launch directly using existing caches. New shaders may compile during play.",13,muted,false,6);
  }
 }
}
