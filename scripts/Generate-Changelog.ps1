<#
.SYNOPSIS
    Generates CHANGELOG.md entries from git commit messages since the last tag.

.DESCRIPTION
    This script analyzes git commit messages using Conventional Commits format
    and generates structured CHANGELOG.md entries categorized by type:
    - feat → Added
    - fix → Fixed
    - docs → Documentation
    - refactor/perf → Changed
    - test → Testing

    Designed for use in release workflows (manual or automated).

.PARAMETER Since
    Git ref to generate changelog since (default: last tag)

.PARAMETER Output
    Output mode: 'console' (default), 'file' (append to CHANGELOG.md), or 'return' (return string)

.PARAMETER IncludeBreaking
    Highlight breaking changes in separate section

.EXAMPLE
    .\Generate-Changelog.ps1
    Generates changelog since last tag and prints to console

.EXAMPLE
    .\Generate-Changelog.ps1 -Since "v1.0.5" -Output file
    Generates changelog since v1.0.5 and appends to CHANGELOG.md

.EXAMPLE
    .\Generate-Changelog.ps1 -IncludeBreaking
    Generates changelog with breaking changes highlighted
#>

param(
    [Parameter(Mandatory=$false)]
    [string]$Since,

    [Parameter(Mandatory=$false)]
    [ValidateSet('console', 'file', 'return')]
    [string]$Output = 'console',

    [switch]$IncludeBreaking
)

$ErrorActionPreference = "Stop"

# Determine script root
$scriptRoot = if ($PSScriptRoot) { Split-Path -Parent $PSScriptRoot } else { Get-Location }

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Changelog Generation Script" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Auto-detect last tag if not specified
if (-not $Since) {
    try {
        $tags = git tag -l "v*" --sort=-version:refname 2>$null
        if ($tags -and $tags.Count -gt 0) {
            $Since = $tags[0]
            Write-Host "Auto-detected last tag: $Since" -ForegroundColor Yellow
        } else {
            Write-Warning "No tags found. Using all commits."
            $Since = ""
        }
    } catch {
        Write-Warning "Could not detect tags. Using all commits."
        $Since = ""
    }
}

# Get commits since specified ref
$commitRange = if ($Since) { "$Since..HEAD" } else { "HEAD" }
Write-Host "Analyzing commits: $commitRange" -ForegroundColor Gray
Write-Host ""

$commits = git log $commitRange --pretty=format:"%H|%s|%b" 2>$null
if ($LASTEXITCODE -ne 0 -or -not $commits) {
    Write-Warning "No commits found in range $commitRange"
    exit 0
}

# Parse commits into categories
$categories = @{
    'Added' = @()
    'Changed' = @()
    'Fixed' = @()
    'Documentation' = @()
    'Testing' = @()
    'Breaking' = @()
}

foreach ($line in $commits) {
    if (-not $line) { continue }

    $parts = $line -split '\|', 3
    $hash = $parts[0].Substring(0, 7)  # Short hash
    $subject = $parts[1]
    $body = if ($parts.Count -gt 2) { $parts[2] } else { "" }

    # Parse conventional commit format: type(scope): message
    if ($subject -match '^(\w+)(\([^\)]+\))?: (.+)$') {
        $type = $Matches[1].ToLower()
        $scope = if ($Matches[2]) { $Matches[2].Trim('(', ')') } else { "" }
        $message = $Matches[3]

        # Check for breaking change
        $isBreaking = $body -match 'BREAKING CHANGE' -or $subject -match '!'

        if ($isBreaking -and $IncludeBreaking) {
            $categories['Breaking'] += "- **BREAKING:** $message"
        }

        # Categorize by type
        switch ($type) {
            'feat'     { $categories['Added'] += "- $message" }
            'add'      { $categories['Added'] += "- $message" }
            'fix'      { $categories['Fixed'] += "- $message" }
            'docs'     { $categories['Documentation'] += "- $message" }
            'refactor' { $categories['Changed'] += "- $message" }
            'perf'     { $categories['Changed'] += "- $message" }
            'style'    { $categories['Changed'] += "- $message" }
            'test'     { $categories['Testing'] += "- $message" }
            'chore'    { } # Skip chore commits
            default    { $categories['Changed'] += "- $message" }
        }
    } else {
        # Non-conventional commit - add to Changed
        $categories['Changed'] += "- $subject"
    }
}

# Generate changelog markdown
$changelog = @()
$changelog += "## [Unreleased]"
$changelog += ""

$hasContent = $false

# Add breaking changes first (if any)
if ($IncludeBreaking -and $categories['Breaking'].Count -gt 0) {
    $changelog += "### ⚠️ Breaking Changes"
    $changelog += ""
    $changelog += $categories['Breaking']
    $changelog += ""
    $hasContent = $true
}

# Add each category if it has entries
foreach ($category in @('Added', 'Changed', 'Fixed', 'Documentation', 'Testing')) {
    if ($categories[$category].Count -gt 0) {
        $changelog += "### $category"
        $changelog += ""
        $changelog += $categories[$category]
        $changelog += ""
        $hasContent = $true
    }
}

if (-not $hasContent) {
    Write-Warning "No conventional commits found. Nothing to add to changelog."
    exit 0
}

# Output changelog
$changelogText = $changelog -join "`n"

Write-Host "Generated Changelog:" -ForegroundColor Green
Write-Host "-------------------" -ForegroundColor Gray
Write-Host $changelogText
Write-Host "-------------------" -ForegroundColor Gray
Write-Host ""

switch ($Output) {
    'console' {
        # Already printed above
        Write-Host "Changelog generated successfully!" -ForegroundColor Green
    }
    'file' {
        $changelogPath = Join-Path $scriptRoot "CHANGELOG.md"
        if (-not (Test-Path $changelogPath)) {
            Write-Error "CHANGELOG.md not found: $changelogPath"
            exit 1
        }

        # Read existing changelog
        $existingContent = Get-Content $changelogPath -Raw

        # Find insertion point (after header, before first version)
        if ($existingContent -match '(# Changelog.*?\n\n)(## \[)') {
            $header = $Matches[1]
            $restOfFile = $existingContent.Substring($header.Length)

            # Insert new content
            $newContent = $header + $changelogText + "`n`n" + $restOfFile

            # Write back to file
            Set-Content -Path $changelogPath -Value $newContent -NoNewline

            Write-Host "Changelog appended to: $changelogPath" -ForegroundColor Green
        } else {
            Write-Error "Could not find insertion point in CHANGELOG.md. Expected format: # Changelog header followed by ## [version] sections"
            exit 1
        }
    }
    'return' {
        return $changelogText
    }
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Green
Write-Host "Changelog generation complete!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Green
Write-Host ""
