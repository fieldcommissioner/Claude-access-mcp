# Access MCP Server - Installation Guide

**Model Context Protocol server for Microsoft Access database automation**

Version 1.0.3

## Overview

Access MCP Server enables Claude and other AI assistants to directly interact with Microsoft Access databases through the Model Context Protocol. It provides **50 comprehensive tools** for database automation:

- **Phase 1:** 15 core data operation tools (connect, query, schema discovery)
- **Phase 2:** 10 DDL tools (create/alter/drop tables, relationships, indexes)
- **Phase 3:** 10 VBA code manipulation tools (read, write, export, import, compile)
- **Phase 4:** 8 forms and reports automation tools (list, inspect, export, import)
- **Phase 5:** 7 advanced database administration tools (compact, analyze, backup, split)

## System Requirements

### Required

- **Operating System:** Windows 10/11 (64-bit) or Windows Server 2016+
- **Access Database Engine:** [Microsoft Access Database Engine 2016 Redistributable (64-bit)](https://www.microsoft.com/en-us/download/details.aspx?id=54920)
- **Claude Desktop:** [Download from Anthropic](https://claude.ai/download)

### Optional (for advanced features)

- **Microsoft Access:** Required for VBA manipulation (Phase 3), forms/reports automation (Phase 4), and some advanced admin tools
  - Core data operations (Phases 1-2) work without Microsoft Access installed

## Installation

### Option 1: Install via .mcpb Bundle (Recommended)

1. **Download** the latest `access-mcp-server-v1.0.2.mcpb` file from [GitHub Releases](https://github.com/fieldcommissioner/Claude-access-mcp/releases)

2. **Install in Claude Desktop:**
   - Open Claude Desktop
   - Go to **Settings** > **Developer** > **MCP Servers**
   - Click **"Install from file"**
   - Select the downloaded `.mcpb` file
   - Wait for installation to complete

3. **Verify Installation:**
   - Restart Claude Desktop
   - The Access MCP Server should appear in your MCP servers list
   - All 50 tools should be available

### Option 2: Manual Installation

If you prefer manual configuration:

1. **Extract** the `.mcpb` file (it's a ZIP archive) to a permanent location

2. **Configure Claude Desktop** by editing `%APPDATA%\Claude\claude_desktop_config.json`:

```json
{
  "mcpServers": {
    "access-mcp-server": {
      "type": "stdio",
      "command": "C:\\path\\to\\extracted\\server\\access-mcp-server.exe",
      "args": []
    }
  }
}
```

3. **Restart Claude Desktop**

## Quick Start

Once installed, you can ask Claude to interact with your Access databases:

### Example Conversations

**Connect to a database:**
```
Claude, connect to my Access database at C:\Projects\inventory.accdb
```

**Query data:**
```
Show me all records from the Products table where Price > 100
```

**Schema discovery:**
```
What tables are in this database? Show me the schema for the Customers table.
```

**Create a table:**
```
Create a new table called Orders with columns: OrderID (AutoNumber),
CustomerID (Long), OrderDate (DateTime), TotalAmount (Currency)
```

**VBA manipulation:**
```
Show me all VBA modules in this database. Export them to text files
for version control.
```

**Database administration:**
```
Analyze the health of my database and give me recommendations.
Then compact it to reclaim space.
```

## Available Tools

### Phase 1: Core Data Operations (15 tools)

**Connection Management:**
- `connect_database` - Connect to Access database
- `disconnect_database` - Close connection
- `list_connections` - List active connections
- `is_connected` - Check connection status

**Schema Discovery:**
- `get_tables` - List all tables
- `get_table_schema` - Get column definitions
- `get_indexes` - List table indexes
- `get_relationships` - Get foreign key relationships
- `get_queries` - List saved queries
- `get_query_definition` - Get query SQL

**Data Operations:**
- `query_data` - Execute SELECT queries
- `execute_update` - Execute INSERT/UPDATE/DELETE
- `execute_transaction` - Multi-statement ACID transactions
- `get_record_count` - Count records in table
- `table_exists` - Check if table exists

### Phase 2: Schema Management (10 tools)

**Table Operations:**
- `create_table` - Create new table with columns
- `alter_table` - Modify table structure (add/modify/drop columns)
- `drop_table` - Delete table
- `rename_table` - Rename table

**Relationship Management:**
- `create_relationship` - Add foreign key
- `drop_relationship` - Remove foreign key
- `get_relationship_details` - Get FK details

**Index Management:**
- `create_index` - Create index
- `drop_index` - Remove index
- `analyze_index_usage` - Index performance analysis

### Phase 3: VBA Code Manipulation (10 tools)

Requires Microsoft Access installed.

- `list_vba_modules` - List all VBA modules with metadata
- `get_vba_code` - Retrieve VBA source code
- `set_vba_code` - Set/replace VBA code
- `add_vba_procedure` - Add Sub/Function/Property
- `export_vba_to_files` - Export to .bas/.cls/.frm files
- `import_vba_from_files` - Import from text files
- `get_vba_references` - List VBA references
- `check_broken_references` - Find broken references
- `compile_vba` - Compile VBA project
- `get_vba_project_properties` - Get project metadata

### Phase 4: Forms and Reports (8 tools)

Requires Microsoft Access installed.

- `list_forms` - List all forms with metadata
- `list_reports` - List all reports with metadata
- `get_form_controls` - Get control hierarchy for a form
- `get_control_properties` - Read all properties of a control
- `export_form_to_text` - Export form to text file (version control)
- `import_form_from_text` - Import form from text file
- `export_report_to_text` - Export report to text file
- `import_report_from_text` - Import report from text file

### Phase 5: Advanced Database Administration (7 tools)

- `backup_database` - Create verified backup copy
- `compact_database` - Compact & repair to reclaim space
- `get_database_properties` - Get comprehensive metadata
- `analyze_database` - Health analysis with recommendations
- `split_database` - Split into frontend/backend
- `query_system_tables` - Query MSys* tables for low-level metadata
- `get_object_dependencies` - Analyze object dependencies

## Troubleshooting

### Server not appearing in Claude Desktop

1. Verify the `.mcpb` file installed successfully
2. Check Claude Desktop logs: `%APPDATA%\Claude\logs`
3. Restart Claude Desktop
4. Try manual installation (Option 2)

### "Access Database Engine not found" error

1. Download and install [Access Database Engine 2016 (64-bit)](https://www.microsoft.com/en-us/download/details.aspx?id=54920)
2. Restart Claude Desktop
3. If you have 32-bit Office installed, you may need to use the `/quiet` flag during installation

### VBA/Forms tools not working

1. Verify Microsoft Access is installed
2. Check that the VBA project is not password-protected
3. Ensure Macro Security settings allow VBA access:
   - Open Access > File > Options > Trust Center > Trust Center Settings
   - Enable "Trust access to the VBA project object model"

### "Operation not supported" errors

Some advanced operations require:
- **ADOX:** Phase 2 DDL operations (built-in via COM)
- **DAO:** Database compacting (built-in via COM)
- **Access Automation:** VBA/Forms manipulation (requires Access installation)

Core data operations (Phase 1) work without any COM dependencies.

### Known Issues and Workarounds

**Version 1.0.3** has the following known issues. These will be addressed in upcoming releases.

#### BUG-002: Database Analysis Tools Error

**Affected Tools:** `analyze_database`, `get_object_dependencies`

**Workaround:** Use individual schema tools: `get_tables`, `get_relationships`, `get_indexes`, `get_queries`

**Status:** Fix planned for v1.0.4

#### BUG-008: Create Table JSON Parsing

**Affected Tools:** `create_table`

**Workaround:** Use raw SQL with `execute_update`:
```sql
CREATE TABLE MyTable (ID AUTOINCREMENT PRIMARY KEY, Name TEXT(50))
```

**Status:** Fix planned for v1.0.4

#### BUG-009: System Table Access

**Affected Tools:** `query_system_tables`

**Workaround:** Use standard schema tools instead

**Status:** Investigation planned for v1.1.0

**See:** [Compatibility Test Report](../../docs/project/CLAUDE_CODE_COMPATIBILITY_TEST_REPORT.md) for full details

## Support

- **Documentation:** [GitHub Repository](https://github.com/fieldcommissioner/Claude-access-mcp)
- **Issues:** [GitHub Issues](https://github.com/fieldcommissioner/Claude-access-mcp/issues)
- **Specification:** See project documentation for detailed API reference

## License

This project is licensed under the MIT License.

**Third-party dependencies:**
- ModelContextProtocol SDK - MIT License
- System.Data.OleDb - MIT License
- Microsoft Access Database Engine - Proprietary (Microsoft)
- ADOX/DAO COM Interop - Requires Access Database Engine

---

**Last Updated:** 2025-10-09
**Version:** 1.0.3
**Status:** Production Ready (93% compatibility - 42/45 tested tools working)
