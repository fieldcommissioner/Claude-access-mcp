#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Validate MS Access MCP Server protocol compliance.

.DESCRIPTION
    Validates the MCP server implementation by testing:
    - Initialize request/response
    - Tools list request
    - Basic tool execution (query_execute)
    - Error handling
    - Protocol compliance

.PARAMETER Configuration
    Build configuration (Debug or Release). Default: Debug

.PARAMETER Quick
    Run quick validation (initialize and list only).

.PARAMETER Timeout
    Timeout in seconds for each test. Default: 10

.EXAMPLE
    .\scripts\validate-mcp.ps1
    Run full validation suite.

.EXAMPLE
    .\scripts\validate-mcp.ps1 -Quick
    Run quick validation (initialize and list only).

.EXAMPLE
    .\scripts\validate-mcp.ps1 -Configuration Release
    Validate release build.

.NOTES
    Author: MS Access MCP Server Team
    Version: 1.0.0
#>

[CmdletBinding()]
param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug",
    [switch]$Quick,
    [int]$Timeout = 10
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

# Initialize logging
$timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
$scriptDir = $PSScriptRoot
$solutionDir = Split-Path $scriptDir -Parent
$logDir = Join-Path $solutionDir "logs"
$validateLog = Join-Path $logDir "validate-mcp-$timestamp.log"

function Write-Log {
    param([string]$Message, [string]$Level = "INFO")
    $logMessage = "[$timestamp] [$Level] $Message"
    Add-Content -Path $validateLog -Value $logMessage -Encoding UTF8

    switch ($Level) {
        "ERROR" { Write-Host $Message -ForegroundColor Red }
        "WARN"  { Write-Host $Message -ForegroundColor Yellow }
        "SUCCESS" { Write-Host $Message -ForegroundColor Green }
        "INFO"  { Write-Host $Message -ForegroundColor Cyan }
        "TEST"  { Write-Host $Message -ForegroundColor Magenta }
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

function Test-MCPRequest {
    param(
        [string]$TestName,
        [string]$Request,
        [string]$ExpectedPattern,
        [scriptblock]$Validate
    )

    Write-Log "  Testing: $TestName" "TEST"

    try {
        # Create temporary request file
        $requestFile = [System.IO.Path]::GetTempFileName()
        Set-Content -Path $requestFile -Value $Request -Encoding UTF8 -NoNewline

        # Run MCP server with request
        $response = Get-Content $requestFile | & $binaryPath 2>&1 | Out-String

        # Log request and response
        "Request: $Request" | Out-File $validateLog -Append -Encoding UTF8
        "Response: $response" | Out-File $validateLog -Append -Encoding UTF8

        # Validate response
        if ($ExpectedPattern -and $response -notmatch $ExpectedPattern) {
            Write-Log "    FAILED: Response does not match expected pattern" "ERROR"
            Write-Log "    Expected pattern: $ExpectedPattern" "ERROR"
            Write-Log "    Got: $($response.Substring(0, [Math]::Min(200, $response.Length)))..." "ERROR"
            return $false
        }

        # Custom validation
        if ($Validate) {
            $result = & $Validate $response
            if (-not $result) {
                Write-Log "    FAILED: Custom validation failed" "ERROR"
                return $false
            }
        }

        Write-Log "    PASSED" "SUCCESS"
        return $true

    } catch {
        Write-Log "    FAILED: $($_.Exception.Message)" "ERROR"
        return $false
    } finally {
        if (Test-Path $requestFile) {
            Remove-Item $requestFile -Force
        }
    }
}

# Ensure logs directory exists
if (-not (Test-Path $logDir)) {
    New-Item -ItemType Directory -Path $logDir -Force | Out-Null
}

Write-Header "MS Access MCP Server - Protocol Validation"
Write-Log "Validation started at $timestamp"
Write-Log "Configuration: $Configuration"
Write-Log "Mode: $(if ($Quick) { 'Quick' } else { 'Full' })"

$testResults = @{
    Total = 0
    Passed = 0
    Failed = 0
}

# Verify binary exists
$binaryPath = Join-Path $solutionDir "src\MS.Access.MCP.Server\bin\$Configuration\net8.0\MS.Access.MCP.Server.exe"

if (-not (Test-Path $binaryPath)) {
    Write-Log "Binary not found at: $binaryPath" "ERROR"
    Write-Log "Run build first: .\scripts\mcp-build.ps1" "ERROR"
    exit 1
}

Write-Log "Binary: $binaryPath" "SUCCESS"

# Test 1: Initialize Request
Write-Header "Test 1: Initialize Request"
$testResults.Total++

$initRequest = @'
{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"test-client","version":"1.0.0"}}}
'@

$result = Test-MCPRequest `
    -TestName "Initialize" `
    -Request $initRequest `
    -ExpectedPattern '"result".*"protocolVersion"' `
    -Validate {
        param($response)
        try {
            $json = $response | ConvertFrom-Json
            return ($null -ne $json.result -and $null -ne $json.result.protocolVersion)
        } catch {
            return $false
        }
    }

if ($result) { $testResults.Passed++ } else { $testResults.Failed++ }

# Test 2: List Tools
Write-Header "Test 2: List Tools"
$testResults.Total++

$listRequest = @'
{"jsonrpc":"2.0","id":2,"method":"tools/list","params":{}}
'@

$result = Test-MCPRequest `
    -TestName "Tools List" `
    -Request $listRequest `
    -ExpectedPattern '"tools".*\[' `
    -Validate {
        param($response)
        try {
            $json = $response | ConvertFrom-Json
            $tools = $json.result.tools
            return ($null -ne $tools -and $tools.Count -gt 0)
        } catch {
            return $false
        }
    }

if ($result) { $testResults.Passed++ } else { $testResults.Failed++ }

# Quick mode stops here
if ($Quick) {
    Write-Log ""
    Write-Log "Quick validation complete (use -Quick:$false for full suite)"
} else {
    # Test 3: Call Tool (query_execute)
    Write-Header "Test 3: Call Tool (query_execute)"
    $testResults.Total++

    # Note: This test requires a valid database path
    # In a real scenario, you would use a test database
    $testDbPath = Join-Path $solutionDir "tests\TestDatabases\Minimal.accdb"

    if (Test-Path $testDbPath) {
        $callRequest = @"
{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"query_execute","arguments":{"database_path":"$($testDbPath -replace '\\', '\\')", "query":"SELECT COUNT(*) AS Count FROM Categories"}}}
"@

        $result = Test-MCPRequest `
            -TestName "Query Execute" `
            -Request $callRequest `
            -ExpectedPattern '"content"' `
            -Validate {
                param($response)
                try {
                    $json = $response | ConvertFrom-Json
                    return ($null -ne $json.result -or $null -ne $json.error)
                } catch {
                    return $false
                }
            }

        if ($result) { $testResults.Passed++ } else { $testResults.Failed++ }
    } else {
        Write-Log "  Test database not found, skipping query test" "WARN"
        Write-Log "  Run: .\scripts\setup-testdb.ps1 to create test database" "INFO"
    }

    # Test 4: Error Handling
    Write-Header "Test 4: Error Handling"
    $testResults.Total++

    $errorRequest = @'
{"jsonrpc":"2.0","id":4,"method":"invalid_method","params":{}}
'@

    $result = Test-MCPRequest `
        -TestName "Invalid Method" `
        -Request $errorRequest `
        -ExpectedPattern '"error"' `
        -Validate {
            param($response)
            try {
                $json = $response | ConvertFrom-Json
                return ($null -ne $json.error)
            } catch {
                return $false
            }
        }

    if ($result) { $testResults.Passed++ } else { $testResults.Failed++ }
}

# Summary
Write-Header "Validation Summary"

$passRate = if ($testResults.Total -gt 0) {
    [math]::Round(($testResults.Passed / $testResults.Total) * 100, 1)
} else { 0 }

Write-Log "Total Tests: $($testResults.Total)"
Write-Log "Passed: $($testResults.Passed)" $(if ($testResults.Passed -eq $testResults.Total) { "SUCCESS" } else { "INFO" })
Write-Log "Failed: $($testResults.Failed)" $(if ($testResults.Failed -gt 0) { "ERROR" } else { "SUCCESS" })
Write-Log "Pass Rate: $passRate%"
Write-Log ""
Write-Log "Validation log: $validateLog"

if ($testResults.Failed -eq 0) {
    Write-Log ""
    Write-Log "MCP Protocol Validation: PASSED" "SUCCESS"
    Write-Log ""
    exit 0
} else {
    Write-Log ""
    Write-Log "MCP Protocol Validation: FAILED" "ERROR"
    Write-Log "Review the log for details: $validateLog" "ERROR"
    Write-Log ""
    exit 1
}
