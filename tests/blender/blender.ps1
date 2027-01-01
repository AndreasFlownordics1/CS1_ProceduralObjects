# Lets the real Blender read the files that the mod writes, change the shapes in them and write them again, and checks what the mod makes of it.
# It needs no game. Without Blender on the computer there is nothing to check.
param([string]$Game = 'C:\Program Files (x86)\Steam\steamapps\common\Cities_Skylines', [string]$Blender)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
if (-not $Blender) {
    $Blender = @("$env:LOCALAPPDATA\Programs\Blender\*\blender.exe", "$env:ProgramFiles\Blender Foundation\*\blender.exe") | ForEach-Object { Get-ChildItem $_ -ErrorAction SilentlyContinue } |
        Sort-Object { $_.VersionInfo.FileVersion } | Select-Object -Last 1 | ForEach-Object { $_.FullName }
}
if (-not $Blender) { 'Blender is not on this computer, so its files were not checked.'; exit 0 }
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v3.5\csc.exe'
$pure = Get-ChildItem "$root\src\ProceduralObjects\*.cs" | Where-Object {
    -not (Select-String -Path $_ -Pattern '^using (ICities|ColossalFramework)|^\s*// Needs the game' -Quiet) -and
    (-not (Select-String -Path $_ -Pattern '^using UnityEngine' -Quiet) -or (Select-String -Path $_ -Pattern "// Only Unity's numbers" -Quiet)) } | ForEach-Object { $_.FullName }
$out = "$root\bin\blender"
if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory -Force "$out\files" | Out-Null
$unity = "$Game\Cities_Data\Managed\UnityEngine.dll"
$zip = "$Game\Cities_Data\Managed\ICSharpCode.SharpZipLib.dll"
Copy-Item $unity, $zip $out
& $csc /nologo /optimize+ /platform:x64 "/reference:$unity" "/reference:$zip" "/out:$out\Trip.exe" $pure "$PSScriptRoot\Trip.cs"
if ($LASTEXITCODE -ne 0) { throw 'The test did not build.' }
$with = @("$out\files", "$root\old\cities")
# The drawing tests make this list of what stands in the city.
if (Test-Path "$root\bin\bench\Haneda29.assets.bin") { $with += "$root\bin\bench\Haneda29.assets.bin" }
& "$out\Trip.exe" write $with
if ($LASTEXITCODE -ne 0) { throw 'The files were not written.' }
$ErrorActionPreference = 'Continue'
& $Blender -b --factory-startup --python "$PSScriptRoot\trip.py" -- "$out\files" *> "$out\blender.log"
$ErrorActionPreference = 'Stop'
Select-String -Path "$out\blender.log" -Pattern '^TRIP|Error|Traceback' | ForEach-Object { $_.Line } | Select-Object -First 20
if (-not (Select-String -Path "$out\blender.log" -Pattern '^TRIP done' -Quiet)) { throw "Blender did not get through. See $out\blender.log" }
& "$out\Trip.exe" read $with
exit $LASTEXITCODE
