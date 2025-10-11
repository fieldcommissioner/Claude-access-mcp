<#
.SYNOPSIS
    Automates updates to ROADMAP.md for version changes and phase completions.

.DESCRIPTION
    This script provides automation for common ROADMAP.md maintenance tasks:
    - Updating version numbers throughout the document
    - Marking phases as complete with checkmarks
    - Updating tool counts in the progress table
    - Setting "Last Updated" date
    - Adding completion milestones

.PARAMETER NewVersion
    The new version number to update to (e.g., "1.3.0")

.PARAMETER MarkPhaseComplete
    The phase to mark as complete (e.g., "6.4" or "Sprint 4")

.PARAMETER UpdateToolCount
    Update the total tool count in the progress table

.PARAMETER NewToolCount
    The new total tool count (required when UpdateToolCount is specified)

.PARAMETER AddMilestone
    Add a new milestone entry to the Recent Milestones section

.PARAMETER MilestoneText
    The milestone text to add (required when AddMilestone is specified)

.PARAMETER UpdateLastModified
    Update the "Last Updated" date to today

.EXAMPLE
    .\Update-Roadmap.ps1 -NewVersion "1.3.0" -UpdateLastModified
    Updates all version references from current to 1.3.0 and updates last modified date

.EXAMPLE
    .\Update-Roadmap.ps1 -MarkPhaseComplete "6.4"
    Marks Phase 6.4 as complete with checkmarks and completion status

.EXAMPLE
    .\Update-Roadmap.ps1 -UpdateToolCount -NewToolCount 72
    Updates the tool count from current to 72 in the progress table

.EXAMPLE
    .\Update-Roadmap.ps1 -AddMilestone -MilestoneText "**2025-10-15:** 🎉 **Phase 6.4 COMPLETE** - New features (4 tools)"
    Adds a new milestone to the top of the Recent Milestones section

.NOTES
    File Name      : Update-Roadmap.ps1
    Author         : Access MCP Server Project
    Prerequisite   : PowerShell 7+
    Version        : 1.0.0
    Created        : 2025-10-10
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $false)]
    [string]$NewVersion,

    [Parameter(Mandatory = $false)]
    [string]$MarkPhaseComplete,

    [Parameter(Mandatory = $false)]
    [switch]$UpdateToolCount,

    [Parameter(Mandatory = $false)]
    [int]$NewToolCount,

    [Parameter(Mandatory = $false)]
    [switch]$AddMilestone,

    [Parameter(Mandatory = $false)]
    [string]$MilestoneText,

    [Parameter(Mandatory = $false)]
    [switch]$UpdateLastModified
)

$ErrorActionPreference = "Stop"

# Script configuration
$scriptRoot = Split-Path -Parent $PSScriptRoot
$roadmapPath = Join-Path $scriptRoot "ROADMAP.md"
$today = Get-Date -Format "yyyy-MM-dd"

# Validation
if (-not (Test-Path $roadmapPath)) {
    throw "ROADMAP.md not found at: $roadmapPath"
}

if ($UpdateToolCount -and -not $NewToolCount) {
    throw "-NewToolCount is required when -UpdateToolCount is specified"
}

if ($AddMilestone -and [string]::IsNullOrWhiteSpace($MilestoneText)) {
    throw "-MilestoneText is required when -AddMilestone is specified"
}

# Read current roadmap
Write-Host "Reading ROADMAP.md..." -ForegroundColor Cyan
$content = Get-Content $roadmapPath -Raw

# Backup original
$backupPath = "$roadmapPath.bak"
Copy-Item $roadmapPath $backupPath -Force
Write-Host "Created backup: $backupPath" -ForegroundColor Green

# Track changes made
$changesMade = @()

# Function to extract current version
function Get-CurrentVersion {
    param([string]$Content)

    if ($Content -match '\*\*Version:\*\*\s+([\d\.]+)') {
        return $matches[1]
    }
    return $null
}

# Function to extract current tool count
function Get-CurrentToolCount {
    param([string]$Content)

    if ($Content -match '\|\s*\*\*TOTAL\*\*\s*\|\s*\*\*✅ 100%\*\*\s*\|\s*\*\*(\d+)/(\d+)\*\*\s*\|') {
        return [int]$matches[1]
    }
    return $null
}

# 1. Update Version Numbers
if ($NewVersion) {
    $currentVersion = Get-CurrentVersion $content

    if ($currentVersion) {
        Write-Host "Updating version: $currentVersion → $newVersion" -ForegroundColor Yellow

        # Update main version header
        $content = $content -replace "\*\*Version:\*\*\s+$currentVersion", "**Version:** $NewVersion"

        # Update "Current Version" line
        $content = $content -replace "(\*\*Current Version:\*\*\s+)$currentVersion", "`${1}$NewVersion"

        # Update version in various contexts
        $content = $content -replace "v$currentVersion", "v$NewVersion"
        $content = $content -replace "Version:\s+$currentVersion", "Version: $NewVersion"
        $content = $content -replace "\($currentVersion\s+released", "($NewVersion released"

        $changesMade += "Updated version: $currentVersion → $NewVersion"
    }
    else {
        Write-Warning "Could not find current version in ROADMAP.md"
    }
}

# 2. Update Tool Count
if ($UpdateToolCount) {
    $currentToolCount = Get-CurrentToolCount $content

    if ($currentToolCount) {
        Write-Host "Updating tool count: $currentToolCount → $NewToolCount" -ForegroundColor Yellow

        # Update TOTAL line in progress table
        $content = $content -replace "\|\s*\*\*TOTAL\*\*\s*\|\s*\*\*✅ 100%\*\*\s*\|\s*\*\*$currentToolCount/$currentToolCount\*\*\s*\|",
            "| **TOTAL** | **✅ 100%** | **$NewToolCount/$NewToolCount** |"

        # Update ToolCount_ShouldBe test reference
        $content = $content -replace "Assert\.Equal\($currentToolCount, totalToolCount\)", "Assert.Equal($NewToolCount, totalToolCount)"

        # Update tool count mentions in text
        $content = $content -replace "$currentToolCount total tools", "$NewToolCount total tools"
        $content = $content -replace "\($currentToolCount tools\)", "($NewToolCount tools)"

        $changesMade += "Updated tool count: $currentToolCount → $NewToolCount"
    }
    else {
        Write-Warning "Could not find current tool count in ROADMAP.md"
    }
}

# 3. Mark Phase Complete
if ($MarkPhaseComplete) {
    Write-Host "Marking Phase $MarkPhaseComplete as complete..." -ForegroundColor Yellow

    # Find the phase header and mark it complete
    $phasePattern = "(\*\*Phase $MarkPhaseComplete.*?\*\*)\s*\n\*\*Status:\*\*\s+🟡\s+(.+?)\n"

    if ($content -match $phasePattern) {
        $replacement = "`$1`n**Status:** ✅ **100% COMPLETE**`n"
        $content = $content -replace $phasePattern, $replacement

        $changesMade += "Marked Phase $MarkPhaseComplete as complete"
    }
    else {
        Write-Warning "Could not find Phase $MarkPhaseComplete in ROADMAP.md"
    }
}

# 4. Add Milestone
if ($AddMilestone) {
    Write-Host "Adding milestone..." -ForegroundColor Yellow

    # Find the Recent Milestones section and add to top
    $milestonesPattern = "(### Recent Milestones\s*\n\s*\n)"

    if ($content -match $milestonesPattern) {
        $replacement = "`${1}- $MilestoneText`n"
        $content = $content -replace $milestonesPattern, $replacement

        $changesMade += "Added milestone entry"
    }
    else {
        Write-Warning "Could not find Recent Milestones section in ROADMAP.md"
    }
}

# 5. Update Last Modified Date
if ($UpdateLastModified) {
    Write-Host "Updating last modified date to: $today" -ForegroundColor Yellow

    # Update the footer "Last Updated" field
    $content = $content -replace "\*\*Last Updated:\*\*\s+\d{4}-\d{2}-\d{2}.*?\n",
        "**Last Updated:** $today`n"

    $changesMade += "Updated last modified date to $today"
}

# Write updated content
Write-Host "`nWriting updates to ROADMAP.md..." -ForegroundColor Cyan
Set-Content -Path $roadmapPath -Value $content -NoNewline

# Summary
Write-Host "`n=== Update Summary ===" -ForegroundColor Green
if ($changesMade.Count -eq 0) {
    Write-Host "No changes made to ROADMAP.md" -ForegroundColor Yellow
}
else {
    foreach ($change in $changesMade) {
        Write-Host "✓ $change" -ForegroundColor Green
    }
}

Write-Host "`nBackup saved to: $backupPath" -ForegroundColor Cyan
Write-Host "Updated file: $roadmapPath" -ForegroundColor Cyan
Write-Host "`nTo restore from backup: Copy-Item '$backupPath' '$roadmapPath' -Force" -ForegroundColor DarkGray
