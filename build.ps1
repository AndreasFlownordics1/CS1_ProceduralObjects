# Builds the mod with the .NET 3.5 compiler in Windows, against the game's own assemblies. It is two files: the mod itself, and a small one
# with the names that Move It and Find It look for. research/findings.md says why, under "Two files".
# The test in the game (tests\ingame) is a third file, in a folder of its own. It is only for this computer.
# -ToShare builds the two files with the versions for the Workshop, in bin\share\Content.
param([string]$Game = 'C:\Program Files (x86)\Steam\steamapps\common\Cities_Skylines', [switch]$ToShare)
$ErrorActionPreference = 'Stop'
$managed = Join-Path $Game 'Cities_Data\Managed'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v3.5\csc.exe'
$refs = 'mscorlib', 'System', 'System.Core', 'System.Xml', 'UnityEngine', 'ICSharpCode.SharpZipLib', 'ICities', 'ColossalManaged', 'Assembly-CSharp', 'Assembly-CSharp-firstpass' |
    ForEach-Object { "/reference:$managed\$_.dll" }
$out = Join-Path $PSScriptRoot 'bin\CS1_ProceduralObjects'
$test = Join-Path $PSScriptRoot 'bin\CS1_ProceduralObjects_Test'
if ($ToShare) { $out = Join-Path $PSScriptRoot 'bin\share\Content'; $refs = @($refs) + '/define:WORKSHOP' }
New-Item -ItemType Directory -Force $out | Out-Null
function Build($file, $source, $more) {
    & $csc /nologo /noconfig /nostdlib /target:library /optimize+ /warn:4 $refs $more "/out:$file" "$PSScriptRoot\$source\*.cs"
    if ($LASTEXITCODE -ne 0) { throw "$file did not build, exit code $LASTEXITCODE" }
}
Build "$out\CS1_ProceduralObjects.dll" 'src\ProceduralObjects' @()
Build "$out\ProceduralObjects.dll" 'src\Names' @("/reference:$out\CS1_ProceduralObjects.dll")
if ($ToShare -or -not (Test-Path "$PSScriptRoot\tests\ingame")) { Get-ChildItem $out -Filter *.dll | Select-Object Name, Length; return }
New-Item -ItemType Directory -Force $test | Out-Null
Build "$test\CS1_ProceduralObjects_Test.dll" 'tests\ingame' @("/reference:$out\CS1_ProceduralObjects.dll")
Get-ChildItem $out, $test -Filter *.dll | Select-Object Name, Length
