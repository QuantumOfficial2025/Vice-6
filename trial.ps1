$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$hk='HKCU:\Software\Vice6'
$desktop=Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'Vice 6.lnk'
$start=Join-Path ([Environment]::GetFolderPath('Programs')) 'Vice 6.lnk'
if((Test-Path $hk) -or (Test-Path $desktop) -or (Test-Path $start)){throw 'Existing configuration, stopping'}
$msi=(Resolve-Path .tools\Vice6.msi).Path
$dir="$pwd\.tools\Trial $([guid]::NewGuid())"
$install="$dir\App folder"
$cache="$dir\Shader cache"
New-Item $cache -ItemType Directory -Force|Out-Null
Set-Content "$cache\keep.txt" 'Keep'
function Invoke-Trial($argsList,$log){
 $proc=Start-Process -FilePath "$env:windir\System32\msiexec.exe" -WindowStyle Hidden -ArgumentList "$argsList /qn /norestart /L*v ""$dir\$log.log""" -Wait -PassThru
 if($proc.ExitCode){throw "MSI $log failed $($proc.ExitCode) at $dir"}
}
try{
 Invoke-Trial "/i ""$msi"" INSTALLFOLDER=""$install"" SHADERROOT=""$cache"" DESKTOPLINK=1" 'install'
 if(!(Test-Path "$install\Vice 6.exe") -or !(Test-Path "$install\Quantum\Quantum.exe") -or !(Test-Path $desktop) -or !(Test-Path $start) -or (Get-ItemProperty $hk).ShaderRoot -ne $cache){throw 'Install verification failed'}
 'Custom folders and shortcuts passed'
 Invoke-Trial "/i ""$msi"" INSTALLFOLDER=""$install"" SHADERROOT=""$cache 2"" REINSTALL=ALL REINSTALLMODE=vomus" 'repair'
 if((Get-ItemProperty $hk).ShaderRoot -ne "$cache 2" -or (Test-Path $desktop)){throw 'Repair failed'}
 'Repair and change of cache passed'
}finally{
 if((Get-ItemProperty $hk -ErrorAction SilentlyContinue).Path -eq "$install\"){Invoke-Trial "/x ""$msi""" 'uninstall'}
}
if((Test-Path "$install\Vice 6.exe") -or (Test-Path $desktop) -or (Test-Path $start) -or !(Test-Path "$cache\keep.txt") -or (Test-Path $hk)){throw 'Uninstall failed'}
'Uninstall preserved cache and cleared app, shortcuts and registry'
