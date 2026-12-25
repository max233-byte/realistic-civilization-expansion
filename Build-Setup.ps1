#requires -Version 7.0
param([Parameter(Mandatory=$true)][string]$GamePath,[string]$MonoRoot="$env:ProgramFiles\Mono",[string]$OriginalAssembly)
$ErrorActionPreference='Stop'
$managed=Join-Path (Resolve-Path -LiteralPath $GamePath).Path 'Ages of Conflict_Data\Managed'
if(!$OriginalAssembly){$OriginalAssembly=Join-Path $managed 'Assembly-CSharp.dll'}
if((Get-FileHash -LiteralPath $OriginalAssembly).Hash -ne '08E83D5D569401144AF960B36B48ADB5D95E1A47F4A19B4BA27EC1B1C9F160F1'){throw 'Provide the supported clean, owner-supplied game assembly.'}
$work=Join-Path $PSScriptRoot 'work\setup-build';New-Item -ItemType Directory -Path $work -Force|Out-Null
$mono=Join-Path $MonoRoot 'bin\mono.exe';$mcs=Join-Path $MonoRoot 'lib\mono\4.5\mcs.exe'
$original=Join-Path $work 'Assembly-CSharp.dll';Copy-Item -LiteralPath $OriginalAssembly -Destination $original -Force
$rules=Join-Path $work 'ConflictBalance.dll'
$refs=@('mscorlib.dll','netstandard.dll','System.dll','System.Core.dll','Newtonsoft.Json.dll','UnityEngine.CoreModule.dll','UnityEngine.IMGUIModule.dll','UnityEngine.InputLegacyModule.dll','UnityEngine.TextRenderingModule.dll','Unity.InputSystem.dll','Unity.TextMeshPro.dll','UnityEngine.UI.dll','UnityEngine.UIModule.dll','UnityEngine.TextCoreTextEngineModule.dll','UnityEngine.TextCoreFontEngineModule.dll','System.IO.Compression.dll','UnityEngine.ImageConversionModule.dll','UnityEngine.ScreenCaptureModule.dll')|ForEach-Object {"-r:$(Join-Path $managed $_)"}
& $mono $mcs -nostdlib -target:library "-out:$rules" "-r:$original" $refs (Get-ChildItem -LiteralPath "$PSScriptRoot\src" -Filter '*.cs' -File|ForEach-Object FullName)
if($LASTEXITCODE){throw 'MOD build failed'}
$cecil=Join-Path $work 'cecil\lib\net40\Mono.Cecil.dll'
$expected='C41BDB9FFD3C5F6E17D2382C1012D73703E035E3F1100245FDD4E08C8DC6EB5B'
if(!(Test-Path -LiteralPath $cecil)){
 $pkg=Join-Path $work 'cecil.zip'
 Invoke-WebRequest 'https://api.nuget.org/v3-flatcontainer/mono.cecil/0.11.6/mono.cecil.0.11.6.nupkg' -OutFile $pkg
 Expand-Archive -LiteralPath $pkg -DestinationPath (Join-Path $work 'cecil') -Force
}
if((Get-FileHash -LiteralPath $cecil).Hash -ne $expected){throw 'Mono.Cecil dependency hash mismatch'}
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$exe=Join-Path $work 'ConflictBalance-Setup-v13.1.exe'
& $csc /nologo /target:winexe /optimize+ /platform:anycpu "/out:$exe" "/r:$cecil" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll "/resource:$cecil,Mono.Cecil.dll" "/resource:$rules,ConflictBalance.dll" "/resource:$PSScriptRoot\tools\patch.json,patch.json" "/resource:$PSScriptRoot\installer\THIRD-PARTY-NOTICES.txt,THIRD-PARTY-NOTICES.txt" (Get-ChildItem -LiteralPath "$PSScriptRoot\installer" -Filter '*.cs' -File|ForEach-Object FullName)
if($LASTEXITCODE){throw 'Setup build failed'}
Get-FileHash -LiteralPath $exe

