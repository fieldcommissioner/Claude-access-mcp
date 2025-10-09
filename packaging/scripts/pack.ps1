#!/usr/bin/env pwsh
#
# Packaging script for Access MCP Server
# Creates .mcpb bundle for Claude Desktop distribution
#

param(
    [Parameter(Mandatory=$false)]
    [string]$Version = "1.0.0",

    [Parameter(Mandatory=$false)]
    [string]$OutputDir = "dist"
)

# Script configuration
$ErrorActionPreference = "Stop"
$ProjectRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$PackagingDir = Join-Path $ProjectRoot "packaging"
$ServerDir = Join-Path $PackagingDir "server"
$ManifestPath = Join-Path $PackagingDir "manifest.json"
$DistDir = Join-Path $ProjectRoot $OutputDir

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Access MCP Server - Packaging Script" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Validate prerequisites
Write-Host "Validating prerequisites..." -ForegroundColor Green

# Check MCPB CLI
$mcpbVersion = & mcpb --version 2>$null
if ($LASTEXITCODE -ne 0) {
    Write-Error "MCPB CLI not found. Install with: npm install -g @anthropic-ai/mcpb"
    exit 1
}
Write-Host "  MCPB CLI:    v$mcpbVersion" -ForegroundColor Gray

# Check server build output
if (-not (Test-Path $ServerDir)) {
    Write-Error "Server directory not found: $ServerDir. Run build.ps1 first."
    exit 1
}
Write-Host "  Server Dir:  $ServerDir" -ForegroundColor Gray

# Check manifest
if (-not (Test-Path $ManifestPath)) {
    Write-Error "Manifest not found: $ManifestPath"
    exit 1
}
Write-Host "  Manifest:    $ManifestPath" -ForegroundColor Gray

# Update manifest version
Write-Host ""
Write-Host "Updating manifest version to $Version..." -ForegroundColor Green
$manifest = Get-Content $ManifestPath -Raw | ConvertFrom-Json
$manifest.version = $Version
$manifest | ConvertTo-Json -Depth 10 | Set-Content $ManifestPath
Write-Host "  Updated manifest.json" -ForegroundColor Gray

# Create output directory
Write-Host ""
Write-Host "Preparing output directory..." -ForegroundColor Green
if (-not (Test-Path $DistDir)) {
    New-Item -ItemType Directory -Path $DistDir -Force | Out-Null
    Write-Host "  Created: $DistDir" -ForegroundColor Gray
} else {
    Write-Host "  Using existing: $DistDir" -ForegroundColor Gray
}

# Create MCPB bundle
Write-Host ""
Write-Host "Creating MCPB bundle..." -ForegroundColor Green
$BundleName = "access-mcp-server-v$Version.mcpb"
$BundlePath = Join-Path $DistDir $BundleName

Push-Location $PackagingDir
try {
    # Run mcpb pack (syntax: mcpb pack [directory] [output])
    $mcpbOutput = & mcpb pack . $BundlePath 2>&1
    if ($LASTEXITCODE -ne 0) {
        Write-Error "MCPB pack failed with exit code $LASTEXITCODE`n$mcpbOutput"
        exit $LASTEXITCODE
    }
    Write-Host $mcpbOutput
} finally {
    Pop-Location
}

# Verify bundle creation
Write-Host ""
Write-Host "Verifying bundle..." -ForegroundColor Green
if (-not (Test-Path $BundlePath)) {
    Write-Error "Bundle not created: $BundlePath"
    exit 1
}

$BundleSize = (Get-Item $BundlePath).Length / 1MB
Write-Host "  Bundle:      $BundlePath" -ForegroundColor Gray
Write-Host "  Size:        $([math]::Round($BundleSize, 2)) MB" -ForegroundColor Gray

# Success
Write-Host ""
Write-Host "========================================" -ForegroundColor Green
Write-Host "Packaging completed successfully!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Green
Write-Host ""
Write-Host "Bundle created: $BundlePath" -ForegroundColor Yellow
Write-Host ""
Write-Host "To install in Claude Desktop:" -ForegroundColor Cyan
Write-Host "  1. Open Claude Desktop" -ForegroundColor White
Write-Host "  2. Go to Settings > Developer > MCP Servers" -ForegroundColor White
Write-Host "  3. Click 'Install from file' and select the .mcpb file" -ForegroundColor White
Write-Host ""

exit 0
