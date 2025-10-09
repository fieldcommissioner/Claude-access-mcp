# MS Access MCP Server - Scripts Reference

This directory contains production-ready PowerShell scripts for building, testing, and maintaining the MS Access MCP Server.

## Table of Contents

- [Quick Start](#quick-start)
- [Core Scripts](#core-scripts)
- [Maintenance Scripts](#maintenance-scripts)
- [Common Workflows](#common-workflows)
- [Troubleshooting](#troubleshooting)
- [Script Reference](#script-reference)

---

## Quick Start

### First-Time Setup

```powershell
# 1. Bootstrap the environment (one-time setup)
.\scripts\bootstrap.ps1

# 2. Build the project
.\scripts\mcp-build.ps1

# 3. Run tests
.\scripts\mcp-test.ps1

# 4. Validate MCP protocol
.\scripts\validate-mcp.ps1
```

### Daily Development

```powershell
# Build and test
.\scripts\mcp-build.ps1
.\scripts\mcp-test.ps1

# Start development server
.\scripts\mcp-dev.ps1

# Run specific tests
.\scripts\mcp-test.ps1 -Filter "QueryTests"
```

---

## Core Scripts

### bootstrap.ps1

**Purpose**: Complete environment setup for first-time installation.

**What it does**:
- Checks all prerequisites (.NET SDK, PowerShell, Access DB Engine)
- Creates required directory structure
- Restores NuGet packages
- Builds the solution
- Creates test databases (optional)
- Runs tests (optional)
- Displays setup summary

**Usage**:
```powershell
# Full bootstrap
.\scripts\bootstrap.ps1

# Skip test database creation
.\scripts\bootstrap.ps1 -SkipTestDatabase

# Skip running tests
.\scripts\bootstrap.ps1 -SkipTests

# Release build
.\scripts\bootstrap.ps1 -Configuration Release

# Force overwrite test databases
.\scripts\bootstrap.ps1 -Force
```

**When to use**:
- First-time setup
- After cloning the repository
- Setting up a new development machine
- Resetting the environment

---

### mcp-build.ps1

**Purpose**: Build the MS Access MCP Server with validation.

**What it does**:
- Optional clean build (removes bin/obj first)
- Restores NuGet packages
- Builds the solution
- Validates binary exists and runs
- Checks dependencies
- Smoke tests the executable
- Reports build metrics

**Usage**:
```powershell
# Standard debug build
.\scripts\mcp-build.ps1

# Release build
.\scripts\mcp-build.ps1 -Configuration Release

# Clean build (removes bin/obj first)
.\scripts\mcp-build.ps1 -Clean

# Verbose output
.\scripts\mcp-build.ps1 -Verbose

# Skip post-build validation
.\scripts\mcp-build.ps1 -SkipValidation
```

**Parameters**:
- `-Configuration`: Debug or Release (default: Debug)
- `-Clean`: Remove bin/obj before building
- `-SkipValidation`: Skip post-build validation
- `-Verbose`: Enable verbose build output

**Output**:
- Logs to: `logs/build.log` and `logs/session-TIMESTAMP.log`
- Binary location: `src/MS.Access.MCP.Server/bin/{Config}/net8.0/MS.Access.MCP.Server.exe`

---

### mcp-test.ps1

**Purpose**: Run tests with comprehensive reporting and accurate result parsing.

**What it does**:
- Builds before testing (optional)
- Runs filtered or full test suite
- Parses test results from "Total tests: X Passed: Y Failed: Z Skipped: W" format
- Extracts detailed failure information
- Calculates test metrics (pass rate, duration)
- Logs to multiple files

**Usage**:
```powershell
# Run all tests
.\scripts\mcp-test.ps1

# Run specific test filter
.\scripts\mcp-test.ps1 -Filter "QueryTests"

# Run tests by category
.\scripts\mcp-test.ps1 -Category Integration

# Skip build (run tests only)
.\scripts\mcp-test.ps1 -NoBuild

# Release configuration
.\scripts\mcp-test.ps1 -Configuration Release

# Verbose output
.\scripts\mcp-test.ps1 -Verbose
```

**Parameters**:
- `-Configuration`: Debug or Release (default: Debug)
- `-Filter`: Filter tests by name pattern
- `-Category`: Filter tests by category trait
- `-NoBuild`: Skip building before tests
- `-Verbose`: Enable verbose test output

**Output**:
- Logs to: `logs/test.log`, `logs/session-TIMESTAMP.log`
- Errors to: `logs/errors.log` (if failures occur)
- Exit code: 0 = success, non-zero = failures

**Test Result Parsing**:
The script correctly parses test output in the format:
```
Total tests: 319     Passed: 309     Failed: 1    Skipped: 9
```

---

### mcp-dev.ps1

**Purpose**: Run the MCP server in development mode.

**What it does**:
- Builds the solution (optional)
- Validates binary exists
- Runs MCP server in stdio mode
- Logs session output
- Captures errors

**Usage**:
```powershell
# Build and run
.\scripts\mcp-dev.ps1

# Run without building
.\scripts\mcp-dev.ps1 -NoBuild

# Release configuration
.\scripts\mcp-dev.ps1 -Configuration Release

# Pass additional arguments
.\scripts\mcp-dev.ps1 -Args "--verbose"
```

**Parameters**:
- `-Configuration`: Debug or Release (default: Debug)
- `-NoBuild`: Skip building before run
- `-Args`: Additional arguments to pass to the server

**Output**:
- Logs to: `logs/run.log` and `logs/session-TIMESTAMP.log`
- Server output displayed in real-time

**How to stop**:
- Press `Ctrl+C` to stop the server

---

### validate-mcp.ps1

**Purpose**: Validate MCP protocol compliance.

**What it does**:
- Tests initialize request/response
- Tests tools/list request
- Tests basic tool execution (query_execute)
- Tests error handling
- Validates JSON-RPC protocol compliance

**Usage**:
```powershell
# Full validation
.\scripts\validate-mcp.ps1

# Quick validation (initialize and list only)
.\scripts\validate-mcp.ps1 -Quick

# Release build
.\scripts\validate-mcp.ps1 -Configuration Release

# Custom timeout
.\scripts\validate-mcp.ps1 -Timeout 30
```

**Parameters**:
- `-Configuration`: Debug or Release (default: Debug)
- `-Quick`: Run only initialize and list tests
- `-Timeout`: Timeout in seconds for each test (default: 10)

**Output**:
- Logs to: `logs/validate-mcp-TIMESTAMP.log`
- Exit code: 0 = all tests passed, 1 = some tests failed

**Test Coverage**:
1. Initialize request (protocol version negotiation)
2. Tools list (verify tools are registered)
3. Query execute (basic tool functionality)
4. Error handling (invalid method)

---

### setup-testdb.ps1

**Purpose**: Create test databases with sample data.

**What it does**:
- Creates `Minimal.accdb` (MS Access database)
- Creates `test-database.db` (SQLite database, optional)
- Creates sample schema (Categories, Products tables)
- Inserts sample data

**Usage**:
```powershell
# Create test databases
.\scripts\setup-testdb.ps1

# Force overwrite existing databases
.\scripts\setup-testdb.ps1 -Force

# Custom output location
.\scripts\setup-testdb.ps1 -OutputPath "C:\Temp\TestDBs"

# Quiet mode (suppress messages)
.\scripts\setup-testdb.ps1 -Quiet
```

**Parameters**:
- `-OutputPath`: Custom directory for databases (default: tests/TestDatabases)
- `-Force`: Overwrite existing databases
- `-Quiet`: Suppress progress messages

**Output**:
- Access DB: `tests/TestDatabases/Minimal.accdb`
- SQLite DB: `tests/TestData/test-database.db`

**Sample Schema**:
- **Categories**: CategoryID, CategoryName, Description (5 records)
- **Products**: ProductID, ProductName, CategoryID, UnitPrice, UnitsInStock, Discontinued (10 records)

**Requirements**:
- Microsoft Access Database Engine (for .accdb creation)
- Falls back gracefully if Access DB Engine is not available

---

## Maintenance Scripts

### maintenance/clean-logs.ps1

**Purpose**: Clean old log files to free disk space.

**What it does**:
- Removes session-*.log files older than specified days
- Removes validate-mcp-*.log files older than specified days
- Preserves master logs (build.log, test.log, run.log, errors.log)
- Supports dry run mode

**Usage**:
```powershell
# Clean logs older than 7 days
.\scripts\maintenance\clean-logs.ps1

# Keep 14 days
.\scripts\maintenance\clean-logs.ps1 -KeepDays 14

# Dry run (preview what would be deleted)
.\scripts\maintenance\clean-logs.ps1 -DryRun

# Force (skip confirmation)
.\scripts\maintenance\clean-logs.ps1 -Force
```

**Parameters**:
- `-KeepDays`: Number of days to keep (default: 7)
- `-DryRun`: Preview mode, no files deleted
- `-Force`: Skip confirmation prompt

**Preserved Files**:
- `build.log` - Master build log
- `test.log` - Master test log
- `run.log` - Master run log
- `errors.log` - Master error log

**Cleaned Files**:
- `session-*.log` - Session logs
- `validate-mcp-*.log` - Validation logs
- `bootstrap-*.log` - Bootstrap logs

---

### maintenance/clean-build.ps1

**Purpose**: Clean build artifacts to force a fresh rebuild.

**What it does**:
- Removes all bin/ directories
- Removes all obj/ directories
- Optional: Clears NuGet package cache
- Reports space freed

**Usage**:
```powershell
# Clean bin and obj
.\scripts\maintenance\clean-build.ps1

# Clean everything including NuGet cache
.\scripts\maintenance\clean-build.ps1 -All

# Dry run (preview)
.\scripts\maintenance\clean-build.ps1 -DryRun
```

**Parameters**:
- `-All`: Also clear NuGet package cache
- `-DryRun`: Preview mode, no files deleted

**When to use**:
- Build errors that might be cache-related
- Switching branches with different dependencies
- Before a clean release build
- Troubleshooting build issues

---

### maintenance/verify-install.ps1

**Purpose**: Verify complete installation and setup.

**What it does**:
- Checks all prerequisites
- Verifies directory structure
- Checks build artifacts for both Debug and Release
- Verifies test databases exist
- Validates all script files
- Checks configuration files

**Usage**:
```powershell
# Basic verification
.\scripts\maintenance\verify-install.ps1

# Detailed verification
.\scripts\maintenance\verify-install.ps1 -Detailed
```

**Parameters**:
- `-Detailed`: Show detailed information for all checks

**Check Categories**:
1. **Prerequisites**: .NET SDK, PowerShell, Git, Access DB Engine
2. **Directory Structure**: src, tests, scripts, logs
3. **Build Artifacts**: Debug and Release binaries
4. **Test Databases**: Minimal.accdb, test-database.db
5. **Script Files**: All core and maintenance scripts
6. **Configuration Files**: .sln, .gitignore, README.md

**Exit Codes**:
- 0: All critical checks passed
- 1: One or more critical checks failed

---

## Common Workflows

### First-Time Setup

```powershell
# 1. Clone repository (if not done)
git clone https://github.com/fieldcommissioner/Claude-access-mcp.git
cd Claude-Access-MCP

# 2. Bootstrap environment
.\scripts\bootstrap.ps1

# 3. Verify installation
.\scripts\maintenance\verify-install.ps1 -Detailed

# 4. You're ready to develop!
```

### Daily Development

```powershell
# 1. Pull latest changes
git pull

# 2. Clean build
.\scripts\mcp-build.ps1 -Clean

# 3. Run tests
.\scripts\mcp-test.ps1

# 4. Start coding and testing
.\scripts\mcp-dev.ps1 -NoBuild
```

### Before Committing

```powershell
# 1. Build release version
.\scripts\mcp-build.ps1 -Configuration Release -Clean

# 2. Run all tests
.\scripts\mcp-test.ps1 -Configuration Release

# 3. Validate MCP protocol
.\scripts\validate-mcp.ps1 -Configuration Release

# 4. Commit if all pass
git add .
git commit -m "Your commit message"
git push Claude-Access-mcp master
```

### Running Specific Tests

```powershell
# Run DDL tests only
.\scripts\mcp-test.ps1 -Filter "DDL"

# Run query tests only
.\scripts\mcp-test.ps1 -Filter "Query"

# Run integration tests
.\scripts\mcp-test.ps1 -Category Integration

# Run unit tests
.\scripts\mcp-test.ps1 -Category Unit
```

### Cleaning Up

```powershell
# Clean old logs (older than 7 days)
.\scripts\maintenance\clean-logs.ps1

# Clean build artifacts
.\scripts\maintenance\clean-build.ps1

# Full clean (including NuGet cache)
.\scripts\maintenance\clean-build.ps1 -All

# Rebuild from scratch
.\scripts\maintenance\clean-build.ps1
.\scripts\mcp-build.ps1 -Clean
```

### Troubleshooting Build Issues

```powershell
# 1. Clean everything
.\scripts\maintenance\clean-build.ps1 -All

# 2. Verify installation
.\scripts\maintenance\verify-install.ps1 -Detailed

# 3. Bootstrap again if needed
.\scripts\bootstrap.ps1 -Force

# 4. Try building
.\scripts\mcp-build.ps1 -Clean -Verbose
```

### Creating Test Databases

```powershell
# Create test databases
.\scripts\setup-testdb.ps1

# Recreate (overwrite existing)
.\scripts\setup-testdb.ps1 -Force

# Create in custom location
.\scripts\setup-testdb.ps1 -OutputPath "C:\MyTestDBs" -Force
```

### Release Build Workflow

```powershell
# 1. Clean everything
.\scripts\maintenance\clean-build.ps1 -All
.\scripts\maintenance\clean-logs.ps1 -Force

# 2. Build release
.\scripts\mcp-build.ps1 -Configuration Release -Clean

# 3. Run tests
.\scripts\mcp-test.ps1 -Configuration Release

# 4. Validate protocol
.\scripts\validate-mcp.ps1 -Configuration Release

# 5. Package (manual or automation)
# Binary location: src/MS.Access.MCP.Server/bin/Release/net8.0/
```

---

## Troubleshooting

### "Binary not found" Error

**Problem**: Script can't find the compiled executable.

**Solution**:
```powershell
# Verify build succeeded
.\scripts\mcp-build.ps1 -Verbose

# Check binary location manually
ls "src\MS.Access.MCP.Server\bin\Debug\net8.0\MS.Access.MCP.Server.exe"

# Try clean build
.\scripts\mcp-build.ps1 -Clean
```

---

### "Access Database Engine not found" Warning

**Problem**: Cannot create Access databases (.accdb files).

**Solution**:
1. Install [Microsoft Access Database Engine 2016 Redistributable](https://www.microsoft.com/en-us/download/details.aspx?id=54920)
2. Choose 64-bit version to match your .NET runtime
3. Re-run: `.\scripts\setup-testdb.ps1 -Force`

**Note**: This is optional. SQLite databases will still be created.

---

### Tests Fail with "Database not found"

**Problem**: Test databases don't exist.

**Solution**:
```powershell
# Create test databases
.\scripts\setup-testdb.ps1 -Force

# Verify they exist
ls tests\TestDatabases\
ls tests\TestData\

# Re-run tests
.\scripts\mcp-test.ps1
```

---

### Build Fails with NuGet Errors

**Problem**: Package restore or dependency issues.

**Solution**:
```powershell
# Clear NuGet cache
.\scripts\maintenance\clean-build.ps1 -All

# Restore packages
dotnet restore

# Rebuild
.\scripts\mcp-build.ps1 -Clean
```

---

### "Permission Denied" Errors

**Problem**: Files are locked or script execution is disabled.

**Solution**:
```powershell
# Enable script execution (run as Administrator)
Set-ExecutionPolicy -ExecutionPolicy RemoteSigned -Scope CurrentUser

# Check for locked files
# Close Visual Studio, MCP server, or any processes using the files

# Try again
.\scripts\mcp-build.ps1 -Clean
```

---

### Test Results Not Parsing Correctly

**Problem**: Test summary shows 0 tests or wrong counts.

**Solution**:
The script parses the format: `Total tests: 319     Passed: 309     Failed: 1    Skipped: 9`

If this changes:
1. Check `logs/session-TIMESTAMP.log` for actual test output
2. Update the regex in `mcp-test.ps1` if needed
3. Run with `-Verbose` to see full output

---

### Development Server Won't Start

**Problem**: `mcp-dev.ps1` fails to start server.

**Solution**:
```powershell
# Build first
.\scripts\mcp-build.ps1

# Check binary exists
ls src\MS.Access.MCP.Server\bin\Debug\net8.0\MS.Access.MCP.Server.exe

# Check logs
cat logs\run.log

# Try running directly
& "src\MS.Access.MCP.Server\bin\Debug\net8.0\MS.Access.MCP.Server.exe"
```

---

### Validation Fails

**Problem**: `validate-mcp.ps1` reports failures.

**Solution**:
```powershell
# Check validation log
cat logs\validate-mcp-*.log | Select-Object -Last 1

# Ensure test database exists
.\scripts\setup-testdb.ps1 -Force

# Try quick validation first
.\scripts\validate-mcp.ps1 -Quick

# Check if server runs at all
.\scripts\mcp-dev.ps1 -NoBuild
# Press Ctrl+C after confirming it starts
```

---

### Logs Directory Filling Up

**Problem**: Too many log files consuming disk space.

**Solution**:
```powershell
# Preview what would be deleted
.\scripts\maintenance\clean-logs.ps1 -DryRun

# Clean logs older than 7 days
.\scripts\maintenance\clean-logs.ps1

# Aggressive cleanup (keep only 3 days)
.\scripts\maintenance\clean-logs.ps1 -KeepDays 3 -Force
```

---

## Script Reference Summary

| Script | Purpose | Key Parameters | Output |
|--------|---------|---------------|--------|
| `bootstrap.ps1` | First-time setup | `-SkipTestDatabase`, `-SkipTests`, `-Force` | Complete environment |
| `mcp-build.ps1` | Build solution | `-Configuration`, `-Clean`, `-Verbose` | Binary + logs |
| `mcp-test.ps1` | Run tests | `-Filter`, `-Category`, `-NoBuild` | Test results + logs |
| `mcp-dev.ps1` | Dev server | `-NoBuild`, `-Args` | Running server + logs |
| `validate-mcp.ps1` | MCP validation | `-Quick`, `-Timeout` | Validation report |
| `setup-testdb.ps1` | Create test DBs | `-Force`, `-OutputPath` | Test databases |
| `maintenance/clean-logs.ps1` | Clean logs | `-KeepDays`, `-DryRun` | Freed space |
| `maintenance/clean-build.ps1` | Clean build | `-All`, `-DryRun` | Freed space |
| `maintenance/verify-install.ps1` | Verify setup | `-Detailed` | Installation report |

---

## Log Files

All scripts log to the `logs/` directory:

### Master Logs (Never Auto-Deleted)
- `build.log` - All build operations
- `test.log` - All test runs
- `run.log` - All server runs
- `errors.log` - All errors across scripts

### Session Logs (Auto-Cleaned)
- `session-TIMESTAMP.log` - Individual session logs
- `validate-mcp-TIMESTAMP.log` - Validation runs
- `bootstrap-TIMESTAMP.log` - Bootstrap runs

### Cleanup
```powershell
# Clean logs older than 7 days
.\scripts\maintenance\clean-logs.ps1

# Keep only 3 days
.\scripts\maintenance\clean-logs.ps1 -KeepDays 3
```

---

## Best Practices

### Development
1. Always run `mcp-build.ps1` before `mcp-test.ps1`
2. Use `-NoBuild` flag for quick test iterations
3. Use `-Filter` to run specific test suites during development
4. Check logs when troubleshooting

### Testing
1. Run full test suite before committing
2. Test both Debug and Release configurations
3. Validate MCP protocol compliance
4. Review test metrics (pass rate should be 95%+)

### Maintenance
1. Clean logs weekly: `.\scripts\maintenance\clean-logs.ps1`
2. Clean build artifacts when switching branches
3. Verify installation after major changes
4. Keep test databases up to date

### Logging
1. Check `logs/errors.log` for persistent issues
2. Session logs are timestamped for debugging
3. Master logs provide historical context
4. Use `-Verbose` for detailed troubleshooting

---

## Remote Name Note

This repository uses `Claude-Access-mcp` as the remote name (not `origin`).

```powershell
# Push to remote
git push Claude-Access-mcp master

# Pull from remote
git pull Claude-Access-mcp master

# Check remotes
git remote -v
```

---

## Binary Locations

### Debug Build
```
src/MS.Access.MCP.Server/bin/Debug/net8.0/MS.Access.MCP.Server.exe
```

### Release Build
```
src/MS.Access.MCP.Server/bin/Release/net8.0/MS.Access.MCP.Server.exe
```

---

## Support

For issues or questions:
1. Check this README first
2. Review troubleshooting section
3. Check logs in `logs/` directory
4. Run `.\scripts\maintenance\verify-install.ps1 -Detailed`
5. Open an issue on GitHub

---

## Version History

- **1.0.0** (2025-10-08): Initial production-ready script suite
  - Bootstrap script for environment setup
  - Build, test, and dev server scripts
  - MCP protocol validation
  - Comprehensive maintenance tools
  - Complete documentation

---

**Happy Coding!**
