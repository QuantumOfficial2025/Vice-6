using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
class Coast {
 public const string Invite="https://discord.gg/UhNYuaXheb";
 public static void JoinDiscord(){
  try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Invite){UseShellExecute=true});}
  catch(Exception){MessageBox.Show("Open this invitation in your browser:\n"+Invite,"Vice 6 Discord");}
 }
 static BitmapSource badge;
 public static BitmapSource Logo {
  get{
   if(badge==null){
    using(var input=typeof(Coast).Assembly.GetManifestResourceStream("vice.ico")){
     var frames=new IconBitmapDecoder(input,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames;
     foreach(var frame in frames)if(badge==null||frame.PixelWidth>badge.PixelWidth)badge=frame;
     badge.Freeze();
    }
   }
   return badge;
  }
 }
 public static FrameworkElement Badge(int size){
  var icon=new System.Windows.Shapes.Ellipse{Width=size,Height=size,Fill=new ImageBrush(Logo),Margin=new Thickness(0,0,11,0)};
  RenderOptions.SetBitmapScalingMode(icon,BitmapScalingMode.HighQuality);
  return icon;
 }
 static Brush B(string value){return (Brush)new BrushConverter().ConvertFromString("#"+value);}
 static Color C(string s){return ((SolidColorBrush)B(s)).Color;}
 static LinearGradientBrush G(string a,string b){return new LinearGradientBrush(C(a),C(b),90);}
 public static ImageBrush Draw(){
 var v=new DrawingVisual();var r=new Random(645);
 using(var d=v.RenderOpen()){
 Action<Brush,double,double,double,double> box=(b,x,y,w,h)=>d.DrawRectangle(b,null,new Rect(x,y,w,h));
 Action<Brush,string> path=(b,s)=>d.DrawGeometry(b,null,Geometry.Parse(s));
 var sky=G("232C70","FFBA86");sky.GradientStops.Add(new GradientStop(C("CA4B91"),.55));
 box(sky,0,0,1100,270);
 for(int i=0;i<130;i++)box(B("26FFD3B4"),r.Next(1100),r.Next(210),r.Next(7,124),r.Next(1,4));
 d.DrawEllipse(new RadialGradientBrush(C("AAFFB55B"),C("00FF9652")),null,new Point(756,146),291,263);
 d.PushClip(new EllipseGeometry(new Point(756,149),114,114));
 var sun=G("FFFCC4","FF8370");sun.MappingMode=BrushMappingMode.Absolute;sun.StartPoint=new Point(0,33);sun.EndPoint=new Point(0,241);
 box(sun,630,30,250,91);
 for(int i=0;i<10;i++)box(sun,630,121+15*i,250,14-i);
 d.Pop();
 for(int n=0;n<2;n++){
 for(int x=0;x<1100;){
 int w=r.Next(14,46),h=r.Next(21,86)+(int)(58*Math.Abs(Math.Sin((x-745)*.011))),y=266-h+n*24;
 if(x>700&&x<815)y=Math.Min(265,y+36);
 var b=B(n==0?"984175":"362050");
 box(b,x,y,w,280-y);box(b,x+5,y-6,w/2,6);
 if(r.Next(3)==1)box(b,x+8,y-24,2,24);
 for(int j=4;j<w-3;j+=6)for(int k=y+6;k<262;k+=7)if(r.Next(5)==0)box(B(r.Next(2)==0?"C46995":"F7A684"),x+j,k,3,2);
 x+=w+2;
 }}
 box(G("C54A83","422669"),0,260,1100,100);
 for(int i=0;i<660;i++){
 int x=r.Next(1100);box(B(Math.Abs(x-750)<r.Next(125)?"BFFFBC7E":"70772D73"),x,r.Next(260,360),r.Next(3,63),r.Next(1,4));}
 var ink=B("160F30");
 path(ink,"M0,267 Q430,310 660,339 L1100,304 V360 H0Z");
 Action<int,int,double> palm=(x,y,z)=>{
 d.PushTransform(new TranslateTransform(x,y));d.PushTransform(new ScaleTransform(z,z));
 path(ink,"M0,0 Q-25,126 18,329 L-9,329 Q-34,143 -5,0Z");
 for(int i=0;i<11;i++){
 d.PushTransform(new RotateTransform(i*31-70));double len=r.Next(84,161);
 d.PushTransform(new ScaleTransform(len/135,1));
 path(ink,"M0,0 Q75,-53 140,20 Q116,5 107,6 L99,-4 L102,6 L84,0 L75,-10 L79,0 L55,-2 L46,-10 L49,-2 L32,-3 L23,-8 L26,-2Z");
 d.Pop();d.Pop();}
 d.Pop();d.Pop();};
 palm(981,34,1.19);palm(1088,141,.72);palm(496,138,.68);palm(570,221,.39);palm(256,44,1.1);
 for(int i=0;i<7;i++){int x=603+r.Next(115),y=47+r.Next(55);d.PushTransform(new TranslateTransform(x,y));path(ink,"M0,0 Q6,0 10,4 Q14,-1 22,-2 Q15,0 10,7 Q6,2 0,0");d.Pop();}
 var shade=new LinearGradientBrush(C("FF101328"),C("00101328"),0);shade.GradientStops.Add(new GradientStop(C("F0101328"),.32));shade.GradientStops.Add(new GradientStop(C("00101328"),.65));box(shade,0,0,1100,360);
 }
 var img=new RenderTargetBitmap(1650,540,144,144,PixelFormats.Pbgra32);img.Render(v);img.Freeze();return new ImageBrush(img){Stretch=Stretch.UniformToFill,AlignmentY=AlignmentY.Center};
 }
}

