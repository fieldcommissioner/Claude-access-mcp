# ADR-003: Service Layer Design

**Status:** Accepted

**Date:** 2025-10-08

**Deciders:** Project Lead, Development Team

**Technical Story:** Architecture Design - All Phases

---

## Context

The Access MCP Server needs a clean separation between MCP tool implementations and database operations. We need to decide on the service layer architecture that supports all 50 tools across 5 phases.

### Problem

MCP tools need to:
- Access databases via different technologies (OleDb, ADOX, COM)
- Share connection management
- Handle errors consistently
- Support dependency injection
- Be testable in isolation

Without proper architecture, code duplication and tight coupling will make the codebase unmaintainable.

### Constraints

- Must support MCP SDK dependency injection
- Must be testable with mocked services
- Must handle multiple concurrent database connections
- Must integrate with OleDb, ADOX, DAO, and Access COM automation
- Must provide consistent error handling

## Considered Options

### Option 1: Tools Directly Access Data Layer

**Description:**
MCP tool classes directly create OleDbConnection, ADOX objects, etc.

**Pros:**
- Simple - no abstraction layer
- Direct control
- Fewer classes

**Cons:**
- Tight coupling to data access technologies
- Difficult to test (can't mock database)
- Code duplication across tools
- Connection management scattered
- Inconsistent error handling

### Option 2: Single "DatabaseService" Class

**Description:**
One large service class with all database operations

**Pros:**
- Single place for all operations
- Easy to find methods
- Simple dependency injection

**Cons:**
- **God object anti-pattern**
- Thousands of lines in one class
- Violates Single Responsibility Principle
- Hard to maintain
- Difficult to test
- All tools depend on everything

### Option 3: Layered Service Architecture

**Description:**
Multiple focused service interfaces, each handling specific concerns

**Pros:**
- **Separation of concerns**
- Each service has single responsibility
- Easy to test with mocks
- Tools only depend on what they need
- Can swap implementations
- Clear contracts via interfaces

**Cons:**
- More classes to maintain
- Must design good interfaces
- Slightly more complex DI setup

### Option 4: Repository Pattern

**Description:**
Repository classes for each entity type (Table, Relationship, etc.)

**Pros:**
- Domain-driven design
- Clear entity boundaries

**Cons:**
- Overkill for this use case
- Access is not entity-based
- Would need repositories for everything
- Complex for DDL/admin operations

## Decision

**We chose Option 3: Layered Service Architecture**

### Rationale

1. **Separation of Concerns:**
   - `IOleDbService` - OleDb and ADOX operations
   - `IComInteropService` - COM automation (VBA, Forms, Admin)
   - `IConnectionRegistry` - Connection management

2. **Testability:**
   - Tools can be unit tested with mocked services
   - Services can be tested independently
   - Clear contracts via interfaces

3. **Maintainability:**
   - Each service is focused and manageable
   - Changes to one service don't affect others
   - Easy to locate functionality

4. **Flexibility:**
   - Can add new services without changing existing ones
   - Can swap implementations (e.g., for different Access versions)
   - Can compose services as needed

5. **Dependency Injection:**
   - Nat natural fit with .NET DI
   - Tools declare exactly what they need
   - Services have clear lifetimes

## Consequences

### Positive

- **Clean Architecture:** Clear separation between layers
- **Testable:** All tools and services can be unit tested
- **Maintainable:** Each service is focused and manageable (400-700 lines)
- **Extensible:** New tools or services can be added easily
- **Type Safe:** Interfaces provide compile-time contracts

### Negative

- **More Files:** More classes to navigate
  - **Mitigation:** Clear naming conventions and organization

- **Interface Overhead:** Must define and maintain interfaces
  - **Mitigation:** Interfaces are stable, rarely change

- **DI Configuration:** Must register all services
  - **Mitigation:** Simple registration in Program.cs

### Neutral

- **Learning Curve:** Developers must understand the architecture
- **Documentation:** Must document service responsibilities

## Implementation

### Service Interfaces

**IOleDbService** - Database operations via OleDb and ADOX
- Lifetime: Singleton
- Responsibilities: Connection, queries, DDL, schema discovery
- File: `Services/IOleDbService.cs`, `Services/OleDbService.cs`

**IComInteropService** - COM automation
- Lifetime: Scoped (per-tool invocation)
- Responsibilities: VBA, Forms, Reports, DAO operations
- File: `Services/IComInteropService.cs`, `Services/ComInteropService.cs`
- Implements: IDisposable (COM cleanup)

**IConnectionRegistry** - Connection management
- Lifetime: Singleton
- Responsibilities: Track active connections, provide connection retrieval
- File: `Services/IConnectionRegistry.cs`, `Services/ConnectionRegistry.cs`

### Tool Pattern

Tools inject only the services they need:

```csharp
public class DataOperationTools
{
    private readonly IOleDbService _oleDbService;

    public DataOperationTools(IOleDbService oleDbService)
    {
        _oleDbService = oleDbService;
    }

    [McpServerTool("query_data", "Execute SELECT query")]
    public async Task<CallToolResult> QueryData(
        string connectionKey,
        string query)
    {
        var result = await _oleDbService.ExecuteQuery(
            connectionKey,
            query);
        return CallToolResultFactory.Success(result);
    }
}
```

### Dependency Registration

```csharp
// Program.cs
builder.Services.AddSingleton<IConnectionRegistry, ConnectionRegistry>();
builder.Services.AddSingleton<IOleDbService, OleDbService>();
builder.Services.AddScoped<IComInteropService, ComInteropService>();
```

### Service Lifetime Rules

**Singleton:**
- `IConnectionRegistry` - Must persist connections across tool calls
- `IOleDbService` - Stateless, can be shared

**Scoped:**
- `IComInteropService` - Manages COM objects, must dispose per-request
  - Each tool invocation gets new instance
  - COM objects released after tool completes

**Transient:** (Not used)
- Would create new instance every time
- Not suitable for our services

### Cross-Service Communication

Services can depend on each other:

```csharp
public class OleDbService : IOleDbService
{
    private readonly IConnectionRegistry _registry;
    private readonly IAdoxService _adoxService;

    public OleDbService(
        IConnectionRegistry registry,
        IAdoxService adoxService)
    {
        _registry = registry;
        _adoxService = adoxService;
    }

    public async Task AlterTable(...)
    {
        // Use AdoxService
        await _adoxService.AlterTable(...);

        // Refresh connection
        await RefreshConnection(...);
    }
}
```

### Migration Path

Phase 1 started with `IOleDbService` only. As new phases were added:
- Phase 2: Added `IAdoxService` (later merged into OleDbService)
- Phase 3: Added `IComInteropService`
- Phases 4-5: Extended `IComInteropService`

No breaking changes to existing interfaces.

## Related Decisions

- [ADR-001: Use ADOX for DDL](ADR-001-adox-for-ddl.md) - ADOX integration in OleDbService
- [ADR-002: COM Without PIAs](ADR-002-com-without-pia.md) - ComInteropService implementation

## References

- [Dependency Injection in .NET](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection)
- [Service Lifetimes](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection#service-lifetimes)
- [Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)

---

**Last Updated:** 2025-10-09
