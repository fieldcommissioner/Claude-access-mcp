# Sprint 1 Debug Cycle Notes

**Date:** 2025-10-10
**Issue:** BUG-002 fix required multiple debugging iterations
**Status:** Code fixes complete, server restart mechanism needed

## Debug Cycle Summary

### Iteration 1-2: Initial Fix
- **Commit:** 2fe82a1
- **Issue:** AllTables property accessed outside try-catch
- **Fix:** Moved currentProject inside try block
- **Result:** Partial fix, currentProject assignment still unprotected

### Iteration 3: Corrected Fix
- **Commit:** 12df4db
- **Issue:** currentProject = app.CurrentProject outside try block
- **Fix:** Moved assignment inside try block
- **Result:** Still missing outer catch block

### Iteration 4: Final Fix
- **Commit:** 3f3a2e3
- **Issue:** Inner try-finally had no catch block
- **Fix:** Added catch block at line 1622 to handle CurrentProject access failures
- **Result:** Code correct, but binary caching prevented testing

## Root Cause

MCP server subprocess caches DLL in memory. Killing process (taskkill) and restarting Claude Code doesn't consistently reload new binary.

## Solutions Attempted

1. ✅ Kill MCP server process before rebuild - Helps but insufficient
2. ✅ Restart Claude Code - Doesn't force MCP server reload
3. ❌ Multiple restart cycles - Hit diminishing returns

## Recommended Testing Approach

**For Future Developers:**

1. **Build** with server processes killed:
   ```bash
   taskkill //F //IM access-mcp-server.exe
   dotnet build
   ```

2. **Test** using standalone server run:
   ```bash
   # Run server directly (not via Claude Code MCP)
   src/MS.Access.MCP.Server/bin/Debug/net8.0-windows/win-x64/access-mcp-server.exe
   ```

3. **Or use unit tests** which don't cache binaries:
   ```bash
   dotnet test --filter "AnalyzeDatabase"
   ```

## Code Verification

All fixes verified in source:
- Line 1523: `dynamic? currentProject = null;`
- Line 1527: `currentProject = app.CurrentProject;` (inside try)
- Line 1622-1631: Catch block with graceful defaults
- Line 1633-1638: Finally block with null checks

## Final Status

- ✅ BUG-002: Code fix complete and correct
- ✅ BUG-008: Code fix complete (JsonPropertyName attributes)
- ⏳ Functional testing: Requires proper server reload or unit test approach
- 📝 3 commits on bugfix/production-issues branch

## Solutions Implemented

**Feature Branch:** feature/mcp-server-refresh (branched from bugfix/production-issues)

### 1. Diagnostic Tool (get_server_info)

**File:** `src/MS.Access.MCP.Server/Tools/DiagnosticTools.cs`

New MCP tool that returns:
- Server version from assembly
- Build timestamp
- Process ID (for verification)
- Binary path and last modified date
- Server uptime
- .NET runtime version
- **Binary mismatch detection** - warns if disk binary is newer than running binary

**Usage:**
```json
// Call get_server_info tool via MCP
// Returns JSON with all version/process information
// Check "NeedsRestart" field to see if binary has been updated
```

### 2. Restart Script

**File:** `scripts/Restart-MCPServer.ps1`

PowerShell script to automate the kill-rebuild-restart cycle:

**Usage:**
```powershell
# Kill all MCP server processes
.\scripts\Restart-MCPServer.ps1

# Build first, then kill processes
.\scripts\Restart-MCPServer.ps1 -BuildFirst

# Verify all processes terminated
.\scripts\Restart-MCPServer.ps1 -BuildFirst -VerifyKilled
```

**Features:**
- Kills all access-mcp-server.exe processes
- Optional build before kill
- Verification that processes are terminated
- Clear status messages

### 3. Version Synchronization

**Files Updated:**
- `MS.Access.MCP.Server.csproj` - Updated to version 1.0.3
- `Program.cs` - Now reads version dynamically from assembly
- `packaging/manifest.json` - Already at 1.0.3

**Before:**
- .csproj: 1.0.1
- Program.cs: Hardcoded "v1.0.2"
- manifest.json: 1.0.3

**After:**
- All synchronized at 1.0.3
- Program.cs uses `Assembly.GetExecutingAssembly().GetName().Version`

## Recommended Workflow

**For Future Development:**

1. **Before making code changes:**
   ```bash
   # Call get_server_info via MCP to record current version
   ```

2. **After making code changes:**
   ```powershell
   # Use restart script to rebuild and kill old processes
   .\scripts\Restart-MCPServer.ps1 -BuildFirst
   ```

3. **After restarting Claude Code:**
   ```bash
   # Verify new version is running
   # Call get_server_info via MCP
   # Check "NeedsRestart" = false
   # Compare BuildTimestamp to verify it changed
   ```

4. **If get_server_info shows old version:**
   - Run restart script again
   - Fully exit Claude Code (not just restart)
   - Wait 5 seconds for process cleanup
   - Start Claude Code fresh

## Alternative Testing Methods

If binary caching continues to be an issue:

1. **Unit Tests** (no caching):
   ```bash
   dotnet test --filter "MethodName"
   ```

2. **Standalone Server Run**:
   ```bash
   # Run server directly without MCP wrapper
   src/MS.Access.MCP.Server/bin/Debug/net8.0-windows/win-x64/access-mcp-server.exe
   ```

## Next Steps

Merge feature/mcp-server-refresh → bugfix/production-issues, then complete Sprint 1 testing with new diagnostic tools.

**Commits:**
- 2fe82a1: Initial BUG-002 and BUG-008 fixes
- 12df4db: Corrected currentProject placement
- 3f3a2e3: Added catch block for CurrentProject access
- [pending]: Add DiagnosticTools and restart script

---

**Context Used:** ~62% during debug cycle (multiple restarts + testing attempts)
