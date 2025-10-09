#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Clean build artifacts from the solution.

.DESCRIPTION
    Removes build artifacts to force a clean rebuild:
    - Removes bin/ directories
    - Removes obj/ directories
    - Optional: Clear NuGet package cache
    - Supports dry run mode

.PARAMETER All
    Clean everything including NuGet package cache.

.PARAMETER DryRun
    Show what would be deleted without actually deleting.

.EXAMPLE
    .\scripts\maintenance\clean-build.ps1
    Clean bin and obj directories.

.EXAMPLE
    .\scripts\maintenance\clean-build.ps1 -All
    Clean build artifacts and NuGet cache.

.EXAMPLE
    .\scripts\maintenance\clean-build.ps1 -DryRun
    Preview what would be deleted.

.NOTES
    Author: MS Access MCP Server Team
    Version: 1.0.0
#>

[CmdletBinding()]
param(
    [switch]$All,
    [switch]$DryRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$scriptDir = Split-Path $PSScriptRoot -Parent
$solutionDir = Split-Path $scriptDir -Parent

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

Write-Info "MS Access MCP Server - Build Cleanup"
Write-Info "====================================="
Write-Info ""
Write-Info "Solution directory: $solutionDir"
Write-Info "Mode: $(if ($DryRun) { 'DRY RUN (no files will be deleted)' } else { 'DELETE' })"
Write-Info ""

$totalSize = 0
$directoriesToDelete = @()

# Find bin and obj directories
Write-Info "Scanning for build artifacts..."

Get-ChildItem -Path $solutionDir -Include bin,obj -Recurse -Directory -ErrorAction SilentlyContinue | ForEach-Object {
    $dirSize = (Get-ChildItem $_.FullName -Recurse -File -ErrorAction SilentlyContinue | Measure-Object -Property Length -Sum).Sum
    if ($null -eq $dirSize) { $dirSize = 0 }

    $directoriesToDelete += @{
        Path = $_.FullName
        Name = $_.FullName.Replace($solutionDir, ".")
        Size = $dirSize
    }

    $totalSize += $dirSize
}

if ($directoriesToDelete.Count -eq 0) {
    Write-Success "No build artifacts found."
    exit 0
}

Write-Info ""
Write-Info "Found $($directoriesToDelete.Count) directories"
Write-Info "Total size: $([math]::Round($totalSize / 1MB, 2)) MB"
Write-Info ""

if ($DryRun) {
    Write-Warning "DRY RUN - The following directories would be deleted:"
    Write-Info ""
}

$directoriesToDelete | ForEach-Object {
    $size = [math]::Round($_.Size / 1MB, 2)
    $status = if ($DryRun) { "[DRY RUN]" } else { "[DELETE]" }
    Write-Info "  $status $($_.Name) - $size MB"
}

if ($All) {
    Write-Info ""
    Write-Warning "NuGet package cache will also be cleared (with -All flag)"
}

if ($DryRun) {
    Write-Info ""
    Write-Success "Dry run complete. No directories were deleted."
    Write-Info "Run without -DryRun to actually delete these directories."
    exit 0
}

# Delete directories
Write-Info ""
Write-Info "Deleting directories..."
$deletedCount = 0
$deletedSize = 0

foreach ($dir in $directoriesToDelete) {
    try {
        Remove-Item $dir.Path -Recurse -Force -ErrorAction Stop
        $deletedCount++
        $deletedSize += $dir.Size
        Write-Info "  Deleted: $($dir.Name)"
    } catch {
        Write-Warning "  Failed to delete: $($dir.Name) - $($_.Exception.Message)"
    }
}

# Clean NuGet cache if requested
if ($All) {
    Write-Info ""
    Write-Info "Clearing NuGet package cache..."
    try {
        dotnet nuget locals all --clear | Out-Null
        Write-Success "  NuGet cache cleared"
    } catch {
        Write-Warning "  Failed to clear NuGet cache: $($_.Exception.Message)"
    }
}

Write-Info ""
Write-Success "Cleanup complete!"
Write-Info "  Deleted: $deletedCount directories"
Write-Info "  Freed: $([math]::Round($deletedSize / 1MB, 2)) MB"
Write-Info ""
Write-Info "Next steps:"
Write-Info "  1. Run: .\scripts\mcp-build.ps1 -Clean"
Write-Info "  2. Or run: dotnet build"
Write-Info ""

exit 0
