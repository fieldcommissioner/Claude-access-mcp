# build.ps1 - Build with comprehensive logging
# Usage: .\scripts\build.ps1 [-Configuration Release] [-Clean]

param(
    [string]$Configuration = "Debug",
    [switch]$Clean,
    [switch]$Verbose
)

$ErrorActionPreference = "Continue"
$timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
$logDir = Join-Path $PSScriptRoot "..\logs"
$buildLog = Join-Path $logDir "build.log"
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
BUILD LOG - $timestamp
Configuration: $Configuration
Clean Build: $Clean
$separator
"@

Write-Host $header -ForegroundColor Cyan
$header | Out-File $buildLog -Encoding UTF8
$header | Out-File $sessionLog -Encoding UTF8

try {
    # Navigate to solution directory
    $solutionDir = Split-Path $PSScriptRoot -Parent
    Set-Location $solutionDir
    
    Write-Host "Working Directory: $solutionDir" -ForegroundColor Yellow
    "Working Directory: $solutionDir" | Out-File $buildLog -Append -Encoding UTF8
    
    # Clean if requested
    if ($Clean) {
        Write-Host "`nCleaning solution..." -ForegroundColor Yellow
        "`nCleaning solution..." | Out-File $buildLog -Append -Encoding UTF8
        
        $cleanOutput = dotnet clean --configuration $Configuration 2>&1
        $cleanOutput | Out-File $buildLog -Append -Encoding UTF8
        $cleanOutput | Out-File $sessionLog -Append -Encoding UTF8
        
        if ($LASTEXITCODE -ne 0) {
            Write-Host "Clean failed!" -ForegroundColor Red
            $cleanOutput | Where-Object { $_ -match "error" } | Out-File $errorLog -Append -Encoding UTF8
        }
    }
    
    # Restore packages
    Write-Host "`nRestoring NuGet packages..." -ForegroundColor Yellow
    "`nRestoring NuGet packages..." | Out-File $buildLog -Append -Encoding UTF8
    
    $restoreOutput = dotnet restore 2>&1
    $restoreOutput | Out-File $buildLog -Append -Encoding UTF8
    $restoreOutput | Out-File $sessionLog -Append -Encoding UTF8
    
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Restore failed!" -ForegroundColor Red
        $restoreOutput | Where-Object { $_ -match "error" } | Out-File $errorLog -Append -Encoding UTF8
        exit 1
    }
    
    # Build
    Write-Host "`nBuilding solution..." -ForegroundColor Yellow
    "`nBuilding solution..." | Out-File $buildLog -Append -Encoding UTF8
    
    $verbosityFlag = if ($Verbose) { "--verbosity detailed" } else { "--verbosity normal" }
    $buildCmd = "dotnet build --configuration $Configuration --no-restore $verbosityFlag"
    
    Write-Host "Command: $buildCmd" -ForegroundColor Gray
    "Command: $buildCmd" | Out-File $buildLog -Append -Encoding UTF8
    
    $buildOutput = Invoke-Expression "$buildCmd 2>&1"
    $buildOutput | Out-File $buildLog -Append -Encoding UTF8
    $buildOutput | Out-File $sessionLog -Append -Encoding UTF8
    
    # Extract errors and warnings
    $errors = $buildOutput | Where-Object { $_ -match "error " }
    $warnings = $buildOutput | Where-Object { $_ -match "warning " }
    
    # Display summary
    $summary = @"
$separator
BUILD SUMMARY
Configuration: $Configuration
Exit Code: $LASTEXITCODE
Errors: $($errors.Count)
Warnings: $($warnings.Count)
$separator
"@
    
    Write-Host $summary -ForegroundColor $(if ($LASTEXITCODE -eq 0) { "Green" } else { "Red" })
    $summary | Out-File $buildLog -Append -Encoding UTF8
    $summary | Out-File $sessionLog -Append -Encoding UTF8
    
    if ($errors.Count -gt 0) {
        Write-Host "`nERRORS FOUND:" -ForegroundColor Red
        "`nERRORS FOUND - $timestamp" | Out-File $errorLog -Append -Encoding UTF8
        $errors | ForEach-Object {
            Write-Host $_ -ForegroundColor Red
            $_ | Out-File $errorLog -Append -Encoding UTF8
        }
    }
    
    if ($warnings.Count -gt 0) {
        Write-Host "`nWARNINGS FOUND:" -ForegroundColor Yellow
        $warnings | ForEach-Object {
            Write-Host $_ -ForegroundColor Yellow
        }
    }
    
    # Success message
    if ($LASTEXITCODE -eq 0) {
        Write-Host "`n✓ Build completed successfully!" -ForegroundColor Green
        "`n✓ Build completed successfully!" | Out-File $buildLog -Append -Encoding UTF8
    } else {
        Write-Host "`n✗ Build failed!" -ForegroundColor Red
        "`n✗ Build failed!" | Out-File $buildLog -Append -Encoding UTF8
    }
    
    Write-Host "`nLogs saved to:" -ForegroundColor Cyan
    Write-Host "  - $buildLog" -ForegroundColor Gray
    Write-Host "  - $sessionLog" -ForegroundColor Gray
    if ($errors.Count -gt 0) {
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
    $errorMessage | Out-File $buildLog -Append -Encoding UTF8
    $errorMessage | Out-File $errorLog -Append -Encoding UTF8
    exit 1
}

exit $LASTEXITCODE
