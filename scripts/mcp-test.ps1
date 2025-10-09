#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Test runner for MS Access MCP Server with comprehensive reporting.

.DESCRIPTION
    Production-ready test script that runs tests with detailed reporting.

.PARAMETER Configuration
    Build configuration (Debug or Release). Default: Debug

.PARAMETER Filter
    Filter tests by name pattern

.PARAMETER Category
    Filter tests by category

.PARAMETER Verbose
    Enable verbose test output

.PARAMETER NoBuild
    Skip build before testing

.EXAMPLE
    .\scripts\mcp-test.ps1
    Run all tests

.EXAMPLE
    .\scripts\mcp-test.ps1 -Filter "DDL*" -Verbose
    Run DDL tests with verbose output

.NOTES
    Logs are saved to logs/test.log and logs/session-*.log
#>

param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug",
    [string]$Filter = "",
    [string]$Category = "",
    [switch]$Verbose,
    [switch]$NoBuild
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Continue"

# Refresh environment variables to pick up dotnet and other tools
$env:Path = [System.Environment]::GetEnvironmentVariable("Path","Machine") + ";" + [System.Environment]::GetEnvironmentVariable("Path","User")

$timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
$solutionDir = Split-Path $PSScriptRoot -Parent
$logDir = Join-Path $solutionDir "logs"
$testLog = Join-Path $logDir "test.log"
$sessionLog = Join-Path $logDir "session-$timestamp.log"
$errorLog = Join-Path $logDir "errors.log"

# Ensure logs directory exists
if (-not (Test-Path $logDir)) {
    New-Item -ItemType Directory -Path $logDir -Force | Out-Null
}

# Start logging
$separator = "`n" + ("=" * 80) + "`n"
$filterDesc = if ($Filter) { $Filter } elseif ($Category) { "Category: $Category" } else { "All Tests" }
$header = @"
$separator
MCP SERVER TEST SUITE - $timestamp
Configuration: $Configuration
Filter: $filterDesc
Verbose: $Verbose
$separator
"@

Write-Host $header -ForegroundColor Cyan
$header | Out-File $testLog -Encoding UTF8
$header | Out-File $sessionLog -Encoding UTF8

Set-Location $solutionDir

try {
    $testStartTime = Get-Date

    # Build (if not skipped)
    if (-not $NoBuild) {
        Write-Host "[1/3] Building solution..." -ForegroundColor Yellow
        "`n[1/3] Building solution..." | Out-File $testLog -Append -Encoding UTF8

        $buildOutput = dotnet build --configuration $Configuration --verbosity quiet 2>&1
        if ($LASTEXITCODE -ne 0) {
            Write-Host "  X Build failed!" -ForegroundColor Red
            $buildOutput | Where-Object { $_ -match "error" } | ForEach-Object {
                Write-Host "    $_" -ForegroundColor Red
                $_ | Out-File $errorLog -Append -Encoding UTF8
            }
            exit 1
        }
        Write-Host "  Checkmark Build succeeded" -ForegroundColor Green
    } else {
        Write-Host "[1/3] Skipping build..." -ForegroundColor Gray
    }

    # Run tests
    Write-Host "`n[2/3] Running tests..." -ForegroundColor Yellow
    "`n[2/3] Running tests..." | Out-File $testLog -Append -Encoding UTF8

    # Build test command
    $verbosityFlag = if ($Verbose) { "--verbosity detailed" } else { "--verbosity normal" }
    $noBuildFlag = if ($NoBuild) { "--no-build" } else { "" }
    $filterFlag = ""

    if ($Filter) {
        $filterFlag = "--filter `"FullyQualifiedName~$Filter`""
    } elseif ($Category) {
        $filterFlag = "--filter `"Category=$Category`""
    }

    $testCmd = "dotnet test --configuration $Configuration $noBuildFlag $verbosityFlag $filterFlag"

    Write-Host "  Running: dotnet test --configuration $Configuration $filterFlag" -ForegroundColor Gray
    "  Command: $testCmd" | Out-File $testLog -Append -Encoding UTF8
    
    # Run tests
    $testOutput = Invoke-Expression "$testCmd 2>&1"
    $testOutput | Out-File $testLog -Append -Encoding UTF8
    $testOutput | Out-File $sessionLog -Append -Encoding UTF8

    # Parse test results - look for lines like:
    #    Passed: 309
    #    Failed: 1
    #    Skipped: 9
    $passedTests = 0
    $failedTests = 0
    $skippedTests = 0
    $totalTests = 0

    # Find the lines with test counts (look for standalone lines, not "Total tests: Unknown")
    foreach ($line in $testOutput) {
        # Match lines like "     Passed: 309"
        if ($line -match "^\s+Passed:\s*(\d+)\s*$") {
            $passedTests = [int]$matches[1]
        }
        elseif ($line -match "^\s+Failed:\s*(\d+)\s*$") {
            $failedTests = [int]$matches[1]
        }
        elseif ($line -match "^\s+Skipped:\s*(\d+)\s*$") {
            $skippedTests = [int]$matches[1]
        }
    }

    $totalTests = $passedTests + $failedTests + $skippedTests

    # Extract failure details
    $failures = @()
    $inFailure = $false
    foreach ($line in $testOutput) {
        if ($line -match "Failed\s+\w+\.\w+") {
            $inFailure = $true
            $failures += $line
        } elseif ($inFailure -and ($line -match "Error Message:" -or $line -match "Stack Trace:")) {
            $failures += $line
        } elseif ($inFailure -and $line -match "^\s*$") {
            $inFailure = $false
        }
    }

    $testExitCode = $LASTEXITCODE

    # Test Summary
    $testEndTime = Get-Date
    $testDuration = $testEndTime - $testStartTime

    Write-Host "`n[3/3] Test Summary" -ForegroundColor Yellow

    $statusColor = if ($testExitCode -eq 0) { "Green" } else { "Red" }
    $statusText = if ($testExitCode -eq 0) { "SUCCESS" } else { "FAILED" }

    $summary = @"
$separator
TEST SUMMARY
Configuration: $Configuration
Status: $statusText
Duration: $([math]::Round($testDuration.TotalSeconds, 2))s
Total Tests: $totalTests
Passed: $passedTests
Failed: $failedTests
Skipped: $skippedTests
$separator
"@
    
    Write-Host $summary -ForegroundColor $statusColor
    $summary | Out-File $testLog -Append -Encoding UTF8
    $summary | Out-File $sessionLog -Append -Encoding UTF8

    # Display failures
    if ($failures.Count -gt 0) {
        Write-Host "Failed Tests:" -ForegroundColor Red
        "`n[TEST FAILURES] - $timestamp" | Out-File $errorLog -Append -Encoding UTF8

        $failures | ForEach-Object {
            Write-Host "  $_" -ForegroundColor Red
            $_ | Out-File $errorLog -Append -Encoding UTF8
        }
    }

    # Display test metrics
    if ($totalTests -gt 0) {
        $passRate = [math]::Round(($passedTests / $totalTests) * 100, 1)
        Write-Host "`nTest Metrics:" -ForegroundColor Cyan
        Write-Host "  Pass Rate: $passRate%" -ForegroundColor $(if ($passRate -eq 100) { "Green" } elseif ($passRate -ge 95) { "Yellow" } else { "Red" })
        if ($skippedTests -gt 0) {
            Write-Host "  Skipped: $skippedTests test(s)" -ForegroundColor Yellow
        }
    }

    Write-Host "`nLogs saved to:" -ForegroundColor Cyan
    Write-Host "  - $testLog" -ForegroundColor Gray
    Write-Host "  - $sessionLog" -ForegroundColor Gray
    if ($failures.Count -gt 0) {
        Write-Host "  - $errorLog" -ForegroundColor Gray
    }

    if ($testExitCode -eq 0) {
        Write-Host "`nCheckmark All tests passed!" -ForegroundColor Green
    } else {
        Write-Host "`nX Test suite failed!" -ForegroundColor Red
        Write-Host "  Review errors above or check logs for details" -ForegroundColor Yellow
    }
    
} catch {
    $errorMessage = @"
$separator
TEST EXCEPTION
$($_.Exception.Message)
$($_.ScriptStackTrace)
$separator
"@
    Write-Host $errorMessage -ForegroundColor Red
    $errorMessage | Out-File $testLog -Append -Encoding UTF8
    $errorMessage | Out-File $errorLog -Append -Encoding UTF8
    exit 1
}

exit $testExitCode
