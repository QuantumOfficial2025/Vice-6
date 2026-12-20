#requires -Version 7.4
param([switch]$Publish,[switch]$RuntimeReady)
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
Set-Location $PSScriptRoot
$v='4.1.0'
$repo='QuantumOfficial2025/Vice-6'
$files=@('Vice.cs','Community.cs','Coast.cs','Setup.cs','Updates.cs','Install.cs','QuantumUI.cs','QuantumReport.cs','Prepare.cs','Test.cs','Fake.cs','build.ps1','test.ps1','package.ps1','runtime.ps1','release.ps1','assets.ps1','trial.ps1','README.md','NOTICE.txt','Quantum-source.zip','vice.ico','icon.ps1','Vice-6-Discord.png','launcher.png','setup.png','AGENTS.md','RELEASE.md','.github/workflows/discord.yml','announce.py','test_announce.py')
if($Publish){
 if((git remote get-url origin) -notin "https://github.com/$repo.git","git@github.com:$repo.git"){throw 'Use the Vice-6 checkout'}
 if((git branch --show-current) -ne 'main' -or (git diff --cached --name-only)){throw 'Use main with an empty staging area'}
 gh api user --jq .login | Out-Null
 git fetch origin main --tags
 if((git rev-parse HEAD) -ne (git rev-parse origin/main)){throw 'Start from the current main branch with your reviewed edits in the working tree.'}
 if(git tag --list "v$v"){throw 'Version already tagged'}
}
python -X utf8 test_announce.py
if($RuntimeReady){
 if($Publish){throw 'Full rebuild required for CLI publication'}
 $q="Vice 6 $v\Quantum"
 foreach($file in @("Quantum-source.zip","NOTICE.txt")){
  if((Get-FileHash "$q\$file").Hash -ne (Get-FileHash $file).Hash){throw "Runtime input mismatch for $file"}
 }
}else{& .\runtime.ps1}
& .\package.ps1
& .\assets.ps1
if(!$Publish){return}
$asset=(Get-Content SHA256SUMS.txt -Last 1).Split(' ')[-1]
git add -- $files
git diff --cached --stat
git commit -m "Release Vice 6 $v with $asset"
$commit=git rev-parse HEAD
git push origin HEAD:main
gh release create "v$v" "Vice-6-Setup-$v.exe" $asset SHA256SUMS.txt --draft --target $commit --repo $repo --title "Vice 6 $v" --notes-file RELEASE.md
$remote=(gh release view "v$v" --repo $repo --json assets | ConvertFrom-Json).assets
foreach($f in @("Vice-6-Setup-$v.exe",$asset,'SHA256SUMS.txt')){
 $match=@($remote | Where-Object name -eq $f)
 if($match.Count -ne 1 -or $match[0].digest -ne "sha256:$((Get-FileHash $f).Hash)"){throw "Draft kept for review. Verify $f"}
}
gh release edit "v$v" --repo $repo --draft=false --latest
gh release view "v$v" --repo $repo --json url,assets
