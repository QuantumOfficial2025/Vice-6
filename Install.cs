using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Diagnostics;
using P=System.IO.Path;

internal static class LayerInstall {
 internal static bool Busy(int i){
  foreach(var name in new[]{i<2?"larp":i==2?"vodka":"Quantum"}){
   var ps=Process.GetProcessesByName(name);
   foreach(var p in ps)p.Dispose();
   if(ps.Length>0)return true;
  }
  return false;
 }
 internal static string Store(string folder,int i,string original){
  using(var sha=SHA256.Create()){
   string key=BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(original.TrimEnd('\\').ToUpperInvariant())),0,8).Replace("-","");
   return P.Combine(folder,"Layers",i+"-"+key);
  }
 }
 static string Resolve(string store,string id,string original){
  if(id=="base")return original;
  if(!Regex.IsMatch(id,@"\A[0-9.]+-[0-9a-f]{12}\z"))throw new InvalidDataException("Invalid runtime reference");
  return P.Combine(store,id);
 }
 internal static string Active(string store,string original){
  var p=P.Combine(store,"active.txt");
  if(!File.Exists(p))return original;
  string root=Resolve(store,File.ReadLines(p).First(),original);
  return Directory.Exists(root)?root:original;
 }
 internal static string Switch(string store,string original,string expected,string next){
  Directory.CreateDirectory(store);
  using(var gate=File.Open(P.Combine(store,"switch.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
   var file=P.Combine(store,"active.txt");
   var current=Active(store,original);
   if(current!=expected)throw new IOException("Runtime changed. Reopen Vice 6.");
   string old=current==original?"base":P.GetFileName(current);
   string id=next==null?File.ReadAllLines(file)[1]:P.GetFileName(next);
   var dest=Resolve(store,id,original);
   if(!Directory.Exists(dest)||(next!=null&&next!=dest))throw new IOException("Runtime folder unavailable");
   var tmp=file+".tmp";
   File.WriteAllLines(tmp,new[]{id,old});
   if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
   return dest;
  }
 }
 internal static void Unpack(Stream stream,string dir){
  using(var zip=new ZipArchive(stream,ZipArchiveMode.Read,true)){
   if(zip.Entries.Count>20000)throw new InvalidDataException("Too many files");
   long remaining=2147483648L;
   byte[] buffer=new byte[131072];
   foreach(var entry in zip.Entries){
    string name=entry.FullName.Replace('\\','/');
    bool isDir=name.EndsWith("/");
    if(isDir)name=name.Substring(0,name.Length-1);
    if(name.Split('/').Any(x=>x.Length==0||x.EndsWith(".")||x.EndsWith(" ")||x.IndexOfAny(P.GetInvalidFileNameChars())>=0||Regex.IsMatch(x,@"^(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])(\.|$)",RegexOptions.IgnoreCase))||
       ((entry.ExternalAttributes>>16)&0xf000)==0xa000||(entry.ExternalAttributes&1024)!=0)throw new InvalidDataException("Unsafe ZIP entry");
    var dest=P.GetFullPath(P.Combine(dir,name));
    if(!dest.StartsWith(P.GetFullPath(dir)+P.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Entry outside staging directory");
    if(isDir){Directory.CreateDirectory(dest);continue;}
    if(entry.Length>remaining)throw new InvalidDataException("Oversized package");
    remaining-=entry.Length;
    Directory.CreateDirectory(P.GetDirectoryName(dest));
    using(var input=entry.Open())using(var output=File.Open(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
     int n;
     while((n=input.Read(buffer,0,buffer.Length))>0){
      if(output.Length+n>entry.Length)throw new InvalidDataException("Invalid ZIP length");
      output.Write(buffer,0,n);
     }
     if(output.Length!=entry.Length)throw new InvalidDataException("Incomplete ZIP");
    }
   }
  }
 }
 static void CopyIfMissing(string src,string dst){
  if(!File.Exists(dst)&&File.Exists(src)){Directory.CreateDirectory(P.GetDirectoryName(dst));File.Copy(src,dst);}
 }
 internal static void Validate(int i,string path,string version){
  if(LayerUpdates.Local(i,path)!=version)throw new InvalidDataException("Package version mismatch");
  var bin=i<2?P.Combine(path,"bin"):path;
  string[] files=i==3?new[]{"Quantum.exe",@"D3D12\D3D12Core.dll"}:
   new[]{i==2?"vodka.exe":"larp.exe",@"D3D12\D3D12Core.dll",@"fsr\amd_fidelityfx_loader_dx12.dll",@"dlss\nvngx_dlss.dll"};
  if(i==2)files=files.Concat(new[]{"SDL3.dll",@"mfg\MFGUnlocker.dll",@"streamline\sl.interposer.dll",@"fsr\amd_fidelityfx_upscaler_dx12.dll",@"fsr\amd_fidelityfx_framegeneration_dx12.dll"}).ToArray();
  foreach(var file in files){
   using(var f=File.OpenRead(P.Combine(bin,file)))if(f.ReadByte()!=77||f.ReadByte()!=90)throw new InvalidDataException("Invalid binary: "+file);
  }
  if(i>=2&&!Directory.EnumerateFiles(P.Combine(path,"shader-replace"),"*.dxil").Any())throw new InvalidDataException("Shaders missing");
 }
 internal static string Prepare(int i,string previous,string store,string zip,string version,LayerUpdates.Asset asset){
  LayerUpdates.Parse(version);
  var id=version+"-"+Guid.NewGuid().ToString("N").Substring(0,12);
  string stage=P.Combine(store,"stage-"+id),dest=P.Combine(store,id);
  Directory.CreateDirectory(stage);
  try{
   using(var f=File.OpenRead(zip)){
    if(!LayerUpdates.Valid(zip,asset))throw new InvalidDataException("ZIP checksum mismatch");
    Unpack(f,stage);
   }
   var src=i==0&&Directory.Exists(P.Combine(stage,"Larp"))?P.Combine(stage,"Larp"):stage;
   if(i==3&&Directory.Exists(P.Combine(stage,"Quantum")))src=P.Combine(stage,"Quantum");
   if(i>=2){
    foreach(string component in i==3?new[]{"D3D12"}:new[]{"D3D12","dlss","dlss-int8","fsr","mfg","streamline","xess"}){
     string from=P.Combine(previous,component);
     if(Directory.Exists(from))foreach(var dll in Directory.GetFiles(from,"*.dll"))
      CopyIfMissing(dll,P.Combine(src,component,P.GetFileName(dll)));
    }
    if(i==2)CopyIfMissing(P.Combine(previous,"SDL3.dll"),P.Combine(src,"SDL3.dll"));
   }
   foreach(var cfg in new[]{"bindings.ini","options.ini","launcher.ini","game-dir.txt"}){
    var prior=P.Combine(previous,cfg);
    if(File.Exists(prior))File.Copy(prior,P.Combine(src,cfg),true);
   }
   Validate(i,src,version);
   Directory.Move(src,dest);
   return dest;
  }finally{
   if(Directory.Exists(stage)&&P.GetDirectoryName(stage)==store&&P.GetFileName(stage)=="stage-"+id)Directory.Delete(stage,true);
  }
 }
}
