# Access MCP Server - Development Context

**Version:** 1.2.0
**Last Updated:** 2025-10-10
**Purpose:** Guide developers using Claude Code to contribute to the Access MCP Server project

---

## Table of Contents

1. [Project Overview](#project-overview)
2. [Architecture](#architecture)
3. [Development Setup](#development-setup)
4. [Building and Testing](#building-and-testing)
5. [Debugging MCP Servers](#debugging-mcp-servers)
6. [Testing Strategies](#testing-strategies)
7. [Adding New Tools](#adding-new-tools)
8. [COM Interop Best Practices](#com-interop-best-practices)
9. [Release Process](#release-process)
10. [Common Pitfalls](#common-pitfalls)

---

## Project Overview

### What is this project?

The **Access MCP Server** is a Model Context Protocol (MCP) server that enables AI assistants (like Claude) to directly interact with Microsoft Access databases. It provides 68 comprehensive tools for database operations, schema management, VBA code manipulation, forms/reports automation, database administration, audit trails, security management, and database health monitoring.

### Key Technologies

- **.NET 8.0** (net8.0-windows, x64 only)
- **System.Data.OleDb** - Core data access (no Access installation needed)
- **ADOX** (COM Interop) - Advanced DDL operations (no PIAs, dynamic invocation)
- **DAO** (COM Interop) - Database engine operations
- **Microsoft Access COM Automation** - VBA and UI manipulation (requires Access installed)
- **ModelContextProtocol SDK v0.3.0-preview.3** - MCP protocol implementation
- **xUnit** + **Moq** - Testing framework

### Project Statistics

- **68 tools** across 6 phases + 2 diagnostic tools
- **667 tests** (658 passing, 9 intentionally skipped, 100% pass rate)
- **~18,000 lines of C# code**
- **100% specification compliance**
- **Production ready** (v1.2.0)

---

## Architecture

### Layered Architecture

```
┌──────────────────────────────────────────────────────┐
│               MCP Tool Layer                         │
│  (ConnectionTools, DataOperationTools, etc.)         │
│  - Handles MCP protocol (JSON-RPC)                   │
│  - Parameter validation                              │
│  - Error formatting                                  │
└──────────────────────────────────────────────────────┘
                         ↓
┌──────────────────────────────────────────────────────┐
│              Service Layer                           │
│  (IOleDbService, IAdoxService, IComInteropService,   │
│   IAuditSecurityService)                             │
│  - Business logic                                    │
│  - Data access                                       │
│  - COM Interop                                       │
│  - Audit & Security                                  │
└──────────────────────────────────────────────────────┘
                         ↓
┌──────────────────────────────────────────────────────┐
│          Data Access Layer                           │
│  OleDb Provider → Access Database Engine (ACE)       │
│  ADOX → COM Interop → ADOX.dll                       │
│  DAO → COM Interop → DAO.dll                         │
│  Access → COM Interop → MSACCESS.EXE                 │
└──────────────────────────────────────────────────────┘
```

### Project Structure

```
Claude-Access-MCP/
├── src/
│   └── MS.Access.MCP.Server/
│       ├── Program.cs                  # MCP server entry point
│       ├── Services/                   # Service layer
│       │   ├── IOleDbService.cs
│       │   ├── OleDbService.cs        # Core data access (ADO.NET)
│       │   ├── IAdoxService.cs
│       │   ├── AdoxService.cs         # DDL operations (COM)
│       │   ├── IComInteropService.cs
│       │   ├── ComInteropService.cs   # VBA/Forms/Admin (COM)
│       │   ├── IAuditSecurityService.cs
│       │   └── AuditSecurityService.cs # Audit/Security/Health
│       ├── Tools/                      # MCP tool wrappers
│       │   ├── ConnectionTools.cs
│       │   ├── SchemaDiscoveryTools.cs
│       │   ├── DataOperationTools.cs
│       │   ├── TableManagementTools.cs
│       │   ├── RelationshipTools.cs
│       │   ├── IndexTools.cs
│       │   ├── VbaTools.cs
│       │   ├── FormReportTools.cs
│       │   ├── DatabaseAdminTools.cs
│       │   ├── AuditSecurityTools.cs   # Audit/Security/Health
│       │   └── DiagnosticTools.cs
│       ├── Models/                     # Data models
│       │   ├── ConnectionInfo.cs
│       │   ├── TableInfo.cs
│       │   ├── ColumnDefinition.cs
│       │   ├── VbaModels.cs
│       │   ├── AuditSecurityModels.cs  # 18 audit/security models
│       │   └── ... (30+ models)
│       └── Utilities/                  # Helper classes
│           ├── CallToolResultFactory.cs
│           ├── ValidationHelper.cs
│           └── AccessConnectionRegistry.cs
├── tests/
│   └── MS.Access.MCP.Server.Tests/
│       ├── Tools/                      # Unit tests
│       ├── Integration/                # Integration tests
│       ├── TestDatabases/              # Test .accdb files
│       └── xunit.runner.json          # Serial execution config
├── packaging/
│   ├── manifest.json                   # MCPB manifest
│   ├── scripts/                        # Build/pack scripts
│   └── claude-code/                    # Claude Code config
├── scripts/                            # PowerShell scripts
│   ├── mcp-build.ps1
│   ├── mcp-test.ps1
│   ├── Restart-MCPServer.ps1
│   ├── Update-Version.ps1
│   └── Generate-Changelog.ps1
├── .github/workflows/                  # CI/CD
│   ├── ci.yml
│   ├── release.yml
│   └── version-bump.yml
└── docs/                               # Documentation
    ├── user/
    ├── developer/
    ├── reference/
    ├── project/
    └── archive/
```

### Dependency Injection

The project uses .NET's built-in DI container:

```csharp
// Program.cs
services.AddSingleton<IOleDbService, OleDbService>();
services.AddSingleton<IAdoxService, AdoxService>();
services.AddSingleton<IComInteropService, ComInteropService>();
```

**Tool classes** receive services via constructor injection:

```csharp
public class DataOperationTools
{
    private readonly IOleDbService _oleDbService;

    public DataOperationTools(IOleDbService oleDbService)
    {
        _oleDbService = oleDbService;
    }
}
```

### COM Interop Pattern

The project uses **dynamic COM invocation** (no PIAs) for maximum compatibility:

```csharp
// Get COM type
Type adoxCatalogType = Type.GetTypeFromProgID("ADOX.Catalog");
dynamic catalog = Activator.CreateInstance(adoxCatalogType);

// Use dynamic invocation
catalog.ActiveConnection = connectionString;
dynamic table = catalog.Tables[tableName];

// Always release COM objects
Marshal.ReleaseComObject(table);
Marshal.ReleaseComObject(catalog);
```

**Why dynamic?**
- No PIA (Primary Interop Assembly) dependencies
- Works with any Access version installed
- No version conflicts
- Simpler deployment

**Tradeoff:**
- No compile-time type checking
- Requires careful testing
- Must manually release COM objects

---

## Development Setup

### Prerequisites

**Required:**
1. **Windows 10/11** (x64)
2. **.NET 8.0 SDK** - [Download](https://dotnet.microsoft.com/download/dotnet/8.0)
3. **Access Database Engine 2016 Redistributable** (64-bit) - [Download](https://www.microsoft.com/en-us/download/details.aspx?id=54920)
4. **Git** - For version control

**Optional (for VBA/Forms tests):**
5. **Microsoft Access 2016+** - For COM Automation tests
6. **Claude Code** - For testing MCP integration

### Initial Setup

```bash
# 1. Clone repository
git clone https://github.com/fieldcommissioner/Claude-access-mcp.git
cd Claude-Access-MCP

# 2. Restore NuGet packages
dotnet restore

# 3. Build solution
dotnet build --configuration Debug

# 4. Run tests
dotnet test

# 5. (Optional) Bootstrap MCP server for Claude Code
pwsh ./scripts/bootstrap.ps1
```

### IDE Setup

**Visual Studio 2022:**
- Open `MS.Access.MCP.Server.sln`
- Set startup project: `MS.Access.MCP.Server`
- Build configuration: Debug (for development) or Release (for testing)

**VS Code:**
- Install C# extension
- Use `.vscode/launch.json` for debugging
- Use `.vscode/tasks.json` for build tasks

**JetBrains Rider:**
- Open solution file
- Configure runtime: .NET 8.0 (net8.0-windows)

### Environment Variables

None required. Configuration via:
- `appsettings.json` - Logging, connection strings
- Command-line args - MCP protocol options
- User input - Database paths at runtime

---

## Building and Testing

### Build Commands

```bash
# Debug build (for development)
dotnet build --configuration Debug

# Release build (for testing)
dotnet build --configuration Release

# Clean before build
dotnet clean && dotnet build

# Build specific project
dotnet build src/MS.Access.MCP.Server/MS.Access.MCP.Server.csproj
```

**Output locations:**
- Debug: `src/MS.Access.MCP.Server/bin/Debug/net8.0-windows/win-x64/`
- Release: `src/MS.Access.MCP.Server/bin/Release/net8.0-windows/win-x64/`

### MCP Build Script

```powershell
# Recommended: Use the build script
pwsh ./scripts/mcp-build.ps1

# What it does:
# 1. Clean previous builds
# 2. Restore NuGet packages
# 3. Build in Release mode
# 4. Validate binary exists
# 5. Report build result
```

### Running Tests

```bash
# Run all tests
dotnet test

# Run all tests with detailed output
dotnet test --verbosity detailed

# Run only unit tests (skip integration)
dotnet test --filter "FullyQualifiedName!~IntegrationTests"

# Run only integration tests
dotnet test --filter "FullyQualifiedName~IntegrationTests"

# Run specific test class
dotnet test --filter "FullyQualifiedName~ConnectionToolsTests"

# Run specific test method
dotnet test --filter "FullyQualifiedName~ConnectionToolsTests.Connect_WithValidPath_ReturnsSuccess"

# Run tests for a specific phase
dotnet test --filter "FullyQualifiedName~Phase1IntegrationTests"

# Generate code coverage report
dotnet test --collect:"XPlat Code Coverage"
```

### Test Database Setup

```powershell
# Create test databases
pwsh ./scripts/setup-testdb.ps1

# Creates:
# - tests/TestDatabases/Minimal.accdb (basic tables, no VBA/forms)
# - tests/TestDatabases/WithVBA.accdb (includes VBA modules)
# - tests/TestDatabases/WithForms.accdb (includes forms/reports)
```

**Test Database Locations:**
- `tests/TestDatabases/Minimal.accdb` - Used by most integration tests
- `tests/TestDatabases/WithVBA.accdb` - Used by VBA tests (if Access installed)
- `tests/TestDatabases/WithForms.accdb` - Used by Forms/Reports tests

---

## Debugging MCP Servers

**MCP servers are challenging to debug** because they run as separate processes spawned by Claude Code. Here's what we learned from Sprint 1 (BUG-010 debugging experience).

### Challenge: Binary Caching

**Problem:** Claude Code may cache the old server binary even after rebuilding.

**Symptoms:**
- Code changes don't take effect
- Bug fixes don't work
- Tool behavior doesn't match source code

**Detection:**
```
get_server_info()
```

Returns:
```json
{
  "buildTimestamp": "2025-10-10T15:30:00Z",     // When binary was built
  "diskBinaryTimestamp": "2025-10-10T16:00:00Z", // Current file timestamp
  "needsRestart": true,                          // Binary mismatch detected
  "message": "Server binary on disk is newer than running server. Restart recommended."
}
```

**Solution:**
1. Rebuild: `pwsh ./scripts/mcp-build.ps1`
2. Restart server: `pwsh ./scripts/Restart-MCPServer.ps1`
3. Verify: `get_server_info()` → `needsRestart: false`

### Restart-MCPServer.ps1 Script

**What it does:**
```powershell
# 1. Find MCP server process
$mcpProcess = Get-Process | Where-Object { $_.ProcessName -like "*access-mcp-server*" }

# 2. Kill MCP server
Stop-Process -Id $mcpProcess.Id -Force

# 3. Kill orphaned MSACCESS.EXE processes (CRITICAL!)
Get-Process | Where-Object { $_.ProcessName -eq "MSACCESS" } | Stop-Process -Force

# 4. Rebuild server
pwsh ./scripts/mcp-build.ps1

# 5. Claude Code auto-restarts server
Write-Host "Server will restart automatically when next MCP command is issued"
```

**Why kill MSACCESS.EXE?**
- COM Interop creates MSACCESS.EXE processes
- These processes maintain file locks on .accdb files
- File locks prevent git operations and database modifications
- Sprint 1 Bug Fix (BUG-010): `disconnect_database` now terminates these processes
- But orphaned processes may still exist from abnormal terminations

### Debugging Workflow (Full)

**Scenario:** User reports bug in `create_table` tool.

```bash
# 1. Reproduce bug
# Use MCP tool via Claude Code to see the error

# 2. Write failing test
dotnet test --filter "CreateTable_WithBuggyScenario"
# Test fails → Confirms bug

# 3. Fix code in src/MS.Access.MCP.Server/Tools/TableManagementTools.cs

# 4. Run test again
dotnet test --filter "CreateTable_WithBuggyScenario"
# Test passes → Fix verified

# 5. Build server
pwsh ./scripts/mcp-build.ps1

# 6. Check if restart needed
# Use MCP tool: get_server_info()
# Returns: needsRestart: true

# 7. Restart server
pwsh ./scripts/Restart-MCPServer.ps1

# 8. Verify restart
# Use MCP tool: get_server_info()
# Returns: needsRestart: false, buildTimestamp: <current time>

# 9. Test bug fix via MCP
# Try original failing scenario via Claude Code
# Bug should be fixed

# 10. Commit fix
git add -A
git commit -m "fix: Create table bug fix"
```

### Alternative: Unit Test First

**Best Practice:** Debug with unit tests when possible (faster iteration).

```bash
# 1. Write unit test
# Add test in tests/.../Tools/TableManagementToolsTests.cs

# 2. Run test (fails)
dotnet test --filter "CreateTable_BugScenario"

# 3. Fix code

# 4. Run test (passes)
dotnet test --filter "CreateTable_BugScenario"

# 5. Run all tests to ensure no regressions
dotnet test

# 6. THEN test via MCP (final verification)
pwsh ./scripts/mcp-build.ps1
pwsh ./scripts/Restart-MCPServer.ps1
# Test via Claude Code
```

**Advantages:**
- Faster feedback loop (no server restart)
- Reproducible test cases
- Regression prevention
- CI/CD integration

**When to use MCP testing:**
- Integration issues (MCP protocol, JSON serialization)
- Claude Code-specific behavior
- End-to-end workflows
- Final verification before release

### Debug Configuration

**For development, use Debug configuration:**

```xml
<!-- MS.Access.MCP.Server.csproj -->
<PropertyGroup Condition="'$(Configuration)' == 'Debug'">
  <DebugType>full</DebugType>
  <DebugSymbols>true</DebugSymbols>
  <Optimize>false</Optimize>
</PropertyGroup>
```

**For MCP testing, use Release configuration:**
- Release builds are deployed to Claude Code
- Release builds have optimizations enabled
- Debug symbols still included for troubleshooting

### Logging and Diagnostics

**Enable verbose logging:**

```json
// appsettings.json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft": "Information"
    }
  }
}
```

**View logs:**
- Claude Code: View → Output → Select "MCP" or "access-mcp-server"
- Console: If running manually, logs go to stdout

**Diagnostic tools:**
```
get_server_info()          # Server version, PID, timestamps
list_connections()         # Active database connections
kill_orphaned_access_processes()  # Clean up COM processes
```

---

## Testing Strategies

### Test Pyramid

```
        ┌─────────────┐
        │   Manual    │ ← MCP integration (Claude Code)
        │   Testing   │
        └─────────────┘
      ┌─────────────────┐
      │   Integration   │ ← End-to-end with test databases
      │     Tests       │
      └─────────────────┘
  ┌───────────────────────┐
  │     Unit Tests        │ ← Mocked dependencies
  │   (Most tests here)   │
  └───────────────────────┘
```

### Unit Tests

**Purpose:** Test individual components in isolation with mocked dependencies.

**Location:** `tests/MS.Access.MCP.Server.Tests/Tools/`

**Example:**

```csharp
public class ConnectionToolsTests
{
    private readonly Mock<IOleDbService> _oleDbServiceMock;
    private readonly ConnectionTools _connectionTools;

    public ConnectionToolsTests()
    {
        _oleDbServiceMock = new Mock<IOleDbService>();
        _connectionTools = new ConnectionTools(_oleDbServiceMock.Object);
    }

    [Fact]
    public async Task Connect_WithValidPath_ReturnsSuccess()
    {
        // Arrange
        _oleDbServiceMock
            .Setup(s => s.Connect(It.IsAny<string>(), It.IsAny<string>()))
            .Returns(new ConnectionInfo { Key = "test", IsConnected = true });

        // Act
        var result = await _connectionTools.ConnectDatabase("test", "C:/test.accdb");

        // Assert
        Assert.True(result.IsSuccess);
        _oleDbServiceMock.Verify(s => s.Connect("test", "C:/test.accdb"), Times.Once);
    }
}
```

**When to write unit tests:**
- New tool added
- Bug fix implemented
- Refactoring code
- Edge cases discovered

**Run unit tests:**
```bash
dotnet test --filter "FullyQualifiedName!~IntegrationTests"
```

### Integration Tests

**Purpose:** Test end-to-end workflows with real databases.

**Location:** `tests/MS.Access.MCP.Server.Tests/Integration/`

**Example:**

```csharp
public class Phase1IntegrationTests : IDisposable
{
    private readonly string _testDbPath;
    private readonly IOleDbService _oleDbService;

    public Phase1IntegrationTests()
    {
        _testDbPath = Path.Combine(TestContext.TestDatabasesPath, "Minimal.accdb");
        _oleDbService = new OleDbService(Mock.Of<ILogger<OleDbService>>());
    }

    [Fact]
    public void Connect_WithRealDatabase_Succeeds()
    {
        // Act
        var result = _oleDbService.Connect("test", _testDbPath);

        // Assert
        Assert.True(result.IsConnected);
        Assert.Equal("test", result.Key);
    }

    public void Dispose()
    {
        _oleDbService.Disconnect("test");
    }
}
```

**When to write integration tests:**
- New phase completed
- Database interaction logic
- Complex workflows (multi-step operations)
- Verifying SQL generation

**Run integration tests:**
```bash
dotnet test --filter "FullyQualifiedName~IntegrationTests"
```

### Manual MCP Testing

**Purpose:** Test via Claude Code as end users would.

**When to use:**
- Release verification
- Claude Code-specific issues
- JSON serialization edge cases
- Final verification before tagging release

**Process:**
1. Build server: `pwsh ./scripts/mcp-build.ps1`
2. Restart server: `pwsh ./scripts/Restart-MCPServer.ps1`
3. Open Claude Code
4. Use MCP tools via natural language
5. Verify tool responses
6. Check logs for errors

**Example test script:**
```markdown
## Manual Test Plan - v1.1.0 Release

### Connection Management
- [ ] connect_database with valid path
- [ ] list_connections shows active connection
- [ ] is_connected returns true
- [ ] disconnect_database succeeds
- [ ] is_connected returns false after disconnect

### Data Operations
- [ ] query_data with SELECT TOP 10
- [ ] execute_update with INSERT
- [ ] get_record_count for table
- [ ] execute_transaction with multiple statements

### Schema Management
- [ ] create_table with JSON columns
- [ ] get_table_schema shows new table
- [ ] alter_table adds column
- [ ] create_index on new column
- [ ] drop_table succeeds

### Diagnostics
- [ ] get_server_info shows correct version
- [ ] kill_orphaned_access_processes runs without error
```

### Test Database Management

**Current test databases:**
- `Minimal.accdb` - Basic tables (Customers, Orders, Products) - No VBA/Forms
- (Future: Comprehensive.accdb with VBA, forms, reports - Sprint 3)

**Creating test data:**

```csharp
// In integration test setup
_oleDbService.Connect("test", _testDbPath);
_oleDbService.ExecuteNonQuery("test", "INSERT INTO Customers (Name, Email) VALUES ('Test Customer', 'test@example.com')");
// Run tests
_oleDbService.Disconnect("test");
```

**Cleanup:**

```csharp
// In test teardown
public void Dispose()
{
    try
    {
        _oleDbService.ExecuteNonQuery("test", "DELETE FROM TestTable");
        _oleDbService.Disconnect("test");
    }
    catch { /* Ignore cleanup errors */ }
}
```

### Test Execution Configuration

**Sprint 2 Fix:** OleDb has thread safety issues.

**Solution:** Serial test execution.

```json
// tests/MS.Access.MCP.Server.Tests/xunit.runner.json
{
  "$schema": "https://xunit.net/schema/current/xunit.runner.schema.json",
  "parallelizeAssembly": false,
  "parallelizeTestCollections": false,
  "maxParallelThreads": 1
}
```

**Result:**
- All 501 tests run reliably without crashes
- No AccessViolationException from OleDb
- Takes ~14 seconds (vs ~6 seconds parallel)
- Acceptable tradeoff for stability

### CI/CD Testing

**GitHub Actions workflow** (`.github/workflows/ci.yml`):

```yaml
- name: Run tests
  run: dotnet test --no-build --verbosity normal --filter "FullyQualifiedName!~Integration"
```

**Why skip integration tests in CI?**
- Require test databases (not in Git)
- Require Access Database Engine installed
- Can fail due to environment issues
- Unit tests provide sufficient coverage

**Future improvement:** Add test database to CI artifacts.

---

## Adding New Tools

### Step-by-Step Guide

#### 1. Design Tool API

**Determine:**
- Tool name (e.g., `get_table_schema`)
- Parameters (e.g., `key`, `tableName`)
- Return type (e.g., `TableSchemaInfo`)
- Error cases

**Example specification:**

```markdown
## get_table_schema

**Purpose:** Get detailed schema information for a specific table

**Parameters:**
- `key` (string, required) - Connection key
- `tableName` (string, required) - Name of table

**Returns:**
- `TableSchemaInfo` object with columns, types, constraints

**Errors:**
- Connection not found
- Table does not exist
- Database error
```

#### 2. Create Model (if needed)

```csharp
// src/MS.Access.MCP.Server/Models/TableSchemaInfo.cs
public class TableSchemaInfo
{
    public string TableName { get; set; } = string.Empty;
    public List<ColumnInfo> Columns { get; set; } = new();
    public string? PrimaryKey { get; set; }
}

public class ColumnInfo
{
    public string Name { get; set; } = string.Empty;
    public string DataType { get; set; } = string.Empty;
    public int? Size { get; set; }
    public bool IsNullable { get; set; }
    public string? DefaultValue { get; set; }
}
```

#### 3. Add Service Method

```csharp
// src/MS.Access.MCP.Server/Services/IOleDbService.cs
public interface IOleDbService
{
    TableSchemaInfo GetTableSchema(string key, string tableName);
}

// src/MS.Access.MCP.Server/Services/OleDbService.cs
public TableSchemaInfo GetTableSchema(string key, string tableName)
{
    var connection = _connectionRegistry.GetConnection(key);
    if (connection == null)
        throw new ArgumentException($"Connection '{key}' not found");

    var schema = new TableSchemaInfo { TableName = tableName };

    // Use OleDb schema API
    var dt = connection.GetSchema("Columns", new[] { null, null, tableName, null });

    foreach (DataRow row in dt.Rows)
    {
        schema.Columns.Add(new ColumnInfo
        {
            Name = row["COLUMN_NAME"].ToString() ?? "",
            DataType = row["DATA_TYPE"].ToString() ?? "",
            Size = row["CHARACTER_MAXIMUM_LENGTH"] as int?,
            IsNullable = (bool)row["IS_NULLABLE"]
        });
    }

    return schema;
}
```

#### 4. Add MCP Tool

```csharp
// src/MS.Access.MCP.Server/Tools/SchemaDiscoveryTools.cs
public class SchemaDiscoveryTools
{
    private readonly IOleDbService _oleDbService;

    public SchemaDiscoveryTools(IOleDbService oleDbService)
    {
        _oleDbService = oleDbService;
    }

    [McpServerTool(
        Name = "get_table_schema",
        Description = "Get detailed schema information for a specific table including columns, data types, and constraints"
    )]
    public async Task<CallToolResult> GetTableSchema(
        [ArgumentDescription("Connection key from connect_database")] string key,
        [ArgumentDescription("Name of the table to inspect")] string tableName)
    {
        try
        {
            // Validate inputs
            ValidationHelper.ValidateRequired(key, nameof(key));
            ValidationHelper.ValidateRequired(tableName, nameof(tableName));

            // Call service
            var schema = _oleDbService.GetTableSchema(key, tableName);

            // Return result
            return CallToolResultFactory.Success(
                $"Schema for table '{tableName}'",
                new
                {
                    tableName = schema.TableName,
                    columns = schema.Columns,
                    primaryKey = schema.PrimaryKey
                }
            );
        }
        catch (ArgumentException ex)
        {
            return CallToolResultFactory.InvalidInput(ex.Message);
        }
        catch (Exception ex)
        {
            return CallToolResultFactory.DatabaseError(ex.Message);
        }
    }
}
```

#### 5. Write Unit Tests

```csharp
// tests/MS.Access.MCP.Server.Tests/Tools/SchemaDiscoveryToolsTests.cs
public class SchemaDiscoveryToolsTests
{
    private readonly Mock<IOleDbService> _oleDbServiceMock;
    private readonly SchemaDiscoveryTools _tools;

    public SchemaDiscoveryToolsTests()
    {
        _oleDbServiceMock = new Mock<IOleDbService>();
        _tools = new SchemaDiscoveryTools(_oleDbServiceMock.Object);
    }

    [Fact]
    public async Task GetTableSchema_WithValidTable_ReturnsSchema()
    {
        // Arrange
        var expectedSchema = new TableSchemaInfo
        {
            TableName = "Customers",
            Columns = new List<ColumnInfo>
            {
                new() { Name = "ID", DataType = "Integer", IsNullable = false },
                new() { Name = "Name", DataType = "Text", Size = 50, IsNullable = false }
            }
        };

        _oleDbServiceMock
            .Setup(s => s.GetTableSchema("test", "Customers"))
            .Returns(expectedSchema);

        // Act
        var result = await _tools.GetTableSchema("test", "Customers");

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Contains("Customers", result.Content.ToString());
    }

    [Fact]
    public async Task GetTableSchema_WithInvalidKey_ReturnsError()
    {
        // Arrange
        _oleDbServiceMock
            .Setup(s => s.GetTableSchema("invalid", "Customers"))
            .Throws(new ArgumentException("Connection 'invalid' not found"));

        // Act
        var result = await _tools.GetTableSchema("invalid", "Customers");

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("Connection 'invalid' not found", result.Content.ToString());
    }
}
```

#### 6. Write Integration Test

```csharp
// tests/MS.Access.MCP.Server.Tests/Integration/SchemaDiscoveryIntegrationTests.cs
public class SchemaDiscoveryIntegrationTests : IDisposable
{
    private readonly string _testDbPath;
    private readonly IOleDbService _oleDbService;

    public SchemaDiscoveryIntegrationTests()
    {
        _testDbPath = Path.Combine(TestContext.TestDatabasesPath, "Minimal.accdb");
        _oleDbService = new OleDbService(Mock.Of<ILogger<OleDbService>>());
        _oleDbService.Connect("test", _testDbPath);
    }

    [Fact]
    public void GetTableSchema_WithRealTable_ReturnsCorrectSchema()
    {
        // Act
        var schema = _oleDbService.GetTableSchema("test", "Customers");

        // Assert
        Assert.Equal("Customers", schema.TableName);
        Assert.NotEmpty(schema.Columns);
        Assert.Contains(schema.Columns, c => c.Name == "CustomerID");
    }

    public void Dispose()
    {
        _oleDbService.Disconnect("test");
    }
}
```

#### 7. Test Manually

```bash
# Build
pwsh ./scripts/mcp-build.ps1

# Restart server
pwsh ./scripts/Restart-MCPServer.ps1

# Test via Claude Code
# "Connect to Minimal.accdb and get schema for Customers table"
```

#### 8. Update Documentation

```markdown
# Update ROADMAP.md
- [x] get_table_schema tool implemented

# Update CHANGELOG.md
## [Unreleased]
### Added
- `get_table_schema` tool for detailed table schema inspection

# Update docs/reference/API_REFERENCE.md
## get_table_schema
...
```

---

## COM Interop Best Practices

### Dynamic Invocation Pattern

**Always use this pattern for COM Interop:**

```csharp
// 1. Get COM type by ProgID
Type comType = Type.GetTypeFromProgID("ADOX.Catalog");
if (comType == null)
    throw new InvalidOperationException("ADOX not installed");

// 2. Create instance
dynamic comObject = Activator.CreateInstance(comType);

try
{
    // 3. Use dynamic invocation
    comObject.ActiveConnection = connectionString;
    dynamic tables = comObject.Tables;

    // 4. Enumerate if needed
    foreach (dynamic table in tables)
    {
        string name = table.Name;
        // Use table

        // 5. Release enumerated objects
        Marshal.ReleaseComObject(table);
    }
}
finally
{
    // 6. ALWAYS release in finally block
    if (tables != null) Marshal.ReleaseComObject(tables);
    if (comObject != null) Marshal.ReleaseComObject(comObject);
}
```

### Common COM Errors

#### "Object reference not set to an instance"

**Cause:** COM object was released too early or never created
**Solution:** Check object creation and lifetime management

```csharp
// Bad: Released too early
dynamic table = catalog.Tables[0];
Marshal.ReleaseComObject(table);
string name = table.Name; // ERROR: Object already released

// Good: Release after use
dynamic table = catalog.Tables[0];
string name = table.Name;
Marshal.ReleaseComObject(table);
```

#### "Arguments are of the wrong type"

**Cause:** COM method parameter type mismatch
**Solution:** Cast parameters to correct type

```csharp
// Bad: Integer passed as object
index.Columns.Append("ColumnName", 3); // 3 is int, not enum

// Good: Use correct enum value
index.Columns.Append("ColumnName", DataTypeEnum.adInteger);
```

#### "COM object that has been separated from its underlying RCW cannot be used"

**Cause:** COM object was garbage collected but still referenced
**Solution:** Use GC.KeepAlive or don't release prematurely

```csharp
// Prevent GC during operation
dynamic catalog = GetCatalog();
GC.KeepAlive(catalog);
// Use catalog
```

### Memory Management

**Always release COM objects:**

```csharp
private void ProcessTables()
{
    dynamic catalog = null;
    dynamic tables = null;

    try
    {
        catalog = CreateCatalog();
        tables = catalog.Tables;

        // Process tables
    }
    finally
    {
        // Release in reverse order of creation
        if (tables != null) Marshal.ReleaseComObject(tables);
        if (catalog != null) Marshal.ReleaseComObject(catalog);
    }
}
```

**Track COM object count in logs (debugging):**

```csharp
private int _comObjectCount = 0;

private dynamic CreateCatalog()
{
    var catalog = Activator.CreateInstance(...);
    _comObjectCount++;
    _logger.LogDebug($"Created COM object. Count: {_comObjectCount}");
    return catalog;
}

private void ReleaseCatalog(dynamic catalog)
{
    Marshal.ReleaseComObject(catalog);
    _comObjectCount--;
    _logger.LogDebug($"Released COM object. Count: {_comObjectCount}");
}
```

### Application Pooling (Sprint 1 Lesson)

**Problem:** Creating MSACCESS.EXE process for every tool call is slow (2-3 seconds startup).

**Solution:** Pool Access.Application instances and reuse.

```csharp
// ComInteropService.cs
private readonly Dictionary<string, dynamic> _applications = new();
private readonly Dictionary<string, int> _processIds = new();

private dynamic GetOrCreateApplication(string databasePath)
{
    if (_applications.ContainsKey(databasePath))
    {
        _logger.LogDebug($"Reusing existing Application for {databasePath}");
        return _applications[databasePath];
    }

    Type accessType = Type.GetTypeFromProgID("Access.Application");
    dynamic app = Activator.CreateInstance(accessType);

    // Capture process ID for cleanup (BUG-010 fix)
    int pid = GetAccessProcessId(app);
    _processIds[databasePath] = pid;

    app.OpenCurrentDatabase(databasePath);
    _applications[databasePath] = app;

    _logger.LogDebug($"Created new Application for {databasePath} (PID: {pid})");
    return app;
}
```

**Benefits:**
- 2-3 second startup → 100ms subsequent calls
- Reduced resource usage
- Better user experience

**Tradeoff:**
- Must manage process lifetime
- Must terminate processes on disconnect (BUG-010)

### Process Termination (BUG-010 Fix)

**Problem:** MSACCESS.EXE processes persist after `disconnect_database`, causing file locks.

**Solution:** Track PIDs and force-kill after disconnect.

```csharp
private void CloseApplication(string databasePath)
{
    if (!_applications.ContainsKey(databasePath))
        return;

    dynamic app = _applications[databasePath];
    int? pid = _processIds.ContainsKey(databasePath) ? _processIds[databasePath] : null;

    try
    {
        // Graceful quit
        app.Quit();
        app.CloseCurrentDatabase();

        // Wait for graceful exit (up to 5 seconds)
        if (pid.HasValue)
        {
            var process = Process.GetProcessById(pid.Value);
            if (!process.WaitForExit(5000))
            {
                // Force kill if doesn't exit gracefully
                process.Kill();
                _logger.LogWarning($"Force-killed MSACCESS.EXE (PID: {pid.Value})");
            }
        }
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, $"Error closing Application: {ex.Message}");

        // Force kill as last resort
        if (pid.HasValue)
        {
            try
            {
                var process = Process.GetProcessById(pid.Value);
                process.Kill();
            }
            catch { /* Process may already be gone */ }
        }
    }
    finally
    {
        Marshal.ReleaseComObject(app);
        _applications.Remove(databasePath);
        _processIds.Remove(databasePath);
    }
}
```

**Result:** File locks fully released, git operations no longer blocked.

---

## Release Process

### Version Management

**Version number locations** (updated by `scripts/Update-Version.ps1`):
1. `src/MS.Access.MCP.Server/MS.Access.MCP.Server.csproj` - `<Version>` and `<FileVersion>`
2. `packaging/manifest.json` - `"version"`
3. `ROADMAP.md` - Version header and footer
4. `README.md` - Version badge and quick stats
5. `CONTRIBUTING.md` - Footer metadata
6. `docs/developer/VERSION_MANAGEMENT.md` - Current version
7. `CHANGELOG.md` - Comparison links

**Semantic Versioning:**
- `X.Y.Z` format
- `X` = Major (breaking changes)
- `Y` = Minor (new features, backward compatible)
- `Z` = Patch (bug fixes)

**Examples:**
- `1.0.5` → `1.0.6` - Bug fix
- `1.0.5` → `1.1.0` - New features (context documents)
- `1.1.0` → `2.0.0` - Breaking changes

### Release Checklist

#### 1. Pre-Release Testing

```bash
# Run all tests
dotnet test

# Verify test pass rate
# Expected: 492/492 passing, 9 skipped

# Run integration tests
dotnet test --filter "FullyQualifiedName~IntegrationTests"

# Build release configuration
dotnet build --configuration Release

# Manual MCP testing
pwsh ./scripts/mcp-build.ps1
pwsh ./scripts/Restart-MCPServer.ps1
# Test critical workflows via Claude Code
```

#### 2. Update Version

```powershell
# Update version across all files
pwsh ./scripts/Update-Version.ps1 -NewVersion "1.1.0"

# Review changes
git diff

# Commit version bump
git add -A
git commit -m "chore: bump version to 1.1.0"
```

#### 3. Update CHANGELOG.md

```powershell
# Generate changelog (v1.1.0+)
pwsh ./scripts/Generate-Changelog.ps1

# Or manually add entry
```

```markdown
## [1.1.0] - 2025-10-10

### Added
- LLM context document for AI assistant guidance
- Development context document for Claude Code contributors
- Enhanced release automation (multi-platform packaging)
- Claude Code installation package
- Automatic changelog generation script

### Changed
- Release workflow now creates both MCPB and Claude Code packages
- Both packages include llm_context.md for AI assistants
- Release notes enhanced with system requirements and dual installation methods

[1.1.0]: https://github.com/fieldcommissioner/Claude-access-mcp/compare/v1.0.5...v1.1.0
```

#### 4. Tag Release

```bash
# Create annotated tag
git tag v1.1.0 -a -m "Release v1.1.0 - Context Documents + Enhanced Releases

New Features:
- LLM usage context guide
- Development context for contributors
- Multi-platform packaging (MCPB + Claude Code)
- Enhanced release automation

See CHANGELOG.md for full details."

# Push tag (triggers release workflow)
git push origin master --tags
```

#### 5. GitHub Release Workflow

**Automated by `.github/workflows/release.yml`:**

1. Triggers on tag push (`v*.*.*`)
2. Builds solution in Release mode
3. Runs tests
4. Creates MCPB package:
   - Publishes binary to `packaging/server/`
   - Copies `llm_context.md` to package
   - Runs `mcpb pack`
   - Generates `access-mcp-server-v1.1.0.mcpb`
5. Creates Claude Code package:
   - Copies binary to `packaging/claude-code/`
   - Copies `llm_context.md` to package
   - Creates `.mcp.json` configuration
   - Zips as `access-mcp-server-claude-code-v1.1.0.zip`
6. Extracts CHANGELOG excerpt for version
7. Creates GitHub release:
   - Uploads both packages
   - Generates release notes
   - Publishes release

#### 6. Post-Release Verification

```bash
# Download release artifacts
# Install MCPB in Claude Desktop
# Install Claude Code package
# Test both installations
# Verify tools work correctly
```

#### 7. Announcement

- Update project README.md if needed
- Post in relevant communities
- Update documentation site (if applicable)

### Hotfix Process

**For critical bugs in production:**

```bash
# 1. Create hotfix branch from master
git checkout -b hotfix/critical-bug master

# 2. Fix bug and test
# ... make changes ...
dotnet test

# 3. Update version (patch bump)
pwsh ./scripts/Update-Version.ps1 -NewVersion "1.1.1"

# 4. Update CHANGELOG.md
# Add [1.1.1] section with fix

# 5. Commit and merge to master
git commit -am "fix: Critical bug fix"
git checkout master
git merge hotfix/critical-bug --no-ff

# 6. Tag and push
git tag v1.1.1 -a -m "Hotfix v1.1.1"
git push origin master --tags

# 7. Delete hotfix branch
git branch -d hotfix/critical-bug
```

---

## Common Pitfalls

### 1. Forgetting to Release COM Objects

**Symptom:** Memory leaks, MSACCESS.EXE processes accumulating

**Fix:**
```csharp
// ALWAYS use try/finally
dynamic catalog = null;
try
{
    catalog = CreateCatalog();
    // Use catalog
}
finally
{
    if (catalog != null) Marshal.ReleaseComObject(catalog);
}
```

### 2. Not Using ValidationHelper

**Symptom:** Inconsistent error messages, no input validation

**Fix:**
```csharp
// ALWAYS validate inputs
ValidationHelper.ValidateRequired(key, nameof(key));
ValidationHelper.ValidateRequired(tableName, nameof(tableName));
```

### 3. Not Using CallToolResultFactory

**Symptom:** Inconsistent JSON responses, poor error formatting

**Fix:**
```csharp
// ALWAYS use factory for responses
return CallToolResultFactory.Success("Operation succeeded", data);
return CallToolResultFactory.InvalidInput("Parameter 'key' is required");
return CallToolResultFactory.DatabaseError(ex.Message);
```

### 4. Skipping Unit Tests

**Symptom:** Bugs discovered in production, regressions

**Fix:**
- Write unit tests FIRST (TDD)
- Aim for >80% coverage
- Run tests before every commit

### 5. Not Testing with Real Databases

**Symptom:** Integration issues, SQL syntax errors

**Fix:**
- Write integration tests for critical workflows
- Use test databases (Minimal.accdb)
- Test with various Access versions

### 6. Ignoring Binary Caching

**Symptom:** Code changes don't take effect, debugging failures

**Fix:**
- ALWAYS use `get_server_info()` after rebuilds
- ALWAYS restart server if `needsRestart: true`
- Use `Restart-MCPServer.ps1` script

### 7. Not Killing Orphaned MSACCESS.EXE

**Symptom:** File locks, git operations blocked

**Fix:**
- Call `disconnect_database` when done
- Use `kill_orphaned_access_processes()` if needed
- Restart-MCPServer.ps1 automatically kills orphans

### 8. Using Wrong JSON Property Names

**Symptom:** "Name cannot be empty" errors, deserialization failures

**Fix:**
```csharp
// Use [JsonPropertyName] attributes
[JsonPropertyName("name")]
public string Name { get; set; }

// Enable case-insensitive deserialization
JsonSerializerOptions options = new() { PropertyNameCaseInsensitive = true };
```

### 9. Not Documenting Breaking Changes

**Symptom:** Users confused, unexpected behavior

**Fix:**
- Document all breaking changes in CHANGELOG.md
- Bump major version for breaking changes
- Provide migration guide

### 10. Forgetting to Update Documentation

**Symptom:** Stale docs, user confusion

**Fix:**
- Update ROADMAP.md after each phase
- Update CHANGELOG.md for each release
- Update API_REFERENCE.md for new tools
- Keep README.md current

### 11. Using Parameterized Queries After DDL Operations

**Symptom:** "Data type mismatch in criteria expression" errors when inserting data into newly created tables

**Root Cause:** Access/OleDb parameterized queries are unreliable after DDL operations (CREATE TABLE, CREATE INDEX, ALTER TABLE). The OleDb connection caches schema metadata that becomes stale after schema modifications, causing parameter binding issues.

**When This Happens:**
- Immediately after creating a table with CREATE TABLE
- Immediately after adding indexes with ADOX CreateIndex
- Immediately after ALTER TABLE operations
- Even after calling `RefreshConnectionAfterAdoxOperation()`

**Fix:**
Use non-parameterized SQL with embedded values instead of `?` placeholders:

```csharp
// ❌ BAD - Parameterized query after CREATE TABLE
var sql = "INSERT INTO NewTable (Name, CreatedDate) VALUES (?, ?)";
_oleDbService.ExecuteNonQuery(key, sql, new List<object?> { name, DateTime.Now });

// ✅ GOOD - Embedded values
var name = "John Doe".Replace("'", "''");  // Escape single quotes
var now = DateTime.Now;
var sql = $"INSERT INTO NewTable (Name, CreatedDate) " +
          $"VALUES ('{name}', #{now:MM/dd/yyyy HH:mm:ss}#)";
_oleDbService.ExecuteNonQuery(key, sql);
```

**Access Date Literal Format:**
- Use `#MM/dd/yyyy HH:mm:ss#` syntax for DateTime values
- Example: `#10/10/2025 14:30:00#`

**String Escaping:**
- Replace single quotes with two single quotes: `value.Replace("'", "''")`
- Example: `"O'Brien"` becomes `"O''Brien"`

**Additional Considerations:**
- Add `RefreshConnectionAfterAdoxOperation(key)` after all DDL operations
- Add `RefreshConnectionAfterAdoxOperation(key)` after CREATE TABLE (even with pure SQL DDL)
- For rapid successive INSERT operations, add a small delay (50-1000ms) if timestamp uniqueness is required
- This issue was discovered during Phase 6.3.1 audit trail implementation (Sprint 2)

**Why Connection Refresh Isn't Enough:**
Even with proper connection refresh after DDL operations, the OleDb provider maintains internal schema caches that don't fully clear. Non-parameterized queries bypass these caches by not requiring schema-based parameter binding.

---

## Additional Resources

### Internal Documentation

- `.claude/project specification.md` - Technical architecture (LAW)
- `.claude/dotnet and c# style guide.md` - C# coding standards (LAW)
- `.claude/mdk style guide.md` - Markdown standards (LAW)
- `docs/user/USER_GUIDE.md` - User-facing guide
- `docs/developer/ENABLING_VBA_TESTS.md` - VBA test setup
- `docs/reference/API_REFERENCE.md` - Complete API docs
- `CONTRIBUTING.md` - Contribution guidelines

### External Resources

- [MCP Documentation](https://docs.mcp.run/)
- [.NET 8.0 Documentation](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-8)
- [Access Database Engine Download](https://www.microsoft.com/en-us/download/details.aspx?id=54920)
- [ADOX Reference](https://learn.microsoft.com/en-us/office/client-developer/access/desktop-database-reference/adox-api-reference)
- [DAO Reference](https://learn.microsoft.com/en-us/office/client-developer/access/desktop-database-reference/dao-object-model-reference)

---

**Last Updated:** 2025-10-10 (Added Pitfall #11: Parameterized Queries After DDL)
**Version:** 1.1.0
**Questions?** Open an issue on GitHub or refer to CONTRIBUTING.md
