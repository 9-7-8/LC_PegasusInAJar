# Checks that every game method the mod patches exists, once, in the installed game (nothing is run). Exits 1 if one doesn't.
$core = "$env:APPDATA\Thunderstore Mod Manager\DataFolder\LethalCompany\profiles\RnD-SelfTest\BepInEx\core"
Add-Type -Path "$core\Mono.Cecil.dll"
$asm = [Mono.Cecil.AssemblyDefinition]::ReadAssembly("C:\Program Files (x86)\Steam\steamapps\common\Lethal Company\Lethal Company_Data\Managed\Assembly-CSharp.dll")
$all = $asm.MainModule.GetTypes()
$src = Join-Path (Split-Path $PSScriptRoot) "src\Pegasus"
$bad = 0; $n = 0
foreach ($file in Get-ChildItem $src -Filter *.cs -Recurse | Where-Object FullName -NotMatch '[\\/](bin|obj)[\\/]') {
  $class = $null
  foreach ($line in Get-Content $file.FullName) {
    if ($line -match '^\s*\[HarmonyPatch\(typeof\((\w+)\)(?:, "(\w+)")?\)') { $class = $Matches[1]; $method = $Matches[2] }
    elseif ($line -match 'Harmony(?:Prefix|Postfix), HarmonyPatch\("(\w+)"\)') { $method = $Matches[1] }
    else { continue }
    if (-not $method) { continue }
    $n++
    $t = $all | Where-Object Name -eq $class | Select-Object -First 1
    $found = @($t.Methods | Where-Object Name -eq $method)
    $ok = $found.Count -eq 1
    if (-not $ok) { $bad++ }
    "$(if ($ok) { 'ok     ' } else { 'PROBLEM' }) $class.$method ($($found.Count) found)"
  }
}
"$n patches, $bad problems"
if ($bad -gt 0 -or $n -eq 0) { exit 1 }
