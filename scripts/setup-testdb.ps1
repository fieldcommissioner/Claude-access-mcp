#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Create test databases for MS Access MCP Server.

.DESCRIPTION
    Creates test databases with sample schema and data:
    - Minimal.accdb: MS Access database with Categories/Products tables
    - test-database.db: SQLite database for comparison testing
    - Sample data for testing queries and operations

.PARAMETER OutputPath
    Custom output directory for test databases. Default: tests/TestDatabases

.PARAMETER Force
    Overwrite existing test databases.

.PARAMETER Quiet
    Suppress progress messages.

.EXAMPLE
    .\scripts\setup-testdb.ps1
    Create test databases in default location.

.EXAMPLE
    .\scripts\setup-testdb.ps1 -Force
    Recreate test databases, overwriting existing ones.

.EXAMPLE
    .\scripts\setup-testdb.ps1 -OutputPath "C:\Temp\TestDBs"
    Create test databases in custom location.

.NOTES
    Author: MS Access MCP Server Team
    Version: 1.0.0
    Requires: Microsoft Access Database Engine
#>

[CmdletBinding()]
param(
    [string]$OutputPath = "",
    [switch]$Force,
    [switch]$Quiet
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

# Initialize paths
$scriptDir = $PSScriptRoot
$solutionDir = Split-Path $scriptDir -Parent
$logDir = Join-Path $solutionDir "logs"

if (-not $OutputPath) {
    $OutputPath = Join-Path $solutionDir "tests\TestDatabases"
}

$testDataPath = Join-Path $solutionDir "tests\TestData"

function Write-Info {
    param([string]$Message)
    if (-not $Quiet) {
        Write-Host $Message -ForegroundColor Cyan
    }
}

function Write-Success {
    param([string]$Message)
    if (-not $Quiet) {
        Write-Host $Message -ForegroundColor Green
    }
}

function Write-Warning {
    param([string]$Message)
    Write-Host $Message -ForegroundColor Yellow
}

function Write-ErrorMsg {
    param([string]$Message)
    Write-Host $Message -ForegroundColor Red
}

Write-Info "MS Access MCP Server - Test Database Setup"
Write-Info "=========================================="

# Create directories
if (-not (Test-Path $OutputPath)) {
    New-Item -ItemType Directory -Path $OutputPath -Force | Out-Null
    Write-Info "Created directory: $OutputPath"
}

if (-not (Test-Path $testDataPath)) {
    New-Item -ItemType Directory -Path $testDataPath -Force | Out-Null
    Write-Info "Created directory: $testDataPath"
}

# Define database paths
$minimalDbPath = Join-Path $OutputPath "Minimal.accdb"
$sqliteDbPath = Join-Path $testDataPath "test-database.db"

# Check existing databases
if ((Test-Path $minimalDbPath) -and -not $Force) {
    Write-Warning "Minimal.accdb already exists. Use -Force to overwrite."
    Write-Info "Skipping Access database creation."
    $createAccess = $false
} else {
    $createAccess = $true
}

if ((Test-Path $sqliteDbPath) -and -not $Force) {
    Write-Warning "test-database.db already exists. Use -Force to overwrite."
    Write-Info "Skipping SQLite database creation."
    $createSqlite = $false
} else {
    $createSqlite = $true
}

# Create Access Database
if ($createAccess) {
    Write-Info ""
    Write-Info "Creating Access database: Minimal.accdb"

    try {
        # Remove existing file if Force is specified
        if (Test-Path $minimalDbPath) {
            Remove-Item $minimalDbPath -Force
        }

        # Create Access database using ADOX
        $adox = New-Object -ComObject ADOX.Catalog
        $connectionString = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=$minimalDbPath"
        $adox.Create($connectionString)

        Write-Success "  Created database file"

        # Create connection for schema and data
        $conn = New-Object -ComObject ADODB.Connection
        $conn.Open($connectionString)

        # Create Categories table
        $sql = @"
CREATE TABLE Categories (
    CategoryID AUTOINCREMENT PRIMARY KEY,
    CategoryName VARCHAR(50) NOT NULL,
    Description MEMO
)
"@
        $conn.Execute($sql) | Out-Null
        Write-Success "  Created table: Categories"

        # Create Products table
        $sql = @"
CREATE TABLE Products (
    ProductID AUTOINCREMENT PRIMARY KEY,
    ProductName VARCHAR(100) NOT NULL,
    CategoryID LONG,
    UnitPrice CURRENCY,
    UnitsInStock INTEGER,
    Discontinued BIT DEFAULT 0,
    CONSTRAINT FK_Products_Categories FOREIGN KEY (CategoryID) REFERENCES Categories(CategoryID)
)
"@
        $conn.Execute($sql) | Out-Null
        Write-Success "  Created table: Products"

        # Insert sample categories
        $categories = @(
            @("Beverages", "Soft drinks, coffees, teas, beers, and ales"),
            @("Condiments", "Sweet and savory sauces, relishes, spreads, and seasonings"),
            @("Confections", "Desserts, candies, and sweet breads"),
            @("Dairy Products", "Cheeses"),
            @("Grains/Cereals", "Breads, crackers, pasta, and cereal")
        )

        foreach ($cat in $categories) {
            $sql = "INSERT INTO Categories (CategoryName, Description) VALUES ('$($cat[0])', '$($cat[1])')"
            $conn.Execute($sql) | Out-Null
        }
        Write-Success "  Inserted $($categories.Count) categories"

        # Insert sample products
        $products = @(
            @("Chai", 1, 18.00, 39, 0),
            @("Chang", 1, 19.00, 17, 0),
            @("Aniseed Syrup", 2, 10.00, 13, 0),
            @("Chef Anton's Cajun Seasoning", 2, 22.00, 53, 0),
            @("Pavlova", 3, 17.45, 29, 0),
            @("Chocolate Biscuits", 3, 9.20, 15, 0),
            @("Queso Cabrales", 4, 21.00, 22, 0),
            @("Queso Manchego La Pastora", 4, 38.00, 86, 0),
            @("Gnocchi di nonna Alice", 5, 38.00, 21, 0),
            @("Ravioli Angelo", 5, 19.50, 36, 0)
        )

        foreach ($prod in $products) {
            $sql = "INSERT INTO Products (ProductName, CategoryID, UnitPrice, UnitsInStock, Discontinued) VALUES ('$($prod[0])', $($prod[1]), $($prod[2]), $($prod[3]), $($prod[4]))"
            $conn.Execute($sql) | Out-Null
        }
        Write-Success "  Inserted $($products.Count) products"

        # Close connection
        $conn.Close()
        [System.Runtime.Interopservices.Marshal]::ReleaseComObject($conn) | Out-Null
        [System.Runtime.Interopservices.Marshal]::ReleaseComObject($adox) | Out-Null

        Write-Success ""
        Write-Success "Access database created successfully: $minimalDbPath"

    } catch {
        Write-ErrorMsg "Failed to create Access database: $($_.Exception.Message)"
        Write-Warning "Make sure Microsoft Access Database Engine is installed."
        Write-Warning "Download from: https://www.microsoft.com/en-us/download/details.aspx?id=54920"
    }
}

# Create SQLite Database
if ($createSqlite) {
    Write-Info ""
    Write-Info "Creating SQLite database: test-database.db"

    try {
        # Remove existing file if Force is specified
        if (Test-Path $sqliteDbPath) {
            Remove-Item $sqliteDbPath -Force
        }

        # Try to find System.Data.SQLite.dll from NuGet packages
        $sqliteDllPaths = @(
            (Get-ChildItem -Path (Join-Path $solutionDir "packages") -Filter "System.Data.SQLite.dll" -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1).FullName,
            (Get-ChildItem -Path "$env:USERPROFILE\.nuget\packages\system.data.sqlite.core" -Filter "System.Data.SQLite.dll" -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1).FullName
        )

        $sqliteDll = $sqliteDllPaths | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1

        if (-not $sqliteDll) {
            throw "System.Data.SQLite.dll not found. Install via: Install-Package System.Data.SQLite.Core"
        }

        # Load SQLite assembly
        Add-Type -Path $sqliteDll -ErrorAction Stop

        # Create SQLite database
        $connectionString = "Data Source=$sqliteDbPath;Version=3;"
        $conn = New-Object System.Data.SQLite.SQLiteConnection($connectionString)
        $conn.Open()

        # Create Categories table
        $sql = @"
CREATE TABLE Categories (
    CategoryID INTEGER PRIMARY KEY AUTOINCREMENT,
    CategoryName TEXT NOT NULL,
    Description TEXT
)
"@
        $cmd = $conn.CreateCommand()
        $cmd.CommandText = $sql
        $cmd.ExecuteNonQuery() | Out-Null
        Write-Success "  Created table: Categories"

        # Create Products table
        $sql = @"
CREATE TABLE Products (
    ProductID INTEGER PRIMARY KEY AUTOINCREMENT,
    ProductName TEXT NOT NULL,
    CategoryID INTEGER,
    UnitPrice REAL,
    UnitsInStock INTEGER,
    Discontinued INTEGER DEFAULT 0,
    FOREIGN KEY (CategoryID) REFERENCES Categories(CategoryID)
)
"@
        $cmd.CommandText = $sql
        $cmd.ExecuteNonQuery() | Out-Null
        Write-Success "  Created table: Products"

        # Insert sample data (same as Access)
        $sql = @"
INSERT INTO Categories (CategoryName, Description) VALUES
    ('Beverages', 'Soft drinks, coffees, teas, beers, and ales'),
    ('Condiments', 'Sweet and savory sauces, relishes, spreads, and seasonings'),
    ('Confections', 'Desserts, candies, and sweet breads'),
    ('Dairy Products', 'Cheeses'),
    ('Grains/Cereals', 'Breads, crackers, pasta, and cereal')
"@
        $cmd.CommandText = $sql
        $cmd.ExecuteNonQuery() | Out-Null
        Write-Success "  Inserted categories"

        $sql = @"
INSERT INTO Products (ProductName, CategoryID, UnitPrice, UnitsInStock, Discontinued) VALUES
    ('Chai', 1, 18.00, 39, 0),
    ('Chang', 1, 19.00, 17, 0),
    ('Aniseed Syrup', 2, 10.00, 13, 0),
    ('Chef Anton''s Cajun Seasoning', 2, 22.00, 53, 0),
    ('Pavlova', 3, 17.45, 29, 0),
    ('Chocolate Biscuits', 3, 9.20, 15, 0),
    ('Queso Cabrales', 4, 21.00, 22, 0),
    ('Queso Manchego La Pastora', 4, 38.00, 86, 0),
    ('Gnocchi di nonna Alice', 5, 38.00, 21, 0),
    ('Ravioli Angelo', 5, 19.50, 36, 0)
"@
        $cmd.CommandText = $sql
        $cmd.ExecuteNonQuery() | Out-Null
        Write-Success "  Inserted products"

        # Close connection
        $conn.Close()
        $conn.Dispose()

        Write-Success ""
        Write-Success "SQLite database created successfully: $sqliteDbPath"

    } catch {
        Write-Warning "SQLite database creation skipped: $($_.Exception.Message)"
        Write-Info "SQLite database is optional for testing."
    }
}

# Summary
Write-Info ""
Write-Info "=========================================="
Write-Info "Test Database Setup Complete"
Write-Info ""

if ($createAccess) {
    Write-Info "Access Database:"
    Write-Info "  Location: $minimalDbPath"
    Write-Info "  Tables: Categories, Products"
    Write-Info "  Records: 5 categories, 10 products"
}

if ($createSqlite) {
    Write-Info ""
    Write-Info "SQLite Database:"
    Write-Info "  Location: $sqliteDbPath"
    Write-Info "  Tables: Categories, Products"
    Write-Info "  Records: 5 categories, 10 products"
}

Write-Info ""
Write-Success "Ready for testing!"

exit 0
