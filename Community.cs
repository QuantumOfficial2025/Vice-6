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
 const string Build="3.1.0";
 Grid shell;
 StackPanel menu;
 ScrollViewer viewport;
 static readonly string[] sections={"Play","Graphics","Game files","Diagnostics","Updates","Quantum","Community"};
 static readonly string[] icons={"\uE768","\uE7F4","\uE8B7","\uE9D9","\uE895","\uE945","\uE716"};
 void DrawShell(){
  Icon=Coast.Logo;shell=new Grid{Background=B(dark)};
  shell.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(202)});
  shell.ColumnDefinitions.Add(new ColumnDefinition());
  var rail=new DockPanel{Background=B("101317")};
  shell.Children.Add(rail);
  var end=new StackPanel{Margin=new Thickness(21,0,0,23)};
  DockPanel.SetDock(end,Dock.Bottom);rail.Children.Add(end);
  var join=Btn(end,"Join Discord  ↗",Coast.JoinDiscord,false,false,160);
  join.Background=B("505AD7");join.Margin=new Thickness(0,0,0,15);join.ToolTip=Coast.Invite;
  T(end,"VICE 6    /    "+Build,12,white,true);
  T(end,"By DriizzyyB",13,muted,false,5);
  menu=new StackPanel{Margin=new Thickness(12,20,12,0)};
  rail.Children.Add(new ScrollViewer{Content=menu,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
  viewport=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto};
  Grid.SetColumn(viewport,1);shell.Children.Add(viewport);Content=shell;
 }
 void DrawMenu(){
  menu.Children.Clear();
  var identity=Stack(menu,true);identity.Margin=new Thickness(5,0,0,25);identity.Children.Add(Coast.Badge(51));var brand=Stack(identity);brand.VerticalAlignment=VerticalAlignment.Center;
  var logo=T(brand,"VICE 6",24,white,true);logo.FontFamily=new FontFamily("Arial Black");logo.FontStyle=FontStyles.Italic;
  T(brand,"COMMUNITY EDITION",9,pink,true,1);
  foreach(int id in new[]{0,1,5,2,4,3,6}){
   int k=id;
   if(k==0||k==2||k==6){var label=T(menu,k==0?"GAME":k==2?"MANAGE":"SUPPORT",11,muted,true);label.Margin=new Thickness(12,k==0?0:22,0,9);}
   var b=Btn(menu,"",()=>ShowPage(k),false,k==page);
   b.Margin=new Thickness(0,1,0,1);b.Padding=new Thickness(0,11,0,11);
   b.Background=B(page==k?"2C2626":"101317");
   var item=new StackPanel{Orientation=Orientation.Horizontal,Width=148};
   var mark=T(item,icons[k],16,page==k?pink:muted);mark.FontFamily=new FontFamily("Segoe MDL2 Assets");mark.Width=31;
   T(item,sections[k],14,page==k?pink:white,page==k);
   b.Content=item;
   System.Windows.Automation.AutomationProperties.SetName(b,sections[k]);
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
  else{if(Q){quantum=false;Load();}layer=index;}
  Save();ShowPage(0);
 }
 void Home(bool ok,string step){
  var header=Stack(body,true);
  var title=T(header,"Grand Theft Auto VI",23,white,true);title.Width=565;
  T(header,ok?"●   Files detected":"●   Setup required",14,ok?mint:pink,true).Width=163;
  Btn(header,"Manage files",()=>ShowPage(2));
  var hero=Card(body,17,coast);hero.Height=231;hero.Margin=new Thickness(12,0,0,0);
  T(hero,"PC   /   COMMUNITY LAUNCHER",12,pink,true,9);
  var word=T(hero,"VICE 6",62,white,true,1);word.FontStyle=FontStyles.Italic;word.FontFamily=new FontFamily("Arial Black");
  T(hero,Runtime+"    •    "+(Q?levels[quality]:House?"House":Drive?"Driving":Tuned?"RTX 2060":Native?"Saved settings":"Custom")+"    •    "+O(0),15,white,true,2);
  var controls=Stack(hero,true);controls.Margin=M(29);
  var play=Btn(controls,proc!=null?"Running":ok?"▶    Play":step,()=>ResolveSetup(step),true,false,170);play.FontSize=17;play.Height=46;play.IsEnabled=proc==null;
  Btn(controls,Q?"Quantum settings":"Graphics",()=>ShowPage(Q?5:1));
  if(!ok){
   var missing=Checks().Where(item=>!item.Value).Select(item=>item.Key).ToArray();
   var prompt=Stack(body,true);prompt.Margin=M(12);
   var list=T(prompt,"Missing   /   "+String.Join(", ",missing),14,pink,true);list.Width=690;list.ToolTip=list.Text;
   Btn(prompt,"View details",()=>ShowPage(2));
  }
  if(newLauncher){var update=Stack(body,true);update.Margin=M(12);T(update,launcherStatus,15,mint,true).Width=630;Btn(update,"Get installer  ↗",LatestLauncher,true);}
  var engines=Stack(body,true);engines.Margin=M(22);
  T(engines,"Compatibility layer",18,white,true).Width=712;
  Btn(engines,"Check updates",()=>{ShowPage(4);CheckLayers();});
  var pick=Cols(body,4,10);
  foreach(int id in new[]{3,2,0,1}){
   int i=id;bool selected=i==(Q?3:layer);
   var b=Btn(pick,"",()=>ChooseLayer(i),false,selected);
   b.Padding=new Thickness(6,13,6,13);b.BorderThickness=new Thickness(0);
   b.IsEnabled=proc==null;
   var s=new StackPanel{Width=166};var l=Stack(s,true);
   T(l,LayerUpdates.Names[i],16,selected?pink:white,true).Width=140;
   T(l,selected?"●":"○",16,selected?pink:muted);
   T(s,VersionAt(i),13,muted,false,5);b.Content=s;
   System.Windows.Automation.AutomationProperties.SetName(b,LayerUpdates.Names[i]);
  }
  var options=Card(body,16);var metrics=Cols(options,4);
  Metric(metrics,"OUTPUT",Tuned?OutputSize:Native?"Automatic":O(1));
  Metric(metrics,"UPSCALING",Q?modes[quality]:House?"FSR "+houseModes[hscale]:Tuned?"DLSS "+choices[4][Drive?1:scale]:Native?"Saved":O(3));
  Metric(metrics,"FRAME GENERATION",Q?"Off":House?(interpolate?"FSR 2×":"Off"):Drive&&!gen?"Off":Native?"DLSS 2×":O(6));
  Metric(metrics,Q?"BEFORE LAUNCH":"FRAME LIMIT",Q?(preload?"Precompile":"Direct launch"):Tuned?(House?"60 FPS":"30 FPS"):Native?"Automatic":O(2)+" FPS");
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
  for(int k=0;k<3;k++){int i=k;Btn(sources,LayerUpdates.Names[i]+"  ↗",()=>Link(LayerUpdates.Repos[i],""));}
  Btn(sources,"Release notes",()=>Process.Start(new ProcessStartInfo("notepad.exe","\""+P.Combine(AppDomain.CurrentDomain.BaseDirectory,"README.txt")+"\""){UseShellExecute=false}));
 }
}
