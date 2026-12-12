# Network Expansion 3 - shell mod build script
#
# Builds NetworkExpansion3.dll against the game's own .NET 2.0 assemblies.
# The mod must be compiled with /nostdlib against Cities_Data\Managed, otherwise
# the DLL references members that do not exist in the game's Mono runtime.
#
# Usage:
#   powershell -ExecutionPolicy Bypass -File .\build.ps1
#   powershell -ExecutionPolicy Bypass -File .\build.ps1 -GameDir "D:\Steam\steamapps\common\Cities_Skylines"
#   powershell -ExecutionPolicy Bypass -File .\build.ps1 -CscPath "C:\path\to\csc.exe"

param(
    [string]$GameDir = 'C:\Program Files (x86)\Steam\steamapps\common\Cities_Skylines',
    [string]$CscPath = ''
)

$ErrorActionPreference = 'Stop'

$here    = Split-Path -Parent $MyInvocation.MyCommand.Path
$managed = Join-Path $GameDir 'Cities_Data\Managed'
if (-not (Test-Path $managed)) { throw "Game managed folder not found: $managed" }

if ([string]::IsNullOrEmpty($CscPath)) {
    $candidates = @(
        (Join-Path $env:ProgramFiles 'Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe'),
        (Join-Path $env:ProgramFiles 'Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\Roslyn\csc.exe'),
        (Join-Path $env:ProgramFiles 'Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe')
    )
    foreach ($c in $candidates) { if (Test-Path $c) { $CscPath = $c; break } }
}
if ([string]::IsNullOrEmpty($CscPath) -or -not (Test-Path $CscPath)) {
    throw 'csc.exe not found. Pass it explicitly with -CscPath "C:\...\csc.exe".'
}

$out = Join-Path $here 'bin\Release\NetworkExpansion3.dll'
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $out) | Out-Null

$refs = @(
    (Join-Path $managed 'mscorlib.dll'),
    (Join-Path $managed 'System.dll'),
    (Join-Path $managed 'System.Core.dll'),
    (Join-Path $managed 'Assembly-CSharp.dll'),
    (Join-Path $managed 'ICities.dll'),
    (Join-Path $managed 'ColossalManaged.dll'),
    (Join-Path $managed 'UnityEngine.dll'),
    (Join-Path $managed 'UnityEngine.UI.dll')
)

$cargs = @('/target:library', "/out:$out", '/nostdlib+', '/noconfig', '/platform:x64',
           '/optimize+', '/langversion:7.3', '/define:RELEASE')
foreach ($r in $refs) { $cargs += "/r:$r" }
$cargs += (Get-ChildItem $here -Filter *.cs | ForEach-Object { $_.FullName })

& $CscPath @cargs
if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE" }

Write-Host ("Built: " + $out)
Write-Host 'To install: copy NetworkExpansion3.dll and brand.txt into'
Write-Host '  %LOCALAPPDATA%\Colossal Order\Cities_Skylines\Addons\Mods\NetworkExpansion3\'
