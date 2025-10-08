# Phase 2 Implementation Guide for Claude Desktop
# Simplified Step-by-Step Instructions

**Date**: October 8, 2025
**Target**: Claude Desktop (Read/Write Role)
**Goal**: Implement Phase 2 DDL operations one tool at a time

---

## ⚠️ CRITICAL: Your Role as Claude Desktop

**YOU ARE RESPONSIBLE FOR**:
- ✅ Reading existing code
- ✅ Writing new implementations
- ✅ Following patterns from Phase 1

**YOU ARE NOT RESPONSIBLE FOR**:
- ❌ Running builds (Claude Code does this)
- ❌ Testing code (Claude Code does this)
- ❌ Git commits (Claude Code does this)
- ❌ Verifying compilation (Claude Code does this)

**YOUR WORKFLOW**:
1. Read the examples below
2. Implement ONE method at a time
3. Hand off to Claude Code saying: "Ready for build verification"
4. Wait for Claude Code to test/commit
5. Receive next task from Claude Code
6. Repeat

---

## 📊 Current Status

### ✅ Phase 1 Complete (15 tools)
All data operations working. Examples you can follow:
- [src/MS.Access.MCP.Server/Tools/SchemaDiscoveryTools.cs](../src/MS.Access.MCP.Server/Tools/SchemaDiscoveryTools.cs) - GetTables(), GetTableSchema()
- [src/MS.Access.MCP.Server/Tools/DataOperationTools.cs](../src/MS.Access.MCP.Server/Tools/DataOperationTools.cs) - QueryData(), ExecuteUpdate()
- [src/MS.Access.MCP.Server/Services/OleDbService.cs](../src/MS.Access.MCP.Server/Services/OleDbService.cs) - All Phase 1 methods

### ⏳ Phase 2 To Implement (10 DDL tools)
Located in three files:
1. **[src/MS.Access.MCP.Server/Tools/TableManagementTools.cs](../src/MS.Access.MCP.Server/Tools/TableManagementTools.cs)** - 4 tools
2. **[src/MS.Access.MCP.Server/Tools/RelationshipTools.cs](../src/MS.Access.MCP.Server/Tools/RelationshipTools.cs)** - 3 tools
3. **[src/MS.Access.MCP.Server/Tools/IndexTools.cs](../src/MS.Access.MCP.Server/Tools/IndexTools.cs)** - 3 tools

All tools currently catch `NotImplementedException` from service layer.

---

## 🎯 START HERE: Task #1 - Implement CreateTable

### Step 1: Read This Example from Phase 1

Open `src/MS.Access.MCP.Server/Services/OleDbService.cs` and look at `GetTables()` method (lines 128-152):

```csharp
public IEnumerable<string> GetTables(string key, bool excludeSystem = true)
{
    var connection = GetConnection(key);  // Gets OleDbConnection

    var schemaTable = connection.GetSchema("Tables");  // Gets schema data

    var tables = new List<string>();

    foreach (DataRow row in schemaTable.Rows)
    {
        var tableName = row["TABLE_NAME"].ToString();
        var tableType = row["TABLE_TYPE"]?.ToString();

        if (excludeSystem && tableType != "TABLE")
            continue;

        if (!string.IsNullOrEmpty(tableName))
            tables.Add(tableName);
    }

    return tables;
}
```

**Pattern**: Get connection → Use connection.GetSchema() → Filter results → Return

### Step 2: Understand What You Need to Implement

Open `src/MS.Access.MCP.Server/Services/OleDbService.cs` and find the `CreateTable()` method around line 248:

```csharp
public void CreateTable(string key, TableDefinition definition)
{
    // Defensive parameter validation
    if (string.IsNullOrWhiteSpace(key))
        throw new ArgumentException("Connection key cannot be empty", nameof(key));

    if (definition == null)
        throw new ArgumentNullException(nameof(definition));

    if (string.IsNullOrWhiteSpace(definition.TableName))
        throw new ArgumentException("Table name cannot be empty");

    if (definition.Columns == null || definition.Columns.Count == 0)
        throw new ArgumentException("Table must have at least one column");

    _logger.LogInformation("Creating table {TableName} on connection {Key}",
        definition.TableName, key);

    throw new NotImplementedException(
        "CreateTable requires ADOX COM interop - not yet implemented. " +
        "See PHASE2_HANDOFF.md section 3 for implementation guidance.");
}
```

**Current state**: Validates parameters, logs, then throws NotImplementedException

### Step 3: Your Implementation Task

**Replace the `throw new NotImplementedException(...)` line** with a simple SQL-based implementation:

```csharp
// Get connection
var connection = GetConnection(key);

// Build CREATE TABLE SQL
var sql = new StringBuilder();
sql.AppendLine($"CREATE TABLE [{definition.TableName}] (");

var columnDefs = new List<string>();
foreach (var col in definition.Columns)
{
    var colDef = $"    [{col.Name}] {MapDataType(col)}";

    if (!col.IsNullable)
        colDef += " NOT NULL";

    if (col.IsAutoIncrement)
        colDef += " AUTOINCREMENT";

    if (!string.IsNullOrEmpty(col.DefaultValue))
        colDef += $" DEFAULT {col.DefaultValue}";

    columnDefs.Add(colDef);
}

sql.AppendLine(string.Join(",\n", columnDefs));
sql.AppendLine(")");

// Execute CREATE TABLE
using var command = connection.CreateCommand();
command.CommandText = sql.ToString();
command.ExecuteNonQuery();

_logger.LogInformation("Table {TableName} created successfully", definition.TableName);
```

### Step 4: Add Helper Method

Add this private method to the OleDbService class (around line 400):

```csharp
private string MapDataType(ColumnDefinition column)
{
    // Map our data types to Access SQL types
    return column.DataType.ToLower() switch
    {
        "text" => column.Size.HasValue ? $"TEXT({column.Size})" : "TEXT(255)",
        "memo" => "MEMO",
        "integer" => "INTEGER",
        "long" => "LONG",
        "byte" => "BYTE",
        "double" => "DOUBLE",
        "currency" => "CURRENCY",
        "datetime" => "DATETIME",
        "yesno" => "YESNO",
        "autonumber" => "AUTOINCREMENT",
        _ => "TEXT(255)" // Default fallback
    };
}
```

### Step 5: Hand Off to Claude Code

After you've written the code above, post this message:

> "Implemented CreateTable() in OleDbService using SQL-based approach (lines 248-285). Added MapDataType() helper method (lines 400-415). Ready for build verification and testing."

**DO NOT**:
- ❌ Run `dotnet build`
- ❌ Try to test it
- ❌ Make a git commit
- ❌ Worry about compilation errors

Claude Code will handle all of that.

---

## 📋 Implementation Order (After CreateTable Works)

Once Claude Code confirms CreateTable works, implement these in order:

### Priority 1 - Simple Operations
1. ✅ **CreateTable** (START HERE - see above)
2. **DropTable** - Simple SQL: `DROP TABLE [tableName]`
3. **RenameTable** - Use SQL: `RENAME TABLE [oldName] TO [newName]`

### Priority 2 - Index Operations
4. **CreateIndex** - SQL: `CREATE [UNIQUE] INDEX [name] ON [table]([columns])`
5. **DropIndex** - SQL: `DROP INDEX [name] ON [table]`

### Priority 3 - Relationship Operations
6. **CreateRelationship** - Use `ALTER TABLE ... ADD CONSTRAINT ... FOREIGN KEY`
7. **DropRelationship** - Use `ALTER TABLE ... DROP CONSTRAINT`

### Priority 4 - Complex Operations
8. **AlterTable** (Add Column) - SQL: `ALTER TABLE [table] ADD COLUMN [colDef]`
9. **AlterTable** (Drop Column) - Complex, may need table recreation workaround
10. **AlterTable** (Modify Column) - Complex, may need table recreation workaround

---

## 🔍 Examples to Follow

### Example 1: Simple Method (DropTable)

```csharp
public void DropTable(string key, string tableName)
{
    if (string.IsNullOrWhiteSpace(key))
        throw new ArgumentException("Connection key cannot be empty", nameof(key));

    if (string.IsNullOrWhiteSpace(tableName))
        throw new ArgumentException("Table name cannot be empty", nameof(tableName));

    _logger.LogInformation("Dropping table {TableName} on connection {Key}",
        tableName, key);

    var connection = GetConnection(key);

    using var command = connection.CreateCommand();
    command.CommandText = $"DROP TABLE [{tableName}]";
    command.ExecuteNonQuery();

    _logger.LogInformation("Table {TableName} dropped successfully", tableName);
}
```

### Example 2: Method with Options (CreateIndex)

```csharp
public void CreateIndex(string key, string tableName, IndexDefinition definition)
{
    // Validation
    if (string.IsNullOrWhiteSpace(key))
        throw new ArgumentException("Connection key cannot be empty", nameof(key));

    if (definition == null)
        throw new ArgumentNullException(nameof(definition));

    _logger.LogInformation("Creating index {IndexName} on table {TableName}",
        definition.IndexName, tableName);

    var connection = GetConnection(key);

    // Build SQL
    var unique = definition.IsUnique ? "UNIQUE " : "";
    var columns = string.Join(", ", definition.Columns.Select(c => $"[{c}]"));
    var sql = $"CREATE {unique}INDEX [{definition.IndexName}] ON [{tableName}]({columns})";

    // Execute
    using var command = connection.CreateCommand();
    command.CommandText = sql;
    command.ExecuteNonQuery();

    _logger.LogInformation("Index {IndexName} created successfully", definition.IndexName);
}
```

---

## 📝 Testing Information

### Test Database Location
**Path**: `tests/TestDatabases/Minimal.accdb`

### Test Database Schema
```
Categories:
  - CategoryID (AutoNumber, PK)
  - CategoryName (Text 50)
  - Description (Memo)

Products:
  - ProductID (AutoNumber, PK)
  - ProductName (Text 100)
  - CategoryID (Long, FK to Categories)
  - UnitPrice (Currency)
  - UnitsInStock (Integer)
  - Discontinued (Yes/No)
  - LaunchDate (DateTime)
```

Claude Code will test your implementations against this database.

---

## ❓ Common Questions

### Q: Do I need to use ADOX?
**A**: Start with SQL-based implementations. ADOX can be added later if needed. SQL covers most operations.

### Q: What if I get stuck?
**A**: Look at Phase 1 methods in the same file. They use the same patterns:
1. Validate parameters
2. Get connection with `GetConnection(key)`
3. Execute SQL with `command.ExecuteNonQuery()` or `connection.GetSchema()`
4. Log success
5. Handle exceptions are already done in tool layer

### Q: Should I test my code?
**A**: NO. That's Claude Code's job. Just write the implementation and hand off.

### Q: What about error handling?
**A**: The tool layer (TableManagementTools.cs, etc.) already catches exceptions. Just throw normal exceptions from the service layer.

### Q: How do I know if it worked?
**A**: Claude Code will run the build and tell you. If there are compilation errors, Claude Code will fix minor ones. If there are logic issues, you'll get specific feedback.

---

## 🚀 Quick Reference: Your Workflow

```
1. Read this guide
2. Open OleDbService.cs
3. Find the method with NotImplementedException
4. Replace throw with implementation (follow examples above)
5. Add helper methods if needed
6. Post handoff message to Claude Code
7. Wait for Claude Code response
8. Repeat for next method
```

---

**Ready to start? Implement CreateTable() following Step 3 above, then hand off to Claude Code!**
