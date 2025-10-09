# ADR-002: COM Interop Without PIAs

**Status:** Accepted

**Date:** 2025-10-08

**Deciders:** Project Lead, Development Team

**Technical Story:** Phases 2-5 - COM Interop Strategy

---

## Context

The Access MCP Server requires COM interop for several features:
- **Phase 2:** ADOX for DDL operations
- **Phase 3:** Access.Application for VBA manipulation
- **Phase 4:** Access.Application for Forms/Reports
- **Phase 5:** DAO for database administration

### Problem

COM interop in .NET can be implemented two ways:
1. Using Primary Interop Assemblies (PIAs)
2. Using dynamic invocation with Type.GetTypeFromProgID

We need to choose an approach that balances ease of use, reliability, and deployment complexity.

### Constraints

- Must work with various Access/Office versions (2010, 2013, 2016, 2019, 365)
- Must support both 32-bit and 64-bit environments (server is 64-bit)
- Must not require Office installation for basic operations
- Should minimize deployment dependencies

## Considered Options

### Option 1: Primary Interop Assemblies (PIAs)

**Description:**
Use Microsoft-provided or generated PIA DLLs for strongly-typed COM access

**Pros:**
- **Strongly typed:** Compile-time checking
- **IntelliSense:** Full IDE support
- **Type safety:** Catches errors at compile time
- **Performance:** Slightly faster than dynamic
- **Familiar:** Traditional .NET COM approach

**Cons:**
- **Version locking:** PIAs are version-specific
- **Distribution:** Must distribute PIA DLLs or use TypeLib embedding
- **Compatibility:** Different PIAs for Access 2010, 2013, 2016, etc.
- **Build complexity:** Must reference correct PIAs
- **Larger deployment:** Additional DLLs to distribute
- **Runtime errors:** If wrong PIA version at runtime

### Option 2: Dynamic COM Invocation

**Description:**
Use `dynamic` keyword with Type.GetTypeFromProgID for late binding

**Pros:**
- **Version independent:** Works with any installed COM version
- **No PIAs:** No PIA DLLs to distribute
- **Flexible:** Adapts to available COM version at runtime
- **Smaller deployment:** No extra assemblies
- **Simple build:** No COM references needed
- **Broad compatibility:** Works with Access 2010-365

**Cons:**
- **No IntelliSense:** IDE can't help with method names/parameters
- **Runtime errors:** Errors only caught at runtime
- **Slightly slower:** Late binding has minimal overhead
- **Nullable warnings:** Compiler warnings about dynamic conversions
- **Documentation:** Requires careful documentation of COM calls

### Option 3: Hybrid Approach

**Description:**
Use PIAs where available, fall back to dynamic for others

**Pros:**
- **Flexibility:** Best of both worlds in theory

**Cons:**
- **Complexity:** Two code paths to maintain
- **Testing:** Must test both paths
- **Confusing:** Inconsistent approach
- **Still needs PIA distribution** for the typed portions

## Decision

**We chose Option 2: Dynamic COM Invocation (No PIAs)**

### Rationale

1. **Version Independence:** Most important factor
   - Users have different Office/Access versions
   - No way to know which version at compile time
   - PIAs would require multiple builds or runtime selection

2. **Simpler Deployment:**
   - No PIA DLLs to include
   - Smaller package size
   - Fewer dependencies
   - Less version conflict risk

3. **Better Compatibility:**
   - Works with Access 2010 through 365
   - Works with future Access versions (probably)
   - Adapts to available COM objects at runtime

4. **Acceptable Tradeoffs:**
   - Loss of IntelliSense mitigated by good documentation
   - Runtime errors mitigated by comprehensive testing
   - Performance difference negligible for our use case

5. **Industry Practice:**
   - Common pattern for Office automation
   - Well-documented approach
   - Proven in production scenarios

## Consequences

### Positive

- **Version Flexibility:** Single build works with all Access versions
- **Simpler Deployment:** No PIA dependencies to manage
- **Future-Proof:** Likely to work with future Access versions
- **Smaller Package:** Reduced distribution size
- **No Version Conflicts:** Can't load wrong PIA at runtime

### Negative

- **No Compile-Time Checking:** COM method errors only found at runtime
  - **Mitigation:** Comprehensive integration tests
  - **Mitigation:** Detailed code documentation
  - **Mitigation:** Try-catch all COM operations

- **No IntelliSense:** Developers lose IDE assistance
  - **Mitigation:** Well-documented code examples
  - **Mitigation:** Helper methods with XML comments
  - **Mitigation:** Reference documentation

- **Nullable Warnings:** Dynamic operations trigger nullable warnings
  - **Mitigation:** Acceptable warnings (18 in Release build)
  - **Mitigation:** Not errors, just warnings
  - **Mitigation:** Documented as expected

- **Debugging:** Slightly harder to debug COM calls
  - **Mitigation:** Detailed logging
  - **Mitigation:** Clear error messages
  - **Mitigation:** Good test coverage

### Neutral

- **Learning Curve:** Developers must learn dynamic COM patterns
- **Documentation:** Requires more comprehensive inline documentation

## Implementation

### Standard COM Pattern

```csharp
dynamic? comObject = null;
try
{
    // Create COM object
    Type objectType = Type.GetTypeFromProgID("Some.COM.Object");
    if (objectType == null)
    {
        throw new COMException("COM object not registered");
    }

    comObject = Activator.CreateInstance(objectType);

    // Use COM object
    comObject.SomeMethod();
    var result = comObject.SomeProperty;

    // Return result
    return result;
}
catch (COMException comEx)
{
    throw new InvalidOperationException(
        $"COM operation failed: {comEx.Message}",
        comEx);
}
finally
{
    // ALWAYS release COM objects
    if (comObject != null)
    {
        Marshal.ReleaseComObject(comObject);
    }
}
```

### Resource Management

Every COM object must be explicitly released:

```csharp
// Good - explicit release
if (comObject != null)
{
    Marshal.ReleaseComObject(comObject);
}

// Bad - relying on GC (causes leaks)
comObject = null;  // DON'T DO THIS
```

### Documentation Requirements

All COM methods require extensive XML documentation:

```csharp
/// <summary>
/// Opens an Access database using COM automation
/// </summary>
/// <remarks>
/// Uses Access.Application COM object. Requires Microsoft Access to be installed.
/// COM Method: Application.OpenCurrentDatabase(filepath, exclusive)
/// </remarks>
/// <param name="databasePath">Full path to database file</param>
/// <exception cref="COMException">If Access is not installed</exception>
```

### Migration Path

No migration needed - this was the initial decision before implementation.

Future: If strong typing becomes critical, could generate runtime type info, but not currently needed.

## Related Decisions

- [ADR-001: Use ADOX for DDL](ADR-001-adox-for-ddl.md) - ADOX accessed via dynamic COM
- [ADR-003: Service Layer Design](ADR-003-service-layer-design.md) - Services encapsulate COM operations

## References

- [Dynamic Type in C#](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/types/using-type-dynamic)
- [COM Interop in .NET](https://learn.microsoft.com/en-us/dotnet/standard/native-interop/cominterop)
- [Office Automation with C#](https://learn.microsoft.com/en-us/office/client-developer/access/access-home)

---

**Last Updated:** 2025-10-09
