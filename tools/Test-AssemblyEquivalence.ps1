#requires -Version 7.0
param(
    [Parameter(Mandatory)][string] $Baseline,
    [Parameter(Mandatory)][string] $Candidate,
    [Parameter(Mandatory)][string] $CecilPath
)
$ErrorActionPreference = 'Stop'
if (!("Mono.Cecil.ModuleDefinition" -as [type])) { Add-Type -Path $CecilPath }

function Get-Types($types) {
    foreach ($type in $types) {
        $type
        if ($type.HasNestedTypes) { Get-Types $type.NestedTypes }
    }
}

function Get-Methods($module) {
    $result = @{}
    foreach ($type in Get-Types $module.Types) {
        foreach ($method in $type.Methods) {
            if ($method.HasBody) { $result[$method.FullName] = $method }
        }
    }
    return $result
}

function ConvertTo-InstructionStream($method) {
    $index = @{}
    $position = 0
    foreach ($instruction in $method.Body.Instructions) {
        $index[$instruction] = $position++
    }

    $instructions = foreach ($instruction in $method.Body.Instructions) {
        $operand = $instruction.Operand
        $value = if ($operand -is [Mono.Cecil.Cil.Instruction]) {
            $index[$operand]
        } elseif ($operand -is [Mono.Cecil.Cil.Instruction[]]) {
            ($operand | ForEach-Object { $index[$_] }) -join ','
        } elseif ($operand -is [Mono.Cecil.ParameterDefinition]) {
            "arg:$($operand.Index)"
        } elseif ($null -eq $operand) {
            ''
        } else {
            $operand.ToString()
        }
        "$($instruction.OpCode.Name) $value"
    }

    $handlers = foreach ($handler in $method.Body.ExceptionHandlers) {
        $parts = @($handler.HandlerType, $handler.CatchType.FullName)
        foreach ($property in 'TryStart', 'TryEnd', 'HandlerStart', 'HandlerEnd', 'FilterStart') {
            $parts += if ($handler.$property) { $index[$handler.$property] } else { -1 }
        }
        $parts -join ','
    }
    $locals = $method.Body.Variables | ForEach-Object { $_.VariableType.FullName }
    return ($instructions -join [Environment]::NewLine) + '|' + ($locals -join ',') + '|' + ($handlers -join ';')
}

$left = [Mono.Cecil.ModuleDefinition]::ReadModule((Resolve-Path -LiteralPath $Baseline).Path)
$right = [Mono.Cecil.ModuleDefinition]::ReadModule((Resolve-Path -LiteralPath $Candidate).Path)
try {
    $original = Get-Methods $left
    $updated = Get-Methods $right
    $changed = @()
    foreach ($name in $original.Keys) {
        if (!$updated.ContainsKey($name) -or (ConvertTo-InstructionStream $original[$name]) -cne (ConvertTo-InstructionStream $updated[$name])) {
            $changed += $name
        }
    }
    foreach ($name in $updated.Keys) {
        if (!$original.ContainsKey($name)) { $changed += $name }
    }
    Write-Host "Compared $($original.Count) methods; $($changed.Count) differences."
    if ($changed.Count) {
        $changed | Write-Output
        throw 'Executable instruction streams differ.'
    }
} finally {
    $left.Dispose()
    $right.Dispose()
}
