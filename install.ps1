# Builds and tests, then copies the two files of the mod to the game's local mods folder. Close the game first.
# -WithTest adds a third file that tests the mod in the game when Ctrl + Shift + F7 is pressed, and the objects of the old city Haneda29 for a
# test in a new city. They are the player's own, so they are not in the project: -Old says where they are. The next install without -WithTest
# takes all of it away, and leaves the reports of the tests.
param([switch]$SkipTests, [switch]$WithTest, [string]$Old = "$PSScriptRoot\old\cities")
$ErrorActionPreference = 'Stop'
function Assert-Closed { if (Get-Process Cities -ErrorAction SilentlyContinue) { throw 'Close Cities: Skylines first. Nothing was installed.' } }
Assert-Closed
& "$PSScriptRoot\build.ps1"
if (-not $SkipTests) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\test.ps1"
    if ($LASTEXITCODE -ne 0) { throw 'The tests failed. Nothing was installed.' }
}
$source = Join-Path $PSScriptRoot 'bin\CS1_ProceduralObjects'
$target = Join-Path $env:LOCALAPPDATA 'Colossal Order\Cities_Skylines\Addons\Mods\CS1_ProceduralObjects'
# See Copy in src\ProceduralObjects\Mod.cs.
$shared = 'C:\Program Files (x86)\Steam\steamapps\workshop\content\255710\3863072916'
foreach ($file in 'ProceduralObjects.dll', 'CS1_ProceduralObjects.dll') {
    if ((Test-Path "$shared\$file") -and [Reflection.AssemblyName]::GetAssemblyName("$shared\$file").Version -eq [Reflection.AssemblyName]::GetAssemblyName("$source\$file").Version) {
        throw "$file from the Workshop has the same version, so the game would leave this one out. Nothing was installed."
    }
}
# The tests take a while, and the game may have been started since. It loads a mod again when its file changes.
Assert-Closed
New-Item -ItemType Directory -Force $target | Out-Null
# Without the big file the small one can do nothing, so the big one comes last.
foreach ($file in 'ProceduralObjects.dll', 'CS1_ProceduralObjects.dll') {
    Copy-Item "$source\$file" "$target\$file" -Force
    if ((Get-FileHash "$source\$file").Hash -ne (Get-FileHash "$target\$file").Hash) { throw "$target\$file differs from the build." }
}
$test = 'CS1_ProceduralObjects_Test.dll'
$reports = Join-Path $env:LOCALAPPDATA 'Colossal Order\Cities_Skylines\CS1_ProceduralObjects_Test'
$city = 'Haneda29.objects.bin', 'Haneda29.layers.bin', 'Haneda29.ground.bin'
if ($WithTest) {
    Copy-Item "$PSScriptRoot\bin\CS1_ProceduralObjects_Test\$test" "$target\$test" -Force
    $here = @($city | Where-Object { Test-Path "$Old\$_" })
    if ($here.Count -eq $city.Count) {
        New-Item -ItemType Directory -Force $reports | Out-Null
        foreach ($file in $city) { Copy-Item "$Old\$file" "$reports\$file" -Force }
    }
    else { Write-Output "The objects of Haneda29 are not in $Old, so the test only works in a city with objects." }
}
else { foreach ($file in @("$target\$test") + ($city | ForEach-Object { "$reports\$_" })) { if (Test-Path $file) { Remove-Item $file } } }
Write-Output "INSTALLED $target$(if ($WithTest) { ' with the test for the game' })"
