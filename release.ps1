#requires -Version 7.4
param([switch]$Publish)
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
Set-Location $PSScriptRoot
$v='3.0.1'
$repo='QuantumOfficial2025/Vice-6'
$files=@('Vice.cs','Community.cs','Coast.cs','Setup.cs','Updates.cs','Install.cs','QuantumUI.cs','Prepare.cs','Test.cs','Fake.cs','build.ps1','test.ps1','package.ps1','runtime.ps1','release.ps1','assets.ps1','trial.ps1','README.md','NOTICE.txt','Quantum-source.zip','vice.ico','icon.ps1','Vice-6-Discord.png','launcher.png','setup.png','AGENTS.md')
if($Publish){
 if((git remote get-url origin) -notin "https://github.com/$repo.git","git@github.com:$repo.git"){throw 'Use the Vice-6 checkout'}
 if((git branch --show-current) -ne 'main' -or (git diff --cached --name-only)){throw 'Use main with an empty staging area'}
 gh api user --jq .login | Out-Null
 git fetch origin main --tags
 if((git rev-parse HEAD) -ne (git rev-parse origin/main)){throw 'Start from the current main branch with your reviewed edits in the working tree.'}
 if(git tag --list "v$v"){throw 'Version already tagged'}
}
& .\runtime.ps1
& .\package.ps1
& .\assets.ps1
if(!$Publish){return}
$asset=(Get-Content SHA256SUMS.txt -Last 1).Split(' ')[-1]
git add -- $files
git diff --cached --stat
git commit -m "Release Vice 6 $v with $asset"
$commit=git rev-parse HEAD
git push origin HEAD:main
gh release create "v$v" "Vice-6-Setup-$v.exe" $asset SHA256SUMS.txt --target $commit --repo $repo --title "Vice 6 $v" --notes "Download Vice-6-Setup-$v.exe for Windows x64. Includes Quantum. Join the [Vice 6 Discord](https://discord.gg/UhNYuaXheb) for support. See the README for requirements and changes. Game files are supplied separately."
gh release view "v$v" --repo $repo --json url,assets

