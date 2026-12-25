#requires -Version 7.0
param(
 [Parameter(Mandatory=$true)][string]$GamePath,
 [string]$MonoRoot="$env:ProgramFiles\Mono",
 [string]$CecilPath,
 [ValidateSet('Install','Uninstall')][string]$Action='Install'
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $GamePath).Path
$managed=Join-Path $root 'Ages of Conflict_Data\Managed'
$game=Join-Path $managed 'Assembly-CSharp.dll'
$helper=Join-Path $managed 'ConflictBalance.dll'
$backup=Join-Path $managed 'ConflictBalance.backup'
$statePath=Join-Path $backup 'state.json'
$original=Join-Path $backup 'Assembly-CSharp.dll'
$vanilla='08E83D5D569401144AF960B36B48ADB5D95E1A47F4A19B4BA27EC1B1C9F160F1'
function Hash($f){(Get-FileHash -LiteralPath $f -Algorithm SHA256).Hash}
function RequireHash($f,$expected){if(!(Test-Path -LiteralPath $f -PathType Leaf) -or (Hash $f) -ne $expected){throw "Unexpected file version: $f. No patch will be applied."}}
if(!(Test-Path -LiteralPath (Join-Path $root 'Ages of Conflict.exe') -PathType Leaf)){throw 'GamePath must identify the Ages of Conflict installation folder.'}
if(Get-Process -Name 'Ages of Conflict' -ErrorAction SilentlyContinue){throw 'Close Ages of Conflict before changing its files.'}
if($Action -eq 'Uninstall'){
 if(!(Test-Path -LiteralPath $statePath)){throw 'No installer-managed backup exists; do not overwrite an unknown installation.'}
 $state=Get-Content -LiteralPath $statePath -Raw|ConvertFrom-Json
 RequireHash $game $state.patched;RequireHash $helper $state.helper;RequireHash $original $vanilla
 $stage="$game.cb-restore";if(Test-Path -LiteralPath $stage){throw 'Restore stage already exists.'}
 [IO.File]::Copy($original,$stage,$false)
 $previous="$game.cb-previous-"+[guid]::NewGuid().ToString('N')
 [IO.File]::Replace($stage,$game,$previous)
 RequireHash $game $vanilla
 Remove-Item -LiteralPath $helper
 Remove-Item -LiteralPath $previous
 Remove-Item -LiteralPath $statePath
 Write-Host 'Uninstalled. Original backup retained.'
 return
}
RequireHash $game $vanilla
if(Test-Path -LiteralPath $helper){throw 'A conflicting helper is already installed.'}
if(Test-Path -LiteralPath $statePath){throw 'Previous install metadata exists. Inspect the backup before installing.'}
$mono=Join-Path $MonoRoot 'bin\mono.exe';$mcs=Join-Path $MonoRoot 'lib\mono\4.5\mcs.exe'
if(!(Test-Path -LiteralPath $mono) -or !(Test-Path -LiteralPath $mcs)){throw 'Mono compiler not found. Set -MonoRoot to an installed Mono distribution.'}
if(!$CecilPath){$CecilPath=Join-Path $MonoRoot 'lib\mono\gac\Mono.Cecil\0.11.1.0__0738eb9f132ed756\Mono.Cecil.dll'}
if(!(Test-Path -LiteralPath $CecilPath)){throw 'Mono.Cecil 0.11.1 not found. Provide -CecilPath.'}
if(!(Test-Path -LiteralPath $backup)){New-Item -ItemType Directory -Path $backup|Out-Null}
if(!(Test-Path -LiteralPath $original)){[IO.File]::Copy($game,$original,$false)}
RequireHash $original $vanilla
$build=Join-Path $backup ('build-'+[guid]::NewGuid().ToString('N'));New-Item -ItemType Directory -Path $build|Out-Null
$rules=Join-Path $build 'ConflictBalance.dll';$patched=Join-Path $build 'Patched.dll'
$refs=@('mscorlib.dll','netstandard.dll','System.dll','System.Core.dll','Newtonsoft.Json.dll','UnityEngine.CoreModule.dll','UnityEngine.IMGUIModule.dll','UnityEngine.InputLegacyModule.dll','UnityEngine.TextRenderingModule.dll','Unity.InputSystem.dll','Unity.TextMeshPro.dll','UnityEngine.UI.dll','UnityEngine.UIModule.dll','UnityEngine.TextCoreTextEngineModule.dll','UnityEngine.TextCoreFontEngineModule.dll','System.IO.Compression.dll','UnityEngine.ImageConversionModule.dll','UnityEngine.ScreenCaptureModule.dll')|ForEach-Object {"-r:$(Join-Path $managed $_)"}
& $mono $mcs -nostdlib -target:library "-out:$rules" "-r:$original" $refs (Get-ChildItem -LiteralPath "$PSScriptRoot\src" -Filter '*.cs' -File|ForEach-Object FullName)
if($LASTEXITCODE -ne 0){throw 'MOD build failed; game unchanged.'}
& "$PSScriptRoot\tools\Apply-Patch.ps1" -Original $original -Helper $rules -Output $patched -Cecil $CecilPath -Managed $managed
$state=[ordered]@{version='13.1';original=$vanilla;patched=(Hash $patched);helper=(Hash $rules)}
$stage="$game.cb-stage";$helperStage="$helper.cb-stage"
if((Test-Path -LiteralPath $stage) -or (Test-Path -LiteralPath $helperStage)){throw 'A stale installation stage exists.'}
[IO.File]::Copy($patched,$stage,$false);[IO.File]::Copy($rules,$helperStage,$false)
$previous="$game.cb-previous-"+[guid]::NewGuid().ToString('N')
try{
 RequireHash $game $vanilla
 [IO.File]::Move($helperStage,$helper)
 [IO.File]::Replace($stage,$game,$previous)
 RequireHash $game $state.patched;RequireHash $helper $state.helper
 $state|ConvertTo-Json|Set-Content -LiteralPath $statePath -Encoding UTF8
}catch{
 if(Test-Path -LiteralPath $previous){[IO.File]::Copy($previous,$game,$true)}
 if((Test-Path -LiteralPath $helper) -and (Hash $helper) -eq $state.helper){Remove-Item -LiteralPath $helper}
 throw
}
Remove-Item -LiteralPath $previous
Write-Host 'ConflictBalance V13 installed. Backup and install manifest are in ConflictBalance.backup.'


