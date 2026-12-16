$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force "Vice 6 3.0.1" | Out-Null
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$fx\csc.exe" /nologo /target:winexe /platform:x64 /resource:vice.ico,vice.ico /optimize+ /codepage:65001 /out:"Vice 6 3.0.1\Vice 6.exe" /r:"$fx\WPF\PresentationFramework.dll" /r:"$fx\WPF\PresentationCore.dll" /r:"$fx\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /win32icon:vice.ico /r:System.Web.Extensions.dll /r:System.IO.Compression.dll Vice.cs Coast.cs Updates.cs Install.cs QuantumUI.cs Prepare.cs Community.cs
if($LASTEXITCODE){throw 'Build failed'}
