# Runs the checks that need no running game: first the mod's own logic, then the finished mod in the game's own code. Run build.ps1 first.
param([string]$Game = 'C:\Program Files (x86)\Steam\steamapps\common\Cities_Skylines')
$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v3.5\csc.exe'
New-Item -ItemType Directory -Force "$PSScriptRoot\bin" | Out-Null
# These files must stay free of Unity and the game. A few use Unity's points and colors, which are plain numbers and work without it.
$pure = Get-ChildItem "$PSScriptRoot\src\ProceduralObjects\*.cs" | Where-Object {
    -not (Select-String -Path $_ -Pattern '^using (ICities|ColossalFramework)|^\s*// Needs the game' -Quiet) -and
    (-not (Select-String -Path $_ -Pattern '^using UnityEngine' -Quiet) -or (Select-String -Path $_ -Pattern "// Only Unity's numbers" -Quiet)) } | ForEach-Object { $_.FullName }
$unity = "$Game\Cities_Data\Managed\UnityEngine.dll"
$zip = "$Game\Cities_Data\Managed\ICSharpCode.SharpZipLib.dll"
Copy-Item $unity, $zip "$PSScriptRoot\bin" -Force
& $csc /nologo /optimize+ /warn:4 /platform:x64 "/reference:$unity" "/reference:$zip" "/out:$PSScriptRoot\bin\Tests.exe" $pure (Get-ChildItem "$PSScriptRoot\tests\*.cs" | ForEach-Object { $_.FullName })
if ($LASTEXITCODE -ne 0) { throw 'The tests did not build.' }
# The three old cities are not in git. "python research\probe\cities.py --export old\cities" gets them again.
& "$PSScriptRoot\bin\Tests.exe" "$PSScriptRoot\old\cities" "$PSScriptRoot\bin\cities" $PSScriptRoot "$Game\Cities_Data"
$failed = $LASTEXITCODE
& "$PSScriptRoot\tests\game\game.ps1" -Game $Game
if ($LASTEXITCODE -ne 0) { $failed = 1 }
# The files for Blender go through the real one, when it is on the computer.
& powershell -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\tests\blender\blender.ps1" -Game $Game
if ($LASTEXITCODE -ne 0) { $failed = 1 }
# The tests that draw need Unity and take long. Whether they can still be built is known at once.
if (Test-Path 'C:\Program Files\Unity\Editor\Unity.exe') {
    & powershell -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\tests\bench\bench.ps1" -BuildOnly -Game $Game
    if ($LASTEXITCODE -ne 0) { $failed = 1 }
}
exit $failed
