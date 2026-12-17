[CmdletBinding()]
param(
    [switch]$SelfContained
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$appProject = Join-Path $repoRoot "src\MyTimer.App\MyTimer.App.csproj"
$outputDir = Join-Path $repoRoot "dist"

Write-Host "==> Running verification before publish..." -ForegroundColor Cyan
& (Join-Path $PSScriptRoot "verify.ps1") -Configuration Release
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

if (Test-Path $outputDir) {
    Remove-Item $outputDir -Recurse -Force
}

$selfContainedFlag = if ($SelfContained) { "true" } else { "false" }
Write-Host "==> Publishing single-file Windows executable (SelfContained=$selfContainedFlag)..." -ForegroundColor Cyan

& dotnet publish $appProject `
    -c Release `
    -r win-x64 `
    --self-contained $selfContainedFlag `
    -p:PublishSingleFile=true `
    -p:EnableCompressionInSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    -o $outputDir

if ($LASTEXITCODE -ne 0) {
    Write-Error "Publish failed with exit code $LASTEXITCODE."
    exit $LASTEXITCODE
}

$exePath = Join-Path $outputDir "MyTimer.exe"
$exeInfo = Get-Item $exePath
$sizeMb = [Math]::Round($exeInfo.Length / 1MB, 2)
Write-Host "==> Published: $exePath ($sizeMb MB)" -ForegroundColor Green
exit 0
