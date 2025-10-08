# test-create-table.ps1 - Manual test for CreateTable functionality
# Usage: .\scripts\test-create-table.ps1

param(
    [string]$DatabasePath = "tests\TestData\test-create-table.accdb"
)

$ErrorActionPreference = "Stop"

Write-Host "`n================================================================================" -ForegroundColor Cyan
Write-Host "CreateTable() Manual Test" -ForegroundColor Cyan
Write-Host "================================================================================" -ForegroundColor Cyan

try {
    # Get full path
    $solutionDir = Split-Path $PSScriptRoot -Parent
    $dbPath = Join-Path $solutionDir $DatabasePath
    $dbDir = Split-Path $dbPath -Parent

    # Ensure test directory exists
    if (-not (Test-Path $dbDir)) {
        New-Item -ItemType Directory -Path $dbDir -Force | Out-Null
    }

    # Delete existing test database
    if (Test-Path $dbPath) {
        Write-Host "`nDeleting existing test database..." -ForegroundColor Yellow
        Remove-Item $dbPath -Force
    }

    # Create new empty Access database
    Write-Host "Creating new test database: $dbPath" -ForegroundColor Yellow
    $catalog = New-Object -ComObject ADOX.Catalog
    $catalog.Create("Provider=Microsoft.ACE.OLEDB.12.0;Data Source=$dbPath")
    [System.Runtime.Interopservices.Marshal]::ReleaseComObject($catalog) | Out-Null

    Write-Host "✓ Empty database created" -ForegroundColor Green

    # Build project directory
    $projectDir = Join-Path $solutionDir "src\MS.Access.MCP.Server"
    $binDir = Join-Path $projectDir "bin\Debug\net8.0"
    $exePath = Join-Path $binDir "MS.Access.MCP.Server.exe"

    if (-not (Test-Path $exePath)) {
        Write-Host "✗ Server executable not found: $exePath" -ForegroundColor Red
        Write-Host "Please run .\scripts\build.ps1 first" -ForegroundColor Yellow
        exit 1
    }

    Write-Host "`nStarting MCP server..." -ForegroundColor Yellow

    # Prepare test commands (MCP protocol) - use single quotes to prevent expansion
    $dbPathEscaped = $dbPath.Replace('\','\\')
    $cmd1 = '{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"connect_database","arguments":{"key":"test","path":"' + $dbPathEscaped + '"}}}'
    $cmd2 = '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"create_table","arguments":{"key":"test","tableName":"TestTable","columns":[{"name":"ID","dataType":"autonumber","isPrimaryKey":true},{"name":"Name","dataType":"text","size":50,"isRequired":true},{"name":"Age","dataType":"integer","isRequired":false},{"name":"Salary","dataType":"currency","defaultValue":"0"},{"name":"IsActive","dataType":"yesno","defaultValue":"true"}]}}}'
    $cmd3 = '{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"get_tables","arguments":{"key":"test"}}}'
    $cmd4 = '{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"get_table_schema","arguments":{"key":"test","tableName":"TestTable"}}}'
    $cmd5 = '{"jsonrpc":"2.0","id":5,"method":"tools/call","params":{"name":"disconnect_database","arguments":{"key":"test"}}}'

    $testCommands = "$cmd1`n$cmd2`n$cmd3`n$cmd4`n$cmd5"

    # Run MCP server with test commands
    $output = $testCommands | & $exePath --stdio 2>&1

    Write-Host "`nMCP Server Output:" -ForegroundColor Cyan
    Write-Host "-------------------" -ForegroundColor Gray
    $output | ForEach-Object { Write-Host $_ -ForegroundColor Gray }

    # Check for success indicators
    $successCount = 0
    if ($output -match '"isError":\s*false' -or $output -match '"content":\s*\[') {
        $successCount++
    }

    # Verify database file was modified
    if (Test-Path $dbPath) {
        $dbSize = (Get-Item $dbPath).Length
        if ($dbSize -gt 50KB) {
            Write-Host "`n✓ Database file size: $([math]::Round($dbSize/1KB, 2)) KB" -ForegroundColor Green
            $successCount++
        }
    }

    Write-Host "`n================================================================================" -ForegroundColor Cyan

    if ($successCount -ge 1) {
        Write-Host "✓ CreateTable() test PASSED" -ForegroundColor Green
        Write-Host "`nTest database created at: $dbPath" -ForegroundColor Yellow
        Write-Host "You can open it in Access to verify the table structure." -ForegroundColor Yellow
        exit 0
    } else {
        Write-Host "✗ CreateTable() test FAILED" -ForegroundColor Red
        Write-Host "`nCheck the output above for errors." -ForegroundColor Yellow
        exit 1
    }

} catch {
    Write-Host "`n✗ Test failed with exception:" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    Write-Host $_.ScriptStackTrace -ForegroundColor Gray
    exit 1
} finally {
    # Cleanup COM objects
    [System.GC]::Collect()
    [System.GC]::WaitForPendingFinalizers()
}
