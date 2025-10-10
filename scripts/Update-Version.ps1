<#
.SYNOPSIS
    Updates version numbers and metadata across all project files for consistent versioning.

.DESCRIPTION
    This script updates version numbers and metadata in:
    - .csproj files (Version, FileVersion)
    - manifest.json (MCP package manifest)
    - ROADMAP.md (version header, last updated date, footer metadata)
    - README.md (badges, quick stats, footer metadata)
    - CONTRIBUTING.md (footer metadata)
    - VERSION_MANAGEMENT.md (footer metadata)
    - CHANGELOG.md (version comparison links)

    Designed for use both locally and in CI/CD pipelines (GitHub Actions).

.PARAMETER NewVersion
    The new semantic version (e.g., "1.0.5")

.PARAMETER Date
    The date to use for "Last Updated" fields (defaults to today in yyyy-MM-dd format)

.PARAMETER PreviousVersion
    The previous version for CHANGELOG comparison links (optional, auto-detected from git tags if not provided)

.PARAMETER DryRun
    If specified, shows what would be changed without modifying files

.EXAMPLE
    .\Update-Version.ps1 -NewVersion "1.0.5"
    Updates all files to version 1.0.5 with today's date

.EXAMPLE
    .\Update-Version.ps1 -NewVersion "1.1.0" -Date "2025-10-15" -DryRun
    Preview changes with a specific date without modifying files

.EXAMPLE
    .\Update-Version.ps1 -NewVersion "1.0.6" -PreviousVersion "1.0.5"
    Updates version and explicitly sets the previous version for CHANGELOG links
#>

param(
    [Parameter(Mandatory=$true)]
    [ValidatePattern('^\d+\.\d+\.\d+(-[a-zA-Z0-9]+)?$')]
    [string]$NewVersion,

    [Parameter(Mandatory=$false)]
    [string]$Date = (Get-Date -Format "yyyy-MM-dd"),

    [Parameter(Mandatory=$false)]
    [ValidatePattern('^\d+\.\d+\.\d+(-[a-zA-Z0-9]+)?$')]
    [string]$PreviousVersion,

    [switch]$DryRun
)

$ErrorActionPreference = "Stop"

# Determine script root (works in both local and CI environments)
$scriptRoot = if ($PSScriptRoot) { Split-Path -Parent $PSScriptRoot } else { Get-Location }

# Auto-detect previous version from git tags if not provided
if (-not $PreviousVersion) {
    try {
        $tags = git tag -l "v*" --sort=-version:refname 2>$null
        if ($tags -and $tags.Count -gt 0) {
            # Get the most recent tag
            $latestTag = $tags[0] -replace '^v', ''
            $PreviousVersion = $latestTag
            Write-Verbose "Auto-detected previous version: $PreviousVersion"
        }
    } catch {
        Write-Verbose "Could not auto-detect previous version from git tags"
    }
}

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Version & Metadata Update Script" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "New Version:      $NewVersion" -ForegroundColor Yellow
Write-Host "Update Date:      $Date" -ForegroundColor Yellow
Write-Host "Previous Version: $($PreviousVersion ?? 'N/A')" -ForegroundColor Yellow
Write-Host "Dry Run:          $DryRun" -ForegroundColor Yellow
Write-Host "Root Path:        $scriptRoot" -ForegroundColor Gray
Write-Host ""

# Track changes
$filesChanged = @()

function Update-FileVersion {
    param(
        [string]$FilePath,
        [string]$Pattern,
        [string]$Replacement,
        [string]$Description
    )

    if (-not (Test-Path $FilePath)) {
        Write-Warning "File not found: $FilePath"
        return
    }

    $content = Get-Content $FilePath -Raw
    $newContent = $content -replace $Pattern, $Replacement

    if ($content -ne $newContent) {
        Write-Host "✓ $Description" -ForegroundColor Green
        Write-Host "  File: $FilePath" -ForegroundColor Gray

        if (-not $DryRun) {
            Set-Content -Path $FilePath -Value $newContent -NoNewline
        }

        $script:filesChanged += $FilePath
    } else {
        Write-Host "○ $Description (no change needed)" -ForegroundColor Gray
    }
}

Write-Host "Updating version numbers and metadata..." -ForegroundColor Cyan
Write-Host ""

# ============================================================================
# 1. Update .csproj file
# ============================================================================
Write-Host "[1/8] Updating .csproj file..." -ForegroundColor Cyan
$csprojPath = Join-Path $scriptRoot "src\MS.Access.MCP.Server\MS.Access.MCP.Server.csproj"
Update-FileVersion -FilePath $csprojPath `
    -Pattern '<Version>\d+\.\d+\.\d+</Version>' `
    -Replacement "<Version>$NewVersion</Version>" `
    -Description "Update .csproj Version property"

Update-FileVersion -FilePath $csprojPath `
    -Pattern '<FileVersion>\d+\.\d+\.\d+\.\d+</FileVersion>' `
    -Replacement "<FileVersion>$NewVersion.0</FileVersion>" `
    -Description "Update .csproj FileVersion property"

# ============================================================================
# 2. Update manifest.json
# ============================================================================
Write-Host ""
Write-Host "[2/8] Updating manifest.json..." -ForegroundColor Cyan
$manifestPath = Join-Path $scriptRoot "packaging\manifest.json"
Update-FileVersion -FilePath $manifestPath `
    -Pattern '"version":\s*"\d+\.\d+\.\d+"' `
    -Replacement "`"version`": `"$NewVersion`"" `
    -Description "Update manifest.json version"

# ============================================================================
# 3. Update ROADMAP.md (version header + last updated date + footer)
# ============================================================================
Write-Host ""
Write-Host "[3/8] Updating ROADMAP.md..." -ForegroundColor Cyan
$roadmapPath = Join-Path $scriptRoot "ROADMAP.md"
Update-FileVersion -FilePath $roadmapPath `
    -Pattern '\*\*Version:\*\* \d+\.\d+\.\d+[^\)]*' `
    -Replacement "**Version:** $NewVersion" `
    -Description "Update ROADMAP.md version header (line 3)"

Update-FileVersion -FilePath $roadmapPath `
    -Pattern '\*\*Last Updated:\*\* \d{4}-\d{2}-\d{2}' `
    -Replacement "**Last Updated:** $Date" `
    -Description "Update ROADMAP.md last updated date"

Update-FileVersion -FilePath $roadmapPath `
    -Pattern '(^---\s*\r?\n\s*\*\*Last Updated:\*\*)[^\r\n]*(\r?\n\s*\*\*Next Review:\*\*[^\r\n]*\r?\n\s*\*\*Version:\*\*\s*)\d+\.\d+\.\d+[^\r\n]*(\r?\n\s*\*\*Next Version:\*\*)' `
    -Replacement "`$1 $Date`$2$NewVersion (Production Ready)`$3" `
    -Description "Update ROADMAP.md footer metadata"

# ============================================================================
# 4. Update README.md (badges + quick stats + footer)
# ============================================================================
Write-Host ""
Write-Host "[4/8] Updating README.md..." -ForegroundColor Cyan
$readmePath = Join-Path $scriptRoot "README.md"

Update-FileVersion -FilePath $readmePath `
    -Pattern '\[!\[Version\]\([^\)]*version-\d+\.\d+\.\d+-[^\)]*\)\]' `
    -Replacement "[![Version](https://img.shields.io/badge/version-$NewVersion-blue)]" `
    -Description "Update README.md version badge"

Update-FileVersion -FilePath $readmePath `
    -Pattern '\*\*Version:\*\* \d+\.\d+\.\d+[^\r\n]*' `
    -Replacement "**Version:** $NewVersion (Production Ready)" `
    -Description "Update README.md Quick Stats version"

Update-FileVersion -FilePath $readmePath `
    -Pattern '(^---\s*\r?\n\s*\*\*Last Updated:\*\*)[^\r\n]*(\r?\n\s*\*\*Version:\*\*\s*)\d+\.\d+\.\d+[^\r\n]*' `
    -Replacement "`$1 $Date`$2$NewVersion (Production Ready)" `
    -Description "Update README.md footer metadata"

# ============================================================================
# 5. Update CONTRIBUTING.md (footer)
# ============================================================================
Write-Host ""
Write-Host "[5/8] Updating CONTRIBUTING.md..." -ForegroundColor Cyan
$contributingPath = Join-Path $scriptRoot "CONTRIBUTING.md"
Update-FileVersion -FilePath $contributingPath `
    -Pattern '\*\*Last Updated:\*\* \d{4}-\d{2}-\d{2}' `
    -Replacement "**Last Updated:** $Date" `
    -Description "Update CONTRIBUTING.md last updated date"

Update-FileVersion -FilePath $contributingPath `
    -Pattern '(^---\s*\r?\n\s*\*\*Last Updated:\*\*[^\r\n]*\r?\n\s*\*\*Version:\*\*\s*)\d+\.\d+\.\d+' `
    -Replacement "`$1$NewVersion" `
    -Description "Update CONTRIBUTING.md version"

# ============================================================================
# 6. Update VERSION_MANAGEMENT.md (footer)
# ============================================================================
Write-Host ""
Write-Host "[6/8] Updating VERSION_MANAGEMENT.md..." -ForegroundColor Cyan
$versionDocPath = Join-Path $scriptRoot "docs\developer\VERSION_MANAGEMENT.md"
Update-FileVersion -FilePath $versionDocPath `
    -Pattern '\*\*Last Updated:\*\* \d{4}-\d{2}-\d{2}' `
    -Replacement "**Last Updated:** $Date" `
    -Description "Update VERSION_MANAGEMENT.md last updated date"

Update-FileVersion -FilePath $versionDocPath `
    -Pattern '\*\*Current Version:\*\* \d+\.\d+\.\d+' `
    -Replacement "**Current Version:** $NewVersion" `
    -Description "Update VERSION_MANAGEMENT.md current version"

# ============================================================================
# 7. Update CHANGELOG.md (comparison links)
# ============================================================================
Write-Host ""
Write-Host "[7/8] Updating CHANGELOG.md..." -ForegroundColor Cyan
$changelogPath = Join-Path $scriptRoot "CHANGELOG.md"
if ($PreviousVersion) {
    # Update the comparison link for the new version
    Update-FileVersion -FilePath $changelogPath `
        -Pattern "\[$PreviousVersion\]:[^\r\n]*" `
        -Replacement "[$NewVersion]: https://github.com/fieldcommissioner/Claude-access-mcp/compare/v$PreviousVersion...v$NewVersion`r`n[$PreviousVersion]:" `
        -Description "Add CHANGELOG.md comparison link for v$NewVersion"
} else {
    Write-Host "○ CHANGELOG.md comparison links (skipped - no previous version)" -ForegroundColor Gray
}

# ============================================================================
# 8. Update any other version references in markdown files
# ============================================================================
Write-Host ""
Write-Host "[8/8] Checking for other version references..." -ForegroundColor Cyan
$otherMdFiles = @(
    (Join-Path $scriptRoot "docs\project\PROJECT_COMPLETE.md"),
    (Join-Path $scriptRoot "docs\project\PHASE5_COMPLETE.md")
)

foreach ($mdFile in $otherMdFiles) {
    if (Test-Path $mdFile) {
        $content = Get-Content $mdFile -Raw
        if ($content -match 'Version.{0,20}\d+\.\d+\.\d+' -or $content -match '\d{4}-\d{2}-\d{2}') {
            Write-Host "  Found version/date references in: $mdFile" -ForegroundColor Gray
            Write-Host "  Note: These files may need manual review" -ForegroundColor Yellow
        }
    }
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Summary" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

if ($filesChanged.Count -gt 0) {
    Write-Host "Files modified: $($filesChanged.Count)" -ForegroundColor Green
    Write-Host ""
    foreach ($file in $filesChanged) {
        $relativePath = $file.Replace($scriptRoot, "").TrimStart("\").TrimStart("/")
        Write-Host "  ✓ $relativePath" -ForegroundColor Gray
    }

    if ($DryRun) {
        Write-Host ""
        Write-Host "========================================" -ForegroundColor Yellow
        Write-Host "DRY RUN - No files were actually modified" -ForegroundColor Yellow
        Write-Host "========================================" -ForegroundColor Yellow
        Write-Host ""
        Write-Host "To apply these changes, run without -DryRun:" -ForegroundColor White
        Write-Host "  .\scripts\Update-Version.ps1 -NewVersion $NewVersion" -ForegroundColor Cyan
    } else {
        Write-Host ""
        Write-Host "========================================" -ForegroundColor Green
        Write-Host "Success! Version updated to $NewVersion" -ForegroundColor Green
        Write-Host "========================================" -ForegroundColor Green
        Write-Host ""
        Write-Host "Changes Applied:" -ForegroundColor Cyan
        Write-Host "  • Version number: $NewVersion" -ForegroundColor White
        Write-Host "  • Last updated date: $Date" -ForegroundColor White
        if ($PreviousVersion) {
            Write-Host "  • CHANGELOG links: v$PreviousVersion → v$NewVersion" -ForegroundColor White
        }
        Write-Host ""
        Write-Host "Next Steps:" -ForegroundColor Cyan
        Write-Host "  1. Review changes:" -ForegroundColor White
        Write-Host "     git diff" -ForegroundColor Gray
        Write-Host ""
        Write-Host "  2. Commit changes:" -ForegroundColor White
        Write-Host "     git add -A" -ForegroundColor Gray
        Write-Host "     git commit -m `"chore: bump version to $NewVersion`"" -ForegroundColor Gray
        Write-Host ""
        Write-Host "  3. Tag release:" -ForegroundColor White
        Write-Host "     git tag v$NewVersion -a -m `"Release v$NewVersion`"" -ForegroundColor Gray
        Write-Host ""
        Write-Host "  4. Push changes:" -ForegroundColor White
        Write-Host "     git push origin master --tags" -ForegroundColor Gray
    }
} else {
    Write-Host "No files needed updating" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "All files are already at version $NewVersion with date $Date" -ForegroundColor Gray
}

Write-Host ""
