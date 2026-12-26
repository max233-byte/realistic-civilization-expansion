$ModVersion = '13.3'
$ReleaseVersion = '1.0'
$OriginalGameHash = 'F9FA22C9B3576D23EF4AA06FADF0D51C018A76DED588A72C3A6CC8DAB7E46A14'
$CecilVersion = '0.11.6'
$CecilHash = 'C41BDB9FFD3C5F6E17D2382C1012D73703E035E3F1100245FDD4E08C8DC6EB5B'

function Get-ManagedFolder {
    param([string] $GamePath)
    $game = (Resolve-Path -LiteralPath $GamePath).Path
    $managed = Join-Path $game 'Ages of Conflict_Data\Managed'
    if (!(Test-Path -LiteralPath (Join-Path $managed 'Assembly-CSharp.dll') -PathType Leaf)) {
        throw 'Select the Ages of Conflict game folder.'
    }
    return $managed
}

function Get-OriginalAssembly {
    param([string] $Managed, [string] $ExplicitPath)

    if ($ExplicitPath) {
        $candidate = $ExplicitPath
    } elseif (Test-Path -LiteralPath (Join-Path $Managed 'ConflictBalance.backup\Assembly-CSharp.dll')) {
        $candidate = Join-Path $Managed 'ConflictBalance.backup\Assembly-CSharp.dll'
    } else {
        $candidate = Join-Path $Managed 'Assembly-CSharp.dll'
    }
    if ((Get-FileHash -LiteralPath $candidate).Hash -ne $OriginalGameHash) {
        throw 'Unsupported game assembly. Restore the supported original or provide a clean backup.'
    }
    return (Resolve-Path -LiteralPath $candidate).Path
}

function Get-GameReferences {
    param([string] $Managed)
    $names = @(
        'mscorlib.dll', 'netstandard.dll', 'System.dll', 'System.Core.dll',
        'Newtonsoft.Json.dll',
        'UnityEngine.CoreModule.dll', 'UnityEngine.IMGUIModule.dll',
        'UnityEngine.InputLegacyModule.dll', 'UnityEngine.TextRenderingModule.dll',
        'Unity.InputSystem.dll', 'Unity.TextMeshPro.dll', 'UnityEngine.UI.dll',
        'UnityEngine.UIModule.dll', 'UnityEngine.TextCoreTextEngineModule.dll',
        'UnityEngine.TextCoreFontEngineModule.dll', 'System.IO.Compression.dll',
        'UnityEngine.ImageConversionModule.dll', 'UnityEngine.ScreenCaptureModule.dll'
    )
    foreach ($name in $names) {
        $reference = Join-Path $Managed $name
        if (!(Test-Path -LiteralPath $reference -PathType Leaf)) {
            throw "Missing game dependency: $name"
        }
        "-r:$reference"
    }
}

function Get-MonoCompiler {
    param([string] $MonoRoot)
    $mono = Join-Path $MonoRoot 'bin\mono.exe'
    $mcs = Join-Path $MonoRoot 'lib\mono\4.5\mcs.exe'
    if (!(Test-Path -LiteralPath $mono) -or !(Test-Path -LiteralPath $mcs)) {
        throw 'Mono compiler not found. Set -MonoRoot to your Mono installation.'
    }
    return @{ Runtime = $mono; Compiler = $mcs }
}
