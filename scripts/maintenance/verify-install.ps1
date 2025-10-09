#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Verify MS Access MCP Server installation.

.DESCRIPTION
    Verifies the complete installation by checking:
    - All prerequisites (.NET SDK, Access DB Engine, PowerShell)
    - Directory structure
    - Build artifacts
    - Test databases
    - Script files
    - Configuration files

.PARAMETER Detailed
    Show detailed information for all checks.

.EXAMPLE
    .\scripts\maintenance\verify-install.ps1
    Run basic verification.

.EXAMPLE
    .\scripts\maintenance\verify-install.ps1 -Detailed
    Run detailed verification with full information.

.NOTES
    Author: MS Access MCP Server Team
    Version: 1.0.0
#>

[CmdletBinding()]
param(
    [switch]$Detailed
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Continue"

$scriptDir = Split-Path $PSScriptRoot -Parent
$solutionDir = Split-Path $scriptDir -Parent

$checksPassed = 0
$checksFailed = 0
$checksWarning = 0

function Write-CheckResult {
    param(
        [string]$Name,
        [bool]$Passed,
        [string]$Message = "",
        [bool]$IsWarning = $false
    )

    $status = if ($Passed) {
        $script:checksPassed++
        "[PASS]"
    } elseif ($IsWarning) {
        $script:checksWarning++
        "[WARN]"
    } else {
        $script:checksFailed++
        "[FAIL]"
    }

    $color = if ($Passed) {
        "Green"
    } elseif ($IsWarning) {
        "Yellow"
    } else {
        "Red"
    }

    Write-Host "  $status " -ForegroundColor $color -NoNewline
    Write-Host "$Name" -NoNewline

    if ($Message) {
        Write-Host " - $Message" -ForegroundColor Gray
    } else {
        Write-Host ""
    }
}

function Test-Command {
    param([string]$Command)
    try {
        Get-Command $Command -ErrorAction Stop | Out-Null
        return $true
    } catch {
        return $false
    }
}

Write-Host ""
Write-Host "MS Access MCP Server - Installation Verification" -ForegroundColor Cyan
Write-Host "=================================================" -ForegroundColor Cyan
Write-Host ""

# 1. Prerequisites
Write-Host "1. Checking Prerequisites" -ForegroundColor Yellow
Write-Host ""

# .NET SDK
$dotnetInstalled = Test-Command "dotnet"
if ($dotnetInstalled) {
    $dotnetVersion = dotnet --version 2>&1
    $dotnetValid = $dotnetVersion -match "^8\."
    Write-CheckResult ".NET SDK 8.0" $dotnetValid "Version: $dotnetVersion"
} else {
    Write-CheckResult ".NET SDK 8.0" $false "Not found"
}

# PowerShell
$psVersion = $PSVersionTable.PSVersion
$psValid = $psVersion.Major -ge 7
Write-CheckResult "PowerShell 7.0+" $psValid "Version: $($psVersion.ToString())"

# Git
$gitInstalled = Test-Command "git"
if ($gitInstalled) {
    $gitVersion = git --version 2>&1
    Write-CheckResult "Git" $true "$gitVersion"
} else {
    Write-CheckResult "Git" $false "Not found" -IsWarning $true
}

# Access Database Engine
$acePaths = @(
    "C:\Program Files (x86)\Microsoft Office\root\Office16\ACEOLEDB.DLL",
    "C:\Program Files\Microsoft Office\root\Office16\ACEOLEDB.DLL",
    "C:\Program Files (x86)\Common Files\Microsoft Shared\OFFICE16\ACEOLEDB.DLL"
)

$aceFound = $false
foreach ($path in $acePaths) {
    if (Test-Path $path) {
        $aceFound = $true
        if ($Detailed) {
            Write-CheckResult "Access Database Engine" $true "Found at: $path"
        }
        break
    }
}

if (-not $aceFound -and -not $Detailed) {
    Write-CheckResult "Access Database Engine" $false "Not found (optional)" -IsWarning $true
}

# 2. Directory Structure
Write-Host ""
Write-Host "2. Checking Directory Structure" -ForegroundColor Yellow
Write-Host ""

$requiredDirs = @(
    "src",
    "tests",
    "scripts",
    "scripts\maintenance",
    "logs"
)

foreach ($dir in $requiredDirs) {
    $fullPath = Join-Path $solutionDir $dir
    $exists = Test-Path $fullPath
    Write-CheckResult $dir $exists $(if ($exists -and $Detailed) { $fullPath } else { "" })
}

# 3. Build Artifacts
Write-Host ""
Write-Host "3. Checking Build Artifacts" -ForegroundColor Yellow
Write-Host ""

$configurations = @("Debug", "Release")
foreach ($config in $configurations) {
    $binaryPath = Join-Path $solutionDir "src\MS.Access.MCP.Server\bin\$config\net8.0\MS.Access.MCP.Server.exe"
    $exists = Test-Path $binaryPath

    if ($exists -and $Detailed) {
        $fileInfo = Get-Item $binaryPath
        $size = [math]::Round($fileInfo.Length / 1KB, 2)
        Write-CheckResult "$config build" $exists "Size: $size KB, Modified: $($fileInfo.LastWriteTime)"
    } else {
        Write-CheckResult "$config build" $exists
    }
}

# 4. Test Databases
Write-Host ""
Write-Host "4. Checking Test Databases" -ForegroundColor Yellow
Write-Host ""

$testDbs = @(
    @{Path = "tests\TestDatabases\Minimal.accdb"; Required = $false},
    @{Path = "tests\TestData\test-database.db"; Required = $false}
)

foreach ($db in $testDbs) {
    $fullPath = Join-Path $solutionDir $db.Path
    $exists = Test-Path $fullPath

    if ($exists -and $Detailed) {
        $fileInfo = Get-Item $fullPath
        $size = [math]::Round($fileInfo.Length / 1KB, 2)
        Write-CheckResult (Split-Path $db.Path -Leaf) $exists "Size: $size KB"
    } else {
        Write-CheckResult (Split-Path $db.Path -Leaf) $exists "" -IsWarning (-not $db.Required)
    }
}

# 5. Script Files
Write-Host ""
Write-Host "5. Checking Script Files" -ForegroundColor Yellow
Write-Host ""

$requiredScripts = @(
    "bootstrap.ps1",
    "mcp-build.ps1",
    "mcp-test.ps1",
    "mcp-dev.ps1",
    "validate-mcp.ps1",
    "setup-testdb.ps1"
)

foreach ($script in $requiredScripts) {
    $fullPath = Join-Path $scriptDir $script
    $exists = Test-Path $fullPath
    Write-CheckResult $script $exists
}

# Maintenance scripts
$maintenanceScripts = @(
    "clean-logs.ps1",
    "clean-build.ps1",
    "verify-install.ps1"
)

foreach ($script in $maintenanceScripts) {
    $fullPath = Join-Path $scriptDir "maintenance\$script"
    $exists = Test-Path $fullPath
    Write-CheckResult "maintenance\$script" $exists
}

# 6. Configuration Files
Write-Host ""
Write-Host "6. Checking Configuration Files" -ForegroundColor Yellow
Write-Host ""

$configFiles = @(
    "MS.Access.MCP.Server.sln",
    ".gitignore",
    "README.md"
)

foreach ($file in $configFiles) {
    $fullPath = Join-Path $solutionDir $file
    $exists = Test-Path $fullPath

    if ($exists -and $Detailed) {
        $fileInfo = Get-Item $fullPath
        $size = [math]::Round($fileInfo.Length / 1KB, 2)
        Write-CheckResult $file $exists "Size: $size KB"
    } else {
        Write-CheckResult $file $exists
    }
}

# Summary
Write-Host ""
Write-Host "=================================================" -ForegroundColor Cyan
Write-Host "Verification Summary" -ForegroundColor Cyan
Write-Host "=================================================" -ForegroundColor Cyan
Write-Host ""

$totalChecks = $checksPassed + $checksFailed + $checksWarning

Write-Host "Total Checks: $totalChecks" -ForegroundColor Cyan
Write-Host "Passed: $checksPassed" -ForegroundColor Green
if ($checksWarning -gt 0) {
    Write-Host "Warnings: $checksWarning" -ForegroundColor Yellow
}
if ($checksFailed -gt 0) {
    Write-Host "Failed: $checksFailed" -ForegroundColor Red
}

Write-Host ""

if ($checksFailed -eq 0) {
    Write-Host "Installation Status: " -NoNewline
    Write-Host "VERIFIED" -ForegroundColor Green
    Write-Host ""
    Write-Host "Your MS Access MCP Server installation is complete and functional." -ForegroundColor Green
    Write-Host ""
    Write-Host "Next Steps:" -ForegroundColor Cyan
    Write-Host "  1. Build the project: .\scripts\mcp-build.ps1"
    Write-Host "  2. Run tests: .\scripts\mcp-test.ps1"
    Write-Host "  3. Start dev server: .\scripts\mcp-dev.ps1"
    Write-Host ""
    exit 0
} else {
    Write-Host "Installation Status: " -NoNewline
    Write-Host "INCOMPLETE" -ForegroundColor Red
    Write-Host ""
    Write-Host "Some checks failed. Please review the failures above." -ForegroundColor Red
    Write-Host ""
    Write-Host "Recommended Actions:" -ForegroundColor Yellow
    Write-Host "  1. Install missing prerequisites"
    Write-Host "  2. Run: .\scripts\bootstrap.ps1"
    Write-Host "  3. Re-run verification: .\scripts\maintenance\verify-install.ps1"
    Write-Host ""
    exit 1
}
