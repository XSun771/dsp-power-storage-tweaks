param(
    [string]$Csc = $env:CSC_EXE
)

$ErrorActionPreference = "Stop"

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

$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$source = Join-Path $root "src\ConfigRules.cs"
$testSource = Join-Path $root "tests\ConfigRulesTests.cs"
$outDir = Join-Path $root "tests\bin"
$out = Join-Path $outDir "PowerStorageTweaks.ConfigRulesTests.exe"
New-Item -ItemType Directory -Force $outDir | Out-Null

$refs = @(
    (Join-Path $refDir "mscorlib.dll"),
    (Join-Path $refDir "System.dll"),
    (Join-Path $refDir "System.Core.dll")
)
$args = @("/nologo", "/target:exe", "/langversion:9.0", "/nostdlib+", "/out:$out")
foreach ($r in $refs) { $args += "/r:$r" }
$args += @($source, $testSource)

& $Csc @args
if ($LASTEXITCODE -ne 0) { throw "Test build failed with exit code $LASTEXITCODE" }

& $out
if ($LASTEXITCODE -ne 0) { throw "Tests failed with exit code $LASTEXITCODE" }
