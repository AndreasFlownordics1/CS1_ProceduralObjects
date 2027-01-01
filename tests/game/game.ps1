# Lets the finished mod work in the game's own code, with the three old cities and with everything that can go wrong. The game is only read
# and never started. Run build.ps1 and the tests in test.ps1 first.
# It runs in the Mono that comes with the Unity editor, because that is what the game itself uses. Unity's native part is not there. A copy
# of UnityEngine.dll asks LittleUnity.cs instead.
param(
    [string]$Game = 'C:\Program Files (x86)\Steam\steamapps\common\Cities_Skylines',
    [string]$Unity = 'C:\Program Files\Unity\Editor\Data',
    # A folder with Move It. It is looked for where Steam puts it, and then in old\moveit.
    [string]$MoveIt = '',
    [string[]]$Parts = @('Lost', 'Modes', 'Switches', 'Backup', 'TestFile', 'OldMod', 'FilesOfOldMod', 'OtherMods', 'OtherModsBesideOldMod', 'SelectInstead', 'MoveIt', 'MoveItFromWorkshop', 'ManyInMoveIt', 'MoveItBesideOldMod', 'TurnedOff', 'NewCity', 'BesideWorkshop') + (Get-ChildItem "$PSScriptRoot\..\..\old\cities\*.objects.bin" -ErrorAction SilentlyContinue | ForEach-Object { $_.Name -replace '\.objects\.bin$', '' })
)
$ErrorActionPreference = 'Stop'
$mono = "$Unity\Mono\bin\mono.exe"
if (-not (Test-Path $mono)) { Write-Output 'Unity is not installed here, so the mod was not tried in the code of the game.'; exit 0 }
$root = Split-Path (Split-Path $PSScriptRoot)
$managed = "$Game\Cities_Data\Managed"
$mod = "$root\bin\CS1_ProceduralObjects\CS1_ProceduralObjects.dll"
$out = "$root\bin\game"
$quiet = "$out\quiet"
New-Item -ItemType Directory -Force $quiet | Out-Null
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v3.5\csc.exe'

$quieter = "$PSScriptRoot\Quiet.cs"
$copy = Get-Item "$quiet\UnityEngine.dll" -ErrorAction SilentlyContinue
if (-not $copy -or $copy.LastWriteTime -lt (Get-Item $quieter).LastWriteTime -or $copy.LastWriteTime -lt (Get-Item "$managed\UnityEngine.dll").LastWriteTime) {
    Copy-Item "$Unity\Managed\Mono.Cecil.dll" $out -Force
    & $csc /nologo /optimize+ /warn:4 "/reference:$out\Mono.Cecil.dll" "/out:$out\Quiet.exe" $quieter
    if ($LASTEXITCODE -ne 0) { throw 'Quiet.cs did not build.' }
    & "$out\Quiet.exe" "$managed\UnityEngine.dll" "$quiet\UnityEngine.dll"
    if ($LASTEXITCODE -ne 0) { throw 'There is no quiet copy of Unity.' }
}

$refs = @("/reference:$quiet\UnityEngine.dll") + ('ICities', 'ColossalManaged', 'Assembly-CSharp' | ForEach-Object { "/reference:$managed\$_.dll" })
& $csc /nologo /optimize+ /warn:4 /target:library $refs "/out:$out\AnotherMod.dll" "$PSScriptRoot\AnotherMod.cs"
if ($LASTEXITCODE -ne 0) { throw 'The other mod did not build.' }
New-Item -ItemType Directory -Force "$out\names" | Out-Null
& $csc /nologo /optimize+ /warn:4 /target:library $refs "/out:$out\names\MoveIt.dll" "$PSScriptRoot\NamesOfMoveIt.cs"
if ($LASTEXITCODE -ne 0) { throw 'The file with the names of Move It did not build.' }

# The old mod and Move It are used as they are, and only read.
$workshop = Join-Path (Split-Path (Split-Path $Game)) 'workshop\content\255710'
if (-not (Test-Path "$root\old\mod\ProceduralObjects.dll")) { $Parts = $Parts | Where-Object { $_ -notlike '*OldMod' }; Write-Output 'The old mod is not here, so nothing was tried beside it.' }
if (-not (Test-Path "$workshop\3863072916\CS1_ProceduralObjects.dll")) { $Parts = $Parts | Where-Object { $_ -ne 'BesideWorkshop' }; Write-Output 'The mod is not here from the Workshop, so nothing was tried beside that copy.' }
if (-not $MoveIt) { $MoveIt = @("$workshop\1619685021", "$root\old\moveit") | Where-Object { Test-Path "$_\MoveIt.dll" } | Select-Object -First 1 }
$with = @("/reference:$MoveIt\MoveIt.dll", "/reference:$MoveIt\MoveItIntegration.dll", '/define:MOVEIT')
if (-not $MoveIt -or -not (Test-Path "$MoveIt\MoveIt.dll")) { $with = @(); $Parts = $Parts | Where-Object { $_ -notlike '*MoveIt*' }; Write-Output 'Move It is not here, so nothing was tried beside it.' }

$sources = @(Get-ChildItem "$PSScriptRoot\*.cs" -Exclude 'Quiet.cs', 'AnotherMod.cs', 'NamesOfMoveIt.cs' | ForEach-Object { $_.FullName }) + "$root\tests\ingame\OldCity.cs" + "$root\tests\ingame\TheOldMod.cs"
& $csc /nologo /optimize+ /debug:pdbonly /warn:4 /platform:x64 $refs $with "/reference:$mod" "/out:$out\GameTests.exe" $sources
if ($LASTEXITCODE -ne 0) { throw 'The tests did not build.' }

# Each part is a game of its own, so they can run at the same time.
$env:MONO_PATH = "$quiet;$managed"
$running = foreach ($part in $Parts) {
    $log = "$out\$part.txt"
    [pscustomobject]@{ Part = $part; Log = $log; Process = Start-Process $mono -ArgumentList '--debug', "`"$out\GameTests.exe`"", $part, "`"$root`"", "`"$workshop`"", "`"$MoveIt`"" -NoNewWindow -PassThru -RedirectStandardOutput $log -RedirectStandardError "$out\$part.errors.txt" }
}
# Without this, the exit code is lost when a process ends early.
$running | ForEach-Object { $null = $_.Process.Handle }
$failed = 0
foreach ($r in $running) {
    if (-not $r.Process.WaitForExit(100000)) { $r.Process.Kill(); $failed++; "FAILED: $($r.Part) did not come to an end" }
    elseif ($r.Process.ExitCode -ne 0) { $failed++ }
    # Mono complains there about mods that only some of the parts need.
    if ($r.Process.ExitCode -eq 0) { Get-Content $r.Log | Where-Object { $_ -match '^(  \S|    \[CS1|\S+: \d+ checks)' } } else { Get-Content $r.Log, "$out\$($r.Part).errors.txt" }
}
exit $failed
