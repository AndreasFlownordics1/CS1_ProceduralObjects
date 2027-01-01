# Runs the finished mod in the game's own interface in the Unity 5.6.7 editor, without the game. The interface is read from the game's
# files and runs on the game's own code. The tests have a mouse of their own and save pictures in bin\stage\<test>-<screen>\Out.
# -Tests are classes in this folder. Everything from the game is only read, and stays in bin.
# -From is a folder with a copy of src and tests. Then the code can be changed while a long row of tests runs on the copy.
param([string]$Tests = 'WindowTest', [string]$Screens = '3840x1933 1920x1080', [string]$Unity = 'C:\Program Files\Unity\Editor\Unity.exe', [int]$Seconds = 170, [string]$From = '',
    [string]$Game = 'C:\Program Files (x86)\Steam\steamapps\common\Cities_Skylines')
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..\..").Path
$many = @($Tests -split ' ').Count * @($Screens -split ' ').Count
& "$root\..\CS1_Visuals\tests\room.ps1" -Needs (3 * [Math]::Min(2, $many))
$managed = "$Game\Cities_Data\Managed"
$editor = Join-Path (Split-Path $Unity) 'Data\Managed'
$code = "$root\bin\stage\code"
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v3.5\csc.exe'
New-Item -ItemType Directory -Force $code | Out-Null

# The copy of the game's code is only made again after a change. A new file makes Unity import it again.
$made = Get-Item "$code\CitiesGame.dll" -ErrorAction SilentlyContinue
if (-not $made -or (Get-Item "$PSScriptRoot\Patch.cs", "$managed\Assembly-CSharp.dll" | Where-Object { $_.LastWriteTime -gt $made.LastWriteTime })) {
    Copy-Item "$editor\Mono.Cecil.dll" $code -Force
    & $csc /nologo /warn:4 "/reference:$code\Mono.Cecil.dll" "/out:$code\Patch.exe" "$PSScriptRoot\Patch.cs"
    if ($LASTEXITCODE -ne 0) { throw 'Patch.cs did not build.' }
    & "$code\Patch.exe" $managed $code
    if ($LASTEXITCODE -ne 0) { throw 'The game''s code could not be copied.' }
    Copy-Item "$managed\ICities.dll", "$managed\ICSharpCode.SharpZipLib.dll", "$managed\PopsApiWrapper.dll" $code -Force
}
$libraries = 'CitiesGame.dll', 'CitiesGame-firstpass.dll', 'ColossalManaged.dll', 'ICities.dll', 'ICSharpCode.SharpZipLib.dll', 'PopsApiWrapper.dll'
$from = if ($From) { (Resolve-Path $From).Path } else { $root }
$mod = Get-ChildItem "$from\src\ProceduralObjects\*.cs"
# Drawing with the game's own shaders is shared with the other bench, and the test for the game is tried here first.
& "$root\tests\bench\files.ps1" -Cities:($Tests -match 'City|Run|Panel|Things|Many|Choice|Looks|Paint|Ruler|Moves|Text|Corners|Lay|Outline|Shelf|Blender|Share|Api|Maker') -Game $Game
$own = @(Get-ChildItem "$from\tests\stage\*.cs" -Exclude Patch.cs) + @(Get-Item "$from\tests\bench\Stage.cs", "$from\tests\bench\Packages.cs", "$from\tests\game\Numbers.cs", "$from\tests\ingame\*.cs")

# A mistake in the code is found here in a second, and not after Unity has started.
$references = @($libraries[0..4] | ForEach-Object { "/reference:$code\$_" }) + "/reference:$editor\UnityEngine.dll" + "/reference:$editor\UnityEditor.dll"
& $csc /nologo /target:library /define:UNITY_EDITOR /nowarn:1701,0649,0169 $references "/out:$code\Check.dll" $mod.FullName $own.FullName
if ($LASTEXITCODE -ne 0) { throw 'The test did not build.' }

$runs = @()
foreach ($test in $Tests -split ' ') { foreach ($screen in $Screens -split ' ') {
    $project = "$root\bin\stage\$test-$screen"
    New-Item -ItemType Directory -Force "$project\Assets\Mod", "$project\Assets\Bench", "$project\Assets\Plugins", "$project\Assets\Fonts", "$project\Files\Locale", "$project\Out" | Out-Null
    if (-not (Test-Path "$project\Assets\Fonts\OpenSans.ttf")) {
        python -I "$PSScriptRoot\fonts.py" $Game "$project\Assets\Fonts"
        if ($LASTEXITCODE -ne 0) { throw 'The game''s fonts were not found.' }
    }
    # The mod uses all of .NET, as the game does. Unity's own choice for a new project is a smaller part of it.
    if (-not (Test-Path "$project\ProjectSettings\ProjectSettings.asset")) {
        New-Item -ItemType Directory -Force "$project\ProjectSettings" | Out-Null
        Set-Content "$project\ProjectSettings\ProjectSettings.asset" -Encoding ascii '%YAML 1.1', '%TAG !u! tag:unity3d.com,2011:', '--- !u!129 &1', 'PlayerSettings:', '  serializedVersion: 11',
            '  companyName: Test', '  productName: Test', '  m_ActiveColorSpace: 1', '  runInBackground: 1', '  apiCompatibilityLevelPerPlatform:', '    Standalone: 1', '  apiCompatibilityLevel: 1'
    }
    Copy-Item ($libraries | ForEach-Object { "$code\$_" }) "$project\Assets\Plugins" -Force
    Copy-Item "$Game\Files\Locale\en.locale" "$project\Files\Locale" -Force
    Copy-Item "$root\bin\bench\gameshaders" $project -Force
    # A file that has been given another name must not stay behind.
    Remove-Item "$project\Assets\Mod\*.cs", "$project\Assets\Bench\*.cs" -ErrorAction SilentlyContinue
    Copy-Item $mod.FullName "$project\Assets\Mod" -Force
    Copy-Item ($own.FullName + (Get-ChildItem "$from\tests\stage\*.shader", "$from\tests\bench\*.shader").FullName) "$project\Assets\Bench" -Force
    Set-Content "$project\setup.txt" $screen, $Game, $test, $root -Encoding utf8
    # The game's own settings from the last run, kept in the project. The test starts as a new player.
    Remove-Item "$project\test.txt", "$project\Out\*.png", "$project\Data" -Recurse -ErrorAction SilentlyContinue
    # Two at a time, so they do not take the memory from others who work on this PC.
    while (@($runs | Where-Object { -not $_.Process.HasExited }).Count -ge 2) { Start-Sleep -Milliseconds 300 }
    $process = Start-Process $Unity -ArgumentList "-batchmode -projectPath `"$project`" -executeMethod Bench.PlayTest.Run -logFile `"$project\test.log`"" -PassThru
    # Windows only remembers how it ended for those who hold on to it.
    $null = $process.Handle
    $runs += [pscustomobject]@{ Name = "$test $screen"; Project = $project; Process = $process; Since = Get-Date }
} }
$bad = 0
foreach ($run in $runs) {
    $left = $Seconds - ((Get-Date) - $run.Since).TotalSeconds
    if (-not $run.Process.WaitForExit([int](1000 * [Math]::Max(1, $left)))) { $run.Process.Kill(); Write-Output "$($run.Name): Unity took too long and was stopped."; $bad++; continue }
    if (-not (Test-Path "$($run.Project)\test.txt")) {
        Write-Output "$($run.Name): no result, see $($run.Project)\test.log"
        Select-String -Path "$($run.Project)\test.log" -Pattern 'error CS|Exception|license' | ForEach-Object { $_.Line } | Select-Object -Unique -First 20
        $bad++; continue
    }
    Write-Output "== $($run.Name)"
    Get-Content "$($run.Project)\test.txt" -Encoding utf8
    if ($run.Process.ExitCode -ne 0) { $bad++ }
}
exit $bad
