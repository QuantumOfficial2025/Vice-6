. .\build.ps1
& "$fx\csc.exe" /nologo Fake.cs
& "$fx\csc.exe" /nologo /main:Test /target:exe /platform:x64 /resource:vice.ico,vice.ico /codepage:65001 /out:Test.exe /r:"$fx\WPF\PresentationFramework.dll" /r:"$fx\WPF\PresentationCore.dll" /r:"$fx\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll Vice.cs Coast.cs Updates.cs Install.cs QuantumUI.cs QuantumReport.cs Prepare.cs Community.cs Test.cs
if($LASTEXITCODE){throw "Test compilation failed"}; & .\Test.exe; if($LASTEXITCODE){throw "Tests failed"}
