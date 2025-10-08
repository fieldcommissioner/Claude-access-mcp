#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Creates a minimal Access database for testing the Access MCP Server.

.DESCRIPTION
    This script creates a test Access database (Minimal.accdb) with sample tables
    to support Phase 2 DDL tool development and testing. The database includes:
    - A simple Products table with various data types
    - A Categories table for relationship testing
    - Sample data for query testing

.PARAMETER OutputPath
    Path where the test database will be created. Defaults to tests/TestData/test-database.db

.EXAMPLE
    .\create-test-database.ps1
    Creates the test database in the default location

.EXAMPLE
    .\create-test-database.ps1 -OutputPath "C:\custom\path\test.accdb"
    Creates the test database in a custom location

.NOTES
    Requires: Microsoft Access Database Engine (ACE) OLEDB driver
    The database created is compatible with Access 2007+ (.accdb format)
#>

param(
    [string]$OutputPath = "$PSScriptRoot\..\tests\TestDatabases\Minimal.accdb"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

# Resolve to absolute path
$OutputPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputPath)
$OutputDir = Split-Path -Parent $OutputPath

Write-Host "Access MCP Server - Test Database Creator" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

# Check if output directory exists
if (-not (Test-Path $OutputDir)) {
    Write-Host "Creating output directory: $OutputDir" -ForegroundColor Yellow
    New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null
}

# Check if database already exists
if (Test-Path $OutputPath) {
    Write-Host "WARNING: Database already exists at: $OutputPath" -ForegroundColor Yellow
    $response = Read-Host "Overwrite? (y/N)"
    if ($response -ne 'y' -and $response -ne 'Y') {
        Write-Host "Operation cancelled." -ForegroundColor Yellow
        exit 0
    }
    Write-Host "Removing existing database..." -ForegroundColor Yellow
    Remove-Item $OutputPath -Force
}

Write-Host "Creating test database: $OutputPath" -ForegroundColor Green

# Create the database using ADOX (ADO Extensions for DDL and Security)
try {
    $catalog = New-Object -ComObject ADOX.Catalog
    $connectionString = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=$OutputPath"

    Write-Host "  - Initializing database..." -ForegroundColor Gray
    $catalog.Create($connectionString)

    # Create connection for adding tables and data
    $conn = New-Object -ComObject ADODB.Connection
    $conn.Open($connectionString)

    Write-Host "  - Creating Categories table..." -ForegroundColor Gray
    $conn.Execute(@"
CREATE TABLE Categories (
    CategoryID AUTOINCREMENT PRIMARY KEY,
    CategoryName TEXT(50) NOT NULL,
    Description MEMO
)
"@) | Out-Null

    Write-Host "  - Creating Products table..." -ForegroundColor Gray
    $conn.Execute(@"
CREATE TABLE Products (
    ProductID AUTOINCREMENT PRIMARY KEY,
    ProductName TEXT(100) NOT NULL,
    CategoryID LONG,
    UnitPrice CURRENCY,
    UnitsInStock INTEGER,
    Discontinued YESNO DEFAULT No,
    LaunchDate DATETIME,
    CONSTRAINT FK_Products_Categories FOREIGN KEY (CategoryID) REFERENCES Categories(CategoryID)
)
"@) | Out-Null

    Write-Host "  - Inserting sample Categories..." -ForegroundColor Gray
    $conn.Execute("INSERT INTO Categories (CategoryName, Description) VALUES ('Electronics', 'Electronic devices and accessories')") | Out-Null
    $conn.Execute("INSERT INTO Categories (CategoryName, Description) VALUES ('Books', 'Books and literature')") | Out-Null
    $conn.Execute("INSERT INTO Categories (CategoryName, Description) VALUES ('Clothing', 'Apparel and fashion items')") | Out-Null

    Write-Host "  - Inserting sample Products..." -ForegroundColor Gray
    $conn.Execute("INSERT INTO Products (ProductName, CategoryID, UnitPrice, UnitsInStock, Discontinued, LaunchDate) VALUES ('Laptop', 1, 899.99, 15, No, #2024-01-15#)") | Out-Null
    $conn.Execute("INSERT INTO Products (ProductName, CategoryID, UnitPrice, UnitsInStock, Discontinued, LaunchDate) VALUES ('Wireless Mouse', 1, 29.99, 50, No, #2024-02-01#)") | Out-Null
    $conn.Execute("INSERT INTO Products (ProductName, CategoryID, UnitPrice, UnitsInStock, Discontinued, LaunchDate) VALUES ('Programming Book', 2, 49.95, 30, No, #2024-03-10#)") | Out-Null
    $conn.Execute("INSERT INTO Products (ProductName, CategoryID, UnitPrice, UnitsInStock, Discontinued, LaunchDate) VALUES ('T-Shirt', 3, 19.99, 100, No, #2024-01-20#)") | Out-Null
    $conn.Execute("INSERT INTO Products (ProductName, CategoryID, UnitPrice, UnitsInStock, Discontinued, LaunchDate) VALUES ('Vintage Keyboard', 1, 149.99, 5, Yes, #2020-05-15#)") | Out-Null

    Write-Host "  - Creating indexes..." -ForegroundColor Gray
    $conn.Execute("CREATE INDEX IX_Products_CategoryID ON Products(CategoryID)") | Out-Null
    $conn.Execute("CREATE INDEX IX_Products_ProductName ON Products(ProductName)") | Out-Null

    # Close connections
    $conn.Close()
    [System.Runtime.Interopservices.Marshal]::ReleaseComObject($conn) | Out-Null
    [System.Runtime.Interopservices.Marshal]::ReleaseComObject($catalog) | Out-Null

    Write-Host ""
    Write-Host "SUCCESS: Test database created successfully!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Database Details:" -ForegroundColor Cyan
    Write-Host "  Location: $OutputPath" -ForegroundColor White
    Write-Host "  Size: $([math]::Round((Get-Item $OutputPath).Length / 1KB, 2)) KB" -ForegroundColor White
    Write-Host ""
    Write-Host "Database Schema:" -ForegroundColor Cyan
    Write-Host "  Tables:" -ForegroundColor White
    Write-Host "    - Categories (3 records)" -ForegroundColor Gray
    Write-Host "    - Products (5 records)" -ForegroundColor Gray
    Write-Host ""
    Write-Host "Usage with Access MCP Server:" -ForegroundColor Cyan
    Write-Host "  Connection string: Provider=Microsoft.ACE.OLEDB.12.0;Data Source=$OutputPath" -ForegroundColor White
    Write-Host ""

    exit 0

} catch {
    Write-Host ""
    Write-Host "ERROR: Failed to create test database" -ForegroundColor Red
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
    Write-Host "Troubleshooting:" -ForegroundColor Yellow
    Write-Host "  1. Ensure Microsoft Access Database Engine is installed" -ForegroundColor Gray
    Write-Host "  2. Download from: https://www.microsoft.com/en-us/download/details.aspx?id=54920" -ForegroundColor Gray
    Write-Host "  3. For 64-bit systems, install the 64-bit version" -ForegroundColor Gray
    Write-Host ""

    # Cleanup on error
    if (Test-Path $OutputPath) {
        Remove-Item $OutputPath -Force -ErrorAction SilentlyContinue
    }

    exit 1
}
