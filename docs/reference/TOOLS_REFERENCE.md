# MS Access MCP Server - Complete Tools Reference

**Version:** 1.2.0
**Total Tools:** 68
**Last Updated:** 2025-10-10

This document provides a comprehensive reference for all 68 MCP tools available in the MS Access MCP Server.

---

## Table of Contents

- [Connection Management](#connection-management) (4 tools)
- [Schema Discovery](#schema-discovery) (6 tools)
- [Data Operations](#data-operations) (5 tools)
- [Table Management](#table-management) (4 tools)
- [Relationship Management](#relationship-management) (3 tools)
- [Index Management](#index-management) (3 tools)
- [VBA Module Operations](#vba-module-operations) (4 tools)
- [VBA Import/Export](#vba-importexport) (2 tools)
- [VBA Reference & Compilation](#vba-reference--compilation) (4 tools)
- [Forms Management](#forms-management) (4 tools)
- [Reports Management](#reports-management) (4 tools)
- [Database Maintenance](#database-maintenance) (3 tools)
- [Database Management](#database-management) (4 tools)
- [Audit Trail Tools](#audit-trail-tools) (6 tools)
- [Security Management Tools](#security-management-tools) (5 tools)
- [Database Health & Validation Tools](#database-health--validation-tools) (5 tools)

---

## Connection Management

### 1. connect_database

**Description:** Establish a connection to an Access database

**Parameters:**
- `databasePath` (string, required) - Full path to Access database (.accdb or .mdb)

**Returns:** Connection key for subsequent operations

**Example:**
```json
{
  "tool": "connect_database",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb"
  }
}
```

### 2. disconnect_database

**Description:** Close connection to an Access database

**Parameters:**
- `connectionKey` (string, required) - Connection key from connect_database

**Returns:** Success confirmation

**Example:**
```json
{
  "tool": "disconnect_database",
  "arguments": {
    "connectionKey": "myapp-conn-1"
  }
}
```

### 3. list_connections

**Description:** List all active database connections

**Parameters:** None

**Returns:** Array of active connections with metadata

**Example:**
```json
{
  "tool": "list_connections",
  "arguments": {}
}
```

### 4. is_connected

**Description:** Check if database connection is active

**Parameters:**
- `connectionKey` (string, required) - Connection key to check

**Returns:** Boolean connection status

**Example:**
```json
{
  "tool": "is_connected",
  "arguments": {
    "connectionKey": "myapp-conn-1"
  }
}
```

---

## Schema Discovery

### 5. get_tables

**Description:** List all tables in database with metadata

**Parameters:**
- `connectionKey` (string, required) - Active connection key

**Returns:** Array of table names and types (user/system)

**Example:**
```json
{
  "tool": "get_tables",
  "arguments": {
    "connectionKey": "myapp-conn-1"
  }
}
```

### 6. get_table_schema

**Description:** Get complete column definitions for a table

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `tableName` (string, required) - Name of table

**Returns:** Column definitions with data types, nullability, defaults

**Example:**
```json
{
  "tool": "get_table_schema",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "tableName": "Customers"
  }
}
```

### 7. get_indexes

**Description:** List all indexes on a table

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `tableName` (string, required) - Name of table

**Returns:** Index definitions with columns, uniqueness, primary key status

**Example:**
```json
{
  "tool": "get_indexes",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "tableName": "Customers"
  }
}
```

### 8. get_relationships

**Description:** Get foreign key relationships for database

**Parameters:**
- `connectionKey` (string, required) - Active connection key

**Returns:** Relationship definitions with parent/child tables, columns, cascade rules

**Example:**
```json
{
  "tool": "get_relationships",
  "arguments": {
    "connectionKey": "myapp-conn-1"
  }
}
```

### 9. get_queries

**Description:** List all saved queries in database

**Parameters:**
- `connectionKey` (string, required) - Active connection key

**Returns:** Query names and types

**Example:**
```json
{
  "tool": "get_queries",
  "arguments": {
    "connectionKey": "myapp-conn-1"
  }
}
```

### 10. get_query_definition

**Description:** Get SQL definition of a saved query

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `queryName` (string, required) - Name of query

**Returns:** SQL text of query

**Example:**
```json
{
  "tool": "get_query_definition",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "queryName": "qryActiveCustomers"
  }
}
```

---

## Data Operations

### 11. query_data

**Description:** Execute SELECT query and return results

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `sql` (string, required) - SELECT SQL query
- `parameters` (object, optional) - Named parameters for query

**Returns:** Result set as JSON array

**Example:**
```json
{
  "tool": "query_data",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "sql": "SELECT * FROM Customers WHERE City = @city",
    "parameters": {
      "city": "New York"
    }
  }
}
```

### 12. execute_update

**Description:** Execute INSERT, UPDATE, or DELETE statement

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `sql` (string, required) - DML SQL statement
- `parameters` (object, optional) - Named parameters

**Returns:** Number of rows affected

**Example:**
```json
{
  "tool": "execute_update",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "sql": "UPDATE Customers SET Status = 'Active' WHERE City = @city",
    "parameters": {
      "city": "Boston"
    }
  }
}
```

### 13. execute_transaction

**Description:** Execute multiple statements as ACID transaction

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `statements` (array, required) - Array of SQL statements with parameters

**Returns:** Total rows affected, transaction success

**Example:**
```json
{
  "tool": "execute_transaction",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "statements": [
      {
        "sql": "INSERT INTO Orders (CustomerID, OrderDate) VALUES (@custId, @date)",
        "parameters": { "custId": 123, "date": "2025-10-08" }
      },
      {
        "sql": "UPDATE Customers SET LastOrderDate = @date WHERE ID = @custId",
        "parameters": { "custId": 123, "date": "2025-10-08" }
      }
    ]
  }
}
```

### 14. get_record_count

**Description:** Get count of records in table or query

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `tableName` (string, required) - Name of table or query
- `whereClause` (string, optional) - Optional WHERE clause

**Returns:** Record count

**Example:**
```json
{
  "tool": "get_record_count",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "tableName": "Customers",
    "whereClause": "Status = 'Active'"
  }
}
```

### 15. table_exists

**Description:** Check if table exists in database

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `tableName` (string, required) - Name of table to check

**Returns:** Boolean existence status

**Example:**
```json
{
  "tool": "table_exists",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "tableName": "Customers"
  }
}
```

---

## Table Management

### 16. create_table

**Description:** Create new table with columns via DDL

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `tableName` (string, required) - Name for new table
- `columns` (array, required) - Column definitions (name, dataType, required, primaryKey, etc.)

**Returns:** Success confirmation

**Example:**
```json
{
  "tool": "create_table",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "tableName": "Products",
    "columns": [
      { "name": "ID", "dataType": "INTEGER", "primaryKey": true, "autoIncrement": true },
      { "name": "Name", "dataType": "VARCHAR", "size": 100, "required": true },
      { "name": "Price", "dataType": "CURRENCY" }
    ]
  }
}
```

### 17. alter_table

**Description:** Modify table structure (add/modify/drop columns)

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `tableName` (string, required) - Name of table to alter
- `operation` (string, required) - "add", "modify", or "drop"
- `columnDefinition` (object, required) - Column details

**Returns:** Success confirmation

**Example:**
```json
{
  "tool": "alter_table",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "tableName": "Products",
    "operation": "add",
    "columnDefinition": {
      "name": "Description",
      "dataType": "MEMO"
    }
  }
}
```

### 18. drop_table

**Description:** Delete table from database

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `tableName` (string, required) - Name of table to drop

**Returns:** Success confirmation

**Example:**
```json
{
  "tool": "drop_table",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "tableName": "OldProducts"
  }
}
```

### 19. rename_table

**Description:** Rename existing table

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `oldName` (string, required) - Current table name
- `newName` (string, required) - New table name

**Returns:** Success confirmation

**Example:**
```json
{
  "tool": "rename_table",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "oldName": "Products",
    "newName": "Inventory"
  }
}
```

---

## Relationship Management

### 20. create_relationship

**Description:** Create foreign key relationship between tables

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `name` (string, required) - Relationship name
- `parentTable` (string, required) - Parent table name
- `parentColumn` (string, required) - Parent column name
- `childTable` (string, required) - Child table name
- `childColumn` (string, required) - Child column name
- `cascadeUpdate` (boolean, optional) - Enable cascade update
- `cascadeDelete` (boolean, optional) - Enable cascade delete

**Returns:** Success confirmation

**Example:**
```json
{
  "tool": "create_relationship",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "name": "FK_Orders_Customers",
    "parentTable": "Customers",
    "parentColumn": "ID",
    "childTable": "Orders",
    "childColumn": "CustomerID",
    "cascadeUpdate": true,
    "cascadeDelete": false
  }
}
```

### 21. drop_relationship

**Description:** Remove foreign key relationship

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `relationshipName` (string, required) - Name of relationship to drop

**Returns:** Success confirmation

**Example:**
```json
{
  "tool": "drop_relationship",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "relationshipName": "FK_Orders_Customers"
  }
}
```

### 22. get_relationship_details

**Description:** Get detailed information about a relationship

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `relationshipName` (string, required) - Name of relationship

**Returns:** Relationship metadata including cascade rules

**Example:**
```json
{
  "tool": "get_relationship_details",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "relationshipName": "FK_Orders_Customers"
  }
}
```

---

## Index Management

### 23. create_index

**Description:** Create index on table columns

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `tableName` (string, required) - Name of table
- `indexName` (string, required) - Name for index
- `columns` (array, required) - Column names to index
- `unique` (boolean, optional) - Create unique index
- `primaryKey` (boolean, optional) - Create as primary key

**Returns:** Success confirmation

**Example:**
```json
{
  "tool": "create_index",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "tableName": "Customers",
    "indexName": "idx_City_State",
    "columns": ["City", "State"],
    "unique": false
  }
}
```

### 24. drop_index

**Description:** Remove index from table

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `tableName` (string, required) - Name of table
- `indexName` (string, required) - Name of index to drop

**Returns:** Success confirmation

**Example:**
```json
{
  "tool": "drop_index",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "tableName": "Customers",
    "indexName": "idx_City_State"
  }
}
```

### 25. analyze_index_usage

**Description:** Analyze index usage and provide optimization recommendations

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `tableName` (string, required) - Name of table to analyze

**Returns:** Index metadata and optimization suggestions

**Example:**
```json
{
  "tool": "analyze_index_usage",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "tableName": "Customers"
  }
}
```

---

## VBA Module Operations

### 26. list_vba_modules

**Description:** List all VBA modules in database with metadata

**Parameters:**
- `databasePath` (string, required) - Full path to Access database

**Returns:** Module names, types (Standard/Class/Form), line counts

**Example:**
```json
{
  "tool": "list_vba_modules",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb"
  }
}
```

### 27. get_vba_code

**Description:** Retrieve VBA source code from module

**Parameters:**
- `databasePath` (string, required) - Full path to Access database
- `moduleName` (string, required) - Name of VBA module

**Returns:** VBA source code as text

**Example:**
```json
{
  "tool": "get_vba_code",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb",
    "moduleName": "mdlUtilities"
  }
}
```

### 28. set_vba_code

**Description:** Set/replace VBA module source code

**Parameters:**
- `databasePath` (string, required) - Full path to Access database
- `moduleName` (string, required) - Name of VBA module
- `code` (string, required) - VBA source code to set

**Returns:** Success confirmation

**Example:**
```json
{
  "tool": "set_vba_code",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb",
    "moduleName": "mdlUtilities",
    "code": "Public Function GetVersion() As String\n  GetVersion = \"1.0\"\nEnd Function"
  }
}
```

### 29. add_vba_procedure

**Description:** Add Sub, Function, or Property to VBA module

**Parameters:**
- `databasePath` (string, required) - Full path to Access database
- `moduleName` (string, required) - Name of VBA module
- `procedureType` (string, required) - "Sub", "Function", or "Property"
- `procedureName` (string, required) - Name of procedure
- `code` (string, required) - Procedure code

**Returns:** Success confirmation

**Example:**
```json
{
  "tool": "add_vba_procedure",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb",
    "moduleName": "mdlUtilities",
    "procedureType": "Function",
    "procedureName": "CalculateTotal",
    "code": "Public Function CalculateTotal(price As Double, qty As Integer) As Double\n  CalculateTotal = price * qty\nEnd Function"
  }
}
```

---

## VBA Import/Export

### 30. export_vba_to_files

**Description:** Export VBA modules to text files for version control

**Parameters:**
- `databasePath` (string, required) - Full path to Access database
- `outputDirectory` (string, required) - Directory to export to
- `moduleNames` (array, optional) - Specific modules to export (exports all if omitted)

**Returns:** List of exported files

**Example:**
```json
{
  "tool": "export_vba_to_files",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb",
    "outputDirectory": "C:\\Projects\\vba-exports"
  }
}
```

### 31. import_vba_from_files

**Description:** Import VBA modules from text files

**Parameters:**
- `databasePath` (string, required) - Full path to Access database
- `inputDirectory` (string, required) - Directory containing .bas/.cls/.frm files

**Returns:** List of imported modules

**Example:**
```json
{
  "tool": "import_vba_from_files",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb",
    "inputDirectory": "C:\\Projects\\vba-exports"
  }
}
```

---

## VBA Reference & Compilation

### 32. get_vba_references

**Description:** List all VBA library references

**Parameters:**
- `databasePath` (string, required) - Full path to Access database

**Returns:** Reference names, GUIDs, versions, broken status

**Example:**
```json
{
  "tool": "get_vba_references",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb"
  }
}
```

### 33. check_broken_references

**Description:** Find broken VBA references

**Parameters:**
- `databasePath` (string, required) - Full path to Access database

**Returns:** List of broken references with details

**Example:**
```json
{
  "tool": "check_broken_references",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb"
  }
}
```

### 34. compile_vba

**Description:** Compile VBA project and report errors

**Parameters:**
- `databasePath` (string, required) - Full path to Access database

**Returns:** Compilation result with any errors

**Example:**
```json
{
  "tool": "compile_vba",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb"
  }
}
```

### 35. get_vba_project_properties

**Description:** Get VBA project metadata

**Parameters:**
- `databasePath` (string, required) - Full path to Access database

**Returns:** Project name, description, protection status

**Example:**
```json
{
  "tool": "get_vba_project_properties",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb"
  }
}
```

---

## Forms Management

### 36. list_forms

**Description:** List all forms with metadata

**Parameters:**
- `databasePath` (string, required) - Full path to Access database

**Returns:** Form names, loaded status, dates

**Example:**
```json
{
  "tool": "list_forms",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb"
  }
}
```

### 37. get_form_controls

**Description:** Get control hierarchy for a form

**Parameters:**
- `databasePath` (string, required) - Full path to Access database
- `formName` (string, required) - Name of form

**Returns:** Control tree with types, positions, captions

**Example:**
```json
{
  "tool": "get_form_controls",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb",
    "formName": "frmCustomers"
  }
}
```

### 38. export_form_to_text

**Description:** Export form to text file for version control

**Parameters:**
- `databasePath` (string, required) - Full path to Access database
- `formName` (string, required) - Name of form
- `outputPath` (string, required) - Output file path (.txt)

**Returns:** Success with file size

**Example:**
```json
{
  "tool": "export_form_to_text",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb",
    "formName": "frmCustomers",
    "outputPath": "C:\\Projects\\forms\\frmCustomers.txt"
  }
}
```

### 39. import_form_from_text

**Description:** Import form from text file

**Parameters:**
- `databasePath` (string, required) - Full path to Access database
- `formName` (string, required) - Name for imported form
- `inputPath` (string, required) - Input file path (.txt)

**Returns:** Success confirmation

**Example:**
```json
{
  "tool": "import_form_from_text",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb",
    "formName": "frmCustomers",
    "inputPath": "C:\\Projects\\forms\\frmCustomers.txt"
  }
}
```

---

## Reports Management

### 40. list_reports

**Description:** List all reports with metadata

**Parameters:**
- `databasePath` (string, required) - Full path to Access database

**Returns:** Report names, loaded status, dates

**Example:**
```json
{
  "tool": "list_reports",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb"
  }
}
```

### 41. get_control_properties

**Description:** Read all properties of a control

**Parameters:**
- `databasePath` (string, required) - Full path to Access database
- `formName` (string, required) - Name of form
- `controlName` (string, required) - Name of control

**Returns:** Dictionary of all control properties

**Example:**
```json
{
  "tool": "get_control_properties",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb",
    "formName": "frmCustomers",
    "controlName": "txtCustomerName"
  }
}
```

### 42. export_report_to_text

**Description:** Export report to text file for version control

**Parameters:**
- `databasePath` (string, required) - Full path to Access database
- `reportName` (string, required) - Name of report
- `outputPath` (string, required) - Output file path (.txt)

**Returns:** Success with file size

**Example:**
```json
{
  "tool": "export_report_to_text",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb",
    "reportName": "rptSalesReport",
    "outputPath": "C:\\Projects\\reports\\rptSalesReport.txt"
  }
}
```

### 43. import_report_from_text

**Description:** Import report from text file

**Parameters:**
- `databasePath` (string, required) - Full path to Access database
- `reportName` (string, required) - Name for imported report
- `inputPath` (string, required) - Input file path (.txt)

**Returns:** Success confirmation

**Example:**
```json
{
  "tool": "import_report_from_text",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb",
    "reportName": "rptSalesReport",
    "inputPath": "C:\\Projects\\reports\\rptSalesReport.txt"
  }
}
```

---

## Database Maintenance

### 44. backup_database

**Description:** Create verified backup copy of database

**Parameters:**
- `databasePath` (string, required) - Full path to Access database
- `backupPath` (string, required) - Path for backup file

**Returns:** Backup file size and location

**Example:**
```json
{
  "tool": "backup_database",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb",
    "backupPath": "C:\\Backups\\myapp_2025-10-08.accdb"
  }
}
```

### 45. compact_database

**Description:** Compact and repair database to reclaim space

**Parameters:**
- `databasePath` (string, required) - Full path to Access database
- `backupPath` (string, optional) - Optional backup before compacting

**Returns:** Size before/after, space reclaimed

**Example:**
```json
{
  "tool": "compact_database",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb",
    "backupPath": "C:\\Backups\\myapp_before_compact.accdb"
  }
}
```

### 46. get_database_properties

**Description:** Get comprehensive database metadata

**Parameters:**
- `databasePath` (string, required) - Full path to Access database

**Returns:** DAO properties, file properties, object counts

**Example:**
```json
{
  "tool": "get_database_properties",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb"
  }
}
```

---

## Database Management

### 47. analyze_database

**Description:** Health analysis with recommendations

**Parameters:**
- `databasePath` (string, required) - Full path to Access database

**Returns:** File size, object counts, recommendations, warnings

**Example:**
```json
{
  "tool": "analyze_database",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb"
  }
}
```

### 48. split_database

**Description:** Split into frontend/backend architecture

**Parameters:**
- `databasePath` (string, required) - Full path to Access database
- `backendPath` (string, required) - Path for backend database

**Returns:** Frontend/backend paths, tables linked count

**Example:**
```json
{
  "tool": "split_database",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb",
    "backendPath": "C:\\Server\\myapp_be.accdb"
  }
}
```

### 49. query_system_tables

**Description:** Query MSys* system tables for metadata

**Parameters:**
- `databasePath` (string, required) - Full path to Access database
- `tableName` (string, required) - System table name (MSysObjects, MSysRelationships, etc.)

**Returns:** Query results (limited to 1000 rows for safety)

**Example:**
```json
{
  "tool": "query_system_tables",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb",
    "tableName": "MSysObjects"
  }
}
```

### 50. get_object_dependencies

**Description:** Analyze object dependencies and relationships

**Parameters:**
- `databasePath` (string, required) - Full path to Access database
- `objectName` (string, required) - Name of object to analyze

**Returns:** Dependency graph (what it uses, what uses it)

**Example:**
```json
{
  "tool": "get_object_dependencies",
  "arguments": {
    "databasePath": "C:\\Projects\\myapp.accdb",
    "objectName": "Customers"
  }
}
```

---

## Audit Trail Tools

### 51. create_audit_table

**Description:** Create comprehensive audit table using Allen Browne method

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `sourceTableName` (string, required) - Table to audit
- `auditTableName` (string, optional) - Name for audit table (default: [sourceName]_Audit)
- `auditMethod` (string, optional) - "comprehensive" or "simplified" (default: "comprehensive")

**Returns:** Audit table structure with metadata fields

**Example:**
```json
{
  "tool": "create_audit_table",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "sourceTableName": "Customers",
    "auditTableName": "Customers_Audit",
    "auditMethod": "comprehensive"
  }
}
```

**Related Tools:** add_audit_fields, log_audit_event, query_audit_trail

---

### 52. add_audit_fields

**Description:** Add simplified audit fields to existing table

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `tableName` (string, required) - Table to add fields to
- `includeCreate` (boolean, optional) - Add CreateBy/CreateDate (default: true)
- `includeModify` (boolean, optional) - Add ModBy/ModDate (default: true)

**Returns:** Fields added confirmation

**Example:**
```json
{
  "tool": "add_audit_fields",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "tableName": "Products",
    "includeCreate": true,
    "includeModify": true
  }
}
```

**Related Tools:** create_audit_table

---

### 53. create_error_log_table

**Description:** Create standardized error logging table

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `tableName` (string, optional) - Name for error table (default: "tblErrorLog")

**Returns:** Error log table structure

**Example:**
```json
{
  "tool": "create_error_log_table",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "tableName": "tblErrorLog"
  }
}
```

---

### 54. log_audit_event

**Description:** Manually log audit event to audit table

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `auditTableName` (string, required) - Audit table name
- `auditType` (string, required) - "Insert", "EditFrom", "EditTo", or "Delete"
- `userName` (string, required) - User performing action
- `recordData` (object, required) - Field/value pairs for the record

**Returns:** Audit record ID

**Example:**
```json
{
  "tool": "log_audit_event",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "auditTableName": "Customers_Audit",
    "auditType": "Insert",
    "userName": "jsmith",
    "recordData": {
      "CustomerID": 123,
      "CompanyName": "Acme Corp",
      "City": "Boston"
    }
  }
}
```

**Related Tools:** create_audit_table, query_audit_trail

---

### 55. query_audit_trail

**Description:** Query audit history with filters

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `auditTableName` (string, required) - Audit table name
- `filters` (object, optional) - Field filters (e.g., {"CustomerID": 123})
- `startDate` (string, optional) - Start date (ISO 8601)
- `endDate` (string, optional) - End date (ISO 8601)
- `auditType` (string, optional) - Filter by audit type

**Returns:** Audit trail records

**Example:**
```json
{
  "tool": "query_audit_trail",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "auditTableName": "Customers_Audit",
    "filters": {"CustomerID": 123},
    "startDate": "2025-01-01T00:00:00Z",
    "endDate": "2025-12-31T23:59:59Z",
    "auditType": "EditFrom"
  }
}
```

**Related Tools:** log_audit_event, validate_audit_trail

---

### 56. validate_audit_trail

**Description:** Verify audit trail integrity (check for gaps, tampering)

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `auditTableName` (string, required) - Audit table name

**Returns:** Validation report with any integrity issues

**Example:**
```json
{
  "tool": "validate_audit_trail",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "auditTableName": "Customers_Audit"
  }
}
```

**Related Tools:** query_audit_trail

---

## Security Management Tools

### 57. create_security_schema

**Description:** Create RBAC security tables (users, roles, permissions)

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `includeLoginHistory` (boolean, optional) - Create login history table (default: true)

**Returns:** Security schema structure (5 tables)

**Example:**
```json
{
  "tool": "create_security_schema",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "includeLoginHistory": true
  }
}
```

**Tables Created:**
- tblUsers (user accounts)
- tblRoles (security roles: Administrator, Editor, Viewer, Guest)
- tblUserRoles (user-role assignments)
- tblPermissions (object-level permissions)
- tblLoginHistory (optional login tracking)

**Related Tools:** create_user, assign_role, set_permission

---

### 58. create_user

**Description:** Create user account in security schema

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `userName` (string, required) - Login username (unique)
- `fullName` (string, optional) - Display name
- `email` (string, optional) - Email address
- `roles` (array, optional) - Role names to assign (e.g., ["Editor", "Viewer"])

**Returns:** User ID

**Example:**
```json
{
  "tool": "create_user",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "userName": "jsmith",
    "fullName": "John Smith",
    "email": "jsmith@example.com",
    "roles": ["Editor"]
  }
}
```

**Related Tools:** create_security_schema, assign_role

---

### 59. assign_role

**Description:** Assign security role to user

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `userName` (string, required) - Username
- `roleName` (string, required) - Role name (Administrator, Editor, Viewer, Guest, or custom)

**Returns:** Assignment confirmation

**Example:**
```json
{
  "tool": "assign_role",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "userName": "jsmith",
    "roleName": "Administrator"
  }
}
```

**Related Tools:** create_user, check_user_permission

---

### 60. set_permission

**Description:** Set object-level permissions for role

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `roleName` (string, required) - Role name
- `objectName` (string, required) - Table/query/form/report name
- `objectType` (string, required) - "Table", "Query", "Form", or "Report"
- `canRead` (boolean, optional) - Read permission (default: true)
- `canCreate` (boolean, optional) - Create permission (default: false)
- `canUpdate` (boolean, optional) - Update permission (default: false)
- `canDelete` (boolean, optional) - Delete permission (default: false)

**Returns:** Permission ID

**Example:**
```json
{
  "tool": "set_permission",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "roleName": "Editor",
    "objectName": "Customers",
    "objectType": "Table",
    "canRead": true,
    "canCreate": true,
    "canUpdate": true,
    "canDelete": false
  }
}
```

**Related Tools:** assign_role, check_user_permission

---

### 61. check_user_permission

**Description:** Verify user has permission for operation

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `userName` (string, required) - Username to check
- `objectName` (string, required) - Object name
- `operation` (string, required) - "Read", "Create", "Update", or "Delete"

**Returns:** Permission result with detailed reason

**Example:**
```json
{
  "tool": "check_user_permission",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "userName": "jsmith",
    "objectName": "Customers",
    "operation": "Update"
  }
}
```

**Related Tools:** set_permission, assign_role

---

## Database Health & Validation Tools

### 62. find_orphaned_records

**Description:** Detect records with invalid foreign keys

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `childTableName` (string, required) - Child table name
- `foreignKeyField` (string, required) - Foreign key column
- `parentTableName` (string, required) - Parent table name
- `primaryKeyField` (string, required) - Parent primary key column

**Returns:** List of orphaned records

**Example:**
```json
{
  "tool": "find_orphaned_records",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "childTableName": "Orders",
    "foreignKeyField": "CustomerID",
    "parentTableName": "Customers",
    "primaryKeyField": "ID"
  }
}
```

**Related Tools:** validate_referential_integrity

---

### 63. validate_referential_integrity

**Description:** Check all relationships for integrity violations

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `tableName` (string, optional) - Check specific table (default: all tables)

**Returns:** Comprehensive integrity validation report

**Example:**
```json
{
  "tool": "validate_referential_integrity",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "tableName": "Orders"
  }
}
```

**Checks:**
- Orphaned child records
- Missing parent records
- Circular reference detection
- Cascade delete safety

**Related Tools:** find_orphaned_records, analyze_database_health

---

### 64. analyze_database_health

**Description:** Comprehensive database health assessment

**Parameters:**
- `connectionKey` (string, required) - Active connection key

**Returns:** Health report with metrics and recommendations

**Example:**
```json
{
  "tool": "analyze_database_health",
  "arguments": {
    "connectionKey": "myapp-conn-1"
  }
}
```

**Metrics Analyzed:**
- Database size and growth
- Missing primary keys
- Missing foreign key indexes
- Large text/memo fields
- Tables approaching 2GB limit
- Fragmentation estimate

**Related Tools:** get_database_metrics, validate_referential_integrity

---

### 65. get_database_metrics

**Description:** Retrieve database performance metrics

**Parameters:**
- `connectionKey` (string, required) - Active connection key

**Returns:** Performance metrics and statistics

**Example:**
```json
{
  "tool": "get_database_metrics",
  "arguments": {
    "connectionKey": "myapp-conn-1"
  }
}
```

**Metrics Returned:**
- Total database size (bytes)
- Table/query/form/report/module counts
- VBA lines of code
- Last compact date
- Estimated fragmentation percentage

**Related Tools:** analyze_database_health, compact_database

---

### 66. validate_data_types

**Description:** Check for data type misuse in tables

**Parameters:**
- `connectionKey` (string, required) - Active connection key
- `tableName` (string, optional) - Check specific table (default: all tables)

**Returns:** Data type issues report

**Example:**
```json
{
  "tool": "validate_data_types",
  "arguments": {
    "connectionKey": "myapp-conn-1",
    "tableName": "Customers"
  }
}
```

**Checks:**
- Numeric data stored in text fields
- Date data stored in text fields
- Boolean data stored as text (Y/N)
- Field names suggesting wrong types

**Related Tools:** get_table_schema, analyze_database_health

---

## Common Patterns

### Error Handling

All tools return standardized error responses:

```json
{
  "isError": true,
  "content": [
    {
      "type": "text",
      "text": "Error (CategoryName): Error message\n\nDetails: Exception details\n\nHelp: Helpful guidance"
    }
  ]
}
```

### Success Responses

All tools return standardized success responses:

```json
{
  "isError": false,
  "content": [
    {
      "type": "text",
      "text": "Success message with relevant data formatted as JSON or text"
    }
  ]
}
```

### Connection-Based vs Path-Based Tools

**Connection-Based (Phases 1-2):**
- Use `connectionKey` parameter
- Require active connection from `connect_database`
- Maintain connection state for session

**Path-Based (Phases 3-5):**
- Use `databasePath` parameter
- Open database temporarily for operation
- Application pooling for performance

---

## Quick Reference by Use Case

### Data Analysis
- `connect_database` → `get_tables` → `get_table_schema` → `query_data`

### Schema Modification
- `connect_database` → `create_table` → `create_index` → `create_relationship`

### VBA Development
- `list_vba_modules` → `get_vba_code` → `set_vba_code` → `compile_vba`

### Version Control
- `export_vba_to_files` + `export_form_to_text` + `export_report_to_text`

### Database Maintenance
- `analyze_database` → `backup_database` → `compact_database`

### Multi-User Deployment
- `backup_database` → `split_database`

### Dependency Analysis
- `get_object_dependencies` for impact analysis before changes

### Audit Trail Setup
- `connect_database` → `create_audit_table` → `log_audit_event` → `query_audit_trail`

### Security Management
- `connect_database` → `create_security_schema` → `create_user` → `assign_role` → `set_permission`

### Permission Verification
- `check_user_permission` before data operations

### Database Health Monitoring
- `connect_database` → `analyze_database_health` → `validate_referential_integrity` → `find_orphaned_records`

### Data Quality Checks
- `validate_data_types` → `validate_referential_integrity` → review recommendations

---

## Notes

- **VBA Operations** require VBA programmatic access enabled in Access options
- **System Tables** may require admin permissions
- **Compact/Split** operations require exclusive access (close all connections first)
- **Form/Report** operations open objects hidden to prevent UI flicker
- **Transaction** operations support ACID guarantees
- **Audit Trail** tools support GDPR, HIPAA, SOX, and PCI DSS compliance
- **Security Management** implements Role-Based Access Control (RBAC)
- **Database Health** tools provide automated health monitoring and recommendations
- **All tools** follow MCP SDK v0.3.0-preview.3 patterns

---

**Version:** 1.2.0
**Last Updated:** 2025-10-10
**Total Tools:** 68

For detailed implementation information, see [PROJECT_COMPLETE.md](../project/PROJECT_COMPLETE.md)

For user guides on new features:
- [AUDIT_TRAIL_GUIDE.md](../user/AUDIT_TRAIL_GUIDE.md) - Complete audit trail setup and usage
- [SECURITY_MANAGEMENT_GUIDE.md](../guides/SECURITY_MANAGEMENT_GUIDE.md) - RBAC configuration
- [DATABASE_HEALTH_GUIDE.md](../guides/DATABASE_HEALTH_GUIDE.md) - Health monitoring and validation
