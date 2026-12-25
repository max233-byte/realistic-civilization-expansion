#requires -Version 7.0
param(
    [Parameter(Mandatory)][string] $GamePath,
    [string] $MonoRoot = "$env:ProgramFiles\Mono",
    [string] $CecilPath
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\tools\Build.Common.ps1"

$managed = Get-ManagedFolder $GamePath
$compiler = Get-MonoCompiler $MonoRoot
$testDirectory = Join-Path $PSScriptRoot ('work\tests-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testDirectory -Force | Out-Null

if (!$CecilPath) {
    $CecilPath = Join-Path $MonoRoot 'lib\mono\gac\Mono.Cecil\0.11.1.0__0738eb9f132ed756\Mono.Cecil.dll'
}
Add-Type -Path $CecilPath
$game = Join-Path $managed 'Assembly-CSharp.dll'
$helper = Join-Path $managed 'ConflictBalance.dll'
if (!(Test-Path -LiteralPath $helper)) {
    throw 'Install the mod before running tests.'
}
Copy-Item -LiteralPath $helper -Destination $testDirectory
Get-ChildItem -LiteralPath $managed -File -Filter '*.dll' |
    Where-Object { $_.Name -like 'Unity*.dll' -or $_.Name -in 'Newtonsoft.Json.dll', 'netstandard.dll' } |
    Copy-Item -Destination $testDirectory

$resolver = [Mono.Cecil.DefaultAssemblyResolver]::new()
$resolver.AddSearchDirectory($managed)
$resolver.AddSearchDirectory($testDirectory)
$module = [Mono.Cecil.ModuleDefinition]::ReadModule($game, [Mono.Cecil.ReaderParameters]@{AssemblyResolver=$resolver})
try {
    # Retain calendar constants; skip engine-only initialization in the console copy.
    $initializer = $module.GetType('Constants').Methods | Where-Object Name -eq '.cctor'
    $anchor = $initializer.Body.Instructions |
        Where-Object { $_.Operand -match 'Constants::DAYS_PER_SECOND' -and $_.OpCode.Name -eq 'stsfld' }
    if (@($anchor).Count -ne 1) { throw 'Unsupported test initializer.' }
    $initializer.Body.GetILProcessor().InsertAfter($anchor, [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ret))
    $module.Write("$testDirectory\Assembly-CSharp.dll")
} finally {
    $module.Dispose()
}

$references = @(Get-GameReferences $managed)
$failed = 0
$total = 0
$tests = Get-ChildItem -LiteralPath "$PSScriptRoot\tests" -Filter '*.cs' -File -Recurse | Sort-Object FullName
foreach ($test in $tests) {
    $total++
    $output = Join-Path $testDirectory ($test.BaseName + '.exe')
    & $compiler.Runtime $compiler.Compiler -nostdlib "-out:$output" "-r:$testDirectory\Assembly-CSharp.dll" "-r:$testDirectory\ConflictBalance.dll" $references $test.FullName
    if ($LASTEXITCODE) {
        $failed++
        continue
    }
    & $output
    if ($LASTEXITCODE) { $failed++ }
}

Write-Host "Tests passed: $($total - $failed)/$total"
if ($failed) { throw "$failed tests failed." }
