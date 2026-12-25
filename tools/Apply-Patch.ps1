#requires -Version 7.0
param([Parameter(Mandatory=$true)][string]$Original,[Parameter(Mandatory=$true)][string]$Helper,[Parameter(Mandatory=$true)][string]$Output,[Parameter(Mandatory=$true)][string]$Cecil,[Parameter(Mandatory=$true)][string]$Managed)
$ErrorActionPreference='Stop'
if((Get-FileHash -LiteralPath $Original).Hash -ne '08E83D5D569401144AF960B36B48ADB5D95E1A47F4A19B4BA27EC1B1C9F160F1'){throw 'Unsupported original game build; no changes made.'}
Add-Type -Path (Resolve-Path -LiteralPath $Cecil).Path
$resolver=[Mono.Cecil.DefaultAssemblyResolver]::new();$resolver.AddSearchDirectory((Resolve-Path -LiteralPath $Managed).Path);$resolver.AddSearchDirectory((Split-Path -Parent $Helper));$m=[Mono.Cecil.ModuleDefinition]::ReadModule($Original,[Mono.Cecil.ReaderParameters]@{AssemblyResolver=$resolver}); $h=[Mono.Cecil.ModuleDefinition]::ReadModule($Helper)
function Types($ts){foreach($t in $ts){$t;if($t.HasNestedTypes){Types $t.NestedTypes}}}
$methods=@{};$fields=@{};$types=@{}
foreach($t in @(Types $m.Types)){$types[$t.FullName]=$t;foreach($f in $t.Fields){$fields[$f.FullName]=$f};foreach($met in $t.Methods){$methods[$met.FullName]=$met;if(!$met.HasBody){continue};foreach($i in $met.Body.Instructions){$o=$i.Operand;if($o -is [Mono.Cecil.MethodReference]){if(!$methods.ContainsKey($o.FullName)){$methods[$o.FullName]=$o}}elseif($o -is [Mono.Cecil.FieldReference]){if(!$fields.ContainsKey($o.FullName)){$fields[$o.FullName]=$o}}elseif($o -is [Mono.Cecil.TypeReference]){$types[$o.FullName]=$o}}}}
foreach($t in @(Types $h.Types)){foreach($met in $t.Methods){$methods[$met.FullName]=$m.ImportReference($met)}}
$types['System.Int32']=$m.TypeSystem.Int32
$ops=@{};foreach($f in [Mono.Cecil.Cil.OpCodes].GetFields([Reflection.BindingFlags]'Public,Static')){$op=$f.GetValue($null);$ops[$op.Name]=$op}
$recipe=Get-Content -LiteralPath "$PSScriptRoot\patch.json" -Raw -Encoding UTF8 | ConvertFrom-Json
foreach($r in $recipe){
 if($r.new){
  if($r.method -ne 'System.Void Inputs::OnGUI()' -or $methods.ContainsKey($r.method)){throw 'Unexpected new method'}
  $met=[Mono.Cecil.MethodDefinition]::new('OnGUI',[Mono.Cecil.MethodAttributes]'Private,HideBySig',$m.TypeSystem.Void)
  $m.GetType('Inputs').Methods.Add($met)
 }else{$met=$methods[$r.method];if($met -isnot [Mono.Cecil.MethodDefinition] -or $met.Body.Instructions.Count -ne $r.oldCount){throw "Wrong original method $($r.method)"}}
 $body=$met.Body;$old=@($body.Instructions)
 $originalHandlers=@($body.ExceptionHandlers)
 if($r.PSObject.Properties.Name -contains 'vars'){$body.Variables.Clear();foreach($type in $r.vars){if(!$types.ContainsKey($type)){throw "Missing local type $type"};$body.Variables.Add([Mono.Cecil.Cil.VariableDefinition]::new($types[$type]))}}
 $list=[Collections.Generic.List[Mono.Cecil.Cil.Instruction]]::new()
 $targets=@{}
 foreach($entry in $r.code){
  if($entry.PSObject.Properties.Name -contains 'copy'){
   $count=if($entry.count){[int]$entry.count}else{1};for($i=0;$i -lt $count;$i++){$index=[int]$entry.copy+$i;$list.Add($old[$index])}
   if($entry.PSObject.Properties.Name -contains 'target'){$targets[$list.Count-1]=$entry.target}
  }else{
   $ip=[Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Nop)
   if(!$ops.ContainsKey($entry.op)){throw "Unknown opcode $($entry.op)"};$ip.OpCode=$ops[$entry.op]
   switch($entry.k){
    'None' {}
    'Instruction' {$targets[$list.Count]=[int]$entry.v}
    'Instruction[]' {$targets[$list.Count]=@($entry.v)}
    'VariableDefinition' {$ip.Operand=$body.Variables[[int]$entry.v]}
    'ParameterDefinition' {$ip.Operand=$met.Parameters[[int]$entry.v]}
    'SByte' {$ip.Operand=[sbyte]$entry.v}
    'String' {$ip.Operand=[string]$entry.v}
    {$_ -in 'MethodReference','MethodDefinition'} {if(!$methods.ContainsKey($entry.v)){throw "Missing method $($entry.v)"};$ip.Operand=$methods[$entry.v]}
    {$_ -in 'FieldReference','FieldDefinition'} {if(!$fields.ContainsKey($entry.v)){throw "Missing field $($entry.v)"};$ip.Operand=$fields[$entry.v]}
    default {throw "Unsupported operand $($entry.k)"}
   }
   $list.Add($ip)
  }
 }
 foreach($k in $targets.Keys){$target=$targets[$k];if($target -is [array]){$list[$k].Operand=[Mono.Cecil.Cil.Instruction[]]@($target|ForEach-Object {$list[[int]$_]})}else{$list[$k].Operand=$list[[int]$target]}}
 $body.Instructions.Clear();foreach($ip in $list){$body.Instructions.Add($ip)}
 $body.ExceptionHandlers.Clear();$handlerIndex=0
 foreach($e in $r.eh){$eh=$originalHandlers[$handlerIndex++];if(!$eh -or $eh.HandlerType.ToString() -ne $e.type){throw "Exception handler mismatch $($r.method)"};foreach($key in 'TryStart','TryEnd','HandlerStart','HandlerEnd','FilterStart'){$eh.$key=if($e.$key -eq -1){$null}else{$list[[int]$e.$key]}};$body.ExceptionHandlers.Add($eh)}
 $body.InitLocals=[bool]$r.init;$body.MaxStackSize=[int]$r.max
}
$m.Write($Output);$m.Dispose();$h.Dispose()
Write-Host "Applied $($recipe.Count) validated hooks."


