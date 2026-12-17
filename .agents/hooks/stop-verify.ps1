$ErrorActionPreference = "SilentlyContinue"

try {
    $rawInput = [Console]::In.ReadToEnd()
    if ([string]::IsNullOrWhiteSpace($rawInput)) {
        Write-Output "{}"
        exit 0
    }

    $payload = $rawInput | ConvertFrom-Json

    # Never loop when a Stop continuation already ran, or on non-normal termination.
    if ($payload.continuationActive -eq $true -or $payload.terminationReason -ne "NO_TOOL_CALL") {
        Write-Output "{}"
        exit 0
    }

    $repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
    if ($payload.cwd -and (Test-Path $payload.cwd)) {
        $repoRoot = $payload.cwd
    }

    $statusLines = & git -C $repoRoot status --porcelain 2>$null
    if (-not $statusLines) {
        Write-Output "{}"
        exit 0
    }

    $changedSourceFiles = @()
    foreach ($line in $statusLines) {
        if ($line.Length -lt 4) { continue }
        $relPath = $line.Substring(3).Trim().Trim('"')
        if ($relPath -match ' -> ') {
            $relPath = ($relPath -split ' -> ')[-1].Trim().Trim('"')
        }
        if ($relPath -match '^(src|tests)/.*\.(cs|xaml|csproj)$') {
            $fullPath = Join-Path $repoRoot $relPath
            if (Test-Path $fullPath) {
                $changedSourceFiles += Get-Item $fullPath
            }
        }
    }

    if ($changedSourceFiles.Count -eq 0) {
        Write-Output "{}"
        exit 0
    }

    $newestSourceUtc = ($changedSourceFiles | Measure-Object -Property LastWriteTimeUtc -Maximum).Maximum

    $appDll = Join-Path $repoRoot "src\MyTimer.App\bin\Release\net8.0-windows\MyTimer.dll"
    $testExe = Join-Path $repoRoot "tests\MyTimer.Tests\bin\Release\net8.0\MyTimer.Tests.exe"

    $needsVerify = $false
    if (-not (Test-Path $appDll) -or -not (Test-Path $testExe)) {
        $needsVerify = $true
    }
    else {
        $appTime = (Get-Item $appDll).LastWriteTimeUtc
        $testTime = (Get-Item $testExe).LastWriteTimeUtc
        if ($appTime -lt $newestSourceUtc -or $testTime -lt $newestSourceUtc) {
            $needsVerify = $true
        }
    }

    if ($needsVerify) {
        $result = @{
            decision = "continue"
            reason   = "Modified source files under src/ or tests/ are newer than the Release build. Run .\scripts\verify.ps1 to confirm zero-warning build and passing tests before finishing."
        } | ConvertTo-Json -Compress
        Write-Output $result
        exit 0
    }

    Write-Output "{}"
    exit 0
}
catch {
    Write-Output "{}"
    exit 0
}
