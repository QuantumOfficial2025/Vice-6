using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using P=System.IO.Path;

[assembly:AssemblyTitle("Vice 6 Setup")]
[assembly:AssemblyCompany("DriizzyyB")]
[assembly:AssemblyVersion("3.1.0.0")]
class Setup:Window{
 static Brush B(string hex){return (Brush)new BrushConverter().ConvertFromString("#"+hex);}
 StackPanel content;
 Button next,close;
 CheckBox desktop;
 TextBlock title,detail;
 ProgressBar progress;
 Grid shell;
 bool busy,done;
 string folder,shader;
 TextBox installPath,cachePath;
 bool repair;
 static string Preference(string name,string fallback){try{return Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Vice6",name,fallback) as string??fallback;}catch(System.Security.SecurityException){return fallback;}catch(UnauthorizedAccessException){return fallback;}}
 readonly string defaultCache=P.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Vice 6","Cache");
 readonly string defaultFolder=P.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Vice 6");
 readonly string log=P.Combine(P.GetTempPath(),"Vice6-Setup-"+Guid.NewGuid().ToString("N")+".log");
 static TextBlock Text(Panel parent,string s,int size,string color,bool bold,int top){
  var t=new TextBlock{Text=s,FontSize=size,Foreground=B(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,Margin=new Thickness(0,top,0,0),TextWrapping=TextWrapping.Wrap};parent.Children.Add(t);return t;
 }
 static Button ButtonAt(Panel p,string name,bool primary){
  var b=new Button{Content=name,Width=primary?174:110,Height=42,Margin=new Thickness(0,0,10,0),FontWeight=FontWeights.SemiBold,FontSize=15,Foreground=B(primary?"101317":"F6F4EF"),Background=B(primary?"FF9778":"293039"),BorderThickness=new Thickness(0),Cursor=System.Windows.Input.Cursors.Hand};
  var f=new FrameworkElementFactory(typeof(Border));f.SetValue(Border.CornerRadiusProperty,new CornerRadius(5));f.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
  var c=new FrameworkElementFactory(typeof(ContentPresenter));c.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);c.SetValue(HorizontalAlignmentProperty,HorizontalAlignment.Center);f.AppendChild(c);b.Template=new ControlTemplate(typeof(Button)){VisualTree=f};
  b.MouseEnter+=(s,e)=>b.Opacity=.85;b.MouseLeave+=(s,e)=>b.Opacity=1;p.Children.Add(b);return b;
 }
 TextBox LocationRow(string label,string current,bool locked){
  Text(content,label,12,"B2BBC5",true,13);
  var row=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,5,0,0)};content.Children.Add(row);
  var value=new TextBox{Text=current,Width=617,Height=38,Margin=new Thickness(0,0,12,0),VerticalContentAlignment=VerticalAlignment.Center,Padding=new Thickness(10,0,10,0),FontSize=14,Foreground=B("F6F4EF"),Background=B("1D232B"),BorderBrush=B("374351"),IsReadOnly=locked};
  row.Children.Add(value);
  var browse=ButtonAt(row,"Browse…",false);browse.Height=38;browse.IsEnabled=!locked;browse.Opacity=locked?.45:1;
  browse.Click+=(s,e)=>{using(var dlg=new System.Windows.Forms.FolderBrowserDialog{Description=label,SelectedPath=value.Text}){
   if(dlg.ShowDialog()==System.Windows.Forms.DialogResult.OK)value.Text=dlg.SelectedPath;
  }};
  return value;
 }
 static string Destination(string path){
  path=Environment.ExpandEnvironmentVariables(path.Trim()).Replace('/','\\');
  if(!System.Text.RegularExpressions.Regex.IsMatch(path,@"^[a-zA-Z]:\\")||path.IndexOfAny(new[]{'"','*','?','<','>','|','\r','\n'})>=0||path.Substring(2).Contains(":"))throw new IOException("Choose a folder on a local drive, such as D:\\Vice 6.");
  path=P.GetFullPath(path).TrimEnd('\\');
  if(path.Length<4||path.Length>160||path.EndsWith("."))throw new IOException("Select a subfolder with a path of up to 160 characters.");
  return path;
 }
 static void Probe(string path){
  Directory.CreateDirectory(path);
  using(new FileStream(P.Combine(path,Guid.NewGuid().ToString("N")),FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.DeleteOnClose)){}
 }
 Setup(){
  Icon=Coast.Logo;Title="Vice 6 Setup";SizeToContent=SizeToContent.WidthAndHeight;ResizeMode=ResizeMode.CanMinimize;WindowStartupLocation=WindowStartupLocation.CenterScreen;
  FontFamily=new FontFamily("Segoe UI");Background=B("101317");UseLayoutRounding=true;
  shell=new Grid{Width=806,Height=636,Background=Background};Content=new Viewbox{Child=shell,StretchDirection=StretchDirection.DownOnly,MaxHeight=Math.Max(320,SystemParameters.WorkArea.Height-55),MaxWidth=SystemParameters.WorkArea.Width-25};
  var cover=new StackPanel{Height=166,Background=Coast.Draw(),VerticalAlignment=VerticalAlignment.Top};shell.Children.Add(cover);
  var lockup=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(28,20,0,0)};cover.Children.Add(lockup);
  lockup.Children.Add(Coast.Badge(102));
  var mark=new StackPanel();lockup.Children.Add(mark);
  Text(mark,"COMMUNITY EDITION",12,"FF9778",true,5);
  var logo=Text(mark,"VICE 6",47,"F6F4EF",true,3);logo.FontFamily=new FontFamily("Arial Black");logo.FontStyle=FontStyles.Italic;
  Text(mark,"Windows x64    /    3.1.0    /    DriizzyyB",13,"F6F4EF",true,10);
  content=new StackPanel{Margin=new Thickness(32,180,32,0)};shell.Children.Add(content);
  folder=Preference("Path",defaultFolder);repair=Preference("Version","")=="3.1.0";
  bool upgrade=!repair&&Preference("Version","")!="";
  title=Text(content,repair?"Repair Vice 6":upgrade?"Update Vice 6":"Install Vice 6",27,"F6F4EF",true,0);
  detail=Text(content,"Includes Vice 6 and Quantum 0.2. You’ll need your own game files and a configured VODKA installation for Quantum. Close the launcher and any running game before setup.",15,"C3C9D0",false,7);
  installPath=LocationRow(repair?"INSTALL LOCATION   /   Uninstall first to move Vice 6":"INSTALL LOCATION",folder,repair);
  cachePath=LocationRow("SHADER CACHE   /   An SSD is recommended",Preference("ShaderRoot",defaultCache),false);
  var options=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,10,0,0)};content.Children.Add(options);
  desktop=new CheckBox{Content="Add a desktop shortcut",Foreground=B("F6F4EF"),FontSize=14,Margin=new Thickness(0,14,0,0),Width=577,IsChecked=Preference("Desktop","")=="1"};options.Children.Add(desktop);
  var reset=ButtonAt(options,"Restore defaults",false);reset.Width=162;reset.Height=34;
  reset.Click+=(s,e)=>{if(!repair)installPath.Text=defaultFolder;cachePath.Text=defaultCache;desktop.IsChecked=false;};
  progress=new ProgressBar{Height=5,Margin=new Thickness(0,10,0,0),Foreground=B("83D9B4"),Background=B("293039"),Visibility=Visibility.Hidden};content.Children.Add(progress);
  var foot=new StackPanel{VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(32,0,32,20)};shell.Children.Add(foot);
  var row=new StackPanel{Orientation=Orientation.Horizontal};foot.Children.Add(row);
  next=ButtonAt(row,repair?"Repair":upgrade?"Update":"Install",true);close=ButtonAt(row,"Cancel",false);
  var discord=ButtonAt(row,"Join Discord  ↗",false);discord.Width=164;discord.Margin=new Thickness(274,0,0,0);
  discord.Background=B("505AD7");discord.ToolTip=Coast.Invite;discord.Click+=(s,e)=>Coast.JoinDiscord();
  next.Click+=(s,e)=>Go();close.Click+=(s,e)=>Close();
  Text(foot,"For your Windows account only. Independent community software, unaffiliated with Rockstar Games.",12,"A5ACB5",false,10);
  Closing+=(s,e)=>{if(busy)e.Cancel=true;};
 }
 static void Extract(string path){
  var asm=Assembly.GetExecutingAssembly();
  using(var input=asm.GetManifestResourceStream("payload.msi"))
  using(var file=File.Open(path,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None))
  using(var sha=SHA256.Create()){
   input.CopyTo(file);file.Position=0;
   if(BitConverter.ToString(sha.ComputeHash(file)).Replace("-","")!=Payload.Hash)throw new InvalidDataException("The installer package failed verification.");
  }
 }
 async void Go(){
  if(busy)return;
  if(done){
   try{Process.Start(new ProcessStartInfo(P.Combine(folder,"Vice 6.exe")){WorkingDirectory=folder,UseShellExecute=false});Close();}catch(Exception e){MessageBox.Show(e.Message,Title);}return;
  }
  try{
   folder=Destination(installPath.Text);shader=Destination(cachePath.Text);
   if((shader+"\\").StartsWith(folder+"\\",StringComparison.OrdinalIgnoreCase)||(folder+"\\").StartsWith(shader+"\\",StringComparison.OrdinalIgnoreCase))throw new IOException("Choose separate folders for the launcher and shader cache.");
   if(Directory.Exists(folder)&&Directory.GetFileSystemEntries(folder).Length>0&&!folder.Equals(Preference("Path","").TrimEnd('\\'),StringComparison.OrdinalIgnoreCase))throw new IOException("Choose an empty installation folder to protect existing files.");
   Probe(folder);Probe(shader);
  }catch(Exception err){MessageBox.Show(err.Message,Title);return;}
  content.IsEnabled=false;
  busy=true;next.IsEnabled=close.IsEnabled=false;desktop.Visibility=Visibility.Collapsed;progress.Visibility=Visibility.Visible;progress.IsIndeterminate=true;
  string file=P.Combine(P.GetTempPath(),"Vice6-"+Guid.NewGuid().ToString("N")+".msi");
  title.Text="Installing Vice 6";detail.Text="Verifying the package and registering the launcher with Windows…";
  try{
   bool shortcut=desktop.IsChecked==true;
   int exit=await Task.Run(()=>{
    Extract(file);
    string args="/i \""+file+"\" /qn /norestart REBOOT=ReallySuppress MSIRESTARTMANAGERCONTROL=DisableShutdown "+(shortcut?"DESKTOPLINK=1 ":"")+ "INSTALLFOLDER=\""+folder+"\" SHADERROOT=\""+shader+"\" "+(repair?"REINSTALL=ALL REINSTALLMODE=vomus ":"")+"/L*v \""+log+"\"";
    using(var worker=Process.Start(new ProcessStartInfo(P.Combine(Environment.SystemDirectory,"msiexec.exe"),args){UseShellExecute=false,CreateNoWindow=true})){worker.WaitForExit();return worker.ExitCode;}
   });
   if(exit!=0&&exit!=3010)throw new IOException("Windows Installer returned "+exit+". See "+log);
   if(!File.Exists(P.Combine(folder,"Vice 6.exe")))throw new IOException("Launcher file missing. See "+log);
   done=true;title.Text="Vice 6 is installed";detail.Text=exit==3010?"Restart Windows before playing.":"Open Game files to select your game folder. Use Updates to manage compatibility layers.";
   next.Content="Open Vice 6";close.Content="Finish";progress.Value=100;
  }catch(Exception e){content.IsEnabled=true;title.Text="Installation stopped";detail.Text="Check your folders and retry.";MessageBox.Show(e.Message,Title);next.Content="Try again";desktop.Visibility=Visibility.Visible;}
  finally{busy=false;progress.IsIndeterminate=false;next.IsEnabled=close.IsEnabled=true;try{File.Delete(file);}catch(IOException){}}
 }
 [STAThread]static int Main(string[] args){
  try{
   if(args.Length==1&&args[0]=="--verify"){
    foreach(var bad in new[]{"","relative",@"C:\",@"\\server\folder","C:\\test\" BAD","C:\\test:stream"}){
     try{Destination(bad);return 2;}catch(IOException){}catch(ArgumentException){}
    }
    if(Destination(@"D:\Apps and Games\Vice 6\")!=@"D:\Apps and Games\Vice 6")return 3;
    var app=new Application();var w=new Setup();w.installPath.Text=@"%LOCALAPPDATA%\Programs\Vice 6";w.cachePath.Text=@"%LOCALAPPDATA%\Vice 6\Cache";w.shell.Measure(new Size(806,636));w.shell.Arrange(new Rect(0,0,806,636));w.shell.UpdateLayout();
    var bmp=new RenderTargetBitmap(806,636,96,96,PixelFormats.Pbgra32);bmp.Render(w.shell);
    var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using(var file=File.Create("setup-preview.png"))png.Save(file);
    var test=P.Combine(Environment.CurrentDirectory,Guid.NewGuid().ToString("N")+".msi");try{Extract(test);}finally{File.Delete(test);}return 0;
   }
   return new Application().Run(new Setup());
  }catch(Exception e){if(args.Length==0)MessageBox.Show(e.Message,"Vice 6 Setup");return 1;}
 }
}
