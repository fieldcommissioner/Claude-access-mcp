# Access MCP Server - API Reference

**Version:** 1.2.0
**Last Updated:** 2025-10-10
**Audience:** Developers

---

## Overview

This document provides a technical reference for developers working with or extending the Access MCP Server. For user-level tool documentation, see [TOOLS_REFERENCE.md](TOOLS_REFERENCE.md).

## Table of Contents

1. [Architecture Overview](#architecture-overview)
2. [Service Interfaces](#service-interfaces)
3. [Tool Implementation Pattern](#tool-implementation-pattern)
4. [Data Models](#data-models)
5. [Error Handling](#error-handling)
6. [COM Interop Guidelines](#com-interop-guidelines)
7. [Extension Points](#extension-points)

---

## Architecture Overview

### Layered Architecture

```
┌─────────────────────────────────────────┐
│     MCP Protocol Layer (stdio)          │
│     ModelContextProtocol SDK v0.3.0     │
└─────────────────────────────────────────┘
                  ↓
┌─────────────────────────────────────────┐
│     Tool Layer (68 MCP tools)           │
│     [McpServerTool] attributes          │
└─────────────────────────────────────────┘
                  ↓
┌─────────────────────────────────────────┐
│     Service Layer (Business Logic)      │
│  IOleDbService | IComInteropService     │
│  IAuditSecurityService                  │
│  IConnectionRegistry                    │
└─────────────────────────────────────────┘
                  ↓
┌─────────────────────────────────────────┐
│     Data Access Layer                   │
│  System.Data.OleDb | ADOX | DAO         │
└─────────────────────────────────────────┘
```

### Key Components

- **MCP Tools** - Tool classes with `[McpServerTool]` attributes
- **Services** - Business logic implementation
- **Utilities** - Helper classes (CallToolResultFactory, ValidationHelper)
- **Models** - Data transfer objects

---

## Service Interfaces

### IOleDbService

Primary service for database operations using OleDb and ADOX.

**Location:** `src/MS.Access.MCP.Server/Services/IOleDbService.cs`

**Lifetime:** Singleton

**Key Methods:**

#### Connection Management

```csharp
/// <summary>
/// Connects to an Access database
/// </summary>
/// <param name="databasePath">Full path to .accdb or .mdb file</param>
/// <returns>Unique connection key</returns>
Task<string> Connect(string databasePath);

/// <summary>
/// Disconnects from a database
/// </summary>
/// <param name="connectionKey">Connection key from Connect()</param>
Task Disconnect(string connectionKey);

/// <summary>
/// Checks if a connection is active
/// </summary>
bool IsConnected(string connectionKey);

/// <summary>
/// Gets all active connections
/// </summary>
Dictionary<string, ConnectionInfo> GetActiveConnections();
```

#### Data Operations

```csharp
/// <summary>
/// Executes a SELECT query
/// </summary>
/// <param name="connectionKey">Connection key</param>
/// <param name="query">SQL SELECT statement</param>
/// <param name="parameters">Query parameters (optional)</param>
/// <returns>DataTable with results</returns>
Task<DataTable> ExecuteQuery(
    string connectionKey,
    string query,
    Dictionary<string, object>? parameters = null);

/// <summary>
/// Executes INSERT/UPDATE/DELETE
/// </summary>
/// <param name="connectionKey">Connection key</param>
/// <param name="query">SQL DML statement</param>
/// <param name="parameters">Query parameters (optional)</param>
/// <returns>Number of rows affected</returns>
Task<int> ExecuteNonQuery(
    string connectionKey,
    string query,
    Dictionary<string, object>? parameters = null);

/// <summary>
/// Executes multiple statements in a transaction
/// </summary>
/// <param name="connectionKey">Connection key</param>
/// <param name="statements">List of SQL statements</param>
/// <returns>Results for each statement</returns>
Task<List<TransactionResult>> ExecuteTransaction(
    string connectionKey,
    List<string> statements);
```

#### Schema Discovery

```csharp
/// <summary>
/// Gets list of tables in database
/// </summary>
Task<List<TableInfo>> GetTables(string connectionKey);

/// <summary>
/// Gets schema for a specific table
/// </summary>
Task<List<ColumnInfo>> GetTableSchema(
    string connectionKey,
    string tableName);

/// <summary>
/// Gets relationships in database
/// </summary>
Task<List<RelationshipInfo>> GetRelationships(string connectionKey);

/// <summary>
/// Gets indexes for a table
/// </summary>
Task<List<IndexInfo>> GetIndexes(
    string connectionKey,
    string tableName);
```

#### DDL Operations (ADOX)

```csharp
/// <summary>
/// Creates a new table
/// </summary>
Task CreateTable(
    string connectionKey,
    string tableName,
    List<ColumnDefinition> columns);

/// <summary>
/// Alters table structure
/// </summary>
Task AlterTable(
    string connectionKey,
    string tableName,
    AlterTableOperation operation);

/// <summary>
/// Creates a relationship (foreign key)
/// </summary>
Task CreateRelationship(
    string connectionKey,
    string relationshipName,
    string primaryTable,
    string primaryColumn,
    string foreignTable,
    string foreignColumn,
    CascadeRule cascadeRule);

/// <summary>
/// Creates an index
/// </summary>
Task CreateIndex(
    string connectionKey,
    string tableName,
    string indexName,
    List<string> columns,
    bool isUnique = false,
    bool isPrimary = false);
```

---

### IComInteropService

Service for COM-based operations (VBA, Forms, Reports, Administration).

**Location:** `src/MS.Access.MCP.Server/Services/IComInteropService.cs`

**Lifetime:** Scoped (per-tool invocation)

**Implements:** IDisposable

**Key Methods:**

#### VBA Operations

```csharp
/// <summary>
/// Lists VBA modules in database
/// </summary>
Task<List<VbaModuleInfo>> ListVbaModules(string databasePath);

/// <summary>
/// Gets VBA code from a module
/// </summary>
Task<string> GetVbaCode(string databasePath, string moduleName);

/// <summary>
/// Sets/replaces VBA code in a module
/// </summary>
Task SetVbaCode(
    string databasePath,
    string moduleName,
    string code);

/// <summary>
/// Compiles VBA project
/// </summary>
Task<CompilationResult> CompileVba(string databasePath);

/// <summary>
/// Exports VBA modules to files
/// </summary>
Task ExportVbaToFiles(
    string databasePath,
    string outputDirectory);

/// <summary>
/// Imports VBA modules from files
/// </summary>
Task ImportVbaFromFiles(
    string databasePath,
    string inputDirectory);
```

#### Forms and Reports

```csharp
/// <summary>
/// Lists forms in database
/// </summary>
Task<List<FormInfo>> ListForms(string databasePath);

/// <summary>
/// Lists reports in database
/// </summary>
Task<List<ReportInfo>> ListReports(string databasePath);

/// <summary>
/// Gets controls hierarchy for a form
/// </summary>
Task<List<ControlInfo>> GetFormControls(
    string databasePath,
    string formName);

/// <summary>
/// Exports form to text file (SaveAsText)
/// </summary>
Task ExportFormToText(
    string databasePath,
    string formName,
    string outputPath);

/// <summary>
/// Imports form from text file (LoadFromText)
/// </summary>
Task ImportFormFromText(
    string databasePath,
    string formName,
    string inputPath);
```

#### Database Administration

```csharp
/// <summary>
/// Creates database backup
/// </summary>
Task<BackupResult> BackupDatabase(
    string sourcePath,
    string backupPath);

/// <summary>
/// Compacts and repairs database
/// </summary>
Task<CompactResult> CompactDatabase(
    string databasePath,
    string? tempPath = null);

/// <summary>
/// Gets comprehensive database properties
/// </summary>
Task<DatabaseProperties> GetDatabaseProperties(string databasePath);

/// <summary>
/// Analyzes database health
/// </summary>
Task<DatabaseAnalysis> AnalyzeDatabase(string databasePath);

/// <summary>
/// Splits database into frontend/backend
/// </summary>
Task<SplitResult> SplitDatabase(
    string databasePath,
    string backendPath);
```

---

### IConnectionRegistry

Manages active database connections.

**Location:** `src/MS.Access.MCP.Server/Services/IConnectionRegistry.cs`

**Lifetime:** Singleton

```csharp
public interface IConnectionRegistry
{
    /// <summary>
    /// Registers a new connection
    /// </summary>
    string RegisterConnection(
        string databasePath,
        OleDbConnection connection);

    /// <summary>
    /// Gets a registered connection
    /// </summary>
    OleDbConnection? GetConnection(string connectionKey);

    /// <summary>
    /// Removes a connection
    /// </summary>
    void RemoveConnection(string connectionKey);

    /// <summary>
    /// Gets all active connection keys
    /// </summary>
    IEnumerable<string> GetActiveConnectionKeys();

    /// <summary>
    /// Checks if connection exists
    /// </summary>
    bool HasConnection(string connectionKey);
}
```

---

### IAuditSecurityService

Service for audit trails, security management, and database health validation.

**Location:** `src/MS.Access.MCP.Server/Services/IAuditSecurityService.cs`

**Lifetime:** Singleton

**Key Methods:**

#### Audit Trail Operations

```csharp
/// <summary>
/// Creates comprehensive audit table (Allen Browne method)
/// </summary>
/// <param name="key">Connection key</param>
/// <param name="sourceTableName">Table to audit</param>
/// <param name="auditTableName">Name for audit table (default: [source]_Audit)</param>
/// <param name="auditMethod">"comprehensive" or "simplified"</param>
/// <returns>Audit table structure information</returns>
Task<AuditTableInfo> CreateAuditTableAsync(
    string key,
    string sourceTableName,
    string? auditTableName = null,
    string auditMethod = "comprehensive");

/// <summary>
/// Adds simplified audit fields to existing table
/// </summary>
/// <param name="key">Connection key</param>
/// <param name="tableName">Table to modify</param>
/// <param name="includeCreate">Add CreateBy/CreateDate</param>
/// <param name="includeModify">Add ModBy/ModDate</param>
/// <returns>List of fields added</returns>
Task<List<string>> AddAuditFieldsAsync(
    string key,
    string tableName,
    bool includeCreate = true,
    bool includeModify = true);

/// <summary>
/// Creates standardized error logging table
/// </summary>
/// <param name="key">Connection key</param>
/// <param name="tableName">Name for error table</param>
/// <returns>Error log table structure</returns>
Task<ErrorLogInfo> CreateErrorLogTableAsync(
    string key,
    string tableName = "tblErrorLog");

/// <summary>
/// Manually logs an audit event
/// </summary>
/// <param name="key">Connection key</param>
/// <param name="auditTableName">Audit table name</param>
/// <param name="auditType">Insert/EditFrom/EditTo/Delete</param>
/// <param name="userName">User performing action</param>
/// <param name="recordData">Field/value pairs</param>
/// <returns>Audit record ID</returns>
Task<int> LogAuditEventAsync(
    string key,
    string auditTableName,
    string auditType,
    string userName,
    Dictionary<string, object?> recordData);

/// <summary>
/// Queries audit trail with filters
/// </summary>
/// <param name="key">Connection key</param>
/// <param name="auditTableName">Audit table name</param>
/// <param name="filters">Field filters</param>
/// <param name="startDate">Start date filter</param>
/// <param name="endDate">End date filter</param>
/// <param name="auditType">Audit type filter</param>
/// <returns>Audit records matching criteria</returns>
Task<List<AuditRecord>> QueryAuditTrailAsync(
    string key,
    string auditTableName,
    Dictionary<string, object?>? filters = null,
    DateTime? startDate = null,
    DateTime? endDate = null,
    string? auditType = null);

/// <summary>
/// Validates audit trail integrity
/// </summary>
/// <param name="key">Connection key</param>
/// <param name="auditTableName">Audit table to validate</param>
/// <returns>Validation result with integrity issues</returns>
Task<AuditValidationResult> ValidateAuditTrailAsync(
    string key,
    string auditTableName);
```

#### Security Management Operations

```csharp
/// <summary>
/// Creates RBAC security schema (5 tables)
/// </summary>
/// <param name="key">Connection key</param>
/// <param name="includeLoginHistory">Include login tracking table</param>
/// <returns>Security schema creation result</returns>
Task<SecuritySchemaInfo> CreateSecuritySchemaAsync(
    string key,
    bool includeLoginHistory = true);

/// <summary>
/// Creates user account
/// </summary>
/// <param name="key">Connection key</param>
/// <param name="userName">Username (unique)</param>
/// <param name="fullName">Display name</param>
/// <param name="email">Email address</param>
/// <param name="roles">Roles to assign</param>
/// <returns>User ID</returns>
Task<int> CreateUserAsync(
    string key,
    string userName,
    string? fullName = null,
    string? email = null,
    string[]? roles = null);

/// <summary>
/// Assigns role to user
/// </summary>
/// <param name="key">Connection key</param>
/// <param name="userName">Username</param>
/// <param name="roleName">Role name</param>
/// <returns>Success status</returns>
Task<bool> AssignRoleAsync(
    string key,
    string userName,
    string roleName);

/// <summary>
/// Sets object-level permissions for role
/// </summary>
/// <param name="key">Connection key</param>
/// <param name="roleName">Role name</param>
/// <param name="objectName">Object name</param>
/// <param name="objectType">Table/Query/Form/Report</param>
/// <param name="canRead">Read permission</param>
/// <param name="canCreate">Create permission</param>
/// <param name="canUpdate">Update permission</param>
/// <param name="canDelete">Delete permission</param>
/// <returns>Permission ID</returns>
Task<int> SetPermissionAsync(
    string key,
    string roleName,
    string objectName,
    string objectType,
    bool canRead = true,
    bool canCreate = false,
    bool canUpdate = false,
    bool canDelete = false);

/// <summary>
/// Checks user permission for operation
/// </summary>
/// <param name="key">Connection key</param>
/// <param name="userName">Username</param>
/// <param name="objectName">Object name</param>
/// <param name="operation">Read/Create/Update/Delete</param>
/// <returns>Permission result with reason</returns>
Task<PermissionCheckResult> CheckUserPermissionAsync(
    string key,
    string userName,
    string objectName,
    string operation);
```

#### Database Health Operations

```csharp
/// <summary>
/// Finds records with invalid foreign keys
/// </summary>
/// <param name="key">Connection key</param>
/// <param name="childTableName">Child table</param>
/// <param name="foreignKeyField">Foreign key column</param>
/// <param name="parentTableName">Parent table</param>
/// <param name="primaryKeyField">Parent primary key</param>
/// <returns>List of orphaned records</returns>
Task<List<OrphanedRecord>> FindOrphanedRecordsAsync(
    string key,
    string childTableName,
    string foreignKeyField,
    string parentTableName,
    string primaryKeyField);

/// <summary>
/// Validates referential integrity across relationships
/// </summary>
/// <param name="key">Connection key</param>
/// <param name="tableName">Specific table (null = all)</param>
/// <returns>Integrity validation report</returns>
Task<IntegrityValidationResult> ValidateReferentialIntegrityAsync(
    string key,
    string? tableName = null);

/// <summary>
/// Comprehensive database health assessment
/// </summary>
/// <param name="key">Connection key</param>
/// <returns>Health report with recommendations</returns>
Task<DatabaseHealthReport> AnalyzeDatabaseHealthAsync(string key);

/// <summary>
/// Retrieves database performance metrics
/// </summary>
/// <param name="key">Connection key</param>
/// <returns>Performance metrics and statistics</returns>
Task<DatabaseMetrics> GetDatabaseMetricsAsync(string key);

/// <summary>
/// Validates data types for misuse
/// </summary>
/// <param name="key">Connection key</param>
/// <param name="tableName">Specific table (null = all)</param>
/// <returns>Data type validation report</returns>
Task<DataTypeValidationResult> ValidateDataTypesAsync(
    string key,
    string? tableName = null);
```

---

## Tool Implementation Pattern

### Standard Tool Structure

All MCP tools follow this pattern:

```csharp
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Services;
using MS.Access.MCP.Server.Utilities;

namespace MS.Access.MCP.Server.Tools
{
    public class MyTools
    {
        private readonly IOleDbService _oleDbService;

        public MyTools(IOleDbService oleDbService)
        {
            _oleDbService = oleDbService;
        }

        [McpServerTool("my_tool_name", "Brief description of tool")]
        public async Task<CallToolResult> MyTool(
            [McpToolParameter("parameterName", "Parameter description")]
            string parameterName)
        {
            try
            {
                // 1. Validate parameters
                ValidationHelper.ValidateNotNullOrEmpty(
                    parameterName,
                    nameof(parameterName));

                // 2. Perform operation
                var result = await _oleDbService.SomeOperation(parameterName);

                // 3. Return success result
                return CallToolResultFactory.Success(
                    data: result,
                    message: "Operation completed successfully");
            }
            catch (Exception ex)
            {
                // 4. Return error result
                return CallToolResultFactory.Error(
                    ex.Message,
                    ErrorCategory.DatabaseOperation);
            }
        }
    }
}
```

### Key Requirements

1. **Attribute decoration:**
   - `[McpServerTool]` on method
   - `[McpToolParameter]` on each parameter

2. **Async pattern:**
   - Return `Task<CallToolResult>`
   - Use `async`/`await`

3. **Dependency injection:**
   - Constructor injection for services
   - No parameterless constructors

4. **Error handling:**
   - Try-catch all operations
   - Use CallToolResultFactory for responses

5. **Validation:**
   - Use ValidationHelper for parameter validation
   - Validate before performing operations

6. **No infrastructure leakage:**
   - No ILogger parameters (use constructor injection)
   - No IConfiguration parameters
   - No IServiceProvider parameters

---

## Data Models

### Core Models

Located in: `src/MS.Access.MCP.Server/Models/`

#### TableInfo

```csharp
public class TableInfo
{
    public string TableName { get; set; }
    public string TableType { get; set; }  // "TABLE", "VIEW", "SYSTEM TABLE"
    public DateTime? DateCreated { get; set; }
    public DateTime? DateModified { get; set; }
}
```

#### ColumnInfo

```csharp
public class ColumnInfo
{
    public string ColumnName { get; set; }
    public string DataType { get; set; }
    public int? MaxLength { get; set; }
    public bool IsNullable { get; set; }
    public bool IsPrimaryKey { get; set; }
    public bool IsAutoIncrement { get; set; }
    public string? DefaultValue { get; set; }
}
```

#### RelationshipInfo

```csharp
public class RelationshipInfo
{
    public string RelationshipName { get; set; }
    public string PrimaryTable { get; set; }
    public string PrimaryColumn { get; set; }
    public string ForeignTable { get; set; }
    public string ForeignColumn { get; set; }
    public CascadeRule UpdateRule { get; set; }
    public CascadeRule DeleteRule { get; set; }
}
```

### VBA Models

Located in: `src/MS.Access.MCP.Server/Models/VbaModels.cs`

#### VbaModuleInfo

```csharp
public class VbaModuleInfo
{
    public string Name { get; set; }
    public VbaModuleType Type { get; set; }
    public int LineCount { get; set; }
}

public enum VbaModuleType
{
    StandardModule,
    ClassModule,
    FormModule,
    ReportModule
}
```

#### FormInfo / ReportInfo

```csharp
public class FormInfo
{
    public string Name { get; set; }
    public bool IsLoaded { get; set; }
    public DateTime? DateCreated { get; set; }
    public DateTime? DateModified { get; set; }
}
```

### Audit & Security Models

Located in: `src/MS.Access.MCP.Server/Models/AuditSecurityModels.cs`

#### Audit Trail Models

```csharp
public class AuditTableInfo
{
    public string AuditTableName { get; set; }
    public string SourceTableName { get; set; }
    public string AuditMethod { get; set; }
    public List<string> AuditFields { get; set; }
    public List<string> SourceFields { get; set; }
    public DateTime CreatedDate { get; set; }
}

public class AuditRecord
{
    public int AudID { get; set; }
    public string AudType { get; set; }
    public DateTime AudDate { get; set; }
    public string AudUser { get; set; }
    public Dictionary<string, object?> FieldValues { get; set; }
}

public class AuditValidationResult
{
    public bool IsValid { get; set; }
    public int TotalRecords { get; set; }
    public List<string> Issues { get; set; }
    public List<int> MissingSequenceNumbers { get; set; }
    public bool HasDateGaps { get; set; }
}

public class ErrorLogInfo
{
    public string TableName { get; set; }
    public List<string> Fields { get; set; }
    public DateTime CreatedDate { get; set; }
}
```

#### Security Models

```csharp
public class SecuritySchemaInfo
{
    public List<string> TablesCreated { get; set; }
    public List<string> DefaultRoles { get; set; }
    public bool LoginHistoryIncluded { get; set; }
    public DateTime CreatedDate { get; set; }
}

public class UserInfo
{
    public int UserID { get; set; }
    public string UserName { get; set; }
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? ModifiedDate { get; set; }
}

public class RoleInfo
{
    public int RoleID { get; set; }
    public string RoleName { get; set; }
    public string? Description { get; set; }
}

public class PermissionInfo
{
    public int PermissionID { get; set; }
    public int RoleID { get; set; }
    public string ObjectName { get; set; }
    public string ObjectType { get; set; }
    public bool CanRead { get; set; }
    public bool CanCreate { get; set; }
    public bool CanUpdate { get; set; }
    public bool CanDelete { get; set; }
}

public class PermissionCheckResult
{
    public bool HasPermission { get; set; }
    public string Reason { get; set; }
    public List<string> GrantingRoles { get; set; }
}
```

#### Database Health Models

```csharp
public class OrphanedRecord
{
    public string ChildTable { get; set; }
    public object ChildRecordId { get; set; }
    public string ForeignKeyField { get; set; }
    public object InvalidForeignKey { get; set; }
    public string ParentTable { get; set; }
    public string PrimaryKeyField { get; set; }
}

public class IntegrityValidationResult
{
    public bool IsValid { get; set; }
    public int TotalRelationships { get; set; }
    public int ViolationsFound { get; set; }
    public List<IntegrityViolation> Violations { get; set; }
}

public class IntegrityViolation
{
    public string RelationshipName { get; set; }
    public string ChildTable { get; set; }
    public string ParentTable { get; set; }
    public int OrphanedCount { get; set; }
    public List<OrphanedRecord> SampleRecords { get; set; }
}

public class DatabaseHealthReport
{
    public long DatabaseSizeBytes { get; set; }
    public int TableCount { get; set; }
    public List<TableHealthInfo> TableHealth { get; set; }
    public List<string> Warnings { get; set; }
    public List<string> Recommendations { get; set; }
    public DateTime AnalysisDate { get; set; }
}

public class TableHealthInfo
{
    public string TableName { get; set; }
    public long RecordCount { get; set; }
    public bool HasPrimaryKey { get; set; }
    public bool HasIndexes { get; set; }
    public List<string> Issues { get; set; }
}

public class DatabaseMetrics
{
    public long DatabaseSizeBytes { get; set; }
    public int TableCount { get; set; }
    public int QueryCount { get; set; }
    public int FormCount { get; set; }
    public int ReportCount { get; set; }
    public int ModuleCount { get; set; }
    public int VbaLinesOfCode { get; set; }
    public DateTime? LastCompactDate { get; set; }
    public double EstimatedFragmentation { get; set; }
}

public class DataTypeValidationResult
{
    public int IssuesFound { get; set; }
    public List<DataTypeIssue> Issues { get; set; }
}

public class DataTypeIssue
{
    public string TableName { get; set; }
    public string ColumnName { get; set; }
    public string CurrentDataType { get; set; }
    public string Issue { get; set; }
    public string RecommendedDataType { get; set; }
    public int AffectedRecords { get; set; }
}
```

---

## Error Handling

### CallToolResultFactory

Standardized result creation for all tools.

**Location:** `src/MS.Access.MCP.Server/Utilities/CallToolResultFactory.cs`

#### Success Results

```csharp
// Simple success message
CallToolResultFactory.Success("Operation completed");

// Success with data
CallToolResultFactory.Success(
    data: resultObject,
    message: "Operation completed");

// Success with formatted data
CallToolResultFactory.Success(
    data: tableData,
    message: "Query returned 10 records",
    format: OutputFormat.Table);
```

#### Error Results

```csharp
// Generic error
CallToolResultFactory.Error(
    errorMessage: "Operation failed",
    category: ErrorCategory.DatabaseOperation);

// Error with exception
CallToolResultFactory.Error(
    errorMessage: ex.Message,
    category: ErrorCategory.DatabaseOperation,
    exception: ex);
```

### Error Categories

```csharp
public enum ErrorCategory
{
    Validation,           // Parameter validation errors
    DatabaseConnection,   // Connection-related errors
    DatabaseOperation,    // General database operation errors
    FileSystem,          // File I/O errors
    ComInterop,          // COM automation errors
    NotSupported,        // Feature not supported
    Unknown              // Unexpected errors
}
```

### ValidationHelper

Parameter validation utilities.

**Location:** `src/MS.Access.MCP.Server/Utilities/ValidationHelper.cs`

```csharp
// Validate not null or empty
ValidationHelper.ValidateNotNullOrEmpty(value, paramName);

// Validate file exists
ValidationHelper.ValidateFileExists(filePath);

// Validate file has extension
ValidationHelper.ValidateFileExtension(
    filePath,
    new[] { ".accdb", ".mdb" });

// Validate connection exists
ValidationHelper.ValidateConnectionExists(
    connectionKey,
    connectionRegistry);
```

---

## COM Interop Guidelines

### Resource Management

**Always dispose COM objects:**

```csharp
dynamic? accessApp = null;
try
{
    // Create COM object
    Type accessType = Type.GetTypeFromProgID("Access.Application");
    accessApp = Activator.CreateInstance(accessType);

    // Use COM object
    accessApp.OpenCurrentDatabase(databasePath);

    // Perform operations
}
finally
{
    // ALWAYS release COM objects
    if (accessApp != null)
    {
        try
        {
            accessApp.Quit();
        }
        catch { /* Ignore quit errors */ }

        Marshal.ReleaseComObject(accessApp);
    }
}
```

### Application Pooling

For performance, reuse Application instances when possible:

```csharp
private dynamic? _pooledApplication;

private dynamic GetApplication()
{
    if (_pooledApplication == null)
    {
        Type accessType = Type.GetTypeFromProgID("Access.Application");
        _pooledApplication = Activator.CreateInstance(accessType);
    }
    return _pooledApplication;
}

public void Dispose()
{
    if (_pooledApplication != null)
    {
        try
        {
            _pooledApplication.Quit();
        }
        catch { }

        Marshal.ReleaseComObject(_pooledApplication);
        _pooledApplication = null;
    }
}
```

### Error Handling

```csharp
try
{
    // COM operation
    accessApp.DoCmd.OpenForm(formName, acHidden);
}
catch (COMException comEx)
{
    throw new InvalidOperationException(
        $"COM operation failed: {comEx.Message}",
        comEx);
}
```

### Best Practices

1. **Use dynamic, not PIAs** - Avoid Primary Interop Assemblies
2. **Release ALL COM objects** - Prevent memory leaks
3. **Implement IDisposable** - For services managing COM objects
4. **Handle COMException** - COM-specific error handling
5. **Close databases** - Always close before releasing

---

## Extension Points

### Adding New Tools

1. **Create tool class** in `src/MS.Access.MCP.Server/Tools/`
2. **Implement tool method** with attributes
3. **Inject required services** via constructor
4. **Register in DI** - Automatically discovered by MCP SDK

Example:

```csharp
public class CustomTools
{
    private readonly IOleDbService _oleDbService;

    public CustomTools(IOleDbService oleDbService)
    {
        _oleDbService = oleDbService;
    }

    [McpServerTool("custom_tool", "Custom operation")]
    public async Task<CallToolResult> CustomTool(
        [McpToolParameter("input")] string input)
    {
        // Implementation
    }
}
```

### Adding New Services

1. **Define interface** in `src/MS.Access.MCP.Server/Services/`
2. **Implement service** class
3. **Register in Program.cs**:

```csharp
builder.Services.AddSingleton<IMyService, MyService>();
// or
builder.Services.AddScoped<IMyService, MyService>();
```

### Extending Data Models

Add new models to `src/MS.Access.MCP.Server/Models/`:

```csharp
public class CustomModel
{
    public string Property1 { get; set; }
    public int Property2 { get; set; }
}
```

---

## Testing

### Unit Testing Pattern

```csharp
public class MyToolsTests
{
    private readonly Mock<IOleDbService> _mockService;
    private readonly MyTools _tools;

    public MyToolsTests()
    {
        _mockService = new Mock<IOleDbService>();
        _tools = new MyTools(_mockService.Object);
    }

    [Fact]
    public async Task MyTool_WithValidInput_ReturnsSuccess()
    {
        // Arrange
        _mockService
            .Setup(s => s.SomeOperation(It.IsAny<string>()))
            .ReturnsAsync(expectedResult);

        // Act
        var result = await _tools.MyTool("input");

        // Assert
        Assert.True(result.IsSuccess);
        _mockService.Verify(
            s => s.SomeOperation("input"),
            Times.Once);
    }
}
```

---

## Additional Resources

- **[Project Specification](../.claude/project%20specification.md)** - Complete architecture
- **[C# Style Guide](../.claude/dotnet%20and%20c%23%20style%20guide.md)** - Coding standards
- **[TOOLS_REFERENCE.md](TOOLS_REFERENCE.md)** - User-level tool documentation
- **[Contributing Guide](../CONTRIBUTING.md)** - How to contribute

---

**Last Updated:** 2025-10-10
**Version:** 1.2.0
**For:** Developers extending the server
