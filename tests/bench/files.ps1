# Makes what the tests in Unity need from the game: its shaders, and with -Cities a list of what two old cities are made of and where it is in
# the packages from the Workshop. Everything ends in bin\bench, and is only made again after a change.
param([switch]$Cities, [string]$Game = 'C:\Program Files (x86)\Steam\steamapps\common\Cities_Skylines')
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..\..").Path
$bin = "$root\bin\bench"
New-Item -ItemType Directory -Force $bin | Out-Null

function Test-Old($made, $from) {
    $file = Get-Item $made -ErrorAction SilentlyContinue
    return -not $file -or @(Get-Item $from | Where-Object { $_.LastWriteTime -gt $file.LastWriteTime }).Count -gt 0
}

if (Test-Old "$bin\gameshaders" "$Game\Cities_Data\resources.assets", "$PSScriptRoot\shaders.py") {
    python -I "$PSScriptRoot\shaders.py" "$Game\Cities_Data\resources.assets" "$bin\gameshaders" "$root\..\CS1_Visuals\assets\cs1_visuals"
    if ($LASTEXITCODE -ne 0) { throw 'The shaders of the game could not be read.' }
}
if (-not $Cities) { return }
# Packages come and go, and Steam changes the date of its folder when they do. test.ps1 makes Tests.exe.
$workshop = Join-Path (Split-Path (Split-Path $Game)) 'workshop\content\255710'
foreach ($city in 'Haneda29', 'Coop-Bird') {
    if (-not (Test-Old "$bin\$city.assets.bin" "$PSScriptRoot\packages.py", $workshop)) { continue }
    & "$root\bin\Tests.exe" names "$root\old\cities\$city.objects.bin" "$bin\$city.names.txt"
    if ($LASTEXITCODE -ne 0) { throw 'The names of the assets could not be read.' }
    Write-Output $city
    python -I "$PSScriptRoot\packages.py" "$bin\$city.names.txt" "$bin\$city.assets.bin"
    if ($LASTEXITCODE -ne 0) { throw 'The packages could not be read.' }
}
