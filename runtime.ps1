$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$dir="Vice 6 4.0.0\Quantum"
# Native dependencies embed absolute source paths. Build outside user profiles.
$buildRoot=if($env:VICE6_BUILD_ROOT){[IO.Path]::GetFullPath($env:VICE6_BUILD_ROOT)}else{"$env:SystemDrive\"}
if($buildRoot -match '(?i)\\Users\\'){throw 'Set VICE6_BUILD_ROOT to a writable directory outside user profiles.'}
$work=Join-Path $buildRoot "Vice6Build-$([guid]::NewGuid().ToString('N').Substring(0,8))"
New-Item -ItemType Directory -Force $dir,$work|Out-Null
tar -xf Quantum-source.zip -C $work
if($LASTEXITCODE){throw 'Quantum extraction failed'}
Push-Location $work
$oldFlags=$env:CARGO_ENCODED_RUSTFLAGS
$oldTarget=$env:CARGO_TARGET_DIR
$oldLto=$env:CARGO_PROFILE_RELEASE_LTO
$oldDebug=$env:CARGO_PROFILE_RELEASE_DEBUG
$oldJobs=$env:CARGO_BUILD_JOBS
try{
 $env:CARGO_TARGET_DIR="$work\target"
 $env:CARGO_PROFILE_RELEASE_LTO='thin'
 $env:CARGO_PROFILE_RELEASE_DEBUG='0'
 if(!$oldJobs){$env:CARGO_BUILD_JOBS='2'}
 $env:CARGO_ENCODED_RUSTFLAGS=@("-C","target-cpu=x86-64-v3","-C","strip=debuginfo","--remap-path-prefix=$env:USERPROFILE=/builder","--remap-path-prefix=$work=/build") -join [char]31
 cargo build --release --locked --target x86_64-pc-windows-msvc -p larp
 if($LASTEXITCODE){throw 'Quantum compilation failed'}
}finally{
 $env:CARGO_ENCODED_RUSTFLAGS=$oldFlags
 $env:CARGO_TARGET_DIR=$oldTarget
 $env:CARGO_PROFILE_RELEASE_LTO=$oldLto
 $env:CARGO_PROFILE_RELEASE_DEBUG=$oldDebug
 $env:CARGO_BUILD_JOBS=$oldJobs
 Pop-Location
}
Copy-Item "$work\target\x86_64-pc-windows-msvc\release\vodka.exe" "$dir\Quantum.exe"
Copy-Item "$work\target\shader-replace" $dir -Recurse -Force
Copy-Item "$work\LICENSE",NOTICE.txt,Quantum-source.zip $dir -Force
& "$work\scripts\get-runtimes.ps1" -Components D3D12 -Destination (Resolve-Path $dir).Path

