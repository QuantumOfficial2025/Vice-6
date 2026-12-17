$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
. .\test.ps1
$v='3.1.0'
$base="Vice 6 $v"
$setup="Vice-6-Setup-$v.exe"
$w='.tools\wix314'
if(!(Test-Path "$w\candle.exe")){
 New-Item .tools -ItemType Directory -Force|Out-Null
 Invoke-WebRequest https://github.com/wixtoolset/wix3/releases/download/wix3141rtm/wix314-binaries.zip -OutFile .tools\wix314.zip
 if((Get-FileHash .tools\wix314.zip).Hash -ne '6AC824E1642D6F7277D0ED7EA09411A508F6116BA6FAE0AA5F2C7DAA2FF43D31'){throw 'Unexpected WiX package'}
 Expand-Archive .tools\wix314.zip $w
}
if((Get-FileHash "$base\Quantum\Quantum-source.zip").Hash -ne (Get-FileHash Quantum-source.zip).Hash){throw 'Quantum source mismatch'}
Copy-Item README.md "$base\README.txt"
$script:ids=@()
$script:manifest=@{}
function New-PayloadGroup($dir,$id,$files){
 $script:ids+=$id
 $guid=[guid]::new([System.Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes("Vice6-$id"))[0..15] -as [byte[]])
 $xml="<Component Id='C$id' Guid='$guid' Win64='yes'><RegistryValue Root='HKCU' Key='Software\Vice6' Name='Folder$id' Type='string' Value='[$id]' KeyPath='yes'/><RemoveFolder Id='Remove$id' On='uninstall'/>"
 foreach($name in $files){
  $file=Get-Item -LiteralPath "$dir\$name"
  if(!$file.Length){throw "Missing $name"}
  $fid="F$($script:manifest.Count)"
  $script:manifest[$fid]=$file.FullName
  $xml+="<File Id='$fid' Source='$([Security.SecurityElement]::Escape($file.FullName))'/>"
 }
 if($id -eq 'INSTALLFOLDER'){
  $xml+="<RegistryValue Root='HKCU' Key='Software\Vice6' Name='Path' Value='[INSTALLFOLDER]' Type='string'/><RegistryValue Root='HKCU' Key='Software\Vice6' Name='Version' Value='$v' Type='string'/><RegistryValue Root='HKCU' Key='Software\Vice6' Name='ShaderRoot' Value='[SHADERROOT]' Type='string'/>"
 }
 return $xml+'</Component>'
}
function New-Shaders($dir,$id){
 $files=Get-ChildItem -LiteralPath $dir -File|Where-Object Extension -in '.dxil','.interface','.views','.cbvs','.srvs','.tsrvs','.tuavs'|Sort-Object Name
 if(!$files){throw 'Shader files missing'}
 New-PayloadGroup $dir $id $files.Name
}
$q="$base\Quantum"
$root=New-PayloadGroup $base INSTALLFOLDER @('Vice 6.exe','README.txt')
$runtime=New-PayloadGroup $q QDIR @('Quantum.exe','LICENSE','NOTICE.txt','Quantum-source.zip')
$dx=New-PayloadGroup "$q\D3D12" DXDIR @('D3D12Core.dll','LICENSE.txt','LICENSE-CODE.txt')
$sh=New-Shaders "$q\shader-replace" SHDIR
$nv=New-Shaders "$q\shader-replace\nvidia-od" NVDIR
$product=[guid]::new([System.Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes("Vice6-$v"))[0..15] -as [byte[]])
$refs=($script:ids|ForEach-Object {"<ComponentRef Id='C$_'/>"}) -join ''
@"
<Wix xmlns="http://schemas.microsoft.com/wix/2006/wi">
<Product Id="$product" Name="Vice 6" Manufacturer="DriizzyyB" Version="$v" Language="1033" UpgradeCode="93D696B1-DCC6-43B8-8E67-B37BBA12C869">
<Package InstallerVersion="500" InstallScope="perUser" InstallPrivileges="limited" Platform="x64" Compressed="yes"/>
<MajorUpgrade DowngradeErrorMessage="A more recent version of Vice 6 is already installed."/>
<MediaTemplate EmbedCab="yes" CompressionLevel="medium"/>
<Property Id="SAVEDPATH"><RegistrySearch Id="FindPath" Root="HKCU" Key="Software\Vice6" Name="Path" Type="raw" Win64="yes"/></Property>
<Property Id="SAVEDCACHE"><RegistrySearch Id="FindCache" Root="HKCU" Key="Software\Vice6" Name="ShaderRoot" Type="raw" Win64="yes"/></Property>
<SetProperty Id="INSTALLFOLDER" Value="[SAVEDPATH]" Before="CostFinalize" Sequence="both">Installed AND SAVEDPATH</SetProperty>
<SetProperty Id="SHADERROOT" Value="[SAVEDCACHE]" Before="CostFinalize" Sequence="both">NOT SHADERROOT AND SAVEDCACHE</SetProperty>
<Property Id="ARPNOMODIFY" Value="1"/>
<Icon Id="ViceIcon.exe" SourceFile="vice.ico"/>
<Property Id="ARPPRODUCTICON" Value="ViceIcon.exe"/>
<Directory Id="TARGETDIR" Name="SourceDir">
 <Directory Id="LocalAppDataFolder"><Directory Id="ProgramsParent" Name="Programs">
  <Directory Id="INSTALLFOLDER" Name="Vice 6">$root
   <Directory Id="QDIR" Name="Quantum">$runtime
    <Directory Id="DXDIR" Name="D3D12">$dx</Directory>
    <Directory Id="SHDIR" Name="shader-replace">$sh<Directory Id="NVDIR" Name="nvidia-od">$nv</Directory></Directory>
   </Directory>
  </Directory>
 </Directory></Directory>
 <Directory Id="ProgramMenuFolder">
  <Component Id="StartLink" Guid="*">
   <Shortcut Id="Menu" Name="Vice 6" Target="[INSTALLFOLDER]Vice 6.exe" WorkingDirectory="INSTALLFOLDER" Icon="ViceIcon.exe"/>
   <RegistryValue Root="HKCU" Key="Software\Vice6" Name="Menu" Type="string" Value="1" KeyPath="yes"/>
  </Component>
 </Directory>
 <Directory Id="DesktopFolder">
  <Component Id="DesktopLink" Guid="*" Transitive="yes">
   <Condition>DESKTOPLINK</Condition>
   <Shortcut Id="Desktop" Name="Vice 6" Target="[INSTALLFOLDER]Vice 6.exe" WorkingDirectory="INSTALLFOLDER" Icon="ViceIcon.exe"/>
   <RegistryValue Root="HKCU" Key="Software\Vice6" Name="Desktop" Type="string" Value="1" KeyPath="yes"/>
  </Component>
 </Directory>
</Directory>
<Feature Id="Main" Title="Vice 6" Level="1">$refs<ComponentRef Id="StartLink"/><ComponentRef Id="DesktopLink"/></Feature>
</Product></Wix>
"@|Set-Content .tools\Vice.wxs -Encoding UTF8
& "$w\candle.exe" -nologo -out .tools\Vice.wixobj .tools\Vice.wxs
if($LASTEXITCODE){throw 'WiX compilation failed'}
& "$w\light.exe" -nologo -sval -spdb -out .tools\Vice6.msi .tools\Vice.wixobj
if($LASTEXITCODE){throw 'MSI build failed'}
$check=".tools\check-$([guid]::NewGuid())"
& "$w\dark.exe" -nologo -x $check .tools\Vice6.msi -o "$check.wxs"
if($LASTEXITCODE){throw 'Extraction failed'}
foreach($key in $script:manifest.Keys){
 if((Get-FileHash "$check\File\$key").Hash -ne (Get-FileHash $script:manifest[$key]).Hash){throw "Incorrect content $key"}
}
Write-Host "Validated $($script:manifest.Count) files"
'class Payload {public const string Hash="'+(Get-FileHash .tools\Vice6.msi).Hash+'";}'|Set-Content .tools\Payload.cs -Encoding ASCII
& "$fx\csc.exe" /nologo /target:winexe /platform:x64 /resource:vice.ico,vice.ico /optimize+ /codepage:65001 /out:$setup /r:"$fx\WPF\PresentationFramework.dll" /r:"$fx\WPF\PresentationCore.dll" /r:"$fx\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /win32icon:vice.ico /resource:.tools\Vice6.msi,payload.msi Setup.cs Coast.cs .tools\Payload.cs
if($LASTEXITCODE){throw 'Setup build failed'}
& ".\$setup" --verify | Out-Null
if($LASTEXITCODE){throw 'Setup verification failed'}
((Get-FileHash $setup).Hash.ToLower()+"  $setup")|Set-Content SHA256SUMS.txt -Encoding ASCII

