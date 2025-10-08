# Phase 2 Handoff Documentation
# Access MCP Server v2 - DDL Operations

**Handoff Date**: October 8, 2025
**Status**: Ready to Begin Phase 2
**Phase**: DDL Operations (10 Tools)

---

## Phase 1 Completion Status

✅ **Phase 1 APPROVED** - All 15 data operation tools complete and reviewed

- Build Status: ✅ 0 errors, 0 warnings
- Code Review: ✅ Comprehensive review completed ([PHASE1_CODE_REVIEW.md](PHASE1_CODE_REVIEW.md))
- Test Database: ✅ Created in `tests/TestData/Minimal.accdb`
- Test Script: ✅ Created `scripts/create-test-database.ps1`

---

## Phase 2 Objectives

Implement **10 DDL (Data Definition Language) tools** for managing Access database schema:

### Tools to Implement

**Phase 1 (ALREADY COMPLETE)**:
- ✅ `get_tables` - List all tables (SchemaDiscoveryTools.cs)
- ✅ `get_table_schema` - Get detailed table structure (SchemaDiscoveryTools.cs)
- ✅ `get_indexes` - List indexes on a table (SchemaDiscoveryTools.cs)

**Phase 2 (TO IMPLEMENT)**:
1. ⏳ `create_table` - Create new table with columns
2. ⏳ `alter_table` - Add/modify/drop columns
3. ⏳ `drop_table` - Delete a table
4. ⏳ `rename_table` - Rename a table
5. ⏳ `create_relationship` - Create foreign key relationship
6. ⏳ `drop_relationship` - Remove foreign key
7. ⏳ `get_relationship_details` - Get relationship details
8. ⏳ `create_index` - Create an index on a table
9. ⏳ `drop_index` - Remove an index
10. ⏳ `analyze_index_usage` - Index statistics and recommendations

### Current Implementation Status

**Tool Layer Complete**: All 10 Phase 2 tools exist in:
- [src/MS.Access.MCP.Server/Tools/TableManagementTools.cs](../src/MS.Access.MCP.Server/Tools/TableManagementTools.cs) - 4 tools
- [src/MS.Access.MCP.Server/Tools/RelationshipTools.cs](../src/MS.Access.MCP.Server/Tools/RelationshipTools.cs) - 3 tools
- [src/MS.Access.MCP.Server/Tools/IndexTools.cs](../src/MS.Access.MCP.Server/Tools/IndexTools.cs) - 3 tools

**Status**:
- ✅ Correct MCP tool attributes
- ✅ Proper parameter definitions
- ✅ Non-generic ILogger signatures
- ✅ Error handling structure (catches NotImplementedException)
- ⏳ **Service layer methods** in OleDbService.cs throw NotImplementedException

**What Needs Implementation**: The service layer methods in [src/MS.Access.MCP.Server/Services/OleDbService.cs](../src/MS.Access.MCP.Server/Services/OleDbService.cs)

---

## Test Database Overview

### Location
`tests/TestDatabases/Minimal.accdb` (renamed from TestData per project specification)

### Schema
```
Categories Table:
  - CategoryID (AutoNumber, Primary Key)
  - CategoryName (Text 50, Not Null)
  - Description (Memo)
  - Records: 3 (Electronics, Books, Clothing)

Products Table:
  - ProductID (AutoNumber, Primary Key)
  - ProductName (Text 100, Not Null)
  - CategoryID (Long Integer, Foreign Key → Categories)
  - UnitPrice (Currency)
  - UnitsInStock (Integer)
  - Discontinued (Yes/No, Default: No)
  - LaunchDate (DateTime)
  - Records: 5 (various products)

Indexes:
  - IX_Products_CategoryID (on Products.CategoryID)
  - IX_Products_ProductName (on Products.ProductName)
```

### Recreation Script
Run `scripts/create-test-database.ps1` to recreate the test database if needed.

---

## Phase 2 Implementation Guide

### 1. Understanding Access DDL Operations

**Key Challenges**:
- Access/Jet SQL has **limited ALTER TABLE support**
- No native `RENAME TABLE` or `ALTER COLUMN` in Jet SQL
- Many operations require **ADOX** (ActiveX Data Objects Extensions) COM interop
- Schema operations may require **exclusive database access**

**Recommended Approach**:
- Use **OLE DB schema rowsets** for read operations (list_tables, get_table_schema, list_indexes)
- Use **ADOX COM interop** for write operations (create_table, alter operations)
- Consider creating a new `ISchemaService` for DDL operations

### 2. OLE DB Schema Rowsets Reference

Read-only schema introspection using OleDbConnection.GetSchema():

```csharp
// List tables
var tables = connection.GetSchema("Tables");

// Get columns for a table
var columns = connection.GetSchema("Columns", new[] { null, null, tableName });

// Get indexes
var indexes = connection.GetSchema("Indexes", new[] { null, null, tableName });

// Get primary keys
var primaryKeys = connection.GetSchema("PrimaryKeys", new[] { null, null, tableName });

// Get foreign keys
var foreignKeys = connection.GetSchema("ForeignKeys", new[] { null, null, tableName });
```

**Schema Collections Available**:
- `MetaDataCollections` - List available schema collections
- `DataSourceInformation` - Database capabilities
- `DataTypes` - Supported data types
- `Restrictions` - Filter restrictions for each collection
- `ReservedWords` - SQL reserved keywords
- `Tables` - All tables/views
- `Columns` - Column definitions
- `Views` - Views only
- `Indexes` - Index definitions
- `PrimaryKeys` - Primary key constraints
- `ForeignKeys` - Foreign key relationships
- `Procedures` - Stored procedures (limited in Access)

### 3. ADOX COM Interop for DDL

For write operations (CREATE, ALTER, DROP):

```csharp
// Example: Create table using ADOX
using ADOX;

var catalog = new Catalog();
catalog.ActiveConnection = oleDbConnection;

var table = new Table();
table.Name = "NewTable";

// Add columns
var column = new Column();
column.Name = "ID";
column.Type = DataTypeEnum.adInteger;
column.Properties["AutoIncrement"].Value = true;
table.Columns.Append(column);

// Add to catalog
catalog.Tables.Append(table);
```

**Required NuGet Package**:
```powershell
dotnet add package Microsoft.Office.Interop.Access
```

**Important Notes**:
- ADOX requires COM interop with Access Database Engine
- May need `[STAThread]` for some operations
- Always release COM objects properly
- Consider exclusive access for schema modifications

### 4. Recommended Service Architecture

Create a new `ISchemaService` to encapsulate DDL operations:

```csharp
public interface ISchemaService
{
    // Read operations (using OLE DB schema rowsets)
    DataTable ListTables(string connectionKey);
    DataTable GetTableSchema(string connectionKey, string tableName);
    DataTable ListIndexes(string connectionKey, string tableName);

    // Write operations (using ADOX)
    void CreateTable(string connectionKey, TableDefinition definition);
    void DropTable(string connectionKey, string tableName);
    void RenameTable(string connectionKey, string oldName, string newName);
    void AddColumn(string connectionKey, string tableName, ColumnDefinition column);
    void DropColumn(string connectionKey, string tableName, string columnName);
    void ModifyColumn(string connectionKey, string tableName, ColumnDefinition column);
    void CreateIndex(string connectionKey, string tableName, IndexDefinition index);
}
```

**Implementation Location**: `src/Services/SchemaService.cs`

### 5. Access Data Type Mapping

When implementing schema tools, map between:

**Access/Jet Types** ↔ **OLE DB Types** ↔ **User-Friendly Names**

| User-Friendly | Access SQL | OLE DB DataType | Notes |
|--------------|------------|-----------------|-------|
| `text` | TEXT(n) | adVarWChar | Default n=255 |
| `memo` | MEMO | adLongVarWChar | Long text |
| `integer` | INTEGER | adInteger | 32-bit int |
| `long` | LONG | adInteger | Same as integer |
| `byte` | BYTE | adUnsignedTinyInt | 0-255 |
| `double` | DOUBLE | adDouble | Floating point |
| `currency` | CURRENCY | adCurrency | Fixed decimal |
| `datetime` | DATETIME | adDate | Date/time |
| `yesno` | YESNO | adBoolean | True/False |
| `autonumber` | AUTOINCREMENT | adInteger + AutoIncrement | Primary key |

**Example Tool Parameter**:
```json
{
  "name": "data_type",
  "type": "string",
  "description": "Data type: text, memo, integer, long, byte, double, currency, datetime, yesno, autonumber"
}
```

### 6. Testing Strategy

**Unit Tests** (tests/Services/SchemaServiceTests.cs):
- Mock OLE DB connections
- Test schema parsing logic
- Verify error handling

**Integration Tests** (tests/Integration/DdlToolsTests.cs):
- Use `tests/TestData/Minimal.accdb`
- Test against real Access database
- Verify schema changes persist
- Test error cases (table doesn't exist, etc.)

**Manual Testing**:
```bash
# Run MCP server in stdio mode
dotnet run -- --stdio

# Connect Claude Desktop or use MCP Inspector
# Execute DDL tools against test database
```

### 7. Implementation Priority

**High Priority** (implement first):
1. `list_tables` - Complete the placeholder implementation
2. `get_table_schema` - Essential for understanding database structure
3. `create_table` - Core DDL functionality
4. `alter_table_add_column` - Common operation

**Medium Priority**:
5. `list_indexes` - Important for performance optimization
6. `create_index` - Performance tooling
7. `drop_table` - Cleanup/maintenance

**Lower Priority** (complex implementations):
8. `rename_table` - Requires workaround (create new + copy + drop old)
9. `alter_table_drop_column` - Requires workaround (create temp table + copy + drop + rename)
10. `alter_table_modify_column` - Most complex (may require table recreation)

### 8. Error Handling Patterns

Follow Phase 1 patterns:

```csharp
try
{
    // Validate connection exists
    if (!oleDbService.TryGetConnection(connectionKey, out var connection))
    {
        return new CallToolResult
        {
            IsError = true,
            Content = new List<object>
            {
                new TextContentBlock
                {
                    Type = "text",
                    Text = $"❌ Connection '{connectionKey}' not found.\n\n💡 Use 'connect_database' first."
                }
            }
        };
    }

    // Perform operation
    var result = schemaService.GetTableSchema(connectionKey, tableName);

    return new CallToolResult
    {
        Content = new List<object>
        {
            new TextContentBlock
            {
                Type = "text",
                Text = FormatSchemaOutput(result)
            }
        }
    };
}
catch (Exception ex)
{
    logger.LogError(ex, "Error getting table schema for table {TableName}", tableName);
    return new CallToolResult
    {
        IsError = true,
        Content = new List<object>
        {
            new TextContentBlock
            {
                Type = "text",
                Text = $"❌ Error getting table schema: {ex.Message}\n\n💡 Ensure table exists and connection is valid."
            }
        }
    };
}
```

---

## Key Files to Modify

1. **[src/Tools/DdlTools.cs](../src/Tools/DdlTools.cs)**
   - Replace placeholder implementations
   - Add proper schema service calls
   - Format output for MCP clients

2. **Create: src/Services/SchemaService.cs**
   - Implement ISchemaService interface
   - OLE DB schema rowset operations
   - ADOX COM interop for write operations

3. **Create: src/Services/ISchemaService.cs**
   - Define service interface
   - Method signatures for all DDL operations

4. **[src/Program.cs](../src/Program.cs)**
   - Register ISchemaService in DI container
   - Configure service lifetime (likely Singleton)

5. **Create: tests/Services/SchemaServiceTests.cs**
   - Unit tests for SchemaService

6. **Create: tests/Integration/DdlToolsTests.cs**
   - Integration tests against test database

---

## Success Criteria

Phase 2 is complete when:

1. ✅ All 10 DDL tools have real implementations
2. ✅ Tools can successfully operate on test database
3. ✅ Build completes with 0 errors, 0 warnings
4. ✅ Unit tests pass for SchemaService
5. ✅ Integration tests pass against test database
6. ✅ Error handling follows Phase 1 patterns
7. ✅ MCP SDK patterns maintained (non-generic ILogger, TextContentBlock.Type, etc.)
8. ✅ Code review completed and approved

---

## Known Challenges & Solutions

### Challenge 1: Limited ALTER TABLE Support

**Problem**: Jet SQL doesn't support `ALTER TABLE RENAME COLUMN` or many other ALTER operations.

**Solutions**:
- `rename_table`: Execute raw SQL `RENAME TABLE old TO new` (Access-specific extension)
- `alter_table_drop_column`: Create temp table without column, copy data, drop old, rename temp
- `alter_table_modify_column`: Same workaround as drop column

**Alternative**: Document limitations and provide "not supported" error messages with helpful explanations.

### Challenge 2: Exclusive Database Access

**Problem**: Some schema operations may require exclusive access (no other connections).

**Solutions**:
- Check `oleDbService.GetAllConnections()` before schema modifications
- Provide clear error messages if multiple connections exist
- Document that DDL operations may require disconnecting/reconnecting

### Challenge 3: COM Interop Complexity

**Problem**: ADOX requires COM interop which can be complex.

**Solutions**:
- Keep ADOX code isolated in SchemaService
- Proper COM object cleanup with try/finally
- Consider async operations for long-running schema changes

---

## Resources

**Official Documentation**:
- [OLE DB Schema Rowsets](https://learn.microsoft.com/en-us/previous-versions/windows/desktop/ms714619(v=vs.85))
- [ADOX API Reference](https://learn.microsoft.com/en-us/office/client-developer/access/desktop-database-reference/adox-api-reference)
- [Jet SQL DDL Reference](https://learn.microsoft.com/en-us/office/client-developer/access/desktop-database-reference/microsoft-access-sql-reference)

**Phase 1 Reference**:
- Code Review: [PHASE1_CODE_REVIEW.md](PHASE1_CODE_REVIEW.md)
- Implementation: [src/Tools/DataTools.cs](../src/Tools/DataTools.cs)
- Services: [src/Services/OleDbService.cs](../src/Services/OleDbService.cs)

---

## Next Steps

1. **Start with `list_tables` implementation**
   - Complete the placeholder in DdlTools.cs
   - Use `connection.GetSchema("Tables")`
   - Format output as table list

2. **Implement `get_table_schema`**
   - Use multiple schema rowsets (Columns, PrimaryKeys, ForeignKeys)
   - Format comprehensive schema output

3. **Create SchemaService architecture**
   - Define ISchemaService interface
   - Implement schema rowset operations
   - Set up ADOX infrastructure

4. **Implement remaining tools iteratively**
   - Follow priority order (high → medium → low)
   - Test each tool against test database
   - Maintain Phase 1 code quality standards

---

**Ready to Begin Phase 2!** 🚀

Start with implementing `list_tables` using OLE DB schema rowsets, then proceed to build out the SchemaService architecture for the remaining DDL operations.
