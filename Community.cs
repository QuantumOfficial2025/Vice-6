using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls.Primitives;
using System.IO;
using System.Diagnostics;
using System.Linq;
using P=System.IO.Path;
using System.Text.RegularExpressions;

partial class Vice {
 const string Build="4.1.0";
 Grid shell;
 StackPanel menu;
 ScrollViewer viewport;
 static readonly string[] sections={"Play","Graphics","Files","Diagnostics","Updates","Quantum","Community"};
 void DrawShell(){
  Icon=Coast.Logo;
  shell=new Grid{Background=B(dark)};
  shell.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
  shell.RowDefinitions.Add(new RowDefinition());
  var bar=new DockPanel{Background=B("121423"),Height=76,LastChildFill=true};
  shell.Children.Add(bar);
  var identity=Stack(bar,true);identity.Margin=new Thickness(20,0,16,0);
  identity.Children.Add(Coast.Badge(42));
  var brand=Stack(identity);brand.VerticalAlignment=VerticalAlignment.Center;
  var word=T(brand,"VICE 6",21,white,true);word.FontStyle=FontStyles.Italic;word.FontFamily=new FontFamily("Arial Black");
  T(brand,"BUILD   "+Build,10,pink,true);
  var social=Stack(bar,true);DockPanel.SetDock(social,Dock.Right);social.Margin=new Thickness(8,0,14,0);
  var join=Btn(social,"Discord  ↗",Coast.JoinDiscord);join.Background=B("515CDA");join.Height=36;join.ToolTip=Coast.Invite;
  menu=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
  bar.Children.Add(new Viewbox{Child=menu,StretchDirection=StretchDirection.DownOnly});
  viewport=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto};
  Grid.SetRow(viewport,1);shell.Children.Add(viewport);Content=shell;
 }
 void DrawMenu(){
  menu.Children.Clear();
  foreach(int id in new[]{0,Q?5:1,2,3,4,6}){
   int k=id;
   var b=Btn(menu,sections[k],()=>ShowPage(k),false,k==page);
   b.Background=B(page==k?"37253F":"121423");b.FontSize=15;
   b.Padding=new Thickness(17,10,17,10);
   b.IsEnabled=!preparing||k==5;
  }
  viewport.ScrollToTop();
 }
 string VersionAt(int i){
  try{var v=LayerUpdates.Local(i,Active(i));return v=="Missing"?"Not installed":v=="Unknown"?"Version unknown":"v"+v;}catch{return "Unavailable";}
 }
 void ChooseLayer(int index){
  if(proc!=null)return;
  if(index==3)QuantumMode();
  else{if(Q){quantum=false;Load();}}
  Save();ShowPage(0);
 }
 void Home(bool ok,string step){
  var hero=Card(body,0,coast);hero.Height=236;hero.Margin=new Thickness(16,0,0,0);
  T(hero,ok?"●   READY TO PLAY":"●   SETUP REQUIRED",12,ok?mint:pink,true,17);
  var word=T(hero,"Grand Theft Auto VI",39,white,true,9);
  word.FontFamily=new FontFamily("Segoe UI Black");
  T(hero,Runtime+"    /    "+(Q?levels[quality]:House?"House":Drive?"Driving":Tuned?"RTX 2060":Native?"Saved settings":"Custom")+"    /    "+O(0),16,white,false,8);
  var controls=Stack(hero,true);controls.Margin=M(27);
  var play=Btn(controls,proc!=null?"Running":ok?"▶    Launch game":step,()=>ResolveSetup(step),true,false,190);
  play.FontSize=16;play.Height=48;play.IsEnabled=proc==null;
  Btn(controls,Q?"Tune Quantum":"Graphics settings",()=>ShowPage(Q?5:1));
  Btn(controls,"Manage files",()=>ShowPage(2));
  if(!ok){
   var missing=Checks().Where(item=>!item.Value).Select(item=>item.Key).ToArray();
   var prompt=Stack(body,true);prompt.Margin=M(12);
   var list=T(prompt,"Missing   /   "+String.Join(", ",missing),14,pink,true);list.Width=690;list.ToolTip=list.Text;
   Btn(prompt,"View details",()=>ShowPage(2));
  }
  if(newLauncher){var update=Stack(body,true);update.Margin=M(12);T(update,launcherStatus,15,mint,true).Width=630;Btn(update,"Get installer  ↗",LatestLauncher,true);}
  var engines=Stack(body,true);engines.Margin=M(18);
  var heading=T(engines,"Compatibility layer",20,white,true);heading.Width=700;
  engines.SizeChanged+=(sender,args)=>heading.Width=Math.Max(660,args.NewSize.Width-165);
  Btn(engines,"Check updates",()=>{ShowPage(4);CheckLayers();});
  var pick=Cols(body,2,10);
  foreach(int id in new[]{3,2}){
   int i=id;bool selected=i==(Q?3:layer);
   var b=Btn(pick,"",()=>ChooseLayer(i),false,selected);
   b.Margin=new Thickness(i==3?0:7,0,i==3?7:0,0);
   b.Padding=new Thickness(8,17,8,17);b.IsEnabled=proc==null;
   b.Background=B(selected?"35253F":panel);
   var s=new StackPanel{Width=365};var l=Stack(s,true);
   T(l,selected?"●":"○",19,selected?pink:muted,true).Width=26;
   T(l,LayerUpdates.Names[i],19,selected?pink:white,true).Width=184;
   var version=T(l,VersionAt(i),14,muted,true);version.Width=150;version.TextAlignment=TextAlignment.Right;
   T(s,i==3?"Adaptive compilation and frame timing":"Saved settings and custom graphics profiles",14,white,false,6);
   b.Content=s;
   System.Windows.Automation.AutomationProperties.SetName(b,LayerUpdates.Names[i]);
  }
  var options=Card(body,16);var metrics=Cols(options,4);
  Metric(metrics,"OUTPUT",Tuned?OutputSize:Native?"Automatic":O(1));
  Metric(metrics,"UPSCALING",Q?modes[quality]:House?"FSR "+houseModes[hscale]:Tuned?"DLSS "+choices[4][Drive?1:scale]:Native?"Saved":O(3));
  Metric(metrics,"FRAME GENERATION",Q?"Off":House?(interpolate?"FSR 2×":"Off"):Drive&&!gen?"Off":Native?"DLSS 2×":O(6));
  Metric(metrics,Q?"CAP   /   STARTUP":"FRAME LIMIT",Q?(target+" FPS   /   "+(preload?"Precompile":"Direct")):Tuned?(House?"60 FPS":"30 FPS"):Native?"Automatic":O(2)+" FPS");
  if(Q){var reportRow=Stack(body,true);reportRow.Margin=M(15);
   Btn(reportRow,"Open reports",()=>{var dir=QuantumReport.DirectoryFor(folder);Directory.CreateDirectory(dir);Open(dir);});
   reportLabel=T(reportRow,"",14,muted);UpdateReportLabel();
  }
 }
 string CommunityFile{get{return P.Combine(folder,"community-repo.txt");}}
 static void Link(string repo,string suffix){
  var url="https://github.com/"+LayerUpdates.Repo(repo)+suffix;
  Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
 }
 string SupportText(){
  return "Vice 6 "+Build+"  |  Windows x64\nGPU: "+gpu+"  "+mem+"\nLayer: "+Runtime+"  "+VersionAt(Q?3:layer)+
   "\nProfile: "+(Q?levels[quality]:House?"House":Drive?"Driving":Tuned?"RTX 2060":Native?"Saved":"Custom")+
   "\nOutput: "+(Tuned?OutputSize:Native?"Automatic":O(1))+
   "\nMissing checks: "+string.Join(", ",Checks().Where(x=>!x.Value).Select(x=>x.Key).DefaultIfEmpty("None"))+
   "\n\nWhat happened?\n\nSteps to reproduce:\n";
 }
 void CommunityPage(){
  var links=Stack(body,true);
  T(links,"Community",27,white,true).Width=540;
  var join=Btn(links,"Join Discord  ↗",Coast.JoinDiscord,false,false,164);join.Background=B("505AD7");join.ToolTip=Coast.Invite;
  Btn(links,"Copy invite",()=>Clipboard.SetText(Coast.Invite),false,false,148).ToolTip=Coast.Invite;
  T(body,"Independent software by DriizzyyB. Unaffiliated with Rockstar Games or Take-Two.",14,muted,false,6);
  var p=Card(body,18);T(p,"Project on GitHub",19,white,true);
  string repo=File.Exists(CommunityFile)?File.ReadAllText(CommunityFile).Trim():"QuantumOfficial2025/Vice-6";
  var project=Stack(p,true);project.Margin=M(11);
  var input=new TextBox{Text=repo,Width=320,Padding=new Thickness(9),Background=B(dark),Foreground=B(white),Margin=new Thickness(0,0,10,0),FontSize=15};
  project.Children.Add(input);
  Btn(project,"Save",()=>{var s=input.Text.Trim();Directory.CreateDirectory(folder);File.WriteAllText(CommunityFile,s.Length==0?"":LayerUpdates.Repo(s));ShowPage(6);});
  if(repo!=""){Btn(project,"Releases",()=>Link(repo,"/releases"));Btn(project,"New issue",()=>Link(repo,"/issues/new"));}
  T(p,"Enter owner/repository for project links. This setting does not change update sources.",13,muted,false,8);
  var report=Card(body,12);var top=Stack(report,true);T(top,"Support report",18,white,true).Width=660;
  var box=new TextBox{Text=SupportText(),Height=148,AcceptsReturn=true,FontFamily=new FontFamily("Consolas"),FontSize=13,Background=B(dark),Foreground=B(white),BorderThickness=new Thickness(0),Padding=new Thickness(12),Margin=M(10),VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  var copy=Btn(top,"Copy report",()=>{},true);
  copy.Click+=(a,e)=>{try{Clipboard.SetText(box.Text);copy.Content="Copied";}catch(Exception err){MessageBox.Show(err.Message);}};
  report.Children.Add(box);T(report,"Review and edit before copying. Vice 6 does not send your report or attach logs.",13,muted,false,8);
  var sources=Stack(body,true);sources.Margin=M(15);T(sources,"Layer projects",14,muted,true).Width=155;
  Btn(sources,"VODKA  ↗",()=>Link(LayerUpdates.VodkaRepo,""));Btn(sources,"Quantum  ↗",()=>Link("QuantumOfficial2025/Vice-6",""));
  Btn(sources,"Release notes",()=>Process.Start(new ProcessStartInfo("notepad.exe","\""+P.Combine(AppDomain.CurrentDomain.BaseDirectory,"README.txt")+"\""){UseShellExecute=false}));
 }
}
