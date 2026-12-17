[CmdletBinding()]
param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$solutionPath = Join-Path $repoRoot "MyTimer.sln"
$testExe = Join-Path $repoRoot "tests\MyTimer.Tests\bin\$Configuration\net8.0\MyTimer.Tests.exe"

if (-not $SkipBuild) {
    Write-Host "==> Building MyTimer.sln ($Configuration, warnings as errors)..." -ForegroundColor Cyan
    & dotnet build $solutionPath -c $Configuration -p:TreatWarningsAsErrors=true
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Build failed with exit code $LASTEXITCODE."
        exit $LASTEXITCODE
    }
}

if (-not (Test-Path $testExe)) {
    Write-Error "Test binary not found at '$testExe'. Run without -SkipBuild first."
    exit 1
}

Write-Host "==> Running MyTimer.Tests ($Configuration)..." -ForegroundColor Cyan
& $testExe
if ($LASTEXITCODE -ne 0) {
    Write-Error "Tests failed with exit code $LASTEXITCODE."
    exit $LASTEXITCODE
}

Write-Host "==> Verification passed." -ForegroundColor Green
exit 0
