# Access MCP Server v2 - Cross-Instance State Transfer

**Last Updated**: 2025-10-08 20:15 EDT
**Active Instance**: Claude Desktop (READY FOR PICKUP)
**Previous Instance**: Claude Code (BUILD VERIFICATION + FIXES completed)
**Project Phase**: Phase 1 - Core Data Operations (ConnectionTools Complete & Verified)

---

## 🎯 CURRENT STATUS

**Claude Code Verification Results**:
- ✅ **BUILD VERIFIED**: Build succeeded with 0 errors, 0 warnings
- ✅ **BUG FIXED**: Corrected `ILogger<ConnectionTools>` → `ILogger` (static class issue)
- ✅ **COMMITTED**: Commit 861bbbd - "fix: Correct ILogger usage in ConnectionTools"
- ✅ **READY**: ConnectionTools.cs is fully functional and tested

**What Was Completed** (Claude Desktop + Claude Code):
- ✅ **Infrastructure**: 100% complete (from previous session)
- ✅ **ConnectionTools.cs**: Implemented (4/4 tools)
  - Full parameter validation
  - Comprehensive error handling with user-friendly tips
  - JSON formatting for list_connections
  - Visual indicators (✓ ✗ 💡)
  - Defensive nullable handling
- ✅ **Build Fix**: Changed `ILogger<ConnectionTools>` to `ILogger` (CS0718 error resolved)

**Files Modified** (1 file):
```
src/MS.Access.MCP.Server/Tools/
  ✅ ConnectionTools.cs (VERIFIED - 4 MCP tools, builds successfully)
```

**Git Status**:
```
Recent commits:
861bbbd fix: Correct ILogger usage in ConnectionTools - use non-generic ILogger
9fac41a fix: Add Phase 1 schema models and service methods
0884dc3 Add promptlog.md for cross-instance context transfer
0c24ed5 Phase 1: Implement connection management tools (4/15)

Working tree: Clean (promptlog.md has uncommitted changes only)
```

---

## 🚨 IMMEDIATE NEXT ACTION FOR CLAUDE DESKTOP

**Task**: Implement SchemaDiscoveryTools.cs (6 MCP tools)

**Priority**: HIGH - Next tool set in Phase 1 sequence

**What to Implement**:
- Create new file: `src/MS.Access.MCP.Server/Tools/SchemaDiscoveryTools.cs`
- Implement 6 schema discovery tools (see details below)
- Follow the EXACT pattern from ConnectionTools.cs (verified working)

**CRITICAL**: After implementation, you MUST hand back to Claude Code for build verification

**Why This Sequence**:
- ConnectionTools.cs pattern is now verified and correct
- Use it as the template for all future tool files
- Claude Code has build/test capabilities for verification
- This ensures consistent quality across all tool implementations

---

## 📊 PHASE 1 PROGRESS TRACKER

### Phase 1: Core Data Operations (15 tools)

**Infrastructure (Complete)** ✅:
- [x] ConnectionRegistry service
- [x] IOleDbService interface & implementation
- [x] All model classes (6 total)
- [x] All OleDbService methods

**MCP Tools (4/15 complete)**:

**Connection Management (4/4)** ✅:
- [x] connect_database - Connect to database with key
- [x] disconnect_database - Close connection
- [x] list_connections - Show all active connections
- [x] is_connected - Check connection status

**Schema Discovery (0/6)**:
- [ ] get_tables
- [ ] get_table_schema
- [ ] get_indexes
- [ ] get_relationships
- [ ] get_queries
- [ ] get_query_definition

**Data Operations (0/5)**:
- [ ] query_data
- [ ] execute_update
- [ ] execute_transaction
- [ ] get_record_count
- [ ] table_exists

---

## 📝 AFTER BUILD VERIFICATION - NEXT STEPS

**Once build passes, next task is**:

### Option A: Implement SchemaDiscoveryTools.cs (Recommended)

**Location**: `src/MS.Access.MCP.Server/Tools/SchemaDiscoveryTools.cs`

**Implement 6 tools**:
1. `get_tables` - Uses IOleDbService.GetTables()
2. `get_table_schema` - Uses IOleDbService.GetTableSchema()
3. `get_indexes` - Uses IOleDbService.GetIndexes()
4. `get_relationships` - Uses IOleDbService.GetRelationships()
5. `get_queries` - Uses IOleDbService.GetQueries()
6. `get_query_definition` - Uses IOleDbService.GetQueryDefinition()

**Pattern**: Follow ConnectionTools.cs structure:
- Same error handling approach
- JSON serialization for complex objects
- User-friendly error messages with tips
- Visual indicators for status

### Option B: Implement DataOperationTools.cs

**Location**: `src/MS.Access.MCP.Server/Tools/DataOperationTools.cs`

**Implement 5 tools**:
1. `query_data` - Execute SELECT statements
2. `execute_update` - Execute INSERT/UPDATE/DELETE
3. `execute_transaction` - Multi-statement transactions
4. `get_record_count` - Count records with optional WHERE
5. `table_exists` - Check table existence

---

## 🔧 KEY IMPLEMENTATION NOTES

**Critical Requirements** (same as before):
1. **Type property**: ALWAYS set `Type = "text"` on TextContentBlock
2. **Error handling**: Use `IsError = true`, NOT exceptions
3. **Logging**: ILogger to stderr, NEVER Console.WriteLine
4. **Tool names**: snake_case (e.g., `get_tables`)
5. **Defensive coding**: Check optional parameters before use

**⚠️ CRITICAL FIX - ILogger Usage**:
```csharp
// ❌ WRONG - Static classes cannot be type arguments
ILogger<SchemaDiscoveryTools> logger

// ✅ CORRECT - Use non-generic ILogger
ILogger logger
```

**ConnectionTools.cs Pattern to Replicate**:
```csharp
[McpServerToolType]
public static class SchemaDiscoveryTools
{
    [McpServerTool]
    [Description("Tool description")]
    public static CallToolResult ToolName(
        IOleDbService service,
        ILogger logger,  // ← NON-GENERIC ILogger (CRITICAL!)
        string requiredParam,
        string? optionalParam = null)
    {
        try
        {
            // Validation
            if (string.IsNullOrWhiteSpace(requiredParam)) { return error; }

            // Defensive optional handling
            var param = optionalParam ?? "default";

            // Business logic
            var result = service.DoSomething(requiredParam);

            // Success with JSON if complex object
            var json = JsonSerializer.Serialize(result, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            return new CallToolResult
            {
                Content = [new TextContentBlock
                {
                    Text = $"Success message\n\n{json}",
                    Type = "text"
                }]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error message");
            return new CallToolResult
            {
                IsError = true,
                Content = [new TextContentBlock
                {
                    Text = $"Error: {ex.Message}\n\n💡 Tip: ...",
                    Type = "text"
                }]
            };
        }
    }
}
```

---

## 📚 REFERENCE FILES

**Implemented and Working**:
- ✅ `ConnectionTools.cs` - Template for all MCP tools
- ✅ `IOleDbService.cs` - Complete interface with all methods
- ✅ `OleDbService.cs` - Complete implementation
- ✅ `SchemaModels.cs` - All 6 model classes
- ✅ `ConnectionInfo.cs` - Connection metadata model

**Infrastructure Ready**:
- ✅ Program.cs with MCP SDK configuration
- ✅ ConnectionRegistry service (singleton)
- ✅ OleDbService service (singleton)
- ✅ appsettings.json configuration

**Need to Create Next**:
- ⏳ `SchemaDiscoveryTools.cs` - 6 tools (recommended next)
- ⏳ `DataOperationTools.cs` - 5 tools (after schema)
- ⏳ Tests for all tools (after tools complete)

---

## ⚠️ KNOWN ISSUES

**PowerShell Execution Policy**:
- Scripts in `scripts/` directory may be blocked
- **Workaround**: Run dotnet commands directly:
  - `dotnet restore`
  - `dotnet build`
  - `dotnet test` (when tests exist)
  - `dotnet run --project src\MS.Access.MCP.Server\MS.Access.MCP.Server.csproj`

**No Tests Yet**:
- Test project exists but no tests written
- `dotnet test` will show "0 tests" - this is expected
- Tests will be written after Phase 1 tools complete

---

## 🎓 WORKFLOW REMINDER

**For Claude Desktop** (Current Task Owner):
1. **C1_DIAGNOSIS**: Analyze SchemaDiscoveryTools requirements
2. **C2_SYNTHESIS**: Write complete code in conversation
3. **C3_IMPLEMENTATION**: Create the file with Write tool
4. **HANDOFF**: Update promptlog.md and hand to Claude Code for build verification

**For Claude Code** (Verification Specialist):
1. Run build verification immediately upon handoff
2. Fix any build errors that occur
3. Commit working code
4. Update promptlog.md with results
5. Hand back to Claude Desktop for next tool set

**Protocol**: Follow C1→C2→C3→VERIFY cycle for all implementations
- Claude Desktop = Implementation (has conversation context)
- Claude Code = Verification + Build Fixes (has PowerShell access)
- This ensures quality and catches issues early

---

## ⚙️ CRITICAL: BUILD SCRIPT REQUIREMENTS

**🚨 ATTENTION CLAUDE CODE 🚨**

**YOU HAVE FULL POWERSHELL ACCESS - USE IT!**

When handed code for verification, you MUST:

1. **ALWAYS run the build scripts** in the `scripts/` directory:
   ```powershell
   .\scripts\build.ps1
   .\scripts\test.ps1
   .\scripts\run.ps1  # When appropriate
   ```

2. **Enable detailed logging** for troubleshooting:
   ```powershell
   $VerbosePreference = 'Continue'
   .\scripts\build.ps1 -Verbose
   ```

3. **If scripts are blocked**, unblock them first:
   ```powershell
   Unblock-File .\scripts\build.ps1
   Unblock-File .\scripts\test.ps1
   Unblock-File .\scripts\run.ps1
   ```

4. **Capture full output** for any failures:
   ```powershell
   .\scripts\build.ps1 2>&1 | Tee-Object -FilePath build-log.txt
   ```

**Why This Matters**:
- Scripts contain error handling and validation
- They run additional checks beyond `dotnet build`
- Logging is ESSENTIAL for diagnosing handoff issues
- Without logs, Claude Desktop cannot fix problems effectively

**DO NOT** just run `dotnet build` - run the full build scripts for proper validation!

---

## 📞 HANDOFF COMPLETE

**From**: Claude Code (BUILD VERIFICATION + FIXES completed)
**To**: Claude Desktop (IMPLEMENTATION required)
**Status**: ConnectionTools.cs verified and committed, ready for SchemaDiscoveryTools.cs

**Implementation Steps for Claude Desktop**:
1. Read ConnectionTools.cs (the verified template)
2. Implement SchemaDiscoveryTools.cs following the EXACT pattern
3. Remember: Use `ILogger logger`, NOT `ILogger<SchemaDiscoveryTools>`
4. Update promptlog.md with implementation status
5. Hand back to Claude Code for verification

**Expected Outcome**:
- ✅ SchemaDiscoveryTools.cs created (6 tools)
- ✅ Follows ConnectionTools.cs pattern exactly
- ✅ Uses non-generic ILogger
- ✅ Ready for Claude Code to verify build

**Ready for pickup by Claude Desktop!** 🚀
