<#
.SYNOPSIS
    Restart the Access MCP Server by killing processes and optionally rebuilding.

.DESCRIPTION
    This script helps developers restart the MCP server after making code changes.
    It kills all running access-mcp-server.exe processes, optionally rebuilds the project,
    and verifies the processes are terminated.

    This solves the binary caching issue where MCP server subprocesses cache the DLL
    and prevent hot reloading after builds.

.PARAMETER BuildFirst
    If specified, rebuilds the project after killing the server process.

.PARAMETER VerifyKilled
    If specified, checks that all server processes are terminated before continuing.

.PARAMETER Configuration
    Build configuration (Debug or Release). Default: Release

.PARAMETER ProjectPath
    Path to the .csproj file. Default: src/MS.Access.MCP.Server/MS.Access.MCP.Server.csproj

.EXAMPLE
    .\Restart-MCPServer.ps1
    Kills all MCP server processes.

.EXAMPLE
    .\Restart-MCPServer.ps1 -BuildFirst
    Kills all MCP server processes, then rebuilds the project (Release configuration).

.EXAMPLE
    .\Restart-MCPServer.ps1 -BuildFirst -Configuration Debug
    Kills all MCP server processes, then rebuilds in Debug configuration.

.EXAMPLE
    .\Restart-MCPServer.ps1 -BuildFirst -VerifyKilled
    Kills processes, rebuilds the project, and verifies termination.

.NOTES
    After running this script, you must restart Claude Code or Claude Desktop
    to reload the new binary.
#>

param(
    [switch]$BuildFirst,
    [switch]$VerifyKilled,
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",
    [string]$ProjectPath = "src\MS.Access.MCP.Server\MS.Access.MCP.Server.csproj"
)

$ErrorActionPreference = "Stop"

function Write-Success {
    param([string]$Message)
    Write-Host "[SUCCESS] $Message" -ForegroundColor Green
}

function Write-Info {
    param([string]$Message)
    Write-Host "[INFO] $Message" -ForegroundColor Cyan
}

function Write-Warning2 {
    param([string]$Message)
    Write-Host "[WARNING] $Message" -ForegroundColor Yellow
}

function Write-Error2 {
    param([string]$Message)
    Write-Host "[ERROR] $Message" -ForegroundColor Red
}

# Step 1: Kill all MCP server processes FIRST (to unlock binary for rebuild)
Write-Info "Searching for access-mcp-server.exe processes..."

$processes = Get-Process -Name "access-mcp-server" -ErrorAction SilentlyContinue

if ($processes) {
    Write-Info "Found $($processes.Count) process(es)"

    foreach ($proc in $processes) {
        Write-Info "Killing process: PID=$($proc.Id), Started=$($proc.StartTime)"
        try {
            Stop-Process -Id $proc.Id -Force
            Write-Success "Killed process $($proc.Id)"
        } catch {
            Write-Error2 "Failed to kill process $($proc.Id): $_"
        }
    }

    # Wait for processes to terminate
    Write-Info "Waiting 2 seconds for cleanup..."
    Start-Sleep -Seconds 2

} else {
    Write-Warning2 "No access-mcp-server.exe processes found"
}

# Step 2: Build if requested (AFTER killing processes to avoid binary lock)
if ($BuildFirst) {
    Write-Info "Building project using mcp-build.ps1 ($Configuration configuration)..."

    try {
        $scriptDir = Split-Path -Parent $PSScriptRoot
        $buildScript = Join-Path $scriptDir "scripts\mcp-build.ps1"

        if (Test-Path $buildScript) {
            # Use the proper build script with specified configuration
            $buildResult = & $buildScript -Configuration $Configuration -SkipValidation 2>&1

            if ($LASTEXITCODE -eq 0) {
                Write-Success "Build completed successfully"
            } else {
                Write-Error2 "Build failed with exit code $LASTEXITCODE"
                Write-Host $buildResult
                exit 1
            }
        } else {
            # Fallback to dotnet build if build script not found
            Write-Warning2 "mcp-build.ps1 not found, using dotnet build as fallback"
            $buildResult = & dotnet build $ProjectPath --configuration $Configuration 2>&1

            if ($LASTEXITCODE -eq 0) {
                Write-Success "Build completed successfully"
            } else {
                Write-Error2 "Build failed with exit code $LASTEXITCODE"
                Write-Host $buildResult
                exit 1
            }
        }
    } catch {
        Write-Error2 "Build error: $_"
        exit 1
    }
}

# Step 3: Verify processes are killed (if requested)
if ($VerifyKilled) {
    Write-Info "Verifying all processes terminated..."

    $remainingProcesses = Get-Process -Name "access-mcp-server" -ErrorAction SilentlyContinue

    if ($remainingProcesses) {
        Write-Error2 "Found $($remainingProcesses.Count) remaining process(es):"
        foreach ($proc in $remainingProcesses) {
            Write-Host "  PID=$($proc.Id), Started=$($proc.StartTime)"
        }
        exit 1
    } else {
        Write-Success "All processes terminated successfully"
    }
}

# Final status
Write-Host ""
Write-Success "Restart script complete!"
Write-Host ""
Write-Info "Next steps:"
Write-Host "  1. Restart Claude Code or Claude Desktop"
Write-Host "  2. Use 'get_server_info' tool to verify new version is running"
Write-Host ""
