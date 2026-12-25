#requires -Version 7.0
param([Parameter(Mandatory=$true)][string]$GamePath,[string]$MonoRoot="$env:ProgramFiles\Mono",[string]$CecilPath)
$ErrorActionPreference='Stop'
$managed=Join-Path (Resolve-Path -LiteralPath $GamePath).Path 'Ages of Conflict_Data\Managed'
$test=Join-Path $PSScriptRoot ('work\tests-'+[guid]::NewGuid().ToString('N'));New-Item -ItemType Directory -Path $test -Force|Out-Null
$mono=Join-Path $MonoRoot 'bin\mono.exe';$mcs=Join-Path $MonoRoot 'lib\mono\4.5\mcs.exe'
if(!$CecilPath){$CecilPath=Join-Path $MonoRoot 'lib\mono\gac\Mono.Cecil\0.11.1.0__0738eb9f132ed756\Mono.Cecil.dll'}
Add-Type -Path $CecilPath
$game=Join-Path $managed 'Assembly-CSharp.dll';$helper=Join-Path $managed 'ConflictBalance.dll'
if(!(Test-Path -LiteralPath $helper)){throw 'Install the mod first; tests never modify the installed files.'}
Copy-Item -LiteralPath $helper -Destination $test
Get-ChildItem -LiteralPath $managed -File -Filter '*.dll'|Where-Object {$_.Name -like 'Unity*.dll' -or $_.Name -in 'Newtonsoft.Json.dll','netstandard.dll'}|Copy-Item -Destination $test
$r=[Mono.Cecil.DefaultAssemblyResolver]::new();$r.AddSearchDirectory($managed);$r.AddSearchDirectory($test)
$m=[Mono.Cecil.ModuleDefinition]::ReadModule($game,[Mono.Cecil.ReaderParameters]@{AssemblyResolver=$r})
# Test-only: preserve numeric time constants while avoiding engine-only initialization.
$c=$m.GetType('Constants').Methods|Where-Object Name -eq '.cctor'
$anchor=$c.Body.Instructions|Where-Object {$_.Operand -match 'Constants::DAYS_PER_SECOND' -and $_.OpCode.Name -eq 'stsfld'}
if(@($anchor).Count -ne 1){throw 'Unsupported test initializer'}
$c.Body.GetILProcessor().InsertAfter($anchor,[Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ret))
$m.Write("$test\Assembly-CSharp.dll");$m.Dispose()
$refs=@('mscorlib.dll','netstandard.dll','System.dll','System.Core.dll','Newtonsoft.Json.dll','UnityEngine.CoreModule.dll','UnityEngine.IMGUIModule.dll','UnityEngine.InputLegacyModule.dll','UnityEngine.TextRenderingModule.dll','Unity.InputSystem.dll','Unity.TextMeshPro.dll','UnityEngine.UI.dll','UnityEngine.UIModule.dll','UnityEngine.TextCoreTextEngineModule.dll','UnityEngine.TextCoreFontEngineModule.dll','System.IO.Compression.dll')|ForEach-Object {"-r:$(Join-Path $managed $_)"}
$fail=0;$total=0
foreach($f in Get-ChildItem -LiteralPath "$PSScriptRoot\tests" -Filter '*.cs' -File){
 $total++;$out="$test\$($f.BaseName).exe"
 & $mono $mcs -nostdlib "-out:$out" "-r:$test\Assembly-CSharp.dll" "-r:$test\ConflictBalance.dll" $refs $f.FullName
 if($LASTEXITCODE){$fail++;continue}
 & $out
 if($LASTEXITCODE){$fail++}
}
Write-Host "Tests passed: $($total-$fail)/$total";if($fail){throw "$fail tests failed"}

