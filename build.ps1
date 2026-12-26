param(
    [string]$GameDir = $env:DSP_GAME_DIR,
    [string]$Csc = $env:CSC_EXE
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($GameDir)) {
    throw "GameDir is required. Pass -GameDir or set DSP_GAME_DIR to the Dyson Sphere Program folder."
}
if (-not (Test-Path -LiteralPath $GameDir)) {
    throw "GameDir not found: $GameDir"
}

if ([string]::IsNullOrWhiteSpace($Csc)) {
    $cmd = Get-Command csc.exe -ErrorAction SilentlyContinue
    if ($cmd) { $Csc = $cmd.Source }
}
if ([string]::IsNullOrWhiteSpace($Csc) -or -not (Test-Path -LiteralPath $Csc)) {
    throw "A C# 9-capable csc.exe is required. Pass -Csc or set CSC_EXE."
}

$refDir = Join-Path ${env:ProgramFiles(x86)} "Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
if (-not (Test-Path -LiteralPath (Join-Path $refDir "mscorlib.dll"))) {
    throw ".NET Framework 4.8 reference assemblies not found: $refDir"
}

$refs = @(
    (Join-Path $refDir "mscorlib.dll"),
    (Join-Path $refDir "System.dll"),
    (Join-Path $refDir "System.Core.dll"),
    (Join-Path $refDir "System.Xml.dll"),
    (Join-Path $refDir "System.Xml.Linq.dll"),
    (Join-Path $GameDir "DSPGAME_Data\Managed\netstandard.dll"),
    (Join-Path $GameDir "DSPGAME_Data\Managed\UnityEngine.dll"),
    (Join-Path $GameDir "BepInEx\core\BepInEx.dll"),
    (Join-Path $GameDir "BepInEx\core\0Harmony.dll"),
    (Join-Path $GameDir "DSPGAME_Data\Managed\Assembly-CSharp.dll"),
    (Join-Path $GameDir "DSPGAME_Data\Managed\UnityEngine.CoreModule.dll")
)

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$sourceRoot = Join-Path $root "src"
$out = Join-Path $root "bin\PowerStorageTweaks.dll"
New-Item -ItemType Directory -Force (Split-Path -Parent $out) | Out-Null

$files = Get-ChildItem -LiteralPath $sourceRoot -Recurse -Filter *.cs |
    Where-Object { $_.FullName -notmatch "\\bin\\|\\obj\\" } |
    ForEach-Object { $_.FullName }

$cargs = @("/nologo", "/target:library", "/langversion:9.0", "/nostdlib+", "/out:$out", "/deterministic")
foreach ($r in $refs) { $cargs += "/r:$r" }
$cargs += $files

& $Csc @cargs
if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE" }
Write-Host "Built: $out"
