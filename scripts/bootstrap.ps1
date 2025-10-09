#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Complete environment setup for MS Access MCP Server.

.DESCRIPTION
    Bootstraps the MS Access MCP Server development environment by:
    - Checking all prerequisites (.NET SDK, Access DB Engine, PowerShell)
    - Creating required directory structure
    - Restoring NuGet packages
    - Building the solution
    - Creating test databases (optional)
    - Running tests (optional)
    - Displaying setup summary and next steps

.PARAMETER SkipTestDatabase
    Skip test database creation.

.PARAMETER SkipTests
    Skip running tests after build.

.PARAMETER Configuration
    Build configuration (Debug or Release). Default: Debug

.PARAMETER Force
    Force overwrite of existing test databases.

.EXAMPLE
    .\scripts\bootstrap.ps1
    Complete setup with all steps.

.EXAMPLE
    .\scripts\bootstrap.ps1 -SkipTests
    Setup without running tests.

.EXAMPLE
    .\scripts\bootstrap.ps1 -Configuration Release
    Setup with Release build configuration.

.NOTES
    Author: MS Access MCP Server Team
    Version: 1.0.0
#>

[CmdletBinding()]
param(
    [switch]$SkipTestDatabase,
    [switch]$SkipTests,
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug",
    [switch]$Force
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

# Refresh environment variables to pick up newly installed tools
$env:Path = [System.Environment]::GetEnvironmentVariable("Path","Machine") + ";" + [System.Environment]::GetEnvironmentVariable("Path","User")

# Initialize logging
$timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
$scriptDir = $PSScriptRoot
$solutionDir = Split-Path $scriptDir -Parent
$logDir = Join-Path $solutionDir "logs"
$bootstrapLog = Join-Path $logDir "bootstrap-$timestamp.log"

function Write-Log {
    param([string]$Message, [string]$Level = "INFO")
    $logMessage = "[$timestamp] [$Level] $Message"
    Add-Content -Path $bootstrapLog -Value $logMessage -Encoding UTF8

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

function Test-Prerequisite {
    param(
        [string]$Name,
        [scriptblock]$Check,
        [string]$ErrorMessage,
        [switch]$Optional
    )

    Write-Host "Checking $Name... " -NoNewline
    try {
        $result = & $Check
        if ($result) {
            Write-Host "OK" -ForegroundColor Green
            Write-Log "  $Name detected" "SUCCESS"
            return $true
        } else {
            if ($Optional) {
                Write-Host "NOT FOUND (optional)" -ForegroundColor Yellow
                Write-Log "  $Name not found (optional)" "WARN"
            } else {
                Write-Host "MISSING" -ForegroundColor Red
                Write-Log "  $Name missing" "ERROR"
                Write-Log "  $ErrorMessage" "ERROR"
            }
            return $false
        }
    } catch {
        if ($Optional) {
            Write-Host "NOT FOUND (optional)" -ForegroundColor Yellow
            Write-Log "  $Name not found: $($_.Exception.Message)" "WARN"
        } else {
            Write-Host "ERROR" -ForegroundColor Red
            Write-Log "  $Name check failed: $($_.Exception.Message)" "ERROR"
            Write-Log "  $ErrorMessage" "ERROR"
        }
        return $false
    }
}

# Create logs directory if needed
if (-not (Test-Path $logDir)) {
    New-Item -ItemType Directory -Path $logDir -Force | Out-Null
}

Write-Header "MS Access MCP Server - Environment Bootstrap"
Write-Log "Bootstrap started at $timestamp"
Write-Log "Solution directory: $solutionDir"
Write-Log "Configuration: $Configuration"

# Step 1: Check Prerequisites
Write-Header "Step 1: Checking Prerequisites"

$allPrereqsMet = $true

# Check .NET SDK
$allPrereqsMet = $allPrereqsMet -and (Test-Prerequisite ".NET SDK" {
    try {
        # Refresh environment variables in current session
        $env:Path = [System.Environment]::GetEnvironmentVariable("Path","Machine") + ";" + [System.Environment]::GetEnvironmentVariable("Path","User")

        $dotnetVersion = & dotnet --version 2>&1
        if ($LASTEXITCODE -eq 0) {
            Write-Log "  Version: $dotnetVersion"
            return $true
        }
    } catch {
        # dotnet not found
    }
    return $false
} "Install .NET SDK from https://dotnet.microsoft.com/download")

# Check PowerShell version
$allPrereqsMet = $allPrereqsMet -and (Test-Prerequisite "PowerShell 5.1+" {
    if ($PSVersionTable.PSVersion.Major -ge 5) {
        Write-Log "  Version: $($PSVersionTable.PSVersion)"
        return $true
    }
    return $false
} "Install PowerShell 7+ from https://github.com/PowerShell/PowerShell")

# Check Access Database Engine (optional but recommended)
$aceDetected = Test-Prerequisite "Access Database Engine (ADODB)" -Optional {
    try {
        # Try to create ADODB Connection - best way to verify ACE is working
        $conn = New-Object -ComObject ADODB.Connection
        [System.Runtime.InteropServices.Marshal]::ReleaseComObject($conn) | Out-Null
        return $true
    } catch {
        # COM object creation failed - try checking for DLL files
        $acePaths = @(
            "C:\Program Files\Microsoft Office\root\Office16\ACEOLEDB.DLL",
            "C:\Program Files (x86)\Microsoft Office\root\Office16\ACEOLEDB.DLL",
            "C:\Program Files\Common Files\Microsoft Shared\Office16\ACEOLEDB.DLL",
            "C:\Program Files (x86)\Common Files\Microsoft Shared\Office16\ACEOLEDB.DLL",
            "C:\Windows\System32\aceoledb.dll",
            "C:\Windows\SysWOW64\aceoledb.dll"
        )

        foreach ($path in $acePaths) {
            if (Test-Path $path) {
                return $true
            }
        }
        return $false
    }
} "Download from: https://www.microsoft.com/en-us/download/details.aspx?id=54920"

if (-not $allPrereqsMet) {
    Write-Log "Critical prerequisites missing. Please install required components." "ERROR"
    exit 1
}

# Step 2: Create Directory Structure
Write-Header "Step 2: Creating Directory Structure"

$directories = @(
    "logs",
    "tests\TestData",
    "tests\TestDatabases",
    "scripts\maintenance",
    "scripts\archive"
)

foreach ($dir in $directories) {
    $fullPath = Join-Path $solutionDir $dir
    if (-not (Test-Path $fullPath)) {
        New-Item -ItemType Directory -Path $fullPath -Force | Out-Null
        Write-Log "Created: $dir" "SUCCESS"
    } else {
        Write-Log "Exists: $dir"
    }
}

# Step 3: Restore NuGet Packages
Write-Header "Step 3: Restoring NuGet Packages"

Push-Location $solutionDir
try {
    Write-Log "Running: dotnet restore"
    $restoreOutput = dotnet restore 2>&1 | Out-String
    if ($LASTEXITCODE -eq 0) {
        Write-Log "Package restore completed successfully" "SUCCESS"
        $restoreOutput | Out-File $bootstrapLog -Append -Encoding UTF8
    } else {
        Write-Log "Package restore failed" "ERROR"
        Write-Log $restoreOutput "ERROR"
        exit 1
    }
} finally {
    Pop-Location
}

# Step 4: Build Solution
Write-Header "Step 4: Building Solution"

Push-Location $solutionDir
try {
    Write-Log "Running: dotnet build --configuration $Configuration"
    $buildOutput = dotnet build --configuration $Configuration --no-restore 2>&1 | Out-String
    if ($LASTEXITCODE -eq 0) {
        Write-Log "Build completed successfully" "SUCCESS"
        $buildOutput | Out-File $bootstrapLog -Append -Encoding UTF8

        # Verify binary exists
        $binaryPath = Join-Path $solutionDir "src\MS.Access.MCP.Server\bin\$Configuration\net8.0-windows\win-x64\access-mcp-server.exe"
        if (Test-Path $binaryPath) {
            Write-Log "Binary created: $binaryPath" "SUCCESS"
        } else {
            Write-Log "Binary not found at expected location: $binaryPath" "WARN"
        }
    } else {
        Write-Log "Build failed" "ERROR"
        Write-Log $buildOutput "ERROR"
        exit 1
    }
} finally {
    Pop-Location
}

# Step 5: Create Test Databases
if (-not $SkipTestDatabase) {
    Write-Header "Step 5: Creating Test Databases"

    $setupDbScript = Join-Path $scriptDir "setup-testdb.ps1"
    if (Test-Path $setupDbScript) {
        try {
            $forceFlag = if ($Force) { "-Force" } else { "" }
            & $setupDbScript $forceFlag
            if ($LASTEXITCODE -eq 0) {
                Write-Log "Test databases created successfully" "SUCCESS"
            } else {
                Write-Log "Test database creation failed (non-critical)" "WARN"
            }
        } catch {
            Write-Log "Test database creation failed: $($_.Exception.Message)" "WARN"
        }
    } else {
        Write-Log "setup-testdb.ps1 not found, skipping test database creation" "WARN"
    }
} else {
    Write-Log "Skipping test database creation (use -SkipTestDatabase:$false to enable)"
}

# Step 6: Run Tests
if (-not $SkipTests) {
    Write-Header "Step 6: Running Tests"

    Push-Location $solutionDir
    try {
        Write-Log "Running: dotnet test --configuration $Configuration --no-build"
        $testOutput = dotnet test --configuration $Configuration --no-build 2>&1 | Out-String
        $testOutput | Out-File $bootstrapLog -Append -Encoding UTF8

        if ($LASTEXITCODE -eq 0) {
            Write-Log "All tests passed" "SUCCESS"
        } else {
            Write-Log "Some tests failed (non-critical during setup)" "WARN"
        }
    } catch {
        Write-Log "Test execution failed: $($_.Exception.Message)" "WARN"
    } finally {
        Pop-Location
    }
} else {
    Write-Log "Skipping tests (use -SkipTests:$false to enable)"
}

# Step 7: Summary and Next Steps
Write-Header "Bootstrap Complete!"

Write-Log ""
Write-Log "Environment setup completed successfully!" "SUCCESS"
Write-Log ""
Write-Log "NEXT STEPS:" "INFO"
Write-Log "  1. Review the logs: $bootstrapLog"
Write-Log "  2. Build the project: .\scripts\mcp-build.ps1"
Write-Log "  3. Run tests: .\scripts\mcp-test.ps1"
Write-Log "  4. Start dev server: .\scripts\mcp-dev.ps1"
Write-Log "  5. Validate MCP: .\scripts\validate-mcp.ps1"
Write-Log ""
Write-Log "AVAILABLE SCRIPTS:" "INFO"
Write-Log "  - bootstrap.ps1        : Environment setup (this script)"
Write-Log "  - mcp-build.ps1        : Build with MCP validation"
Write-Log "  - mcp-test.ps1         : Test runner with detailed results"
Write-Log "  - mcp-dev.ps1          : Development server"
Write-Log "  - validate-mcp.ps1     : MCP protocol validation"
Write-Log "  - setup-testdb.ps1     : Test database creation"
Write-Log ""
Write-Log "MAINTENANCE SCRIPTS:" "INFO"
Write-Log "  - maintenance\clean-logs.ps1   : Clean old log files"
Write-Log "  - maintenance\clean-build.ps1  : Clean build artifacts"
Write-Log "  - maintenance\verify-install.ps1 : Verify installation"
Write-Log ""
Write-Log "For more information, see scripts\README.md"
Write-Log ""

exit 0
