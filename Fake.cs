using System;
class Fake {
 static int Main(string[] args){
 if(args.Length>0&&args[0]=="prepare-shaders"){
  if(args.Length!=6||!args[1].EndsWith("game with spaces")||args[2]!="--prepare-mode"||args[3]!="full"||args[4]!="--jobs")return 25;
  string option=Environment.GetEnvironmentVariable("VICE_TEST_PREP");
  Console.WriteLine("containers   scanning for shaders (files scanned: 4, unique shaders: 12, processed: 2)");
  if(option=="cancel")System.Threading.Thread.Sleep(5000);
  Console.WriteLine("PROGRESS 12/12");
  if(option!="empty")Console.WriteLine("prepared     12/12 shaders (4 cached, 8 newly translated, 12 pipelines, 0 skipped)");
  if(option=="failure")Console.Error.WriteLine("Shader preparation: 2 pipeline checks failed. These pipelines may need to compile during play.");
  return option=="exit"?5:0;
 }
 if(args.Length>0&&args[0]=="run"&&Environment.GetEnvironmentVariable("VICE_TEST_PREP")=="pass")return 0;
 if(args.Length!=7||args[0]!="run"||!args[1].EndsWith(@"game with spaces\game_scarlett_master.exe")||args[2]!="--execute"||args[3]!="--console"||args[4]!="series-s"||args[5]!="--"||args[6]!="-skipToIIS"||Environment.GetEnvironmentVariable("LARP_RESOLUTION")!="1280x720")return 22;
 Console.Error.WriteLine("larp_gpu::host: 24.7 fps, 40.5 ms/frame");
 return Environment.GetEnvironmentVariable("LARP_UPSCALER")=="off"?7:0;
 }}
