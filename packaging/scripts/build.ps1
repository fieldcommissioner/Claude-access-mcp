#!/usr/bin/env pwsh
#
# Build script for Access MCP Server
# Builds and publishes the .NET project for MCPB packaging
#

param(
    [Parameter(Mandatory=$false)]
    [string]$Configuration = "Release",

    [Parameter(Mandatory=$false)]
    [string]$OutputDir = "packaging\server"
)

# Script configuration
$ErrorActionPreference = "Stop"
$ProjectRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$ProjectFile = Join-Path $ProjectRoot "src\MS.Access.MCP.Server\MS.Access.MCP.Server.csproj"
$PublishDir = Join-Path $ProjectRoot $OutputDir

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Access MCP Server - Build Script" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Validate project file exists
if (-not (Test-Path $ProjectFile)) {
    Write-Error "Project file not found: $ProjectFile"
    exit 1
}

Write-Host "Configuration: $Configuration" -ForegroundColor Yellow
Write-Host "Project File:  $ProjectFile" -ForegroundColor Yellow
Write-Host "Output Dir:    $PublishDir" -ForegroundColor Yellow
Write-Host ""

# Clean previous build output
Write-Host "Cleaning previous build output..." -ForegroundColor Green
if (Test-Path $PublishDir) {
    Remove-Item -Path $PublishDir -Recurse -Force
    Write-Host "  Removed: $PublishDir" -ForegroundColor Gray
}

# Restore dependencies
Write-Host ""
Write-Host "Restoring NuGet packages..." -ForegroundColor Green
dotnet restore $ProjectFile
if ($LASTEXITCODE -ne 0) {
    Write-Error "dotnet restore failed with exit code $LASTEXITCODE"
    exit $LASTEXITCODE
}

# Build project
Write-Host ""
Write-Host "Building project..." -ForegroundColor Green
dotnet build $ProjectFile -c $Configuration --no-restore
if ($LASTEXITCODE -ne 0) {
    Write-Error "dotnet build failed with exit code $LASTEXITCODE"
    exit $LASTEXITCODE
}

# Publish self-contained
Write-Host ""
Write-Host "Publishing self-contained build..." -ForegroundColor Green
dotnet publish $ProjectFile `
    -c $Configuration `
    --no-build `
    --self-contained true `
    -r win-x64 `
    -o $PublishDir `
    -p:PublishSingleFile=false `
    -p:PublishReadyToRun=true `
    -p:PublishTrimmed=false `
    -p:IncludeNativeLibrariesForSelfExtract=true

if ($LASTEXITCODE -ne 0) {
    Write-Error "dotnet publish failed with exit code $LASTEXITCODE"
    exit $LASTEXITCODE
}

# Verify output
Write-Host ""
Write-Host "Verifying build output..." -ForegroundColor Green
$ExePath = Join-Path $PublishDir "access-mcp-server.exe"
if (-not (Test-Path $ExePath)) {
    Write-Error "Expected executable not found: $ExePath"
    exit 1
}

$FileCount = (Get-ChildItem -Path $PublishDir -File | Measure-Object).Count
$TotalSize = (Get-ChildItem -Path $PublishDir -Recurse -File | Measure-Object -Property Length -Sum).Sum / 1MB

Write-Host "  Executable:  $ExePath" -ForegroundColor Gray
Write-Host "  File Count:  $FileCount" -ForegroundColor Gray
Write-Host "  Total Size:  $([math]::Round($TotalSize, 2)) MB" -ForegroundColor Gray

# Success
Write-Host ""
Write-Host "========================================" -ForegroundColor Green
Write-Host "Build completed successfully!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Green
Write-Host ""
Write-Host "Output directory: $PublishDir" -ForegroundColor Yellow
Write-Host ""

exit 0
