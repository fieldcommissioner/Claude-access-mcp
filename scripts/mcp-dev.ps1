#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Development server for MS Access MCP Server.

.DESCRIPTION
    Runs the MS Access MCP Server in development mode with:
    - Optional build before run
    - Binary validation
    - stdio mode operation
    - Session logging
    - Error capture

.PARAMETER Configuration
    Build configuration (Debug or Release). Default: Debug

.PARAMETER NoBuild
    Skip building before running the server.

.PARAMETER Args
    Additional arguments to pass to the MCP server.

.EXAMPLE
    .\scripts\mcp-dev.ps1
    Build and run the development server.

.EXAMPLE
    .\scripts\mcp-dev.ps1 -NoBuild
    Run without rebuilding.

.EXAMPLE
    .\scripts\mcp-dev.ps1 -Configuration Release
    Run release build.

.NOTES
    Author: MS Access MCP Server Team
    Version: 1.0.0
    Press Ctrl+C to stop the server.
#>

[CmdletBinding()]
param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug",
    [switch]$NoBuild,
    [string[]]$Args = @()
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

# Initialize logging
$timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
$scriptDir = $PSScriptRoot
$solutionDir = Split-Path $scriptDir -Parent
$logDir = Join-Path $solutionDir "logs"
$runLog = Join-Path $logDir "run.log"
$sessionLog = Join-Path $logDir "session-$timestamp.log"

function Write-Log {
    param([string]$Message, [string]$Level = "INFO")
    $logMessage = "[$timestamp] [$Level] $Message"

    # Append to log files
    Add-Content -Path $runLog -Value $logMessage -Encoding UTF8
    Add-Content -Path $sessionLog -Value $logMessage -Encoding UTF8

    switch ($Level) {
        "ERROR" { Write-Host $Message -ForegroundColor Red }
        "WARN"  { Write-Host $Message -ForegroundColor Yellow }
        "SUCCESS" { Write-Host $Message -ForegroundColor Green }
        "INFO"  { Write-Host $Message -ForegroundColor Cyan }
        default { Write-Host $Message }
    }
}

function Write-Header {
    param([string]$Title)
    $line = "=" * 80
    Write-Log ""
    Write-Log $line
    Write-Log "  $Title"
    Write-Log $line
}

# Ensure logs directory exists
if (-not (Test-Path $logDir)) {
    New-Item -ItemType Directory -Path $logDir -Force | Out-Null
}

Write-Header "MS Access MCP Server - Development Mode"
Write-Log "Server starting at $timestamp"
Write-Log "Solution directory: $solutionDir"
Write-Log "Configuration: $Configuration"

# Step 1: Build (if not skipped)
if (-not $NoBuild) {
    Write-Header "Step 1: Building Solution"

    Push-Location $solutionDir
    try {
        Write-Log "Running: dotnet build --configuration $Configuration"
        $buildOutput = dotnet build --configuration $Configuration 2>&1 | Out-String
        $buildOutput | Out-File $sessionLog -Append -Encoding UTF8

        if ($LASTEXITCODE -eq 0) {
            Write-Log "Build completed successfully" "SUCCESS"
        } else {
            Write-Log "Build failed" "ERROR"
            Write-Log $buildOutput "ERROR"
            exit 1
        }
    } finally {
        Pop-Location
    }
} else {
    Write-Log "Skipping build (use -NoBuild:$false to enable)"
}

# Step 2: Validate Binary
Write-Header "Step 2: Validating Binary"

$binaryPath = Join-Path $solutionDir "src\MS.Access.MCP.Server\bin\$Configuration\net8.0\MS.Access.MCP.Server.exe"

if (Test-Path $binaryPath) {
    Write-Log "Binary found: $binaryPath" "SUCCESS"

    $fileInfo = Get-Item $binaryPath
    Write-Log "  Size: $([math]::Round($fileInfo.Length / 1KB, 2)) KB"
    Write-Log "  Modified: $($fileInfo.LastWriteTime)"
} else {
    Write-Log "Binary not found at: $binaryPath" "ERROR"
    Write-Log "Run build first: .\scripts\mcp-build.ps1" "ERROR"
    exit 1
}

# Step 3: Run Server
Write-Header "Step 3: Starting MCP Server"

Write-Log "Press Ctrl+C to stop the server" "INFO"
Write-Log ""
Write-Log "Server output:" "INFO"
Write-Log "----------------------------------------"

try {
    Push-Location $solutionDir

    # Build command
    $serverCmd = "$binaryPath"
    if ($Args.Count -gt 0) {
        $serverCmd += " " + ($Args -join " ")
    }

    Write-Log "Running: $serverCmd"
    Write-Log "Session log: $sessionLog"
    Write-Log ""

    # Run the server and log output
    & $binaryPath @Args 2>&1 | Tee-Object -FilePath $sessionLog -Append

    $exitCode = $LASTEXITCODE

    Write-Log ""
    Write-Log "----------------------------------------"

    if ($exitCode -eq 0) {
        Write-Log "Server exited normally" "SUCCESS"
    } else {
        Write-Log "Server exited with code: $exitCode" "WARN"
    }

} catch {
    Write-Log "Server error: $($_.Exception.Message)" "ERROR"
    $_.Exception | Out-File $sessionLog -Append -Encoding UTF8
    exit 1
} finally {
    Pop-Location
}

Write-Log ""
Write-Log "Logs saved to:"
Write-Log "  - $runLog"
Write-Log "  - $sessionLog"
Write-Log ""

exit $exitCode
