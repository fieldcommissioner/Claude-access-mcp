# ADR-001: Use ADOX for DDL Operations

**Status:** Accepted

**Date:** 2025-10-08

**Deciders:** Project Lead, Development Team

**Technical Story:** Phase 2 - Schema Management Implementation

---

## Context

Phase 2 requires implementing 10 DDL (Data Definition Language) tools for schema management, including creating/altering tables, relationships, and indexes. Microsoft Access databases present unique challenges for DDL operations compared to standard SQL databases.

### Problem

Standard SQL DDL commands have limited support in Access:
- `ALTER TABLE` syntax is restricted (can't modify column types easily)
- `CREATE INDEX` with options is complex
- Foreign key constraints (relationships) cannot be created via standard SQL
- Renaming tables requires special handling

### Constraints

- Must support both .accdb (Access 2007+) and .mdb (Access 97-2003) formats
- Must work without requiring Microsoft Access to be installed (Access Database Engine only)
- Must handle Access-specific features (AutoNumber, Memo fields, etc.)
- Must provide proper error handling and rollback capabilities

## Considered Options

### Option 1: Pure SQL DDL

**Description:**
Use only standard SQL DDL commands through OleDbCommand

**Pros:**
- Simple implementation
- No COM dependencies
- Fast execution
- Works with any database supporting SQL

**Cons:**
- Limited ALTER TABLE support (can only add columns)
- Cannot create relationships (foreign keys)
- Cannot rename tables
- Cannot modify column properties after creation
- Missing many Access-specific features

### Option 2: DAO (Data Access Objects)

**Description:**
Use DAO COM library for all DDL operations

**Pros:**
- Full Access feature support
- Well-documented (legacy)
- Comprehensive API

**Cons:**
- Requires Access installation (not just Database Engine)
- COM complexity
- Deprecated technology
- Limited to older Access versions
- Not available in all environments

### Option 3: ADOX (ADO Extensions for DDL and Security)

**Description:**
Use ADOX COM library for DDL operations, falling back to SQL where appropriate

**Pros:**
- Works with Access Database Engine (no Access required)
- Full DDL capability (alter, rename, relationships, indexes)
- Supported by Microsoft
- Compatible with both .accdb and .mdb
- Can be used via dynamic COM (no PIA dependencies)

**Cons:**
- COM interop complexity
- Requires careful resource management
- Less familiar to modern developers
- Dynamic invocation has runtime overhead

### Option 4: Hybrid Approach (SQL + ADOX)

**Description:**
Use SQL for simple operations (CREATE TABLE, DROP TABLE), ADOX for complex ones

**Pros:**
- Best of both worlds
- Minimizes COM usage
- Good performance for simple operations

**Cons:**
- Increased complexity (two systems)
- Must maintain both implementations
- Harder to test
- More edge cases

## Decision

**We chose Option 3: ADOX for all DDL operations**

### Rationale

1. **Completeness:** ADOX is the only option that supports all required operations without requiring Microsoft Access installation

2. **Consistency:** Using one technology for all DDL operations reduces complexity and testing surface

3. **Database Engine Compatibility:** Works with the free Access Database Engine redistributable

4. **No PIA Dependency:** Can use dynamic COM invocation, avoiding the need to distribute Primary Interop Assemblies

5. **Future-Proof:** Still supported by Microsoft and works with latest Access versions

6. **Access-Specific Features:** Properly handles Access data types, AutoNumber fields, and relationship cascade rules

## Consequences

### Positive

- **Complete DDL Support:** All 10 Phase 2 tools can be fully implemented
- **No Access Required:** Users only need the free Access Database Engine
- **Robust Implementation:** ADOX provides proper error handling and transactional support
- **Maintainable:** Single technology stack for all schema operations

### Negative

- **COM Complexity:** Must implement proper COM resource management
  - Requires Marshal.ReleaseComObject for all COM objects
  - Must handle COMException properly
  - Potential for memory leaks if not careful

- **Learning Curve:** ADOX is less common than SQL, requires documentation

- **Performance:** Dynamic COM invocation has overhead compared to direct SQL
  - Mitigated by: Most DDL operations are infrequent

- **Error Messages:** COM errors can be cryptic
  - Mitigated by: Wrapping with helpful error messages

### Neutral

- **Testing:** Requires integration tests with actual databases
- **Documentation:** Need to document ADOX usage patterns

## Implementation

### Service Layer

Created `IAdoxService` interface and `AdoxService` implementation:

```csharp
public interface IAdoxService
{
    Task AlterTable(string connectionString, string tableName, AlterTableOperation operation);
    Task RenameTable(string connectionString, string oldName, string newName);
    Task CreateRelationship(string connectionString, RelationshipDefinition relationship);
    Task CreateIndex(string connectionString, IndexDefinition index);
    // ... other methods
}
```

### Resource Management Pattern

```csharp
dynamic? catalog = null;
try
{
    Type catalogType = Type.GetTypeFromProgID("ADOX.Catalog");
    catalog = Activator.CreateInstance(catalogType);
    catalog.ActiveConnection = connectionString;
    // Perform operations
}
finally
{
    if (catalog != null)
    {
        Marshal.ReleaseComObject(catalog);
    }
}
```

### Integration with OleDbService

`OleDbService` delegates to `AdoxService` for DDL operations:

```csharp
public async Task AlterTable(string connectionKey, AlterTableOperation operation)
{
    var connectionString = GetConnectionString(connectionKey);
    await _adoxService.AlterTable(connectionString, operation);
    await RefreshConnectionAfterAdoxOperation(connectionKey);
}
```

### Migration Path

Simple DDL methods (CREATE TABLE, DROP TABLE) were initially implemented with SQL. These were later replaced with ADOX for consistency, but SQL versions remain available as fallback if needed.

## Related Decisions

- [ADR-002: COM Interop Without PIAs](ADR-002-com-without-pia.md) - Related to ADOX implementation
- [ADR-003: Service Layer Design](ADR-003-service-layer-design.md) - ADOX integration pattern

## References

- [Microsoft ADOX Documentation](https://learn.microsoft.com/en-us/office/client-developer/access/desktop-database-reference/adox-object-model)
- [Access Database Engine Downloads](https://www.microsoft.com/download/details.aspx?id=54920)
- [Phase 2 Implementation Guide](../archive/PHASE2_IMPLEMENTATION_GUIDE.md)

---

**Last Updated:** 2025-10-09
