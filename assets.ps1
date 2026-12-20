$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$ver=([System.Diagnostics.FileVersionInfo]::GetVersionInfo((Resolve-Path '.\Vice 6 4.0.0\Vice 6.exe'))).FileVersion -replace '\.0$',''
if($ver -ne '4.0.0'){throw 'Launcher version mismatch'}
$q="Vice 6 $ver\Quantum"
$qu=[regex]::Match((Get-Content "$q\NOTICE.txt" -First 1),'^Quantum (\d+\.\d+(?:\.\d+)?) ').Groups[1].Value
if(!$qu){throw 'Missing version in NOTICE.txt'}
$zip="Quantum-$qu-win64.zip"
$exe="Vice-6-Setup-$ver.exe"
if((Get-FileHash Quantum-source.zip).Hash -ne (Get-FileHash "$q\Quantum-source.zip").Hash){throw 'Source archive mismatch'}
$expected=@('Quantum.exe','LICENSE','NOTICE.txt','Quantum-source.zip','D3D12/D3D12Core.dll','D3D12/LICENSE.txt','D3D12/LICENSE-CODE.txt')
$expected+=Get-ChildItem "$q\shader-replace" -Recurse -File | ForEach-Object {
 $name=[IO.Path]::GetRelativePath((Resolve-Path $q).Path,$_.FullName).Replace('\','/')
 if($name -notmatch '^shader-replace/(nvidia-od/)?[a-zA-Z0-9_.-]+\.(dxil|cbvs|interface|srvs|tsrvs|tuavs|views)$'){throw "Review $name"}
 $name
}
$bin=[Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes((Resolve-Path "$q\Quantum.exe")))
if($bin -match '(?i)[a-z]:\\Users\\'){throw 'Rebuild with path remapping'}
tar -a -cf $zip -C $q @expected
if($LASTEXITCODE){throw 'Runtime packaging failed'}
$archive=[IO.Compression.ZipFile]::OpenRead((Resolve-Path $zip))
try{
 if($archive.Entries.Count -ne $expected.Count){throw 'Unexpected archive size'}
 foreach($item in $archive.Entries){
  if($item.FullName -cnotin $expected){throw "Unexpected file $($item.FullName)"}
  $stream=$item.Open()
  try{
   if((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash (Join-Path $q $item.FullName)).Hash){throw 'ZIP content mismatch'}
  }finally{$stream.Dispose()}
 }
}finally{$archive.Dispose()}
@($exe,$zip)|ForEach-Object {(Get-FileHash $_).Hash.ToLower()+"  $_"}|Set-Content SHA256SUMS.txt -Encoding ASCII
Get-Content SHA256SUMS.txt
