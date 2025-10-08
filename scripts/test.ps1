# test.ps1 - Run tests with comprehensive logging
# Usage: .\scripts\test.ps1 [-Configuration Release] [-Filter "TestName"]

param(
    [string]$Configuration = "Debug",
    [string]$Filter = "",
    [switch]$Verbose
)

$ErrorActionPreference = "Continue"
$timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
$logDir = Join-Path $PSScriptRoot "..\logs"
$testLog = Join-Path $logDir "test.log"
$sessionLog = Join-Path $logDir "session-$timestamp.log"
$errorLog = Join-Path $logDir "errors.log"

# Ensure logs directory exists
if (-not (Test-Path $logDir)) {
    New-Item -ItemType Directory -Path $logDir -Force | Out-Null
}

# Start logging
$separator = "`n" + ("=" * 80) + "`n"
$header = @"
$separator
TEST LOG - $timestamp
Configuration: $Configuration
Filter: $(if ($Filter) { $Filter } else { "All Tests" })
$separator
"@

Write-Host $header -ForegroundColor Cyan
$header | Out-File $testLog -Encoding UTF8
$header | Out-File $sessionLog -Encoding UTF8

try {
    # Navigate to solution directory
    $solutionDir = Split-Path $PSScriptRoot -Parent
    Set-Location $solutionDir
    
    Write-Host "Working Directory: $solutionDir" -ForegroundColor Yellow
    "Working Directory: $solutionDir" | Out-File $testLog -Append -Encoding UTF8
    
    # Build test command
    $verbosityFlag = if ($Verbose) { "--verbosity detailed" } else { "--verbosity normal" }
    $filterFlag = if ($Filter) { "--filter `"$Filter`"" } else { "" }
    $testCmd = "dotnet test --configuration $Configuration --no-build $verbosityFlag $filterFlag"
    
    Write-Host "`nRunning tests..." -ForegroundColor Yellow
    Write-Host "Command: $testCmd" -ForegroundColor Gray
    "`nRunning tests..." | Out-File $testLog -Append -Encoding UTF8
    "Command: $testCmd" | Out-File $testLog -Append -Encoding UTF8
    
    # Run tests
    $testOutput = Invoke-Expression "$testCmd 2>&1"
    $testOutput | Out-File $testLog -Append -Encoding UTF8
    $testOutput | Out-File $sessionLog -Append -Encoding UTF8
    
    # Parse test results
    $passed = ($testOutput | Select-String "Passed!" | Measure-Object).Count
    $failed = ($testOutput | Select-String "Failed!" | Measure-Object).Count
    $skipped = ($testOutput | Select-String "Skipped!" | Measure-Object).Count
    
    # Extract failures
    $failures = $testOutput | Where-Object { $_ -match "Failed|Error" }
    
    # Display summary
    $summary = @"
$separator
TEST SUMMARY
Configuration: $Configuration
Exit Code: $LASTEXITCODE
Passed: $passed
Failed: $failed
Skipped: $skipped
$separator
"@
    
    Write-Host $summary -ForegroundColor $(if ($LASTEXITCODE -eq 0) { "Green" } else { "Red" })
    $summary | Out-File $testLog -Append -Encoding UTF8
    $summary | Out-File $sessionLog -Append -Encoding UTF8
    
    if ($failures.Count -gt 0) {
        Write-Host "`nFAILURES FOUND:" -ForegroundColor Red
        "`nTEST FAILURES - $timestamp" | Out-File $errorLog -Append -Encoding UTF8
        $failures | ForEach-Object {
            Write-Host $_ -ForegroundColor Red
            $_ | Out-File $errorLog -Append -Encoding UTF8
        }
    }
    
    # Success message
    if ($LASTEXITCODE -eq 0) {
        Write-Host "`n✓ All tests passed!" -ForegroundColor Green
        "`n✓ All tests passed!" | Out-File $testLog -Append -Encoding UTF8
    } else {
        Write-Host "`n✗ Tests failed!" -ForegroundColor Red
        "`n✗ Tests failed!" | Out-File $testLog -Append -Encoding UTF8
    }
    
    Write-Host "`nLogs saved to:" -ForegroundColor Cyan
    Write-Host "  - $testLog" -ForegroundColor Gray
    Write-Host "  - $sessionLog" -ForegroundColor Gray
    if ($failures.Count -gt 0) {
        Write-Host "  - $errorLog" -ForegroundColor Gray
    }
    
} catch {
    $errorMessage = @"
$separator
EXCEPTION OCCURRED
$($_.Exception.Message)
$($_.ScriptStackTrace)
$separator
"@
    Write-Host $errorMessage -ForegroundColor Red
    $errorMessage | Out-File $testLog -Append -Encoding UTF8
    $errorMessage | Out-File $errorLog -Append -Encoding UTF8
    exit 1
}

exit $LASTEXITCODE
