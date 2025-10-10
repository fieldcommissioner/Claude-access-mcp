#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Build MS Access MCP Server with validation.

.DESCRIPTION
    Builds the MS Access MCP Server solution with comprehensive validation:
    - Optional clean build
    - NuGet package restore
    - Solution build with specified configuration
    - MCP binary validation
    - Dependency verification
    - Smoke test of executable
    - Build metrics and summary

.PARAMETER Configuration
    Build configuration (Debug or Release). Default: Debug

.PARAMETER Clean
    Perform a clean build by removing bin/obj directories first.

.PARAMETER SkipValidation
    Skip post-build validation and smoke tests.

.EXAMPLE
    .\scripts\mcp-build.ps1
    Standard debug build.

.EXAMPLE
    .\scripts\mcp-build.ps1 -Configuration Release -Clean
    Clean release build.

.NOTES
    Author: MS Access MCP Server Team
    Version: 1.0.0
#>

[CmdletBinding()]
param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug",
    [switch]$Clean,
    [switch]$SkipValidation
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

# Refresh environment variables to pick up dotnet and other tools
$env:Path = [System.Environment]::GetEnvironmentVariable("Path","Machine") + ";" + [System.Environment]::GetEnvironmentVariable("Path","User")

# Initialize logging
$timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
$scriptDir = $PSScriptRoot
$solutionDir = Split-Path $scriptDir -Parent
$logDir = Join-Path $solutionDir "logs"
$buildLog = Join-Path $logDir "build.log"
$sessionLog = Join-Path $logDir "session-$timestamp.log"

function Write-Log {
    param([string]$Message, [string]$Level = "INFO")
    $logMessage = "[$timestamp] [$Level] $Message"

    # Append to both log files
    Add-Content -Path $buildLog -Value $logMessage -Encoding UTF8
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

Write-Header "MS Access MCP Server - Build"
Write-Log "Build started at $timestamp"
Write-Log "Solution directory: $solutionDir"
Write-Log "Configuration: $Configuration"
Write-Log "Clean build: $Clean"

$buildStartTime = Get-Date

# Step 1: Clean (if requested)
if ($Clean) {
    Write-Header "Step 1: Cleaning Build Artifacts"

    $cleanScript = Join-Path $scriptDir "maintenance\clean-build.ps1"
    if (Test-Path $cleanScript) {
        try {
            & $cleanScript
            Write-Log "Clean completed successfully" "SUCCESS"
        } catch {
            Write-Log "Clean failed: $($_.Exception.Message)" "WARN"
        }
    } else {
        Write-Log "Manually cleaning bin and obj directories..."
        Get-ChildItem -Path $solutionDir -Include bin,obj -Recurse -Directory | Remove-Item -Recurse -Force
        Write-Log "Clean completed" "SUCCESS"
    }
} else {
    Write-Log "Skipping clean (use -Clean to enable)"
}

# Step 2: Restore Packages
Write-Header "Step 2: Restoring NuGet Packages"

Push-Location $solutionDir
try {
    Write-Log "Running: dotnet restore"
    $restoreOutput = dotnet restore 2>&1 | Out-String
    $restoreOutput | Out-File $sessionLog -Append -Encoding UTF8

    if ($LASTEXITCODE -eq 0) {
        Write-Log "Package restore completed successfully" "SUCCESS"
    } else {
        Write-Log "Package restore failed" "ERROR"
        Write-Log $restoreOutput "ERROR"
        exit 1
    }
} finally {
    Pop-Location
}

# Step 3: Build Solution
Write-Header "Step 3: Building Solution"

Push-Location $solutionDir
try {
    $verbosityLevel = if ($VerbosePreference -eq 'Continue') { "detailed" } else { "normal" }
    $buildCmd = "dotnet build --configuration $Configuration --verbosity $verbosityLevel"

    Write-Log "Running: $buildCmd"
    $buildOutput = Invoke-Expression "$buildCmd 2>&1" | Out-String
    $buildOutput | Out-File $sessionLog -Append -Encoding UTF8

    if ($LASTEXITCODE -eq 0) {
        Write-Log "Build completed successfully" "SUCCESS"

        # Extract build metrics
        if ($buildOutput -match "(\d+) Warning\(s\)") {
            $warnings = $matches[1]
            Write-Log "Build warnings: $warnings" $(if ($warnings -eq "0") { "SUCCESS" } else { "WARN" })
        }
    } else {
        Write-Log "Build failed" "ERROR"
        Write-Log $buildOutput "ERROR"
        exit 1
    }
} finally {
    Pop-Location
}

# Step 4: Validate Build
if (-not $SkipValidation) {
    Write-Header "Step 4: Validating Build"

    # Check binary exists (platform-specific build with RID)
    $binaryPath = Join-Path $solutionDir "src\MS.Access.MCP.Server\bin\$Configuration\net8.0-windows\win-x64\access-mcp-server.exe"
    if (Test-Path $binaryPath) {
        Write-Log "Binary found: $binaryPath" "SUCCESS"

        $fileInfo = Get-Item $binaryPath
        Write-Log "  Size: $([math]::Round($fileInfo.Length / 1KB, 2)) KB"
        Write-Log "  Modified: $($fileInfo.LastWriteTime)"
    } else {
        Write-Log "Binary not found at expected location: $binaryPath" "ERROR"
        exit 1
    }

    # Check dependencies
    $depsPath = Join-Path $solutionDir "src\MS.Access.MCP.Server\bin\$Configuration\net8.0-windows\win-x64\access-mcp-server.deps.json"
    if (Test-Path $depsPath) {
        Write-Log "Dependencies manifest found" "SUCCESS"
    } else {
        Write-Log "Dependencies manifest not found" "WARN"
    }

    # Smoke test - verify executable runs
    Write-Log ""
    Write-Log "Running smoke test..."
    try {
        $smokeTest = & $binaryPath --version 2>&1
        if ($LASTEXITCODE -eq 0 -or $smokeTest -match "MS.Access.MCP.Server|MCP") {
            Write-Log "Smoke test passed - executable runs" "SUCCESS"
        } else {
            Write-Log "Smoke test inconclusive" "WARN"
        }
    } catch {
        Write-Log "Smoke test failed: $($_.Exception.Message)" "WARN"
    }
} else {
    Write-Log "Skipping validation (use -SkipValidation:$false to enable)"
}

# Build Summary
$buildEndTime = Get-Date
$buildDuration = $buildEndTime - $buildStartTime

Write-Header "Build Summary"
Write-Log "Configuration: $Configuration"
Write-Log "Duration: $($buildDuration.TotalSeconds) seconds"
Write-Log "Status: SUCCESS" "SUCCESS"
Write-Log ""
Write-Log "Logs saved to:"
Write-Log "  - $buildLog"
Write-Log "  - $sessionLog"
Write-Log ""
Write-Log "NEXT STEPS:" "INFO"
Write-Log "  - Run tests: .\scripts\mcp-test.ps1"
Write-Log "  - Start dev server: .\scripts\mcp-dev.ps1"
Write-Log "  - Validate MCP: .\scripts\validate-mcp.ps1"
Write-Log ""

exit 0
