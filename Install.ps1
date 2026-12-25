#requires -Version 7.0
param(
    [Parameter(Mandatory)][string] $GamePath,
    [string] $MonoRoot = "$env:ProgramFiles\Mono",
    [string] $OriginalAssembly,
    [ValidateSet('Install', 'Uninstall')][string] $Action = 'Install'
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\tools\Build.Common.ps1"

# Use the same installer for command-line and graphical transactions.
$root = (Resolve-Path -LiteralPath $GamePath).Path
$setup = Join-Path $PSScriptRoot "work\setup-build\Realistic-Civilization-Expansion-v$ReleaseVersion-Setup.exe"
if ($Action -eq 'Install' -or !(Test-Path -LiteralPath $setup)) {
    & "$PSScriptRoot\Build-Setup.ps1" -GamePath $root -MonoRoot $MonoRoot -OriginalAssembly $OriginalAssembly
}

$log = Join-Path $PSScriptRoot ('work\setup-' + [guid]::NewGuid().ToString('N') + '.log')
$command = if ($Action -eq 'Install') { '--install' } else { '--uninstall' }
$arguments = $command + ' "' + $root + '" "' + $log + '"'
$result = Start-Process -FilePath $setup -ArgumentList $arguments -Wait -PassThru -WindowStyle Hidden
if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log }
if ($result.ExitCode) { throw "Setup failed with exit code $($result.ExitCode)." }
