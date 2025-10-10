<#
.SYNOPSIS
    Updates version numbers across all project files for consistent versioning.

.DESCRIPTION
    This script updates version numbers in:
    - .csproj files (Version, FileVersion, InformationalVersion)
    - manifest.json (MCP package manifest)
    - ROADMAP.md (project roadmap header)
    - README.md (main documentation)

    Designed for use both locally and in CI/CD pipelines (GitHub Actions).

.PARAMETER NewVersion
    The new semantic version (e.g., "1.0.5")

.PARAMETER DryRun
    If specified, shows what would be changed without modifying files

.EXAMPLE
    .\Update-Version.ps1 -NewVersion "1.0.5"
    Updates all files to version 1.0.5

.EXAMPLE
    .\Update-Version.ps1 -NewVersion "1.1.0" -DryRun
    Preview changes without modifying files
#>

param(
    [Parameter(Mandatory=$true)]
    [ValidatePattern('^\d+\.\d+\.\d+(-[a-zA-Z0-9]+)?$')]
    [string]$NewVersion,

    [switch]$DryRun
)

$ErrorActionPreference = "Stop"

# Determine script root (works in both local and CI environments)
$scriptRoot = if ($PSScriptRoot) { Split-Path -Parent $PSScriptRoot } else { Get-Location }

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Version Update Script" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "New Version: $NewVersion" -ForegroundColor Yellow
Write-Host "Dry Run:     $DryRun" -ForegroundColor Yellow
Write-Host "Root Path:   $scriptRoot" -ForegroundColor Gray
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

Write-Host "Updating version numbers..." -ForegroundColor Cyan
Write-Host ""

# 1. Update .csproj file
$csprojPath = Join-Path $scriptRoot "src\MS.Access.MCP.Server\MS.Access.MCP.Server.csproj"
Update-FileVersion -FilePath $csprojPath `
    -Pattern '<Version>\d+\.\d+\.\d+</Version>' `
    -Replacement "<Version>$NewVersion</Version>" `
    -Description "Update .csproj Version property"

Update-FileVersion -FilePath $csprojPath `
    -Pattern '<FileVersion>\d+\.\d+\.\d+\.\d+</FileVersion>' `
    -Replacement "<FileVersion>$NewVersion.0</FileVersion>" `
    -Description "Update .csproj FileVersion property"

# 2. Update manifest.json
$manifestPath = Join-Path $scriptRoot "packaging\manifest.json"
Update-FileVersion -FilePath $manifestPath `
    -Pattern '"version":\s*"\d+\.\d+\.\d+"' `
    -Replacement "`"version`": `"$NewVersion`"" `
    -Description "Update manifest.json version"

# 3. Update ROADMAP.md header
$roadmapPath = Join-Path $scriptRoot "ROADMAP.md"
Update-FileVersion -FilePath $roadmapPath `
    -Pattern '\*\*Version:\*\* \d+\.\d+\.\d+' `
    -Replacement "**Version:** $NewVersion" `
    -Description "Update ROADMAP.md version header"

# 4. Update README.md (if version is mentioned)
$readmePath = Join-Path $scriptRoot "README.md"
if (Test-Path $readmePath) {
    $readmeContent = Get-Content $readmePath -Raw
    if ($readmeContent -match 'Version.{0,10}\d+\.\d+\.\d+') {
        Update-FileVersion -FilePath $readmePath `
            -Pattern 'Version.{0,10}\d+\.\d+\.\d+' `
            -Replacement "Version $NewVersion" `
            -Description "Update README.md version reference"
    }
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Summary" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

if ($filesChanged.Count -gt 0) {
    Write-Host "Files modified: $($filesChanged.Count)" -ForegroundColor Green
    foreach ($file in $filesChanged) {
        $relativePath = $file.Replace($scriptRoot, "").TrimStart("\")
        Write-Host "  - $relativePath" -ForegroundColor Gray
    }

    if ($DryRun) {
        Write-Host ""
        Write-Host "DRY RUN - No files were actually modified" -ForegroundColor Yellow
        Write-Host "Run without -DryRun to apply changes" -ForegroundColor Yellow
    } else {
        Write-Host ""
        Write-Host "Version successfully updated to $NewVersion" -ForegroundColor Green
        Write-Host ""
        Write-Host "Next steps:" -ForegroundColor Cyan
        Write-Host "  1. Review changes: git diff" -ForegroundColor Gray
        Write-Host "  2. Commit changes: git add -A && git commit -m 'chore: bump version to $NewVersion'" -ForegroundColor Gray
        Write-Host "  3. Tag release: git tag v$NewVersion" -ForegroundColor Gray
    }
} else {
    Write-Host "No files needed updating (already at version $NewVersion)" -ForegroundColor Yellow
}

Write-Host ""
