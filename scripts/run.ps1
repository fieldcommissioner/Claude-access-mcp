# run.ps1 - Run MCP server with comprehensive logging
# Usage: .\scripts\run.ps1 [-Configuration Release]

param(
    [string]$Configuration = "Debug"
)

$ErrorActionPreference = "Continue"
$timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
$logDir = Join-Path $PSScriptRoot "..\logs"
$runLog = Join-Path $logDir "run.log"
$sessionLog = Join-Path $logDir "session-$timestamp.log"

# Ensure logs directory exists
if (-not (Test-Path $logDir)) {
    New-Item -ItemType Directory -Path $logDir -Force | Out-Null
}

# Start logging
$separator = "`n" + ("=" * 80) + "`n"
$header = @"
$separator
RUN LOG - $timestamp
Configuration: $Configuration
$separator
"@

Write-Host $header -ForegroundColor Cyan
$header | Out-File $runLog -Encoding UTF8
$header | Out-File $sessionLog -Encoding UTF8

try {
    # Navigate to solution directory
    $solutionDir = Split-Path $PSScriptRoot -Parent
    Set-Location $solutionDir
    
    Write-Host "Working Directory: $solutionDir" -ForegroundColor Yellow
    "Working Directory: $solutionDir" | Out-File $runLog -Append -Encoding UTF8
    
    # Find the project file
    $projectPath = Get-ChildItem -Path "$solutionDir\src" -Filter "*.csproj" -Recurse | Select-Object -First 1
    
    if (-not $projectPath) {
        Write-Host "Error: No .csproj file found in src directory" -ForegroundColor Red
        exit 1
    }
    
    $runCmd = "dotnet run --project `"$($projectPath.FullName)`" --configuration $Configuration"
    
    Write-Host "`nRunning MCP server..." -ForegroundColor Yellow
    Write-Host "Command: $runCmd" -ForegroundColor Gray
    Write-Host "Press Ctrl+C to stop the server`n" -ForegroundColor Yellow
    
    "`nRunning MCP server..." | Out-File $runLog -Append -Encoding UTF8
    "Command: $runCmd" | Out-File $runLog -Append -Encoding UTF8
    
    # Run server (this will output to console and log)
    Invoke-Expression "$runCmd 2>&1 | Tee-Object -FilePath `"$runLog`" -Append | Tee-Object -FilePath `"$sessionLog`" -Append"
    
    Write-Host "`n$separator"
    Write-Host "Server stopped. Logs saved to:" -ForegroundColor Cyan
    Write-Host "  - $runLog" -ForegroundColor Gray
    Write-Host "  - $sessionLog" -ForegroundColor Gray
    
} catch {
    $errorMessage = @"
$separator
EXCEPTION OCCURRED
$($_.Exception.Message)
$($_.ScriptStackTrace)
$separator
"@
    Write-Host $errorMessage -ForegroundColor Red
    $errorMessage | Out-File $runLog -Append -Encoding UTF8
    exit 1
}

exit $LASTEXITCODE
