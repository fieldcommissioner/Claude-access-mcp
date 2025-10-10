# Create-Relationships.ps1
# Creates all foreign key relationships in Comprehensive.accdb using ADOX
#
# Prerequisites:
# - Comprehensive.accdb must exist with all tables created
# - Run after Create-ComprehensiveDatabase.ps1
#
# Usage:
#   pwsh .\Create-Relationships.ps1

#Requires -Version 7.0

param(
    [string]$DatabasePath = "$PSScriptRoot\Comprehensive.accdb"
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Create Foreign Key Relationships" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Check database exists
if (-not (Test-Path $DatabasePath)) {
    Write-Host "❌ Database not found: $DatabasePath" -ForegroundColor Red
    exit 1
}

Write-Host "📁 Database: $DatabasePath" -ForegroundColor Green
Write-Host ""

# Define relationships
$relationships = @(
    @{
        Name = "FK_Products_Suppliers"
        Table = "Products"
        Column = "SupplierID"
        RelatedTable = "Suppliers"
        RelatedColumn = "SupplierID"
        DeleteRule = 0  # adRINone
        UpdateRule = 1  # adRICascade
    },
    @{
        Name = "FK_Products_Categories"
        Table = "Products"
        Column = "CategoryID"
        RelatedTable = "Categories"
        RelatedColumn = "CategoryID"
        DeleteRule = 0  # adRINone
        UpdateRule = 1  # adRICascade
    },
    @{
        Name = "FK_Orders_Customers"
        Table = "Orders"
        Column = "CustomerID"
        RelatedTable = "Customers"
        RelatedColumn = "CustomerID"
        DeleteRule = 0  # adRINone
        UpdateRule = 0  # adRINone
    },
    @{
        Name = "FK_Orders_Employees"
        Table = "Orders"
        Column = "EmployeeID"
        RelatedTable = "Employees"
        RelatedColumn = "EmployeeID"
        DeleteRule = 0  # adRINone
        UpdateRule = 1  # adRICascade
    },
    @{
        Name = "FK_Orders_Shippers"
        Table = "Orders"
        Column = "ShipVia"
        RelatedTable = "Shippers"
        RelatedColumn = "ShipperID"
        DeleteRule = 0  # adRINone
        UpdateRule = 0  # adRINone
    },
    @{
        Name = "FK_OrderDetails_Orders"
        Table = "OrderDetails"
        Column = "OrderID"
        RelatedTable = "Orders"
        RelatedColumn = "OrderID"
        DeleteRule = 1  # adRICascade (delete details when order deleted)
        UpdateRule = 1  # adRICascade
    },
    @{
        Name = "FK_OrderDetails_Products"
        Table = "OrderDetails"
        Column = "ProductID"
        RelatedTable = "Products"
        RelatedColumn = "ProductID"
        DeleteRule = 0  # adRINone
        UpdateRule = 1  # adRICascade
    },
    @{
        Name = "FK_Territories_Regions"
        Table = "Territories"
        Column = "RegionID"
        RelatedTable = "Regions"
        RelatedColumn = "RegionID"
        DeleteRule = 1  # adRICascade
        UpdateRule = 0  # adRINone
    },
    @{
        Name = "FK_EmployeeTerritories_Employees"
        Table = "EmployeeTerritories"
        Column = "EmployeeID"
        RelatedTable = "Employees"
        RelatedColumn = "EmployeeID"
        DeleteRule = 1  # adRICascade
        UpdateRule = 0  # adRINone
    },
    @{
        Name = "FK_EmployeeTerritories_Territories"
        Table = "EmployeeTerritories"
        Column = "TerritoryID"
        RelatedTable = "Territories"
        RelatedColumn = "TerritoryID"
        DeleteRule = 1  # adRICascade
        UpdateRule = 0  # adRINone
    },
    @{
        Name = "FK_Employees_Employees"
        Table = "Employees"
        Column = "ReportsTo"
        RelatedTable = "Employees"
        RelatedColumn = "EmployeeID"
        DeleteRule = 0  # adRINone (prevent deleting manager with reports)
        UpdateRule = 0  # adRINone
    }
)

Write-Host "🔗 Creating $($relationships.Count) relationships..." -ForegroundColor Green
Write-Host ""

$connectionString = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=$DatabasePath"

try {
    # Create ADOX Catalog
    $catalog = New-Object -ComObject ADOX.Catalog
    $catalog.ActiveConnection = $connectionString

    $successCount = 0
    $failCount = 0

    foreach ($rel in $relationships) {
        try {
            Write-Host "   Creating $($rel.Name)..." -NoNewline

            # Create new Key (Foreign Key)
            $key = New-Object -ComObject ADOX.Key
            $key.Name = $rel.Name
            $key.Type = 2  # adKeyForeign
            $key.RelatedTable = $rel.RelatedTable
            $key.DeleteRule = $rel.DeleteRule
            $key.UpdateRule = $rel.UpdateRule

            # Add columns to key
            $key.Columns.Append($rel.Column)
            $key.Columns($rel.Column).RelatedColumn = $rel.RelatedColumn

            # Append key to table
            $catalog.Tables($rel.Table).Keys.Append($key)

            # Release COM object
            [System.Runtime.InteropServices.Marshal]::ReleaseComObject($key) | Out-Null

            Write-Host " ✅" -ForegroundColor Green
            $successCount++
        }
        catch {
            Write-Host " ❌ Failed: $_" -ForegroundColor Red
            $failCount++
        }
    }

    Write-Host ""
    Write-Host "✅ Relationships created: $successCount" -ForegroundColor Green
    if ($failCount -gt 0) {
        Write-Host "❌ Failures: $failCount" -ForegroundColor Red
    }
}
catch {
    Write-Host "❌ Error: $_" -ForegroundColor Red
    exit 1
}
finally {
    # Cleanup
    if ($catalog) {
        [System.Runtime.InteropServices.Marshal]::ReleaseComObject($catalog) | Out-Null
    }
}

Write-Host ""
Write-Host "✅ Relationship creation complete!" -ForegroundColor Green
Write-Host ""
