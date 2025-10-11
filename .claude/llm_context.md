# Access MCP Server - LLM Context Guide

**Version:** 1.2.0
**Last Updated:** 2025-10-10
**Purpose:** Guide AI assistants in effectively using the Microsoft Access MCP Server

---

## Table of Contents

1. [Quick Reference](#quick-reference)
2. [Tool Categories](#tool-categories)
3. [Common Workflows](#common-workflows)
4. [Tool Relationships](#tool-relationships)
5. [Error Recovery](#error-recovery)
6. [Performance Optimization](#performance-optimization)
7. [Security Considerations](#security-considerations)

---

## Quick Reference

### Server Overview

The Access MCP Server provides **68 tools** across 6 phases:
- **Phase 1: Core Data Operations** (15 tools) - Connection, schema discovery, data operations
- **Phase 2: Schema Management** (10 tools) - DDL operations (tables, indexes, relationships)
- **Phase 3: VBA Code Manipulation** (10 tools) - VBA module management
- **Phase 4: Forms and Reports** (8 tools) - UI automation and version control
- **Phase 5: Advanced Administration** (7 tools) - Database maintenance and analysis
- **Phase 6.3: Audit & Security** (16 tools) - Audit trails, RBAC security, database health
- **Diagnostic Tools** (2 tools) - Server status and process management

### Key Principles

1. **Always connect first** - Use `connect_database` before any other operations
2. **Check prerequisites** - Many operations require prior steps (e.g., table must exist before creating index)
3. **Handle errors gracefully** - Most errors include clear remediation guidance
4. **Use appropriate tools** - Don't use VBA tools for data operations
5. **Clean up resources** - Always `disconnect_database` when done

---

## Tool Categories

### 1. Connection Management (4 tools)

**Purpose:** Establish and manage database connections

| Tool | Use When | Returns |
|------|----------|---------|
| `connect_database` | Starting any database session | Connection key |
| `disconnect_database` | Finishing work, cleaning up resources | Success confirmation |
| `list_connections` | Checking active connections, debugging | List of active connections |
| `is_connected` | Verifying connection status before operations | Boolean status |

**Typical Usage Pattern:**
1. Connect → 2. Perform operations → 3. Disconnect

---

### 2. Schema Discovery (6 tools)

**Purpose:** Explore and understand database structure

| Tool | Use When | Returns |
|------|----------|---------|
| `get_tables` | Discovering what tables exist | Table names and metadata |
| `get_table_schema` | Understanding table structure (columns, types) | Detailed column information |
| `get_indexes` | Checking performance optimizations | Index definitions |
| `get_relationships` | Understanding foreign key constraints | Relationship metadata |
| `get_queries` | Finding saved queries | Query names and types |
| `get_query_definition` | Getting SQL for a specific query | Query SQL and parameters |

**When to Use:**
- Exploring unfamiliar databases
- Understanding data model before queries
- Checking constraints before inserts
- Planning schema modifications

---

### 3. Data Operations (5 tools)

**Purpose:** Query and modify data

| Tool | Use When | Returns |
|------|----------|---------|
| `query_data` | Reading data (SELECT queries) | JSON result set |
| `execute_update` | INSERT, UPDATE, DELETE operations | Rows affected count |
| `execute_transaction` | Multiple operations that must succeed/fail together | Transaction result |
| `get_record_count` | Getting table size or filtered counts | Count number |
| `table_exists` | Checking if table exists before operations | Boolean |

**Important Notes:**
- Use parameterized queries to prevent SQL injection
- Access SQL syntax differs from standard SQL (e.g., square brackets for names)
- Large result sets should use TOP N or WHERE clauses
- Transactions provide ACID guarantees

---

### 4. Table Management (4 tools)

**Purpose:** Create, modify, and delete tables

| Tool | Use When | Returns |
|------|----------|---------|
| `create_table` | Creating new tables | Success confirmation |
| `alter_table` | Modifying existing tables (add/modify/drop columns) | Success confirmation |
| `drop_table` | Deleting tables (WARNING: destroys data) | Success confirmation |
| `rename_table` | Changing table names | Success confirmation |

**Important Notes:**
- `create_table` uses JSON array of column definitions
- `alter_table` supports add/modify/drop operations via JSON
- Always backup before destructive operations
- Cannot rename tables with active relationships (drop relationships first)

---

### 5. Relationship Management (3 tools)

**Purpose:** Manage foreign key constraints

| Tool | Use When | Returns |
|------|----------|---------|
| `create_relationship` | Creating foreign keys with cascade rules | Success confirmation |
| `drop_relationship` | Removing foreign key constraints | Success confirmation |
| `get_relationship_details` | Getting specific relationship metadata | Relationship details |

**Important Notes:**
- Both tables and columns must exist before creating relationships
- Cascade rules: None, Cascade, SetNull, SetDefault
- Referential integrity is enforced at database level
- Use `get_relationships` to list all relationships

---

### 6. Index Management (3 tools)

**Purpose:** Optimize query performance

| Tool | Use When | Returns |
|------|----------|---------|
| `create_index` | Improving query performance on frequently-searched columns | Success confirmation |
| `drop_index` | Removing unused indexes | Success confirmation |
| `analyze_index_usage` | Getting index recommendations | Analysis and suggestions |

**When to Create Indexes:**
- Columns used in WHERE clauses
- Columns used in JOIN conditions
- Columns used in ORDER BY
- Foreign key columns

**When NOT to Create Indexes:**
- Small tables (< 100 rows)
- Columns with low cardinality (few unique values)
- Columns frequently updated

---

### 7. VBA Code Manipulation (10 tools)

**Purpose:** Manage VBA code modules

| Tool | Use When | Returns |
|------|----------|---------|
| `list_vba_modules` | Discovering what VBA code exists | Module names and types |
| `get_vba_code` | Reading VBA source code | Source code text |
| `set_vba_code` | Replacing entire module code | Success confirmation |
| `add_vba_procedure` | Adding new Sub/Function/Property | Success confirmation |
| `export_vba_to_files` | Version control (export to .bas/.cls/.frm) | Exported file paths |
| `import_vba_from_files` | Restoring from version control | Import result |
| `get_vba_references` | Checking library dependencies | Reference list |
| `check_broken_references` | Detecting missing libraries | Broken reference list |
| `compile_vba` | Validating VBA code syntax | Compilation result |
| `get_vba_project_properties` | Getting project metadata | Project properties |

**Prerequisites:**
- Requires Microsoft Access installed (uses COM Automation)
- VBA project must not be password-protected
- Trust Center settings must allow VBA access

**Common Errors:**
- "Programmatic access to VBA project is not trusted" → Enable in Trust Center
- "Project is protected" → Cannot access password-protected VBA

---

### 8. Forms and Reports (8 tools)

**Purpose:** Automate UI objects and version control

| Tool | Use When | Returns |
|------|----------|---------|
| `list_forms` | Discovering what forms exist | Form names and metadata |
| `list_reports` | Discovering what reports exist | Report names and metadata |
| `get_form_controls` | Inspecting form structure and controls | Control hierarchy |
| `get_control_properties` | Getting detailed control properties | Property name-value pairs |
| `export_form_to_text` | Version control (SaveAsText format) | Exported file path |
| `import_form_from_text` | Restoring from version control | Import result |
| `export_report_to_text` | Version control (SaveAsText format) | Exported file path |
| `import_report_from_text` | Restoring from version control | Import result |

**Prerequisites:**
- Requires Microsoft Access installed (uses COM Automation)

**Use Cases:**
- Exporting forms/reports to Git for version control
- Inspecting UI structure programmatically
- Documenting form layouts
- Migrating forms between databases

---

### 9. Database Administration (7 tools)

**Purpose:** Database maintenance and analysis

| Tool | Use When | Returns |
|------|----------|---------|
| `backup_database` | Creating backups before risky operations | Backup path and verification |
| `compact_database` | Reclaiming disk space, fixing corruption | Compact result |
| `get_database_properties` | Getting comprehensive database metadata | File info, object counts, DAO properties |
| `analyze_database` | Health assessment and recommendations | Health metrics and suggestions |
| `split_database` | Creating frontend/backend architecture | Split result and linked tables |
| `query_system_tables` | Low-level metadata access (MSysObjects, etc.) | System table data |
| `get_object_dependencies` | Finding what objects use/depend on others | Dependency graph |

**Important Notes:**
- Database must not be open by other users for `compact_database`
- `split_database` separates UI (forms/reports) from data (tables)
- System tables may be hidden (check ShowSystemObjects setting)
- `analyze_database` provides actionable recommendations

---

### 10. Diagnostic Tools (2 tools)

**Purpose:** Server diagnostics and troubleshooting

| Tool | Use When | Returns |
|------|----------|---------|
| `get_server_info` | Verifying server version, detecting binary updates | Server version, PID, build timestamp |
| `kill_orphaned_access_processes` | Cleaning up MSACCESS.EXE file locks | Count of processes killed |

**When to Use:**
- After rebuilding server binary (check if restart needed)
- When git operations are blocked by file locks
- Debugging server version mismatches
- Verifying server is running

---

### 11. Audit Trail Tools (6 tools)

**Purpose:** Track data changes for compliance (GDPR, HIPAA, SOX, PCI DSS) and debugging

| Tool | Use When | Returns |
|------|----------|---------|
| `create_audit_table` | Setting up audit trail for a table | Audit table structure info |
| `add_audit_fields` | Adding simplified audit fields (CreateBy/ModBy) | List of fields added |
| `create_error_log_table` | Creating error tracking table | Error log table structure |
| `log_audit_event` | Manually logging data changes | Audit record ID |
| `query_audit_trail` | Retrieving audit history with filters | List of audit records |
| `validate_audit_trail` | Checking for tampering/gaps | Validation result with issues |

**Two Audit Methods:**

1. **Comprehensive (Allen Browne method):**
   - Creates separate `[TableName]_Audit` table
   - Fields: audID (PK), audType, audDate, audUser + all source fields
   - Audit types: "Insert", "EditFrom", "EditTo", "Delete"
   - Best for: Compliance, critical tables, before/after tracking
   - Storage: More (mirrored table)

2. **Simplified:**
   - Adds CreateBy, CreateDate, ModBy, ModDate to existing table
   - Best for: Non-critical tables, lightweight tracking
   - Storage: Minimal (4 fields)
   - Limitation: No delete tracking, no before/after values

**Important Notes:**
- Audit events must be logged manually via `log_audit_event` (VBA not accessible via MCP)
- `validate_audit_trail` detects sequence gaps and tampering attempts
- Query audit trail with date ranges, user filters, audit type filters
- Comprehensive method provides continuous sequence (audID) for integrity

**Common Workflow:**
1. `create_audit_table` → Create audit infrastructure
2. After each data change → `log_audit_event` to record change
3. Periodically → `validate_audit_trail` to check integrity
4. As needed → `query_audit_trail` to view history

---

### 12. Security Management Tools (5 tools)

**Purpose:** Role-Based Access Control (RBAC) and permission management

| Tool | Use When | Returns |
|------|----------|---------|
| `create_security_schema` | Setting up RBAC infrastructure | Security schema info (5 tables) |
| `create_user` | Adding user accounts | User ID |
| `assign_role` | Giving users roles | Success confirmation |
| `set_permission` | Configuring object-level permissions | Permission ID |
| `check_user_permission` | Verifying user has permission | Permission result with reason |

**Security Schema (5 tables):**
- `tblUsers` - User accounts (UserName, FullName, Email, IsActive)
- `tblRoles` - Security roles (RoleID, RoleName, Description)
- `tblUserRoles` - User-role assignments (many-to-many)
- `tblPermissions` - Object permissions (RoleID, ObjectName, ObjectType, canRead/Create/Update/Delete)
- `tblLoginHistory` - Optional login tracking

**Default Roles Created:**
- **Administrator** - Full access to all objects
- **Editor** - Read, create, update (no delete)
- **Viewer** - Read-only access
- **Guest** - Limited read access

**Permission Model:**
- Users can have multiple roles
- If ANY role grants permission, user has that permission (permissive model)
- Inactive users (IsActive=False) are denied all permissions
- Permissions are object-level (Table, Query, Form, Report)
- Four permission types: Read, Create, Update, Delete

**Important Notes:**
- Permissions must be enforced by application logic (not database engine)
- Use `check_user_permission` before data operations
- Security schema works with both .accdb and .mdb (unlike built-in Access security)
- Supports custom roles beyond the 4 defaults

**Common Workflow:**
1. `create_security_schema` → Create RBAC infrastructure
2. `create_user` → Add user accounts
3. `assign_role` → Give users appropriate roles
4. `set_permission` → Configure what each role can do
5. Before operations → `check_user_permission` to verify access

---

### 13. Database Health & Validation Tools (5 tools)

**Purpose:** Detect integrity issues, optimize performance, validate data quality

| Tool | Use When | Returns |
|------|----------|---------|
| `find_orphaned_records` | Detecting invalid foreign keys | List of orphaned records |
| `validate_referential_integrity` | Checking all relationships for violations | Integrity validation report |
| `analyze_database_health` | Comprehensive health assessment | Health report with recommendations |
| `get_database_metrics` | Quick performance/size metrics | Database metrics and statistics |
| `validate_data_types` | Finding data type misuse | Data type validation result |

**What Each Tool Checks:**

**`find_orphaned_records`:**
- Records in child table with FK values that don't exist in parent table
- Requires manual specification of child table, FK field, parent table, PK field
- Returns list of specific orphaned records

**`validate_referential_integrity`:**
- All defined relationships in database (or specific table)
- Orphaned child records across all relationships
- Missing parent records
- Circular reference detection
- Cascade delete safety
- Returns comprehensive violations report

**`analyze_database_health`:**
- Database size and growth trends
- Tables without primary keys
- Missing foreign key indexes (join performance)
- Large text/memo fields (normalization opportunities)
- Tables approaching 2GB limit (Access maximum)
- Estimated fragmentation percentage
- Returns actionable recommendations

**`get_database_metrics`:**
- Total database size (bytes)
- Object counts (tables, queries, forms, reports, modules)
- VBA lines of code
- Last compact date
- Estimated fragmentation percentage
- Fast overview for monitoring

**`validate_data_types`:**
- Numeric data stored in text fields
- Date data stored as text
- Boolean data stored as text (Y/N, Yes/No, True/False)
- Field names suggesting wrong types (e.g., "Price" as text)
- Returns specific recommendations for each issue

**Important Notes:**
- Run `analyze_database_health` before major changes
- Performance impact: Can be slow on large databases (1GB+)
- Use table filtering to focus validation (faster)
- `compact_database` reduces fragmentation
- Create indexes on FK columns if missing

**Common Workflow:**
1. Weekly → `analyze_database_health` for proactive monitoring
2. Monthly → `validate_referential_integrity` to catch issues
3. Before schema changes → `find_orphaned_records` to clean up data
4. After data imports → `validate_data_types` to verify quality
5. After finding issues → Fix data or schema, then re-validate

---

## Common Workflows

### Workflow 1: Exploring a New Database

**Goal:** Understand structure and contents of an unfamiliar database

**Steps:**
1. **Connect:** `connect_database(path="path/to/database.accdb", key="mydb")`
2. **List Tables:** `get_tables(key="mydb")` → See all tables
3. **For each important table:**
   - `get_table_schema(key="mydb", tableName="Customers")` → Understand columns/types
   - `get_record_count(key="mydb", tableName="Customers")` → Understand data volume
   - `get_indexes(key="mydb", tableName="Customers")` → See performance optimizations
4. **Check Relationships:** `get_relationships(key="mydb")` → Understand FK constraints
5. **List Queries:** `get_queries(key="mydb")` → See saved queries
6. **Sample Data:** `query_data(key="mydb", sql="SELECT TOP 10 * FROM [Customers]")` → Preview data
7. **Disconnect:** `disconnect_database(key="mydb")`

**Expected Output:** Complete understanding of database structure, relationships, and data

**Common Errors:**
- If connection fails: Check database path and Access Database Engine installation
- If table access denied: May be system table (use `query_system_tables`)
- If query fails: Check Access SQL syntax (use square brackets for names with spaces)

---

### Workflow 2: Querying and Analyzing Data

**Goal:** Extract and analyze data from database

**Steps:**
1. **Connect:** `connect_database(path="...", key="analysis")`
2. **Understand Schema:**
   - `get_table_schema(key="analysis", tableName="Orders")`
   - `get_table_schema(key="analysis", tableName="OrderDetails")`
3. **Check Relationships:** `get_relationships(key="analysis")` → Verify JOIN keys
4. **Sample Query:** Test query with TOP 10 first
   ```sql
   SELECT TOP 10 o.OrderID, o.OrderDate, od.ProductID, od.Quantity
   FROM [Orders] o
   INNER JOIN [OrderDetails] od ON o.OrderID = od.OrderID
   WHERE o.OrderDate >= #2024-01-01#
   ```
5. **Full Query:** Once verified, remove TOP 10
6. **Aggregate Analysis:**
   ```sql
   SELECT o.CustomerID, COUNT(*) AS OrderCount, SUM(od.Quantity * od.UnitPrice) AS TotalSales
   FROM [Orders] o
   INNER JOIN [OrderDetails] od ON o.OrderID = od.OrderID
   GROUP BY o.CustomerID
   ORDER BY TotalSales DESC
   ```
7. **Disconnect:** `disconnect_database(key="analysis")`

**Access SQL Notes:**
- Use `#` for dates: `#2024-01-01#`
- Use square brackets for names: `[Order Details]`
- Use `&` for string concatenation
- TOP N instead of LIMIT N
- No OFFSET support (use complex WHERE with ID ranges)

---

### Workflow 3: Creating and Modifying Schema

**Goal:** Add new tables or modify existing structure

**Steps:**
1. **Connect:** `connect_database(path="...", key="schema")`
2. **Plan Schema:** Determine tables, columns, relationships
3. **Create Tables:**
   ```json
   create_table(key="schema", tableName="Products", columnsJson=[
     {"name": "ProductID", "dataType": "Integer", "isPrimaryKey": true, "isAutoIncrement": true},
     {"name": "ProductName", "dataType": "Text", "size": 100, "isNullable": false},
     {"name": "UnitPrice", "dataType": "Currency", "isNullable": false},
     {"name": "UnitsInStock", "dataType": "Integer", "defaultValue": "0"}
   ])
   ```
4. **Create Indexes:**
   ```
   create_index(key="schema", tableName="Products", indexName="idx_ProductName",
                columnsJson=[{"name": "ProductName"}], unique=false)
   ```
5. **Create Relationships:**
   ```
   create_relationship(key="schema", relationshipName="FK_OrderDetails_Products",
                      tableName="OrderDetails", columnName="ProductID",
                      referencedTable="Products", referencedColumn="ProductID",
                      deleteRule="Cascade", updateRule="Cascade")
   ```
6. **Verify:** `get_table_schema`, `get_indexes`, `get_relationship_details`
7. **Disconnect:** `disconnect_database(key="schema")`

**Important:**
- Create tables before relationships
- Both tables must exist for foreign keys
- Primary keys recommended for all tables
- Test with sample data before production use

---

### Workflow 4: Managing VBA Code

**Goal:** Export VBA for version control or modify code

**Prerequisites:**
- Microsoft Access installed
- VBA project access enabled in Trust Center

**Steps:**
1. **Connect:** `connect_database(path="...", key="vba")`
2. **List Modules:** `list_vba_modules(databasePath="...")` → See what exists
3. **Export All to Git:**
   ```
   export_vba_to_files(databasePath="...", exportPath="C:/git/myproject/vba")
   ```
   Creates:
   - `Module1.bas` (standard modules)
   - `Class1.cls` (class modules)
   - `Form_frmMain.frm` (form modules)
4. **Commit to Git:** `git add vba/` and `git commit`
5. **Later - Import from Git:**
   ```
   import_vba_from_files(databasePath="...", importPath="C:/git/myproject/vba")
   ```
6. **Compile to Check:** `compile_vba(databasePath="...")` → Verify no errors
7. **Disconnect:** `disconnect_database(key="vba")`

**Common Errors:**
- "Programmatic access to VBA project is not trusted" → Go to Trust Center → Macro Settings → Enable "Trust access to the VBA project object model"
- "Project is protected" → Cannot access password-protected VBA (requires manual unlock)

---

### Workflow 5: Exporting Forms/Reports for Version Control

**Goal:** Track UI changes in Git

**Prerequisites:**
- Microsoft Access installed

**Steps:**
1. **Connect:** `connect_database(path="...", key="ui")`
2. **List Objects:**
   - `list_forms(databasePath="...")` → See all forms
   - `list_reports(databasePath="...")` → See all reports
3. **Export Forms:**
   ```
   export_form_to_text(databasePath="...", formName="frmCustomers",
                       outputPath="C:/git/myproject/forms/frmCustomers.txt")
   ```
4. **Export Reports:**
   ```
   export_report_to_text(databasePath="...", reportName="rptSales",
                         outputPath="C:/git/myproject/reports/rptSales.txt")
   ```
5. **Commit to Git:** `git add forms/ reports/` and `git commit`
6. **Later - Import from Git:**
   ```
   import_form_from_text(databasePath="...", formName="frmCustomers",
                        inputPath="C:/git/myproject/forms/frmCustomers.txt")
   ```
7. **Disconnect:** `disconnect_database(key="ui")`

**Note:** SaveAsText format is human-readable but not ideal for diffs. Consider this for backup/restore rather than detailed change tracking.

---

### Workflow 6: Database Maintenance and Health Checks

**Goal:** Maintain database health and optimize performance

**Steps:**
1. **Backup First:**
   ```
   backup_database(databasePath="...", backupPath="C:/backups/mydb_2025-10-10.accdb")
   ```
2. **Connect:** `connect_database(path="...", key="maint")`
3. **Analyze Health:**
   ```
   analyze_database(databasePath="...")
   ```
   Returns:
   - File size and bloat indicators
   - Table counts and record counts
   - Index usage recommendations
   - Relationship integrity status
   - Performance suggestions
4. **Act on Recommendations:**
   - If bloat detected → `compact_database`
   - If missing indexes → `create_index`
   - If orphaned records → Fix data integrity
5. **Compact Database** (if needed):
   ```
   compact_database(databasePath="...", backupPath="C:/backups/pre-compact.accdb")
   ```
6. **Verify Improvements:** Run `analyze_database` again
7. **Disconnect:** `disconnect_database(key="maint")`

**Best Practices:**
- Run maintenance during off-hours
- Always backup before compact
- Compact regularly (weekly for active databases)
- Monitor file size growth trends

---

### Workflow 7: Testing Bug Fixes with MCP Server Refresh

**Goal:** Verify code changes to the MCP server itself

**Context:** When fixing bugs in the Access MCP Server codebase, you need to rebuild and restart the server to test changes.

**Steps:**
1. **Make Code Changes:** Edit source files
2. **Build Server:**
   ```bash
   pwsh ./scripts/mcp-build.ps1
   ```
3. **Check Server Status:**
   ```
   get_server_info()
   ```
   Returns: version, PID, binary path, build timestamp
4. **Compare Timestamps:**
   - If disk binary timestamp > running server timestamp → **Restart needed**
   - Tool will warn: "Server binary on disk is newer than running server"
5. **Restart Server:**
   ```bash
   pwsh ./scripts/Restart-MCPServer.ps1
   ```
   This script:
   - Kills MCP server process
   - Kills orphaned MSACCESS.EXE processes
   - Rebuilds server
   - Validates build output
6. **Verify Restart:**
   ```
   get_server_info()
   ```
   Check that build timestamp matches current time
7. **Test Bug Fix:** Run the specific test case that was failing
8. **Alternative Testing:**
   - Run unit tests: `dotnet test`
   - Run specific test: `dotnet test --filter "FullyQualifiedName~MyTest"`

**Common Issues:**
- Binary caching: Claude may cache old server binary → Use `get_server_info` to detect
- File locks: Active database connections prevent rebuild → Use `kill_orphaned_access_processes`
- Build configuration: Debug vs Release builds have different binaries

---

### Workflow 8: Using get_server_info to Verify Binary Versions

**Goal:** Detect server version mismatches during development

**When to Use:**
- After rebuilding server binary
- When tools behave unexpectedly
- When testing bug fixes
- Before running tests

**Steps:**
1. **Check Current Server:**
   ```
   get_server_info()
   ```
   Returns:
   ```json
   {
     "version": "1.0.5",
     "processId": 12345,
     "binaryPath": "C:/git/Claude-Access-MCP/src/.../access-mcp-server.exe",
     "buildTimestamp": "2025-10-10T15:30:00Z",
     "serverStartTime": "2025-10-10T15:25:00Z",
     "diskBinaryTimestamp": "2025-10-10T16:00:00Z",
     "needsRestart": true,
     "message": "Server binary on disk is newer than running server. Restart recommended."
   }
   ```
2. **Interpret Results:**
   - `needsRestart: false` → Server is current ✓
   - `needsRestart: true` → Server needs restart ⚠️
   - Disk timestamp > Server timestamp → New build available
3. **If Restart Needed:**
   ```bash
   pwsh ./scripts/Restart-MCPServer.ps1
   ```
4. **Verify After Restart:**
   ```
   get_server_info()
   ```
   Confirm `needsRestart: false`

**Use Case - Debugging Workflow:**
1. User reports bug → Reproduce issue
2. Fix code → Rebuild with `mcp-build.ps1`
3. `get_server_info()` → Detects old binary still running
4. Restart server → `Restart-MCPServer.ps1`
5. `get_server_info()` → Confirms new binary loaded
6. Test bug fix → Verify resolved

---

### Workflow 9: Server Restart Workflow for Code Changes

**Goal:** Properly restart MCP server after code changes

**Full Workflow:**
1. **Save Code Changes:** Edit source files
2. **Build:**
   ```bash
   cd C:/git/Claude-Access-MCP
   pwsh ./scripts/mcp-build.ps1
   ```
   Verifies:
   - Build succeeds (0 errors)
   - Binary exists at expected path
   - Binary is executable
3. **Detect if Restart Needed:**
   ```
   get_server_info()
   ```
   Checks if disk binary is newer than running binary
4. **If Restart Needed - Option A (Automated):**
   ```bash
   pwsh ./scripts/Restart-MCPServer.ps1
   ```
   This script:
   - Finds MCP server PID (via `ps aux | grep access-mcp-server`)
   - Kills MCP server process
   - Kills orphaned MSACCESS.EXE processes (critical for file lock release)
   - Rebuilds server (`mcp-build.ps1`)
   - Waits for Claude Code to restart server automatically
5. **If Restart Needed - Option B (Manual):**
   - Close Claude Code
   - Kill processes: `taskkill /F /IM access-mcp-server.exe /IM MSACCESS.EXE`
   - Reopen Claude Code → Server auto-starts
6. **Verify Restart:**
   ```
   get_server_info()
   ```
   Confirm `needsRestart: false` and build timestamp is current
7. **Test Changes:** Run specific tests or use tools

**Why Kill MSACCESS.EXE?**
- COM Interop creates MSACCESS.EXE processes
- These processes maintain file locks on .accdb files
- File locks prevent git operations and database modifications
- Sprint 1 Bug Fix (BUG-010): `disconnect_database` now terminates these processes
- `Restart-MCPServer.ps1` ensures cleanup
- Use `kill_orphaned_access_processes()` if manual cleanup needed

---

### Workflow 10: Alternative Testing Methods

**Goal:** Test code changes without relying on MCP server restart

**When to Use:**
- MCP server restart is slow or problematic
- Testing specific functionality in isolation
- CI/CD pipeline testing
- Debugging complex issues

**Method 1: Unit Tests**
```bash
# Run all tests
dotnet test

# Run specific test class
dotnet test --filter "FullyQualifiedName~ConnectionToolsTests"

# Run specific test method
dotnet test --filter "FullyQualifiedName~ConnectionToolsTests.Connect_WithValidPath_ReturnsSuccess"

# Run with verbosity
dotnet test --verbosity detailed
```

**Method 2: Integration Tests**
```bash
# Run only integration tests
dotnet test --filter "FullyQualifiedName~IntegrationTests"

# Run Phase 1 integration tests
dotnet test --filter "FullyQualifiedName~Phase1IntegrationTests"

# Skip integration tests (run only unit tests)
dotnet test --filter "FullyQualifiedName!~IntegrationTests"
```

**Method 3: Standalone Execution**
```bash
# Build in Debug mode
dotnet build --configuration Debug

# Run server directly (stdio mode)
./src/MS.Access.MCP.Server/bin/Debug/net8.0-windows/win-x64/access-mcp-server.exe

# Send MCP JSON-RPC requests via stdin
```

**Method 4: Script-Based Testing**
```powershell
# Run test script
pwsh ./scripts/mcp-test.ps1

# Run specific test suite
pwsh ./tests/SPRINT1_TEST_SCRIPT.md
```

**Comparison:**

| Method | Speed | Isolation | MCP Restart Needed | Best For |
|--------|-------|-----------|-------------------|----------|
| Unit Tests | Fast | High | No | Logic testing |
| Integration Tests | Medium | Medium | No | End-to-end flows |
| MCP Server | Slow | Low | Yes | Real-world testing |
| Script Testing | Medium | Low | Yes | Manual verification |

**Recommendation:** Use unit tests during development, integration tests before commit, MCP server testing for final verification.

---

## Tool Relationships

### Prerequisites Chain

Many tools require prior operations. Follow this dependency chain:

```
connect_database (ALWAYS FIRST)
    ↓
[Schema Discovery] → get_tables, get_table_schema, etc.
    ↓
[Data Operations] → query_data, execute_update, etc.
    ↓
disconnect_database (ALWAYS LAST)
```

**Table Creation Chain:**
```
create_table
    ↓
create_index (optional, for performance)
    ↓
create_relationship (if foreign keys needed)
    ↓
execute_update (insert data)
```

**Schema Modification Chain:**
```
get_table_schema (understand current structure)
    ↓
backup_database (safety first!)
    ↓
alter_table OR drop_table
    ↓
get_table_schema (verify changes)
```

**VBA Workflow Chain:**
```
list_vba_modules (discover what exists)
    ↓
get_vba_code (read current code)
    ↓
set_vba_code OR add_vba_procedure (modify)
    ↓
compile_vba (verify syntax)
    ↓
export_vba_to_files (version control)
```

### Tool Compatibility Matrix

| Operation | Requires Access Installed | Requires Database Open | Requires Connection |
|-----------|---------------------------|------------------------|---------------------|
| Connection tools | No | No | Varies |
| Schema discovery | No | No | Yes |
| Data operations | No | No | Yes |
| DDL operations | No | No | Yes |
| VBA tools | Yes | Yes | No (uses databasePath) |
| Forms/Reports | Yes | Yes | No (uses databasePath) |
| Admin tools | Varies | No | Varies |

**Important Notes:**
- VBA and Forms/Reports tools use COM Automation → Require Access installed
- COM tools use `databasePath` parameter (not `key`) → Open database directly
- Data and DDL tools use OleDb → No Access installation needed
- Some admin tools use DAO (COM) → Require Access installed

---

### Mutually Exclusive Operations

**Cannot Do Simultaneously:**
- Compact database while users are connected
- Drop table with active relationships (drop relationships first)
- Rename table with active relationships
- Modify primary key column with relationships
- Import form with same name as existing form (overwrites)

**Sequential Requirements:**
1. **Before dropping table:** Drop all relationships referencing it
2. **Before dropping index:** Ensure no queries depend on it
3. **Before altering column:** Check for foreign key constraints
4. **Before compacting:** Disconnect all users

---

## Error Recovery

### Common Error Patterns and Solutions

#### 1. "Database you are trying to open requires a newer version of Microsoft Access"

**Cause:** Access Database Engine version mismatch
**Solution:**
1. Check installed ACE version: Registry key `HKLM\SOFTWARE\Microsoft\Office\*\Access Connectivity Engine`
2. Download correct version:
   - Access 2016+ databases → Install [Access Database Engine 2016 Redistributable](https://www.microsoft.com/en-us/download/details.aspx?id=54920)
   - 64-bit → Install 64-bit ACE
3. Restart MCP server after ACE installation

**Workaround:** Convert database to older format (if possible)

---

#### 2. "AllTables property not found" (get_database_properties)

**Cause:** DAO property access varies by Access version
**Solution:**
- Tool implements graceful degradation (returns "N/A" for unavailable properties)
- No action needed - tool continues with available properties

**Alternative:** Use individual schema tools:
- `get_tables` instead of AllTables property
- `get_queries` for query counts
- `list_forms` / `list_reports` for UI object counts

---

#### 3. "Syntax error in field definition" (create_table)

**Cause:** Invalid JSON property names (PascalCase vs camelCase)
**Solution:**
- Use **camelCase** for all JSON properties:
  ```json
  {"name": "ID", "dataType": "Integer", "isPrimaryKey": true}
  ```
- NOT: `{"Name": "ID", "DataType": "Integer", "IsPrimaryKey": true}`
- Use `maxLength` or `size` for text fields (both supported)

**Fixed in v1.0.5:** JSON parser now case-insensitive

---

#### 4. "System table 'MSysObjects' not found or not accessible"

**Cause:** System tables hidden by default
**Solution:**
1. Enable ShowSystemObjects in Access: File → Options → Current Database → Navigation → Show System Objects
2. Or use standard schema tools instead: `get_tables`, `get_relationships`

**Note:** System table access is advanced feature, not needed for most operations

---

#### 5. "Programmatic access to VBA project is not trusted"

**Cause:** Trust Center blocks VBA automation
**Solution:**
1. Open Access → File → Options → Trust Center → Trust Center Settings
2. Macro Settings → Enable "Trust access to the VBA project object model"
3. Restart Access and MCP server

**Security Note:** Only enable on trusted databases

---

#### 6. "File is locked" (compact_database, backup_database)

**Cause:** Active connections or orphaned MSACCESS.EXE processes
**Solution:**
1. Disconnect all active connections: `disconnect_database(key="...")`
2. Kill orphaned processes: `kill_orphaned_access_processes()`
3. Retry operation

**Prevention:** Always disconnect after operations

---

#### 7. "Arguments are of the wrong type" (ADOX operations)

**Cause:** COM Interop parameter type mismatch
**Solution:**
- Verify JSON structure matches tool schema
- Check data types are valid Access types
- Use exact column names (case-sensitive)

**Debug:** Check `get_table_schema` for correct column names and types

---

#### 8. Transaction Rollback

**Cause:** One statement in transaction failed
**Solution:**
- Check error message for failing statement
- Fix SQL syntax or data constraint issue
- Retry entire transaction

**Best Practice:**
- Test each statement individually first
- Use transactions only when needed
- Keep transactions short

---

### Retry Strategies

**For Transient Errors (network, locks):**
1. Wait 1-2 seconds
2. Retry up to 3 times
3. If still fails, check root cause

**For Persistent Errors (syntax, constraints):**
- Don't retry automatically
- Fix underlying issue
- Then retry

**For COM Automation Errors:**
1. Verify Access is installed
2. Check Trust Center settings
3. Restart Access and MCP server
4. Retry operation

---

## Performance Optimization

### Query Performance

**1. Use TOP N for Large Tables**
```sql
-- Good: Limits results
SELECT TOP 100 * FROM [LargeTable] WHERE Category = 'Electronics'

-- Bad: Returns millions of rows
SELECT * FROM [LargeTable] WHERE Category = 'Electronics'
```

**2. Create Indexes on Filter Columns**
```json
create_index(key="db", tableName="Products", indexName="idx_Category",
            columnsJson=[{"name": "Category"}])
```

**3. Use Parameterized Queries**
```json
query_data(key="db", sql="SELECT * FROM [Products] WHERE Category = ?",
          parameters={"0": "Electronics"})
```

**4. Avoid SELECT ***
```sql
-- Good: Specific columns
SELECT ProductID, ProductName, Price FROM [Products]

-- Bad: All columns (slower, more memory)
SELECT * FROM [Products]
```

**5. Use Joins Instead of Subqueries**
```sql
-- Good: JOIN
SELECT o.OrderID, c.CustomerName
FROM [Orders] o
INNER JOIN [Customers] c ON o.CustomerID = c.CustomerID

-- Bad: Subquery (slower)
SELECT o.OrderID, (SELECT CustomerName FROM [Customers] WHERE CustomerID = o.CustomerID)
FROM [Orders] o
```

---

### Connection Management

**1. Reuse Connections**
```python
# Good: One connection for multiple operations
connect_database(key="db", path="...")
query_data(key="db", sql="SELECT...")
execute_update(key="db", sql="INSERT...")
disconnect_database(key="db")

# Bad: Connect/disconnect for each operation (slow)
connect_database(key="db1", path="...")
query_data(key="db1", sql="SELECT...")
disconnect_database(key="db1")
connect_database(key="db2", path="...")
execute_update(key="db2", sql="INSERT...")
disconnect_database(key="db2")
```

**2. Use Connection Pooling**
- Enabled by default
- OleDb automatically pools connections
- Reuses connections within 15-minute window

**3. Disconnect When Done**
```python
# Always disconnect to release resources
disconnect_database(key="db")
```

---

### Data Operations

**1. Batch Inserts**
```sql
-- Good: Single transaction with multiple INSERTs
execute_transaction(key="db", sqlStatements=[
  "INSERT INTO [Products] VALUES (1, 'Product A', 10.99)",
  "INSERT INTO [Products] VALUES (2, 'Product B', 15.99)",
  "INSERT INTO [Products] VALUES (3, 'Product C', 12.99)"
])

-- Bad: Individual insert operations (slow)
execute_update(key="db", sql="INSERT INTO [Products] VALUES (1, 'Product A', 10.99)")
execute_update(key="db", sql="INSERT INTO [Products] VALUES (2, 'Product B', 15.99)")
execute_update(key="db", sql="INSERT INTO [Products] VALUES (3, 'Product C', 12.99)")
```

**2. Compact Database Regularly**
```python
# Weekly or after bulk deletions
compact_database(databasePath="...", backupPath="...")
```

**3. Use Transactions for Multiple Related Operations**
```python
# ACID guarantees - all succeed or all fail
execute_transaction(key="db", sqlStatements=[...])
```

---

### Index Strategy

**Create Indexes For:**
- Primary keys (automatically indexed)
- Foreign keys
- Columns in WHERE clauses
- Columns in JOIN conditions
- Columns in ORDER BY

**Don't Over-Index:**
- Small tables (< 100 rows)
- Frequently updated columns
- Low cardinality columns (e.g., boolean flags)

**Monitor Index Usage:**
```python
analyze_index_usage(key="db", tableName="Products")
```

---

### COM Automation Performance

**VBA and Forms/Reports tools use COM → Slower than OleDb**

**Optimization:**
1. **Batch Exports:** Export all VBA at once with `export_vba_to_files`
2. **Avoid Repeated Opens:** COM tools open database each time → Keep operations together
3. **Use OleDb When Possible:** For data operations, use `query_data` not VBA queries

---

## Security Considerations

### SQL Injection Prevention

**ALWAYS use parameterized queries for user input:**

```python
# SECURE: Parameterized query
user_category = get_user_input()
query_data(key="db", sql="SELECT * FROM [Products] WHERE Category = ?",
          parameters={"0": user_category})

# INSECURE: String concatenation (vulnerable to SQL injection)
user_category = get_user_input()
query_data(key="db", sql=f"SELECT * FROM [Products] WHERE Category = '{user_category}'")
```

**Why?**
- Attacker input: `' OR '1'='1` → Returns all rows
- Attacker input: `'; DROP TABLE Products; --` → Deletes table

**Protection:**
- Parameterized queries treat input as data, not code
- OleDb provider escapes special characters automatically

---

### Data Protection

**1. Always Backup Before Destructive Operations**
```python
# Before drop_table, alter_table, compact_database
backup_database(databasePath="...", backupPath="C:/backups/before_change.accdb")
```

**2. Use Transactions for Critical Operations**
```python
# Atomic operations - all succeed or all rollback
execute_transaction(key="db", sqlStatements=[...])
```

**3. Validate User Input**
```python
# Check table exists before operations
if table_exists(key="db", tableName=user_table):
    query_data(key="db", sql=f"SELECT * FROM [{user_table}]")
else:
    return "Table not found"
```

---

### Access Control

**1. Database Passwords**
- Not directly supported by MCP server (connection string limitation)
- Use Windows file permissions instead
- Restrict .accdb file access to authorized users

**2. VBA Project Protection**
- Password-protected VBA projects cannot be accessed
- Tool respects VBA project security
- Error: "Project is protected"

**3. Trust Center Settings**
- VBA automation requires "Trust access to VBA project object model"
- Only enable on trusted machines
- Disable after development work

---

### File System Security

**1. Validate Paths**
- Always use absolute paths
- Reject paths with `..` (directory traversal)
- Validate file extensions (.accdb, .mdb only)

**2. Database File Locks**
- Active connections lock files
- Prevents unauthorized modification
- Use `disconnect_database` to release locks

**3. Orphaned Process Cleanup**
- MSACCESS.EXE processes may outlive sessions
- Use `kill_orphaned_access_processes` to clean up
- Prevents file locks from blocking operations

---

### Error Message Handling

**Don't Expose Sensitive Information:**
- File paths may reveal directory structure
- Connection strings may contain credentials
- Error messages may reveal schema details

**Tool Design:**
- Errors include remediation guidance
- Paths are sanitized in error messages
- Credentials not used (Windows auth only)

---

## Best Practices Summary

### Do's ✅

1. **Always connect first:** `connect_database` before any operation
2. **Always disconnect:** Clean up resources when done
3. **Use parameterized queries:** Prevent SQL injection
4. **Backup before changes:** Use `backup_database` before destructive operations
5. **Test queries with TOP N:** Verify before running on full dataset
6. **Create indexes strategically:** On frequently-queried columns
7. **Use transactions:** For related operations that must succeed/fail together
8. **Check prerequisites:** Verify tables/columns exist before operations
9. **Handle errors gracefully:** Check error messages for remediation guidance
10. **Clean up processes:** Use `kill_orphaned_access_processes` if file locks occur

### Don'ts ❌

1. **Don't skip connection:** Tools require active connection
2. **Don't concatenate SQL:** Use parameterized queries instead
3. **Don't SELECT * on large tables:** Specify columns and use TOP N
4. **Don't create unnecessary indexes:** Slows writes, increases size
5. **Don't modify primary keys:** With active relationships
6. **Don't compact without backup:** Irreversible operation
7. **Don't ignore errors:** Error messages contain important guidance
8. **Don't leave connections open:** Always disconnect when done
9. **Don't use VBA tools for data:** Use OleDb tools (faster, no Access requirement)
10. **Don't forget cascade rules:** When creating relationships

---

## Troubleshooting Guide

### "Server not responding"
1. Check server is running: `get_server_info()`
2. Check Claude Code connection: Logs → MCP section
3. Restart server: Close and reopen Claude Code

### "Connection failed"
1. Verify database path exists and is accessible
2. Check Access Database Engine installed
3. Check database not corrupted (try opening in Access)
4. Check file permissions

### "Query takes too long"
1. Add TOP N to limit results
2. Check indexes on filter columns: `get_indexes`
3. Analyze query performance: `analyze_database`
4. Consider database compact: `compact_database`

### "VBA tools not working"
1. Verify Access installed: Check Program Files
2. Enable Trust Center VBA access: File → Options → Trust Center
3. Check VBA project not password-protected
4. Restart Access and MCP server

### "File is locked"
1. Disconnect all connections: `disconnect_database`
2. Kill orphaned processes: `kill_orphaned_access_processes`
3. Close Access if open manually
4. Retry operation

---

**Last Updated:** 2025-10-10
**Version:** 1.1.0
**For More Information:** See [Access MCP Server Documentation](https://github.com/fieldcommissioner/Claude-access-mcp)
