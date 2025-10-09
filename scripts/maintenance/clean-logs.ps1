#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Clean old log files from the logs directory.

.DESCRIPTION
    Removes old session and validation log files while preserving master logs:
    - Removes session-*.log files older than KeepDays
    - Removes validate-mcp-*.log files older than KeepDays
    - Preserves master logs: build.log, test.log, run.log, errors.log
    - Supports dry run mode to preview what would be deleted

.PARAMETER KeepDays
    Number of days to keep log files. Default: 7

.PARAMETER DryRun
    Show what would be deleted without actually deleting.

.PARAMETER Force
    Skip confirmation prompts.

.EXAMPLE
    .\scripts\maintenance\clean-logs.ps1
    Clean logs older than 7 days with confirmation.

.EXAMPLE
    .\scripts\maintenance\clean-logs.ps1 -KeepDays 14
    Keep logs for 14 days.

.EXAMPLE
    .\scripts\maintenance\clean-logs.ps1 -DryRun
    Preview what would be deleted.

.NOTES
    Author: MS Access MCP Server Team
    Version: 1.0.0
#>

[CmdletBinding()]
param(
    [int]$KeepDays = 7,
    [switch]$DryRun,
    [switch]$Force
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$scriptDir = Split-Path $PSScriptRoot -Parent
$solutionDir = Split-Path $scriptDir -Parent
$logDir = Join-Path $solutionDir "logs"

function Write-Info {
    param([string]$Message)
    Write-Host $Message -ForegroundColor Cyan
}

function Write-Success {
    param([string]$Message)
    Write-Host $Message -ForegroundColor Green
}

function Write-Warning {
    param([string]$Message)
    Write-Host $Message -ForegroundColor Yellow
}

Write-Info "MS Access MCP Server - Log Cleanup"
Write-Info "=================================="
Write-Info ""

if (-not (Test-Path $logDir)) {
    Write-Warning "Logs directory not found: $logDir"
    exit 0
}

Write-Info "Log directory: $logDir"
Write-Info "Keep logs newer than: $KeepDays days"
Write-Info "Mode: $(if ($DryRun) { 'DRY RUN (no files will be deleted)' } else { 'DELETE' })"
Write-Info ""

$cutoffDate = (Get-Date).AddDays(-$KeepDays)
Write-Info "Cutoff date: $($cutoffDate.ToString('yyyy-MM-dd HH:mm:ss'))"
Write-Info ""

# Define file patterns to clean
$patterns = @(
    "session-*.log",
    "validate-mcp-*.log",
    "bootstrap-*.log"
)

# Master logs to preserve
$masterLogs = @(
    "build.log",
    "test.log",
    "run.log",
    "errors.log"
)

$totalFiles = 0
$totalSize = 0
$filesToDelete = @()

foreach ($pattern in $patterns) {
    $files = Get-ChildItem -Path $logDir -Filter $pattern -ErrorAction SilentlyContinue

    foreach ($file in $files) {
        # Skip if it's a master log
        if ($masterLogs -contains $file.Name) {
            continue
        }

        # Check if older than cutoff
        if ($file.LastWriteTime -lt $cutoffDate) {
            $totalFiles++
            $totalSize += $file.Length
            $filesToDelete += $file
        }
    }
}

if ($filesToDelete.Count -eq 0) {
    Write-Success "No log files to clean."
    Write-Info ""
    Write-Info "Current log files:"
    Get-ChildItem -Path $logDir -Filter "*.log" | ForEach-Object {
        Write-Info "  $($_.Name) - $([math]::Round($_.Length / 1KB, 2)) KB - $($_.LastWriteTime)"
    }
    exit 0
}

# Display files to delete
Write-Info "Files to delete: $($filesToDelete.Count)"
Write-Info "Total size: $([math]::Round($totalSize / 1MB, 2)) MB"
Write-Info ""

if ($DryRun) {
    Write-Warning "DRY RUN - The following files would be deleted:"
    Write-Info ""
}

$filesToDelete | ForEach-Object {
    $age = ((Get-Date) - $_.LastWriteTime).Days
    $size = [math]::Round($_.Length / 1KB, 2)
    $status = if ($DryRun) { "[DRY RUN]" } else { "[DELETE]" }
    Write-Info "  $status $($_.Name) - $size KB - $age days old"
}

if ($DryRun) {
    Write-Info ""
    Write-Success "Dry run complete. No files were deleted."
    Write-Info "Run without -DryRun to actually delete these files."
    exit 0
}

# Confirm deletion
if (-not $Force) {
    Write-Info ""
    $confirmation = Read-Host "Delete $($filesToDelete.Count) files? (y/N)"
    if ($confirmation -ne 'y' -and $confirmation -ne 'Y') {
        Write-Warning "Cancelled."
        exit 0
    }
}

# Delete files
Write-Info ""
Write-Info "Deleting files..."
$deletedCount = 0

foreach ($file in $filesToDelete) {
    try {
        Remove-Item $file.FullName -Force
        $deletedCount++
    } catch {
        Write-Warning "Failed to delete: $($file.Name) - $($_.Exception.Message)"
    }
}

Write-Info ""
Write-Success "Cleanup complete!"
Write-Info "  Deleted: $deletedCount files"
Write-Info "  Freed: $([math]::Round($totalSize / 1MB, 2)) MB"
Write-Info ""

# Show remaining logs
Write-Info "Remaining log files:"
Get-ChildItem -Path $logDir -Filter "*.log" | ForEach-Object {
    Write-Info "  $($_.Name) - $([math]::Round($_.Length / 1KB, 2)) KB - $($_.LastWriteTime)"
}

exit 0
