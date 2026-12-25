#requires -Version 7.0
param(
    [Parameter(Mandatory)][string] $GamePath,
    [string] $MonoRoot = "$env:ProgramFiles\Mono",
    [string] $OriginalAssembly,
    [switch] $Qa
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\tools\Build.Common.ps1"

$managed = Get-ManagedFolder $GamePath
$inputAssembly = Get-OriginalAssembly $managed $OriginalAssembly
$compiler = Get-MonoCompiler $MonoRoot
$work = Join-Path $PSScriptRoot 'work\setup-build'
New-Item -ItemType Directory -Path $work -Force | Out-Null

$original = Join-Path $work 'Assembly-CSharp.dll'
Copy-Item -LiteralPath $inputAssembly -Destination $original -Force
$helper = Join-Path $work 'ConflictBalance.dll'
$references = @(Get-GameReferences $managed)
$sources = @(Get-ChildItem -LiteralPath "$PSScriptRoot\src" -Filter '*.cs' -File -Recurse |
    Sort-Object FullName | ForEach-Object FullName)

& $compiler.Runtime $compiler.Compiler -nostdlib -target:library "-out:$helper" "-r:$original" $references $sources
if ($LASTEXITCODE) { throw 'Mod compilation failed.' }

$cecil = Join-Path $work 'cecil\lib\net40\Mono.Cecil.dll'
if (!(Test-Path -LiteralPath $cecil)) {
    $package = Join-Path $work 'cecil.zip'
    Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/mono.cecil/$CecilVersion/mono.cecil.$CecilVersion.nupkg" -OutFile $package
    Expand-Archive -LiteralPath $package -DestinationPath (Join-Path $work 'cecil') -Force
}
if ((Get-FileHash -LiteralPath $cecil).Hash -ne $CecilHash) {
    throw 'Mono.Cecil version or hash mismatch.'
}

$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$suffix = if ($Qa) { '-qa' } else { '' }
$setup = Join-Path $work "Realistic-Civilization-Expansion-v$ReleaseVersion-Setup$suffix.exe"
$defines = if ($Qa) { @('/define:SETUP_QA') } else { @() }
$installerSources = @(Get-ChildItem -LiteralPath "$PSScriptRoot\installer" -Filter '*.cs' -File -Recurse |
    Sort-Object FullName | ForEach-Object FullName)
$resources = @(
    "/resource:$cecil,Mono.Cecil.dll",
    "/resource:$helper,ConflictBalance.dll",
    "/resource:$PSScriptRoot\tools\patch.json,patch.json",
    "/resource:$PSScriptRoot\installer\THIRD-PARTY-NOTICES.txt,THIRD-PARTY-NOTICES.txt"
)
$options = @('/nologo','/target:winexe','/optimize+','/platform:anycpu',"/out:$setup", "/r:$cecil",
    '/r:System.dll','/r:System.Core.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll',
    '/r:System.Web.Extensions.dll')
& $csc $options $defines $resources $installerSources
if ($LASTEXITCODE) { throw 'Installer compilation failed.' }

Get-FileHash -LiteralPath $setup
