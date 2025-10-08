# Phase 5: Advanced Database Operations - Implementation Plan

**Status:** Planning Complete - Ready for Implementation
**Created:** 2025-10-08
**Priority:** HIGH (Final Phase)
**Estimated Timeline:** 5-7 days
**Dependencies:** Phases 3 & 4 Complete (ComInteropService + ADOX available)

---

## Overview

Phase 5 implements advanced database management operations for Microsoft Access databases through COM Interop. This is the **final phase** of the MS Access MCP Server project and focuses on database maintenance, optimization, and administrative capabilities. This phase enables AI assistants to:
- Compact and repair Access databases programmatically
- Analyze database health and performance
- Extract database metadata and properties
- Create database backups
- Split databases into frontend/backend architecture
- Query Access system tables for deep introspection
- Map object dependencies and relationships

**Key Advantage:** Completes the full spectrum of Access automation by adding critical maintenance and administrative capabilities that complement the data, schema, VBA, and UI operations from previous phases.

---

## Research Summary

### Key Technologies

1. **DBEngine.CompactDatabase Method (DAO)**
   - Classic DAO method for compacting Access databases
   - Syntax: `DBEngine.CompactDatabase(sourceDb, destDb, locale, options)`
   - Requires exclusive access (no other users can have database open)
   - Can compact to same location (using temp file) or new location
   - Supports encryption and decryption options
   - Reference: Microsoft.Office.Interop.Access.Dao

2. **JRO.JetEngine.CompactDatabase Method (Jet Replication Objects)**
   - Alternative compacting method using JRO library
   - Syntax: `JetEngine.CompactDatabase(sourceConn, destConn)`
   - Works with connection strings instead of file paths
   - More flexible for network databases
   - Reference: Microsoft.Jet.OLEDB.4.0 (deprecated but still functional)
   - Note: JRO is legacy but still widely used for Access 2003 (.mdb) format

3. **DAO.Database.Properties Collection**
   - Rich set of database properties accessible via DAO
   - Access to built-in properties: Name, Version, CollatingOrder, etc.
   - User-defined properties can also be read/written
   - Properties have Type, Value, and Inherited attributes
   - Example: `db.Properties["Name"].Value`

4. **ADOX.Catalog.Properties Collection**
   - Schema-level properties via ADOX
   - Jet OLEDB properties: Compact Without Replica Repair, Connection Control, etc.
   - More focused on OLE DB provider properties
   - Accessed via `catalog.Properties["PropertyName"].Value`

5. **Access System Tables (MSys*)**
   - **MSysObjects** - All database objects (tables, queries, forms, reports, modules)
   - **MSysRelationships** - Foreign key relationships and constraints
   - **MSysQueries** - Stored query definitions and SQL
   - **MSysAccessObjects** - Access-specific object metadata
   - Requires `ShowSystemObjects` registry setting or programmatic access via OleDb
   - Hidden by default for security reasons

6. **Application.SysCmd Method**
   - Access application system commands
   - Can retrieve Access version, object existence, progress bar control
   - `SysCmd(acSysCmdGetObjectState, objectType, objectName)` for dependency info
   - Useful for checking object states and availability

7. **SaveAsText Parsing for Dependencies**
   - Exported form/report text files contain object references
   - Query SQL can be parsed to find table dependencies
   - VBA code can reference other modules, forms, tables
   - Regex parsing of exported text provides dependency information

### Implementation Approaches

#### Approach 1: DAO for Compact/Repair Operations (RECOMMENDED FOR COMPACT)
```csharp
// Compact using DAO DBEngine
var daoEngine = new DBEngine();
string tempPath = Path.Combine(Path.GetTempPath(), "temp_compact.accdb");

try
{
    // Compact to temporary location
    daoEngine.CompactDatabase(sourcePath, tempPath);

    // Close source, replace with compacted version
    File.Delete(sourcePath);
    File.Move(tempPath, sourcePath);
}
finally
{
    Marshal.ReleaseComObject(daoEngine);
}
```

**Pros:**
- Official Microsoft method for Access compacting
- Handles .accdb and .mdb formats
- Reliable and well-tested
- Can repair corruption during compacting

**Cons:**
- Requires exclusive access (database must be closed)
- Cannot compact database while it's open
- May fail if corruption is severe

#### Approach 2: JRO for Legacy Database Compacting
```csharp
// Compact using JRO (Jet Replication Objects)
var jro = new JRO.JetEngine();
string sourceConn = $"Provider=Microsoft.Jet.OLEDB.4.0;Data Source={sourcePath}";
string destConn = $"Provider=Microsoft.Jet.OLEDB.4.0;Data Source={destPath}";

jro.CompactDatabase(sourceConn, destConn);
Marshal.ReleaseComObject(jro);
```

**Pros:**
- Works well for .mdb (Access 2003) format
- Connection string based (more flexible)
- Can specify provider-specific options

**Cons:**
- JRO is deprecated (still works but not recommended)
- Limited support for .accdb format
- Requires older provider libraries

#### Approach 3: ADOX for Database Properties (RECOMMENDED FOR PROPERTIES)
```csharp
// Get database properties using ADOX
var catalog = new ADOX.Catalog();
var conn = new ADODB.Connection();
conn.Open($"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={dbPath}");
catalog.ActiveConnection = conn;

// Read properties
foreach (ADOX.Property prop in catalog.Properties)
{
    var name = prop.Name;
    var value = prop.Value;
    var type = prop.Type;
}
```

**Pros:**
- Rich property information
- Schema-level access
- Works with ADOX service from Phase 2
- Good for modern .accdb databases

**Cons:**
- Limited to OLE DB provider properties
- May not expose all DAO properties

#### Approach 4: OleDb for System Tables (RECOMMENDED FOR MSYS*)
```csharp
// Query system tables using OleDb
var connString = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={dbPath}";
using var conn = new OleDbConnection(connString);
conn.Open();

// Query MSysObjects
var cmd = new OleDbCommand("SELECT * FROM MSysObjects WHERE Type = 1", conn);
var reader = cmd.ExecuteReader();

while (reader.Read())
{
    var objectName = reader["Name"].ToString();
    var objectType = reader["Type"];
}
```

**Pros:**
- Direct SQL access to system tables
- No Access Application required
- Fast and efficient
- Works with existing OleDbService

**Cons:**
- System tables may be hidden (requires permissions)
- Schema varies between Access versions
- Some system tables are undocumented

#### Approach 5: Hybrid Analysis for Dependencies
```csharp
// Combine multiple techniques for comprehensive dependency analysis
// 1. Parse SaveAsText exports for form/report dependencies
// 2. Query MSysRelationships for table foreign keys
// 3. Parse query SQL for table references
// 4. Analyze VBA code for object references
// 5. Use SysCmd to verify object states
```

**Pros:**
- Most comprehensive dependency graph
- Catches dependencies missed by single methods
- Cross-references multiple data sources

**Cons:**
- Complex implementation
- Slower performance
- May produce false positives

#### Recommended Strategy: Multi-Tool Hybrid Approach
- Use **DAO DBEngine** for compact/repair operations (proven and reliable)
- Use **ADOX + DAO** for database properties (comprehensive coverage)
- Use **OleDb** for system table queries (leverages existing OleDbService)
- Use **File.Copy** for simple backups (fast and reliable)
- Use **Hybrid analysis** for dependency mapping (most accurate)
- Use **Application.CurrentProject** for basic database splitting
- Implement proper error handling and exclusive access checking

---

## Architecture

### Service Layer (Existing - Extension Required)

**IComInteropService Interface** (Phases 3 & 4 - ✅ Already Created)
- 25 methods total across VBA, Forms, Reports, and Advanced operations
- 7 methods for Advanced Database Operations (Phase 5 scope)
- Already registered in DI container
- Already implements Application lifecycle management

**Methods to Implement in ComInteropService (7 total):**
```csharp
// Advanced database operations (Phase 5)
void CompactDatabase(string databasePath, string? backupPath = null);
DatabaseAnalysisResult AnalyzeDatabase(string databasePath);
Dictionary<string, object> GetDatabaseProperties(string databasePath);
void BackupDatabase(string databasePath, string backupPath);
DatabaseSplitResult SplitDatabase(string databasePath, string backendPath);
IEnumerable<Dictionary<string, object>> QuerySystemTables(string databasePath, string tableName);
ObjectDependencyInfo GetObjectDependencies(string databasePath, string objectName);
```

**Additional Service Dependencies:**
- **IOleDbService** (Phase 1) - For system table queries
- **IAdoxService** (Phase 2) - For database property access
- May need to add **IDaoService** for DAO-specific operations

### Model Classes (Existing)

**VbaModels.cs** (Phases 3 & 4 - ✅ Already Created)
- `DatabaseAnalysisResult` - Database health analysis
- `DatabaseSplitResult` - Split operation results
- `ObjectDependencyInfo` - Dependency graph root
- `DependencyItem` - Individual dependency

All required models already exist! No new model classes needed.

### Implementation Strategy

```
ComInteropService (Existing - Extend with 7 methods)
└── Advanced Database Operations (7 methods - Phase 5)
    ├── CompactDatabase() - Compact and repair using DAO
    ├── AnalyzeDatabase() - Multi-faceted database health check
    ├── GetDatabaseProperties() - DAO + ADOX property extraction
    ├── BackupDatabase() - File-based backup with verification
    ├── SplitDatabase() - Frontend/backend split with linking
    ├── QuerySystemTables() - OleDb-based system table access
    └── GetObjectDependencies() - Hybrid dependency analysis

DatabaseAdminTools.cs (New - Create 7 MCP tools)
├── compact_database
├── analyze_database
├── get_database_properties
├── backup_database
├── split_database
├── query_system_tables
└── get_object_dependencies

Optional: DaoService.cs (New helper service if needed)
├── CompactDatabaseImpl()
├── GetDaoProperties()
└── Proper DAO COM lifecycle management
```

---

## Implementation Plan

### Step 1: Research and Prototyping (Day 1)
- [ ] Research DAO DBEngine.CompactDatabase API
  - Test with sample .accdb database
  - Test with .mdb (Access 2003) database
  - Verify exclusive access requirements
  - Test error scenarios (database locked, corrupted)
- [ ] Research database property sources
  - Compare DAO.Database.Properties vs ADOX.Catalog.Properties
  - Document which properties are available in each
  - Test property access with sample databases
- [ ] Research system table schemas
  - Query MSysObjects, MSysRelationships, MSysQueries
  - Document column names and data types
  - Test with different Access versions
- [ ] Create prototype for dependency analysis
  - Test SaveAsText parsing approach
  - Test MSysRelationships queries
  - Evaluate accuracy and completeness

### Step 2: Implement Database Compacting (Day 2)
- [ ] Implement `CompactDatabase()` in ComInteropService
  - Add exclusive access check (ensure database not open)
  - Implement DAO DBEngine compacting approach
  - Create temporary file for compact operation
  - Replace original with compacted version
  - Optional: Create backup before compacting if `backupPath` provided
  - Handle file locking and permission errors
  - Proper COM cleanup for DAO objects
- [ ] Add error handling for compact failures
  - Database locked by another process
  - Insufficient disk space
  - Severe corruption (compact fails)
  - Provide detailed error messages
- [ ] Test with various database sizes
  - Small database (< 10 MB)
  - Medium database (100-500 MB)
  - Large database (> 1 GB)
  - Measure performance and space savings

### Step 3: Implement Database Analysis (Day 2-3)
- [ ] Implement `AnalyzeDatabase()` in ComInteropService
  - Get file size using `FileInfo.Length`
  - Calculate data vs. free space using DAO properties
  - Count objects: tables, queries, forms, reports, modules
  - Check for broken references (Phase 3 reuse)
  - Analyze query complexity and performance
  - Detect potential issues:
    - Large free space (needs compacting)
    - Missing indexes
    - Broken references
    - Outdated Access version
  - Generate recommendations:
    - "Compact database to reclaim X MB"
    - "Add indexes to improve performance"
    - "Fix broken references"
  - Generate warnings for critical issues
- [ ] Implement comprehensive object counting
  - Use `CurrentProject.AllTables` for table count
  - Use `CurrentProject.AllForms` for form count
  - Use `CurrentProject.AllReports` for report count
  - Use `CurrentProject.AllModules` for module count
  - Query MSysObjects for query count
- [ ] Calculate database metrics
  - Data size vs. total size ratio
  - Free space percentage
  - Object count per category
  - Average object size

### Step 4: Implement Property and Backup Operations (Day 3)
- [ ] Implement `GetDatabaseProperties()` in ComInteropService
  - Access DAO Database properties
    - Name, Version, CollatingOrder
    - Replicable, DesignMasterID
    - Connection string
  - Access ADOX Catalog properties
    - Jet OLEDB properties
    - Provider-specific properties
  - Combine both sources into unified dictionary
  - Handle unavailable properties gracefully
  - Include file-level properties:
    - File size, creation date, modified date
    - File format (.accdb vs .mdb)
- [ ] Implement `BackupDatabase()` in ComInteropService
  - Validate source database exists
  - Validate backup path is writable
  - Handle backup path directory creation
  - Use `File.Copy` for simple backup
  - Verify copied file integrity
  - Optional: Add compression support
  - Return backup file size and location
- [ ] Add backup verification
  - Compare file sizes (should match)
  - Optional: Calculate checksums
  - Try to open backup to verify integrity
- [ ] Test backup scenarios
  - Backup to same directory
  - Backup to different drive
  - Backup with long file paths
  - Backup over network path

### Step 5: Implement Database Splitting (Day 4)
- [ ] Implement `SplitDatabase()` in ComInteropService
  - Create new backend database at `backendPath`
  - Identify tables to move to backend
    - Local tables (not system tables)
    - Exclude linked tables
    - Exclude temp tables
  - Export table structures to backend
    - Use TransferDatabase method
    - Or use ADOX to recreate tables
  - Move data to backend tables
  - Create linked tables in frontend
    - Use TransferDatabase with acLink option
    - Verify all links work
  - Preserve relationships
    - Export relationships from MSysRelationships
    - Recreate in backend database
  - Update DatabaseSplitResult
    - Success status
    - Frontend and backend paths
    - Count of tables linked
    - Any error messages
- [ ] Handle splitting edge cases
  - Database already split (detect and warn)
  - Tables with AutoNumber fields
  - Tables with attachments or complex data types
  - Relationships across databases
- [ ] Test split operation
  - Verify frontend can access backend tables
  - Verify data integrity after split
  - Test with multiple users
  - Measure performance impact

### Step 6: Implement System Tables and Dependencies (Day 5)
- [ ] Implement `QuerySystemTables()` in ComInteropService
  - Use IOleDbService for SQL queries
  - Support querying:
    - MSysObjects (object catalog)
    - MSysRelationships (foreign keys)
    - MSysQueries (query definitions)
    - MSysAccessObjects (Access-specific metadata)
  - Return results as `List<Dictionary<string, object>>`
  - Handle system table access permissions
  - Provide helpful errors if tables are hidden
- [ ] Implement `GetObjectDependencies()` in ComInteropService
  - Identify object type (table, query, form, report, module)
  - Find dependencies (what this object uses):
    - For queries: parse SQL to find table references
    - For forms/reports: check RecordSource, ControlSource
    - For modules: parse VBA code for object references
  - Find dependents (what uses this object):
    - Query MSysRelationships for foreign key dependents
    - Search all queries for table references
    - Search all forms/reports for RecordSource matches
    - Search VBA code for object name references
  - Build ObjectDependencyInfo structure
    - ObjectName, ObjectType
    - Dependencies list (things it uses)
    - Dependents list (things that use it)
  - Use caching to improve performance for repeated queries
- [ ] Implement dependency analysis helpers
  - SQL parser to extract table names from queries
  - VBA parser to find object references
  - Form/report property reader for RecordSource
  - Relationship walker for foreign key chains

### Step 7: MCP Tools Layer (Day 5-6)
- [ ] Create DatabaseAdminTools.cs with 7 tool methods
- [ ] Implement tool: `compact_database`
  - Parameters: `databasePath`, `backupPath?`
  - Return: Success message with size before/after
  - Show space reclaimed
- [ ] Implement tool: `analyze_database`
  - Parameter: `databasePath`
  - Return: JSON analysis results
  - Show recommendations prominently
- [ ] Implement tool: `get_database_properties`
  - Parameter: `databasePath`
  - Return: JSON property dictionary
  - Group properties by source (DAO, ADOX, File)
- [ ] Implement tool: `backup_database`
  - Parameters: `databasePath`, `backupPath`
  - Return: Success message with backup location
  - Show backup file size
- [ ] Implement tool: `split_database`
  - Parameters: `databasePath`, `backendPath`
  - Return: JSON split result
  - Show tables linked count
- [ ] Implement tool: `query_system_tables`
  - Parameters: `databasePath`, `tableName`
  - Return: JSON query results
  - Limit results to 100 rows for safety
- [ ] Implement tool: `get_object_dependencies`
  - Parameters: `databasePath`, `objectName`
  - Return: JSON dependency graph
  - Show both dependencies and dependents
- [ ] Add parameter validation using ValidationHelper
- [ ] Use CallToolResultFactory for responses
- [ ] Register tools in Program.cs
- [ ] Update tool catalog with descriptions

### Step 8: Testing (Day 6-7)
- [ ] Create DatabaseAdminToolsTests.cs (unit tests with Moq)
  - Mock IComInteropService
  - Mock IOleDbService (for system table queries)
  - Mock IAdoxService (for properties)
  - Test all 7 tools
  - Test error scenarios
  - Test parameter validation
- [ ] Create DatabaseAdminIntegrationTests.cs (end-to-end tests)
  - Create test Access database with sample data
  - Test compact operation
    - Verify size reduction
    - Verify data integrity after compact
    - Test with bloated database
  - Test analysis operation
    - Verify all metrics calculated correctly
    - Verify recommendations generated
  - Test property retrieval
    - Verify all property sources accessed
    - Verify property values correct
  - Test backup operation
    - Verify backup file created
    - Verify backup file opens correctly
  - Test split operation
    - Verify backend database created
    - Verify linked tables work
    - Verify data accessible
  - Test system table queries
    - Query MSysObjects successfully
    - Verify results structure
  - Test dependency analysis
    - Create objects with known dependencies
    - Verify dependency graph accuracy
- [ ] Test edge cases
  - Empty database
  - Database with no relationships
  - Database with circular dependencies
  - Very large database (performance)
  - Locked database (concurrent access)
  - Corrupted database (error handling)
- [ ] Performance testing
  - Measure compact time for various sizes
  - Measure analysis time
  - Measure dependency analysis time
  - Optimize if necessary

### Step 9: Documentation and Finalization (Day 7)
- [ ] Update README.md with Phase 5 completion
  - Mark Phase 5 as complete
  - Update feature list
  - Add database administration examples
- [ ] Update ROADMAP.md
  - Mark Phase 5 as complete
  - Update project status to "COMPLETE"
  - Document final tool count (41 tools total)
- [ ] Create comprehensive tool documentation
  - Document each of the 7 tools
  - Provide usage examples
  - Document requirements and limitations
  - Include troubleshooting tips
- [ ] Create Phase 5 handoff document
  - Document all implemented features
  - Document known limitations
  - Provide maintenance guidelines
  - List potential future enhancements
- [ ] Create troubleshooting guide
  - Database locked errors
  - System table access denied
  - Compact failures
  - Split operation issues
- [ ] Final code review
  - Check all error handling
  - Verify COM cleanup
  - Check for memory leaks
  - Ensure consistent coding style

---

## Technical Challenges & Solutions

### Challenge 1: Exclusive Access for Compacting
**Problem:** Database must be closed to compact, but we may have it open via ComInteropService

**Solutions:**
1. Check if database is in connection registry (may be open)
2. If open, close all connections temporarily
3. Use DAO DBEngine which opens exclusively for compact
4. Provide clear error if database is locked by external process
5. Document that all connections must be closed before compacting

### Challenge 2: DAO vs JRO Compatibility
**Problem:** DAO works for .accdb, JRO works for .mdb, different APIs

**Solutions:**
1. Detect database format by file extension
2. Use DAO DBEngine for .accdb (Access 2007+)
3. Use DAO DBEngine for .mdb as well (it supports both)
4. Skip JRO entirely (deprecated and unnecessary)
5. Document .accdb as primary supported format

### Challenge 3: System Table Access Permissions
**Problem:** MSys* tables are hidden by default, may require permissions

**Solutions:**
1. Use OleDb connection which can access system tables
2. Don't require ShowSystemObjects registry setting
3. Catch access denied errors gracefully
4. Provide alternative methods if system tables unavailable
5. Document that some features require appropriate permissions

### Challenge 4: Database Splitting Complexity
**Problem:** Splitting involves moving tables, preserving relationships, creating links

**Solutions:**
1. Use Access.Application.CurrentProject for object access
2. Use TransferDatabase method for table export/import
3. Recreate relationships in backend using ADOX
4. Link tables using TransferDatabase with acLink option
5. Validate all links after split
6. Provide detailed error messages for each step
7. Consider split as atomic operation (rollback on failure)

### Challenge 5: Dependency Analysis Accuracy
**Problem:** Object dependencies are complex and multi-layered

**Solutions:**
1. Combine multiple analysis techniques:
   - SQL parsing for query dependencies
   - RecordSource/ControlSource for form/report dependencies
   - VBA code parsing for module dependencies
   - MSysRelationships for foreign key dependencies
2. Accept some false negatives (may miss dynamic references)
3. Provide "best effort" dependency graph
4. Document limitations in tool descriptions
5. Allow users to verify critical dependencies manually

### Challenge 6: Large Database Performance
**Problem:** Analysis and dependency mapping can be slow for large databases

**Solutions:**
1. Implement progress callbacks for long operations
2. Use caching for repeated queries
3. Optimize SQL queries (use indexes where possible)
4. Provide option to limit analysis scope
5. Consider async operations for tools that take > 5 seconds
6. Document expected performance characteristics

### Challenge 7: Database File Locking
**Problem:** Windows file locking can prevent operations

**Solutions:**
1. Check file access before operations
2. Use try-catch for file operations
3. Provide specific error messages for lock scenarios
4. Suggest closing Access application
5. Implement retry logic with timeout
6. Document concurrent access limitations

### Challenge 8: Property Access Variability
**Problem:** Different Access versions expose different properties

**Solutions:**
1. Use try-catch when accessing individual properties
2. Build property dictionary incrementally
3. Skip unavailable properties gracefully
4. Document which properties are version-specific
5. Test with multiple Access versions (2016, 2019, 365)
6. Provide "common" property subset that works everywhere

---

## Dependencies

### Existing Dependencies (Phases 1-4)
- ComInteropService (Phase 3 & 4) - ✅ Implemented
- IOleDbService (Phase 1) - ✅ Implemented
- IAdoxService (Phase 2) - ✅ Implemented
- Connection registry - ✅ Implemented
- Model classes - ✅ All models exist
- Error handling infrastructure - ✅ Implemented

### New COM References Required
- **Microsoft.Office.Interop.Access.Dao** (DAO)
  - For DBEngine.CompactDatabase
  - For Database.Properties access
  - May require separate PIA (Primary Interop Assembly)
  - Or use dynamic binding to avoid PIA dependency

### Optional Dependencies
- **JRO (Jet Replication Objects)** - SKIP (deprecated, DAO sufficient)
- **ADO (ActiveX Data Objects)** - Already available via OleDb

### Runtime Requirements
- Microsoft Access installed (any version 2010+)
- Database must support exclusive access for compacting
- Appropriate file system permissions for backup/split operations
- .NET 8.0 Runtime
- No VBA trust requirement for most operations

---

## Testing Strategy

### Unit Tests (with Moq)
```csharp
// Mock IComInteropService
var mockComInterop = new Mock<IComInteropService>();
mockComInterop
    .Setup(x => x.AnalyzeDatabase(It.IsAny<string>()))
    .Returns(new DatabaseAnalysisResult
    {
        FileSize = 10485760, // 10 MB
        FreeSpace = 2097152, // 2 MB
        TableCount = 15,
        Recommendations = new List<string>
        {
            "Compact database to reclaim 2 MB"
        }
    });

// Test tool with mocked service
var result = DatabaseAdminTools.AnalyzeDatabase(mockComInterop.Object, logger, dbPath);
Assert.False(result.IsError);
```

### Integration Tests (Real Access DB)
```csharp
// Create test database with bloat
var testDb = CreateBloatedTestDatabase(); // Artificially bloated

// Test compact operation
var comInterop = serviceProvider.GetRequiredService<IComInteropService>();
var sizeBefore = new FileInfo(testDb).Length;

comInterop.CompactDatabase(testDb);

var sizeAfter = new FileInfo(testDb).Length;
Assert.True(sizeAfter < sizeBefore); // Verify size reduction

// Test split operation
var backendPath = Path.Combine(Path.GetTempPath(), "backend.accdb");
var splitResult = comInterop.SplitDatabase(testDb, backendPath);
Assert.True(splitResult.Success);
Assert.True(File.Exists(backendPath));

// Verify linked tables work
var oleDbService = serviceProvider.GetRequiredService<IOleDbService>();
var data = oleDbService.ExecuteQuery(testDb, "SELECT * FROM LinkedTable", null);
Assert.True(data.Rows.Count > 0); // Can query linked table
```

### Test Database Requirements
- Sample Access database with:
  - 10-20 tables with data
  - 5-10 queries
  - 3-5 forms and reports
  - VBA modules
  - Table relationships (foreign keys)
  - Some intentional bloat (deleted records, fragmentation)
  - Mix of simple and complex objects
  - Known dependency chains

### Performance Benchmarks
- Compact: < 10s for 100 MB database
- Analyze: < 2s for typical database
- GetProperties: < 500ms
- Backup: ~1s per 50 MB (file copy speed)
- Split: < 30s for typical database
- QuerySystemTables: < 1s for 100 rows
- GetObjectDependencies: < 5s for complex object

---

## Success Criteria

### Functional Requirements
- [ ] All 7 advanced database tools implemented and working
- [ ] Compact operation reduces database size significantly
- [ ] Analysis provides accurate metrics and useful recommendations
- [ ] Properties include DAO, ADOX, and file-level information
- [ ] Backup creates valid, openable database copy
- [ ] Split creates working frontend/backend architecture
- [ ] System table queries return accurate data
- [ ] Dependency analysis captures major relationships
- [ ] Proper error handling for all edge cases
- [ ] COM resources properly cleaned up
- [ ] Works with both .accdb and .mdb formats

### Quality Requirements
- [ ] >80% test coverage for new code
- [ ] All unit tests passing
- [ ] Integration tests passing
- [ ] No memory leaks (COM objects released)
- [ ] Documentation complete
- [ ] Zero compiler errors
- [ ] <20 compiler warnings
- [ ] Code review passed (A+ grade)
- [ ] All Phase 5 tools have examples in README

### Performance Requirements
- [ ] CompactDatabase() < 10s for 100 MB database
- [ ] AnalyzeDatabase() < 2s for typical database
- [ ] GetDatabaseProperties() < 500ms
- [ ] BackupDatabase() ~1s per 50 MB
- [ ] SplitDatabase() < 30s for typical database
- [ ] QuerySystemTables() < 1s for 100 rows
- [ ] GetObjectDependencies() < 5s for complex object graph

### Project Completion Criteria
- [ ] All 5 phases complete (Phases 1-5)
- [ ] Total of 41 MCP tools implemented
- [ ] Comprehensive documentation suite
- [ ] Full test coverage across all phases
- [ ] Production-ready code quality
- [ ] Ready for public release

---

## Risk Assessment

### High Risk
1. **Database Locking Issues** - Compact requires exclusive access
   - Mitigation: Provide clear error messages, suggest closing applications, implement retry logic

2. **Splitting Complexity** - Many edge cases and failure points
   - Mitigation: Implement as series of validated steps, provide rollback, extensive testing

### Medium Risk
3. **System Table Access** - May be blocked by permissions
   - Mitigation: Use OleDb approach, graceful fallback, clear error messages

4. **DAO Dependency** - DAO may not be available on all systems
   - Mitigation: Use late binding, detect availability, document requirements

5. **Large Database Performance** - Operations may be slow
   - Mitigation: Progress callbacks, timeouts, document performance expectations

### Low Risk
6. **Dependency Analysis Accuracy** - May miss some dynamic references
   - Mitigation: Document as "best effort", allow manual verification

7. **Property Variations** - Access versions expose different properties
   - Mitigation: Defensive property reading, graceful handling of missing properties

---

## Integration with Existing Phases

### Phase 1 (Core Data - OleDb)
- System table queries leverage IOleDbService ✅
- Connection registry used for database access ✅
- OleDb used for system table SQL queries ✅

### Phase 2 (DDL - ADOX)
- ADOX properties complement database property retrieval ✅
- Schema operations can be wrapped with backup ✅
- IAdoxService reused for property access ✅

### Phase 3 (VBA Automation)
- VBA modules counted in analysis ✅
- VBA references checked for broken links ✅
- ComInteropService extended with Phase 5 methods ✅
- Module dependencies tracked in dependency graph ✅

### Phase 4 (Forms and Reports)
- Form/report counts included in analysis ✅
- Form/report dependencies mapped ✅
- Forms backed up as part of backup operation ✅

### Cross-Phase Workflow Example
**Complete Database Maintenance:**
1. Analyze database (Phase 5) - Get health metrics
2. Backup database (Phase 5) - Create safety copy
3. Compact database (Phase 5) - Reclaim space
4. Check broken references (Phase 3) - Verify VBA health
5. Query system tables (Phase 5) - Inspect metadata
6. Export all objects (Phases 3 & 4) - Version control

---

## Version Control Integration (User Scenario)

### Scenario: Developer preparing database for deployment

**Step 1: Pre-deployment health check**
```
User: "Analyze my database and tell me if it's ready for deployment"

Claude executes:
1. analyze_database(databasePath="C:\\app\\myapp.accdb")
   - Returns: 15 tables, 8 forms, 3 reports, 5 modules
   - FileSize: 45 MB, FreeSpace: 12 MB (26% wasted)
   - Recommendations: "Compact database to reclaim 12 MB"

2. check_broken_references(key="myapp") [Phase 3]
   - Returns: No broken references

3. compile_vba(key="myapp") [Phase 3]
   - Returns: All modules compile successfully
```

**Step 2: Create deployment package**
```
User: "Create a deployment-ready version with backup"

Claude executes:
1. backup_database(
     databasePath="C:\\app\\myapp.accdb",
     backupPath="C:\\app\\backups\\myapp_2025-10-08.accdb"
   )
   - Backup created successfully

2. compact_database(databasePath="C:\\app\\myapp.accdb")
   - Size before: 45 MB
   - Size after: 33 MB
   - Reclaimed: 12 MB (26.7%)

3. split_database(
     databasePath="C:\\app\\myapp.accdb",
     backendPath="C:\\app\\myapp_be.accdb"
   )
   - Frontend: myapp.accdb (3 MB - forms, reports, VBA)
   - Backend: myapp_be.accdb (30 MB - tables and data)
   - Linked 15 tables successfully
```

**Step 3: Verify dependencies**
```
User: "Show me what depends on the Customers table"

Claude executes:
1. get_object_dependencies(
     databasePath="C:\\app\\myapp.accdb",
     objectName="Customers"
   )
   - Returns dependency graph:
     - Dependents (what uses Customers):
       - qryActiveCustomers (Query)
       - frmCustomerEntry (Form)
       - rptCustomerList (Report)
       - mdlCustomerLogic (VBA Module)
     - Dependencies (what Customers uses):
       - None (base table)
```

**Benefits:**
- Database health verified before deployment
- Space optimized through compacting
- Safe backup created before changes
- Frontend/backend split for multi-user deployment
- Dependencies documented for maintenance

---

## API Design Examples

### Tool: compact_database
```typescript
{
  "name": "compact_database",
  "description": "Compact and repair Access database to reclaim space and fix corruption. Database must not be open by other users.",
  "inputSchema": {
    "type": "object",
    "properties": {
      "databasePath": {
        "type": "string",
        "description": "Full path to Access database (.accdb or .mdb)"
      },
      "backupPath": {
        "type": "string",
        "description": "Optional: Path for backup before compacting"
      }
    },
    "required": ["databasePath"]
  }
}
```

**Example Response:**
```json
{
  "isError": false,
  "content": [{
    "type": "text",
    "text": "Database compacted successfully!\n\nSize before: 45.2 MB\nSize after: 33.1 MB\nSpace reclaimed: 12.1 MB (26.7%)\n\nDatabase: C:\\app\\myapp.accdb"
  }]
}
```

**Error Response:**
```json
{
  "isError": true,
  "content": [{
    "type": "text",
    "text": "Failed to compact database: Database is locked by another process.\n\nPlease close Microsoft Access and any other applications using this database, then try again."
  }]
}
```

### Tool: analyze_database
```typescript
{
  "name": "analyze_database",
  "description": "Analyze database health, performance, and provide optimization recommendations",
  "inputSchema": {
    "type": "object",
    "properties": {
      "databasePath": {
        "type": "string",
        "description": "Full path to Access database"
      }
    },
    "required": ["databasePath"]
  }
}
```

**Example Response:**
```json
{
  "isError": false,
  "content": [{
    "type": "text",
    "text": "Database Analysis Results:\n\n{\n  \"FileSize\": 47374848,\n  \"DataSize\": 34603008,\n  \"FreeSpace\": 12771840,\n  \"TableCount\": 15,\n  \"QueryCount\": 12,\n  \"FormCount\": 8,\n  \"ReportCount\": 3,\n  \"ModuleCount\": 5,\n  \"Recommendations\": [\n    \"Compact database to reclaim 12.2 MB (27% of total size)\",\n    \"Consider adding indexes to frequently queried fields\",\n    \"Export objects to version control for backup\"\n  ],\n  \"Warnings\": []\n}\n\nDatabase: C:\\app\\myapp.accdb"
  }]
}
```

### Tool: get_database_properties
```typescript
{
  "name": "get_database_properties",
  "description": "Get comprehensive database metadata and properties from DAO, ADOX, and file system",
  "inputSchema": {
    "type": "object",
    "properties": {
      "databasePath": {
        "type": "string",
        "description": "Full path to Access database"
      }
    },
    "required": ["databasePath"]
  }
}
```

**Example Response:**
```json
{
  "isError": false,
  "content": [{
    "type": "text",
    "text": "Database Properties:\n\n{\n  \"File Properties\": {\n    \"FileName\": \"myapp.accdb\",\n    \"FileSize\": \"45.2 MB\",\n    \"Created\": \"2024-05-15T10:30:00\",\n    \"Modified\": \"2025-10-08T14:22:00\",\n    \"Format\": \".accdb (Access 2007+)\"\n  },\n  \"DAO Properties\": {\n    \"Name\": \"myapp\",\n    \"Version\": \"16.0\",\n    \"CollatingOrder\": 1033,\n    \"Replicable\": false\n  },\n  \"ADOX Properties\": {\n    \"Jet OLEDB:Compact Without Replica Repair\": false,\n    \"Jet OLEDB:Database Password\": null,\n    \"Jet OLEDB:Engine Type\": 5\n  }\n}"
  }]
}
```

### Tool: split_database
```typescript
{
  "name": "split_database",
  "description": "Split database into frontend (forms, reports, VBA) and backend (tables, data) for multi-user deployment",
  "inputSchema": {
    "type": "object",
    "properties": {
      "databasePath": {
        "type": "string",
        "description": "Full path to Access database to split"
      },
      "backendPath": {
        "type": "string",
        "description": "Full path for new backend database"
      }
    },
    "required": ["databasePath", "backendPath"]
  }
}
```

**Example Response:**
```json
{
  "isError": false,
  "content": [{
    "type": "text",
    "text": "Database split successfully!\n\n{\n  \"Success\": true,\n  \"FrontendPath\": \"C:\\\\app\\\\myapp.accdb\",\n  \"BackendPath\": \"C:\\\\app\\\\myapp_be.accdb\",\n  \"TablesLinked\": 15,\n  \"Messages\": [\n    \"Created backend database\",\n    \"Moved 15 tables to backend\",\n    \"Created linked tables in frontend\",\n    \"Preserved all table relationships\",\n    \"Verified all links functional\"\n  ]\n}\n\nFrontend size: 3.2 MB (forms, reports, VBA)\nBackend size: 30.1 MB (tables and data)"
  }]
}
```

### Tool: query_system_tables
```typescript
{
  "name": "query_system_tables",
  "description": "Query Access system tables (MSysObjects, MSysRelationships, etc.) for low-level metadata",
  "inputSchema": {
    "type": "object",
    "properties": {
      "databasePath": {
        "type": "string",
        "description": "Full path to Access database"
      },
      "tableName": {
        "type": "string",
        "description": "System table name (MSysObjects, MSysRelationships, MSysQueries, etc.)"
      }
    },
    "required": ["databasePath", "tableName"]
  }
}
```

**Example Response:**
```json
{
  "isError": false,
  "content": [{
    "type": "text",
    "text": "Query results from MSysObjects (showing first 10 rows):\n\n[\n  {\n    \"Name\": \"Customers\",\n    \"Type\": 1,\n    \"Flags\": 0,\n    \"DateCreate\": \"2024-05-15 10:30:00\",\n    \"DateUpdate\": \"2025-10-08 14:22:00\"\n  },\n  {\n    \"Name\": \"Orders\",\n    \"Type\": 1,\n    \"Flags\": 0,\n    \"DateCreate\": \"2024-05-15 10:32:00\",\n    \"DateUpdate\": \"2025-10-08 14:23:00\"\n  },\n  ...\n]\n\nTotal rows: 47"
  }]
}
```

### Tool: get_object_dependencies
```typescript
{
  "name": "get_object_dependencies",
  "description": "Get comprehensive dependency graph showing what an object uses and what uses it",
  "inputSchema": {
    "type": "object",
    "properties": {
      "databasePath": {
        "type": "string",
        "description": "Full path to Access database"
      },
      "objectName": {
        "type": "string",
        "description": "Name of object to analyze (table, query, form, report, or module)"
      }
    },
    "required": ["databasePath", "objectName"]
  }
}
```

**Example Response:**
```json
{
  "isError": false,
  "content": [{
    "type": "text",
    "text": "Dependency graph for 'Customers':\n\n{\n  \"ObjectName\": \"Customers\",\n  \"ObjectType\": \"Table\",\n  \"Dependencies\": [],\n  \"Dependents\": [\n    {\n      \"Name\": \"Orders\",\n      \"Type\": \"Table\",\n      \"RelationshipType\": \"ForeignKey\"\n    },\n    {\n      \"Name\": \"qryActiveCustomers\",\n      \"Type\": \"Query\",\n      \"RelationshipType\": \"RecordSource\"\n    },\n    {\n      \"Name\": \"frmCustomerEntry\",\n      \"Type\": \"Form\",\n      \"RelationshipType\": \"RecordSource\"\n    },\n    {\n      \"Name\": \"rptCustomerList\",\n      \"Type\": \"Report\",\n      \"RelationshipType\": \"RecordSource\"\n    },\n    {\n      \"Name\": \"mdlCustomerLogic\",\n      \"Type\": \"Module\",\n      \"RelationshipType\": \"CodeReference\"\n    }\n  ]\n}\n\nThis table is used by 5 other objects."
  }]
}
```

---

## Open Questions

1. **Q:** Should we support compacting while database is in connection registry?
   **A:** No - require database to be closed. Provide clear error if open.

2. **Q:** Should backup be automatic before risky operations (compact, split)?
   **A:** Optional via parameter. User decides if backup is needed.

3. **Q:** How to handle very large databases (> 2 GB)?
   **A:** Test performance, add progress callbacks, document limitations.

4. **Q:** Should we support Access 97-2003 (.mdb) format?
   **A:** Yes via DAO, but document .accdb as recommended format.

5. **Q:** Should we implement database encryption/decryption?
   **A:** Out of scope for Phase 5 - could be future enhancement.

6. **Q:** What about Access Runtime environments (no full Access installed)?
   **A:** May not work - requires full Access installation with DAO.

7. **Q:** Should we provide UI for split database wizard-style experience?
   **A:** No - MCP is API-based. UI would be in client application.

8. **Q:** How to handle dependency analysis for dynamic SQL or late binding?
   **A:** Best effort - document that dynamic references may not be captured.

---

## Future Enhancements (Post-Phase 5)

### Potential Phase 6 Ideas
- **Database Migration Tools**
  - Convert .mdb to .accdb format
  - Migrate to SQL Server backend
  - Export to SQLite

- **Security and Encryption**
  - Set database password
  - Encrypt/decrypt database
  - Manage user-level security (for .mdb)

- **Performance Optimization**
  - Automatic index recommendations
  - Query optimization analysis
  - Defragmentation tools

- **Advanced Version Control**
  - Git integration for object tracking
  - Diff tools for Access objects
  - Merge conflict resolution

- **Multi-Database Operations**
  - Synchronize schemas across databases
  - Batch operations on multiple databases
  - Database comparison tools

- **Replication and Sync**
  - Create database replicas
  - Synchronize data between replicas
  - Conflict resolution

---

## Next Steps

1. **Immediate** (Next Session - Day 1):
   - Research DAO DBEngine API
   - Prototype compact operation
   - Test with sample databases
   - Document DAO property sources

2. **Short Term** (Days 2-4):
   - Implement compact, analyze, properties operations
   - Implement backup and split operations
   - Test each operation thoroughly
   - Begin MCP tools layer

3. **Medium Term** (Days 5-7):
   - Implement system table queries
   - Implement dependency analysis
   - Complete all 7 MCP tools
   - Comprehensive testing
   - Documentation

4. **Project Completion** (End of Phase 5):
   - Final code review
   - Complete documentation suite
   - Update all planning documents
   - Mark project as COMPLETE
   - Prepare for public release

---

## Project Statistics (After Phase 5 Completion)

### Total Implementation
- **Phases Completed:** 5 of 5 (100%)
- **Total MCP Tools:** 41 tools
  - Phase 1 (OleDb): 10 tools
  - Phase 2 (ADOX): 14 tools
  - Phase 3 (VBA): 10 tools
  - Phase 4 (Forms/Reports): 8 tools (estimated, may be different)
  - Phase 5 (Database Admin): 7 tools
- **Service Interfaces:** 4 (IOleDbService, IAdoxService, IComInteropService, IDaoService?)
- **Model Classes:** 15+ models
- **Test Coverage:** >80% across all phases
- **Documentation:** 10+ comprehensive documents

### Feature Coverage
- ✅ Data querying and manipulation (Phase 1)
- ✅ Schema management and DDL operations (Phase 2)
- ✅ VBA code automation (Phase 3)
- ✅ Forms and reports automation (Phase 4)
- ✅ Database administration and maintenance (Phase 5)

### Production Readiness
- ✅ All phases tested and validated
- ✅ Comprehensive error handling
- ✅ Proper COM resource management
- ✅ Complete documentation
- ✅ Performance benchmarked
- ✅ Security considerations addressed
- ✅ Ready for deployment

---

**Status:** Planning complete, ready for implementation
**Next Action:** Begin Day 1 - Research and Prototyping
**Dependencies:** Phases 3 & 4 Complete ✅
**Priority:** HIGH (Final Phase)
**Estimated Completion:** 5-7 days from start
**Project Completion:** Upon Phase 5 completion, entire MS Access MCP Server project is COMPLETE
