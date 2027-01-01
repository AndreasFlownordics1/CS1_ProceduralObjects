# Draws with the game's own shaders in the Unity 5.6.7 editor, without the game. The game's files are only read, and everything made from them stays in bin.
# -Test picks one class in this folder. It writes test.txt and its pictures in bin\bench\project\Out. -BuildOnly tells in a second whether it can be built.
param([switch]$BuildOnly, [string]$Test = 'SurfaceTest', [string]$Unity = 'C:\Program Files\Unity\Editor\Unity.exe', [int]$Seconds = 240,
    [string]$Game = 'C:\Program Files (x86)\Steam\steamapps\common\Cities_Skylines')
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..\..").Path
$bin = "$root\bin\bench"
$project = "$bin\project"
New-Item -ItemType Directory -Force "$project\Assets\Editor", "$project\Out" | Out-Null

# A mistake in the code is found here in a second, and not after Unity has started.
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v3.5\csc.exe'
$editor = Join-Path (Split-Path $Unity) 'Data\Managed'
# The mod's own files that need Unity but not the game.
$files = @(Get-ChildItem "$PSScriptRoot\*.cs") + @(Get-ChildItem "$root\src\ProceduralObjects\*.cs" | Where-Object { -not (Select-String -Path $_ -Pattern '^using (ICities|ColossalFramework)|^\s*// Needs the game' -Quiet) })
$zip = "$Game\Cities_Data\Managed\ICSharpCode.SharpZipLib.dll"
& $csc /nologo /target:library /define:UNITY_EDITOR /nowarn:1701,0649,0169 "/reference:$zip" "/reference:$editor\UnityEngine.dll" "/reference:$editor\UnityEditor.dll" "/out:$bin\Check.dll" $files.FullName
if ($LASTEXITCODE -ne 0) { throw 'The test did not build.' }
if ($BuildOnly) { Write-Output 'The test that draws can be built.'; exit 0 }
& "$root\..\CS1_Visuals\tests\room.ps1" -Needs 3
# What a real city is made of is only needed by some.
& "$PSScriptRoot\files.ps1" -Cities:($Test -match 'City|Decal') -Game $Game
Copy-Item "$bin\gameshaders" $project -Force
Remove-Item "$project\Assets\Editor\*.cs" -ErrorAction SilentlyContinue
Copy-Item (@($files.FullName) + $zip + "$PSScriptRoot\Floor.shader") "$project\Assets\Editor" -Force

Remove-Item "$project\test.txt", "$project\Out\*.png" -ErrorAction SilentlyContinue
$process = Start-Process $Unity -ArgumentList "-batchmode -projectPath `"$project`" -executeMethod Bench.$Test.Run -logFile `"$project\test.log`"" -PassThru
$null = $process.Handle
if (-not $process.WaitForExit($Seconds * 1000)) { $process.Kill(); throw 'Unity took too long and was stopped.' }
if (-not (Test-Path "$project\test.txt")) {
    Select-String -Path "$project\test.log" -Pattern 'error CS|Exception|license' | ForEach-Object { $_.Line } | Select-Object -Unique -First 20
    throw "No result. See $project\test.log"
}
Get-Content "$project\test.txt" -Encoding utf8
exit $process.ExitCode
