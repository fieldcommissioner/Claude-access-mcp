# clean-logs.ps1 - Clean up old log files
# Usage: .\scripts\clean-logs.ps1 [-KeepDays 7] [-DryRun]

param(
    [int]$KeepDays = 7,
    [switch]$DryRun
)

$logDir = Join-Path $PSScriptRoot "..\logs"

if (-not (Test-Path $logDir)) {
    Write-Host "No logs directory found. Nothing to clean." -ForegroundColor Yellow
    exit 0
}

$cutoffDate = (Get-Date).AddDays(-$KeepDays)
$sessionLogs = Get-ChildItem -Path $logDir -Filter "session-*.log" | Where-Object { $_.LastWriteTime -lt $cutoffDate }

Write-Host "Log Cleanup Utility" -ForegroundColor Cyan
Write-Host "===================" -ForegroundColor Cyan
Write-Host "Keep Days: $KeepDays"
Write-Host "Cutoff Date: $($cutoffDate.ToString('yyyy-MM-dd HH:mm:ss'))"
Write-Host "Dry Run: $DryRun`n"

if ($sessionLogs.Count -eq 0) {
    Write-Host "No old session logs to clean." -ForegroundColor Green
    exit 0
}

Write-Host "Found $($sessionLogs.Count) old session log(s) to remove:" -ForegroundColor Yellow

$totalSize = 0
foreach ($log in $sessionLogs) {
    $totalSize += $log.Length
    Write-Host "  - $($log.Name) ($('{0:N2}' -f ($log.Length / 1KB)) KB, Last Modified: $($log.LastWriteTime.ToString('yyyy-MM-dd HH:mm')))"
}

Write-Host "`nTotal space to reclaim: $('{0:N2}' -f ($totalSize / 1KB)) KB" -ForegroundColor Cyan

if ($DryRun) {
    Write-Host "`n[DRY RUN] No files were deleted." -ForegroundColor Yellow
} else {
    $confirmation = Read-Host "`nDelete these files? (Y/N)"
    if ($confirmation -eq 'Y' -or $confirmation -eq 'y') {
        foreach ($log in $sessionLogs) {
            Remove-Item $log.FullName -Force
            Write-Host "✓ Deleted: $($log.Name)" -ForegroundColor Green
        }
        Write-Host "`nCleanup complete!" -ForegroundColor Green
    } else {
        Write-Host "`nCleanup cancelled." -ForegroundColor Yellow
    }
}
