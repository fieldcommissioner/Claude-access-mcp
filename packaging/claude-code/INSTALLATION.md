# Installing Access MCP Server in Claude Code

**Platform:** Claude Code (CLI-based AI assistant)
**Version:** 1.0.3
**Installation Method:** Command-line configuration

---

## Prerequisites

Before installing, ensure you have:

- **Windows 10/11 (64-bit)** or Windows Server 2016+
- **[.NET 8.0 Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)** (or use self-contained build)
- **[Access Database Engine 2016+ (64-bit)](https://www.microsoft.com/download/details.aspx?id=54920)** - Required for all database operations
- **Claude Code** installed and configured

**Optional:**
- Microsoft Access 2016+ (for VBA and Forms/Reports tools)

---

## Installation Methods

### Option 1: Using Claude Code CLI (Recommended)

The easiest way to install is using Claude Code's built-in MCP management:

```bash
# Download the server binary first (see Download section below)

# Add the server using Claude Code CLI
claude mcp add access-mcp-server "C:/path/to/access-mcp-server.exe"

# Verify installation
claude mcp list
```

You should see `access-mcp-server` in the list of available MCP servers.

### Option 2: Manual Configuration

If you prefer manual configuration or the CLI method doesn't work:

**Step 1:** Locate your Claude Code configuration file:

- **Windows:** `%APPDATA%\Claude Code\mcp.json` or `~/.config/claude-code/mcp.json`
- **Linux:** `~/.config/claude-code/mcp.json`
- **macOS:** `~/.config/claude-code/mcp.json`

**Step 2:** Add the server configuration:

```json
{
  "mcpServers": {
    "access-mcp-server": {
      "command": "C:\\Users\\YourName\\Path\\To\\access-mcp-server.exe",
      "args": [],
      "env": {}
    }
  }
}
```

**Important:**
- Use **absolute paths** (not relative)
- On Windows, use **double backslashes** (`\\`) or forward slashes (`/`)
- Replace `YourName` and `Path\\To` with your actual path

**Step 3:** Restart Claude Code or reload MCP servers:

```bash
# Reload MCP configuration
claude mcp reload
```

---

## Download

### Self-Contained Build (Recommended)

Download the self-contained build that includes .NET runtime:

**GitHub Release:** [Latest Release](https://github.com/fieldcommissioner/Claude-access-mcp/releases/latest)

- **File:** `access-mcp-server-v1.0.3-win-x64-standalone.zip`
- **Size:** ~100-150 MB (includes .NET runtime)
- **Benefit:** No .NET installation required

**Extract and use:**
```bash
# Extract the ZIP
unzip access-mcp-server-v1.0.3-win-x64-standalone.zip -d C:/Tools/access-mcp-server

# The executable is at:
C:/Tools/access-mcp-server/access-mcp-server.exe
```

### Framework-Dependent Build

If you already have .NET 8.0 Runtime installed:

**GitHub Release:** [Latest Release](https://github.com/fieldcommissioner/Claude-access-mcp/releases/latest)

- **File:** `access-mcp-server-v1.0.3-win-x64.zip`
- **Size:** ~50 MB (requires .NET 8.0 Runtime)
- **Benefit:** Smaller download

---

## Testing the Installation

### Step 1: Verify Server is Registered

```bash
claude mcp list
```

You should see:
```
access-mcp-server (binary)
  Command: C:/path/to/access-mcp-server.exe
  Status: Ready
```

### Step 2: Start Claude Code

```bash
claude
```

### Step 3: Test Basic Functionality

In Claude Code, try these commands:

```
You: Can you list the available MCP tools?
```

You should see all 50 Access MCP Server tools listed.

```
You: Please connect to my Access database at C:/path/to/your/database.accdb
```

If successful, you'll see a connection confirmation with a connection key.

```
You: What tables are in the database?
```

You should see a list of tables from your database.

---

## Configuration Options

### User Configuration

The server supports optional user configuration in your MCP config:

```json
{
  "mcpServers": {
    "access-mcp-server": {
      "command": "C:\\path\\to\\access-mcp-server.exe",
      "args": [],
      "env": {
        "MAX_MCP_OUTPUT_TOKENS": "20000"
      },
      "user_config": {
        "defaultDatabasePath": "C:\\Databases\\MyApp.accdb",
        "enableVerboseLogging": false
      }
    }
  }
}
```

**Available Options:**

- `defaultDatabasePath` - Default database to connect to
- `enableVerboseLogging` - Enable detailed logging for debugging
- `MAX_MCP_OUTPUT_TOKENS` - Override default 10K token output limit (Claude Code)

---

## Known Limitations

### Output Token Limit

**Claude Code has a 10,000 token output limit by default.** Large operations may be truncated:

**Affected Operations:**
- Very large query results (1000+ rows)
- Schema discovery for databases with 100+ tables
- VBA code from modules with 1000+ lines
- Forms/Reports with extensive control hierarchies

**Workarounds:**

1. **Use LIMIT/TOP clauses:**
   ```sql
   SELECT TOP 100 * FROM LargeTable
   ```

2. **Query specific columns:**
   ```sql
   SELECT CustomerID, Name FROM Customers  -- vs SELECT *
   ```

3. **Filter results:**
   ```sql
   WHERE CreatedDate > '2024-01-01'
   ```

4. **Increase token limit:**
   ```json
   "env": {
     "MAX_MCP_OUTPUT_TOKENS": "20000"
   }
   ```

5. **Query specific objects:**
   - List tables one at a time instead of all at once
   - Get schema for specific tables instead of entire database

### VBA Operations Require Access

Tools that manipulate VBA code, forms, or reports require **Microsoft Access** to be installed:

**Requires Access:**
- All 10 VBA tools (list modules, get/set code, compile, etc.)
- All 8 Forms/Reports tools (list, inspect, export/import)
- Some admin tools (compact, analyze)

**Works Without Access:**
- All 15 Core Data Operations
- All 10 Schema Management tools (DDL operations)
- Basic admin tools (backup, properties)

---

## Troubleshooting

### Server Not Found

**Error:** `access-mcp-server not found`

**Solutions:**
1. Check path in configuration is correct (absolute path)
2. Verify executable exists at specified location
3. Ensure executable has execute permissions
4. Try running directly: `C:/path/to/access-mcp-server.exe`

### Connection Errors

**Error:** `Failed to connect to database`

**Solutions:**
1. Verify Access Database Engine is installed:
   - Check Windows Registry: `HKLM\SOFTWARE\Microsoft\Office\16.0\Common\FilesPaths`
   - Expected: `mso.dll` path exists
2. Download and install [Access Database Engine 2016 (64-bit)](https://www.microsoft.com/download/details.aspx?id=54920)
3. Ensure database path is absolute and file exists
4. Check file permissions (read/write access)

### VBA Access Errors

**Error:** `Cannot access VBA project`

**Solutions:**
1. Install Microsoft Access (2016 or later)
2. Enable VBA access in Access Trust Center:
   - File → Options → Trust Center → Trust Center Settings
   - Macro Settings → ✅ Trust access to the VBA project object model
3. See detailed guide: [docs/developer/ENABLING_VBA_TESTS.md](../../docs/developer/ENABLING_VBA_TESTS.md)

### Output Truncation

**Warning:** `Output exceeded 10,000 tokens and was truncated`

**Solutions:**
1. Reduce query size (use TOP/LIMIT)
2. Query specific columns instead of SELECT *
3. Increase token limit via environment variable
4. Process data in smaller batches

### Performance Issues

**Symptoms:** Slow queries, timeouts

**Solutions:**
1. Create indexes on frequently queried columns
2. Use WHERE clauses to filter data
3. Avoid SELECT * on large tables
4. Compact database regularly (`compact_database` tool)
5. Check database size (2GB limit for .accdb)

### Known Issues and Workarounds

**Version 1.0.3** has the following known issues. These will be addressed in upcoming releases.

#### BUG-002: Database Analysis Tools Error

**Affected Tools:**
- `analyze_database`
- `get_object_dependencies`

**Error:** `'System.__ComObject' does not contain a definition for 'AllTables'`

**Impact:** Cannot perform automated database health analysis or dependency mapping

**Workaround:**
Use individual schema tools instead:
```
Instead of:     analyze_database
Use:            get_tables, get_relationships, get_indexes, get_queries
```

**Status:** Fix planned for v1.0.4 (Sprint 1)

#### BUG-008: Create Table JSON Parsing Issue

**Affected Tools:**
- `create_table`

**Error:** `'' is not a valid name`

**Impact:** Cannot create tables using the structured `create_table` tool

**Workaround:**
Use raw SQL with `execute_update` instead:
```sql
-- Instead of using create_table tool, use execute_update with SQL:
CREATE TABLE TestTable (
  ID AUTOINCREMENT PRIMARY KEY,
  Name TEXT(50) NOT NULL,
  CreatedAt DATETIME
)
```

**Status:** Fix planned for v1.0.4 (Sprint 2)

#### BUG-009: System Table Access

**Affected Tools:**
- `query_system_tables`

**Error:** `System table 'MSysObjects' not found or not accessible`

**Impact:** Cannot query Access system tables for advanced metadata

**Workaround:**
Use standard schema discovery tools:
```
Instead of:     query_system_tables
Use:            get_tables, get_table_schema, get_relationships
```

**Status:** Investigation planned for v1.1.0 (Sprint 3 - low priority)

#### Testing Limitations

**Note:** 5 out of 50 tools cannot be fully tested without VBA modules, forms, reports, and saved queries in your database:
- `get_query_definition` - requires saved queries
- `get_vba_code`, `set_vba_code`, `add_vba_procedure`, `export_vba_to_files`, `import_vba_from_files`, `compile_vba` - require VBA modules
- `get_form_controls`, `get_control_properties`, `export_form_to_text`, `import_form_from_text` - require forms
- `export_report_to_text`, `import_report_from_text` - require reports

**Compatibility:** **93%** of tested tools (42/45) work correctly in Claude Code environment.

**See:** [Compatibility Test Report](../../docs/project/CLAUDE_CODE_COMPATIBILITY_TEST_REPORT.md) for full details

---

## Advanced Configuration

### Project-Scoped Configuration

For project-specific configuration, create `.mcp.json` in your project directory:

```json
{
  "mcpServers": {
    "access-mcp-server": {
      "command": "../tools/access-mcp-server.exe",
      "user_config": {
        "defaultDatabasePath": "./data/project.accdb"
      }
    }
  }
}
```

This configuration will be used when Claude Code is run from that directory.

### Debugging

Enable debug logging:

```bash
# Launch Claude Code with MCP debug mode
claude --mcp-debug
```

This will show detailed MCP communication for troubleshooting.

---

## Uninstallation

### Using CLI

```bash
claude mcp remove access-mcp-server
```

### Manual

Remove the server entry from your `mcp.json` configuration file.

Optionally, delete the server executable and any downloaded files.

---

## Getting Help

**Documentation:**
- [User Guide](../../docs/user/USER_GUIDE.md) - Complete usage guide
- [Tutorial](../../docs/user/TUTORIAL.md) - Hands-on walkthrough
- [FAQ](../../docs/user/FAQ.md) - Common questions
- [Tools Reference](../../docs/reference/TOOLS_REFERENCE.md) - All 50 tools documented

**Support:**
- [GitHub Issues](https://github.com/fieldcommissioner/Claude-access-mcp/issues)
- [GitHub Discussions](https://github.com/fieldcommissioner/Claude-access-mcp/discussions)

---

## Next Steps

After installation:

1. **Try the Tutorial:** Follow the [30-minute tutorial](../../docs/user/TUTORIAL.md)
2. **Explore Tools:** Review the [Tools Reference](../../docs/reference/TOOLS_REFERENCE.md)
3. **Read Best Practices:** Check the [User Guide](../../docs/user/USER_GUIDE.md)

---

**Last Updated:** 2025-10-09
**Version:** 1.0.3
**Platform:** Claude Code
