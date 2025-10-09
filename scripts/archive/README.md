# Archived Scripts

This directory contains previous versions of scripts that have been replaced by the production-ready script suite.

## Migration Guide

The scripts in this archive have been superseded by new, improved versions. Use this guide to migrate your workflows.

---

## Archived Scripts

### build.ps1 → mcp-build.ps1

**Old Usage**:
```powershell
.\scripts\build.ps1
.\scripts\build.ps1 -Configuration Release
```

**New Usage**:
```powershell
.\scripts\mcp-build.ps1
.\scripts\mcp-build.ps1 -Configuration Release -Clean
```

**Improvements**:
- Added pre-build validation
- Added smoke testing of binary
- Better error handling and logging
- Clean build option
- Post-build validation

---

### test.ps1 → mcp-test.ps1

**Old Usage**:
```powershell
.\scripts\test.ps1
.\scripts\test.ps1 -Filter "TestName"
.\scripts\test.ps1 -Verbose
```

**New Usage**:
```powershell
.\scripts\mcp-test.ps1
.\scripts\mcp-test.ps1 -Filter "TestName"
.\scripts\mcp-test.ps1 -Verbose
```

**Improvements**:
- Accurate test result parsing (handles "Total tests: X Passed: Y Failed: Z Skipped: W" format)
- Better failure detail extraction
- Test metrics (pass rate, duration)
- Category filtering support
- NoBuild option for faster iterations

---

### run.ps1 → mcp-dev.ps1

**Old Usage**:
```powershell
.\scripts\run.ps1
.\scripts\run.ps1 -Configuration Release
```

**New Usage**:
```powershell
.\scripts\mcp-dev.ps1
.\scripts\mcp-dev.ps1 -Configuration Release
.\scripts\mcp-dev.ps1 -NoBuild
```

**Improvements**:
- Binary validation before running
- Better session logging
- Error capture
- NoBuild option
- Support for passing arguments to server

---

### clean-logs.ps1 → maintenance/clean-logs.ps1

**Old Usage**:
```powershell
.\scripts\clean-logs.ps1
```

**New Usage**:
```powershell
.\scripts\maintenance\clean-logs.ps1
.\scripts\maintenance\clean-logs.ps1 -KeepDays 7
.\scripts\maintenance\clean-logs.ps1 -DryRun
```

**Improvements**:
- Configurable retention period (KeepDays parameter)
- Dry run mode to preview deletions
- Preserves master logs (build.log, test.log, run.log, errors.log)
- Better reporting of freed space
- Confirmation prompts

---

### create-test-database.ps1 → setup-testdb.ps1

**Old Usage**:
```powershell
.\scripts\create-test-database.ps1
```

**New Usage**:
```powershell
.\scripts\setup-testdb.ps1
.\scripts\setup-testdb.ps1 -Force
.\scripts\setup-testdb.ps1 -OutputPath "C:\MyTestDBs"
```

**Improvements**:
- Creates both Access and SQLite databases
- Force option to overwrite existing databases
- Custom output path support
- Quiet mode
- Better error handling
- Sample data included

---

### test-create-table.ps1

**Status**: Deprecated

**Reason**: Specific test functionality is now part of the comprehensive test suite.

**Alternative**:
```powershell
# Use the full test suite
.\scripts\mcp-test.ps1 -Filter "CreateTable"

# Or run specific DDL tests
.\scripts\mcp-test.ps1 -Filter "DDL"
```

---

## New Scripts (No Old Equivalents)

### bootstrap.ps1

Complete environment setup script. No previous equivalent.

```powershell
.\scripts\bootstrap.ps1
```

**Use for**:
- First-time setup
- Environment reset
- New developer onboarding

---

### validate-mcp.ps1

MCP protocol validation script. No previous equivalent.

```powershell
.\scripts\validate-mcp.ps1
.\scripts\validate-mcp.ps1 -Quick
```

**Use for**:
- Validating MCP protocol compliance
- Testing initialize/tools/list/call operations
- Pre-commit validation

---

### maintenance/clean-build.ps1

Build artifact cleanup script. No previous equivalent.

```powershell
.\scripts\maintenance\clean-build.ps1
.\scripts\maintenance\clean-build.ps1 -All
```

**Use for**:
- Cleaning bin/obj directories
- Clearing NuGet cache
- Forcing fresh rebuilds

---

### maintenance/verify-install.ps1

Installation verification script. No previous equivalent.

```powershell
.\scripts\maintenance\verify-install.ps1
.\scripts\maintenance\verify-install.ps1 -Detailed
```

**Use for**:
- Verifying prerequisites
- Checking installation completeness
- Troubleshooting setup issues

---

## Key Differences

### Script Naming Convention

**Old**: Generic names (build.ps1, test.ps1, run.ps1)

**New**: Prefixed with `mcp-` for clarity (mcp-build.ps1, mcp-test.ps1, mcp-dev.ps1)

**Reason**: Better namespacing, clearer purpose in multi-project environments

---

### Error Handling

**Old**: Basic error handling with `$ErrorActionPreference = "Continue"`

**New**: Comprehensive error handling with:
- `Set-StrictMode -Version Latest`
- Try/catch blocks
- Detailed error logging to errors.log
- Better error messages

---

### Logging

**Old**: Single log file per script

**New**: Multi-level logging:
- Master logs (build.log, test.log, run.log, errors.log)
- Session logs (session-TIMESTAMP.log)
- Centralized logs directory
- Better log rotation

---

### Parameters

**Old**: Limited parameters

**New**: Rich parameter sets:
- Validation attributes
- Default values
- Switch parameters
- Comment-based help

---

### Documentation

**Old**: Minimal inline comments

**New**: Complete documentation:
- Comment-based help
- Parameter descriptions
- Examples
- Comprehensive README.md

---

## Migration Checklist

If you're migrating from old scripts to new ones:

- [ ] Read the new scripts/README.md
- [ ] Update any automation/CI scripts to use new script names
- [ ] Update any documentation referencing old scripts
- [ ] Test new scripts in your workflow
- [ ] Update git remote name to `Claude-Access-mcp` if needed
- [ ] Remove any custom modifications from old scripts (port to new ones if needed)
- [ ] Update bookmarks/shortcuts to new script paths

---

## Why These Scripts Are Archived

The old scripts worked but had several limitations:

1. **Test Result Parsing**: Old test.ps1 didn't correctly parse the dotnet test summary format
2. **Error Handling**: Limited error handling and recovery
3. **Logging**: Basic logging without rotation or categorization
4. **Validation**: No pre/post validation checks
5. **Documentation**: Minimal help and examples
6. **Maintenance**: No cleanup or verification scripts
7. **Consistency**: Inconsistent parameter naming and behavior

The new script suite addresses all these issues while maintaining backward compatibility where possible.

---

## Can I Still Use These?

**Short answer**: Not recommended.

**Long answer**: These scripts may still work but:
- They lack recent bug fixes
- They don't have the improvements from the new suite
- They won't receive updates
- They may have parsing issues with latest dotnet test output

**Recommendation**: Migrate to the new scripts. They're more reliable and feature-rich.

---

## Porting Custom Changes

If you customized the old scripts, here's how to port your changes:

### 1. Identify Your Changes

```powershell
# Compare with git
git diff HEAD scripts/archive/build.ps1
```

### 2. Find Equivalent Section in New Script

The new scripts are well-structured with clear sections:
- Initialization
- Parameter validation
- Main logic
- Logging
- Error handling

### 3. Port Your Changes

Add your custom logic to the appropriate section in the new script.

### 4. Test Thoroughly

```powershell
# Test your modified script
.\scripts\mcp-build.ps1 -Verbose

# Verify logging still works
cat logs\build.log
```

---

## Questions?

If you have questions about migration:

1. Check the new scripts/README.md
2. Review the new script's comment-based help:
   ```powershell
   Get-Help .\scripts\mcp-build.ps1 -Detailed
   ```
3. Compare old and new scripts side-by-side
4. Open an issue on GitHub

---

## Archive Date

These scripts were archived on **2025-10-08** as part of the production-ready script suite release.

---

**Note**: These archived scripts are kept for reference only. Always use the scripts in the parent `scripts/` directory for current development.
