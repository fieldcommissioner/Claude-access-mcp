# Changelog

All notable changes to the Microsoft Access MCP Server will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Planned
- Phase 6.3: Audit Trail and Security Enhancements (v1.2.0)
- Sprint 3: Comprehensive Test Database Creation

## [1.1.0] - 2025-10-10

### Added
- **LLM Context Guide** (`.claude/llm_context.md`) - Comprehensive guide (~1,100 lines) for AI assistants
  - 10 tool categories with detailed usage patterns
  - 10+ common workflows (database exploration, querying, schema changes, VBA management, debugging)
  - Tool relationship mapping (prerequisites, dependencies, compatibility)
  - Error recovery strategies for 8 common error patterns
  - Performance optimization guidance
  - Security considerations (SQL injection prevention, data protection)
- **Development Context Guide** (`.claude/development_context.md`) - Guide for developers using Claude Code (~1,200 lines)
  - Project architecture overview
  - Development workflows (building, testing, debugging MCP servers)
  - Sprint 1 debugging lessons learned (binary caching, process management)
  - Testing strategies (unit, integration, manual, CI/CD)
  - Complete guide for adding new tools (8-step process)
  - COM Interop best practices
  - Release process walkthrough
- **Enhanced Release Automation:**
  - Multi-platform packaging (MCPB + Claude Code) in single workflow
  - Automated changelog generation script (`scripts/Generate-Changelog.ps1`)
  - Both packages now include `llm_context.md` for AI assistant guidance
  - Enhanced release notes with installation instructions for both clients
- **Claude Code Package:** New installation package with:
  - `.mcp.json` configuration template
  - `INSTALLATION.md` comprehensive guide (3 installation methods)
  - Binary, dependencies, and llm_context.md
- **Documentation:**
  - `docs/developer/RELEASE_PROCESS_SUMMARY.md` - Complete release workflow documentation
  - Updated `VERSION_MANAGEMENT.md` with automated release process
  - Updated `CONTRIBUTING.md` with release process reference

### Changed
- **Release workflow** (`.github/workflows/release.yml`):
  - Now creates both MCPB and Claude Code packages
  - Copies `llm_context.md` to both packages before packaging
  - Enhanced release notes (download table, system requirements, dual installation methods)
  - Job renamed to "Build and Release Multi-Platform Packages"
- **Package contents:** Both MCPB and Claude Code packages now ship with `llm_context.md`
- Tool count in release notes updated to **52 tools** (added 2 diagnostic tools in v1.0.5)

### Documentation
- Comprehensive LLM usage context for improved AI assistant tool selection
- Developer context for Claude Code contributors
- Release process documentation with automated workflows
- Installation guides for both Claude Desktop and Claude Code

## [1.0.5] - 2025-10-10

### Fixed
- **BUG-010: MSACCESS.EXE File Locks** - CRITICAL usability fix
  - Issue: COM Interop MSACCESS.EXE processes persisted after disconnect, blocking git operations
  - Solution: Implemented process tracking and verified termination in ComInteropService
  - Added `_processIds` dictionary to track MSACCESS.EXE process IDs
  - Enhanced `CloseApplication()` with 5-second grace period + force kill
  - Enhanced `DisconnectDatabase()` to close both ADO.NET and COM Interop connections
  - File locks now fully released on disconnect
- **Sprint 2: Test Suite Remediation** - 100% pass rate achieved (492/492 active tests)
  - Fixed tool count validation (50 → 52 tools after Sprint 1 diagnostic tools)
  - Fixed test concurrency issues - disabled parallel execution due to OleDb thread safety
  - Created `xunit.runner.json` for serial test execution
  - Fixed AlterTable test JSON property names (camelCase vs PascalCase)

### Added
- **Automated Version Management** - Infrastructure for consistent versioning
  - Created `docs/developer/VERSION_MANAGEMENT.md` with versioning workflow
  - Centralized version tracking in `.csproj` file
- **New MCP Tool:** `kill_orphaned_access_processes` - Cleanup tool for orphaned MSACCESS.EXE processes
- **Enhanced Scripts:**
  - `Restart-MCPServer.ps1` - Now kills processes BEFORE build to prevent binary locks
  - `mcp-build.ps1` - Fixed validation paths for win-x64 RID

### Changed
- **DisconnectDatabase behavior** - Now closes both connection types (ADO.NET + COM) for better UX
- **Test execution** - All tests now run serially to avoid OleDb thread safety issues

## [1.0.3] - 2025-10-09

### Added
- **Phase 6.1: Claude Code Operability** - Comprehensive compatibility verification
  - Tested all 50 tools in Claude Code environment
  - Created `CLAUDE_CODE_COMPATIBILITY_TEST_REPORT.md` with detailed results
  - 93% compatibility (42/45 testable tools passing)
  - Documented known bugs (BUG-002, BUG-008, BUG-009) with workarounds
- **Sprint 1: Bug Fixes** - Critical production bugs resolved
  - BUG-001: Database version compatibility detection and validation
  - BUG-002: AllTables property access - graceful degradation for missing COM properties
  - BUG-008: create_table JSON parsing - added JsonPropertyName attributes
- **MCP Server Diagnostics:**
  - New `get_server_info` tool for server version/status verification
  - `Restart-MCPServer.ps1` script for kill-rebuild-restart automation
  - Binary mismatch detection (warns if disk binary is newer than running)
- **Documentation Reorganization** - Complete docs restructure
  - Created `docs/user/`, `docs/developer/`, `docs/reference/`, `docs/project/` structure
  - Added `NAVIGATION.md` for easy documentation discovery
  - Added `USER_GUIDE.md`, `TUTORIAL.md`, `FAQ.md`
  - Added `API_REFERENCE.md`, `DEPLOYMENT.md`
  - Archived historical planning documents to `docs/archive/`
- **VBA Test Documentation:**
  - `docs/developer/ENABLING_VBA_TESTS.md` - Complete security and setup guide
  - `docs/developer/QUICK_START_VBA_TESTS.md` - Quick reference for developers
- **Integration Tests:**
  - Phase 4 (Forms/Reports) integration tests
  - Phase 5 (Admin) integration tests
  - MS Access installation detection for conditional test skipping

### Fixed
- **Sprint 2: ADOX Schema Caching** - Resolved stale schema cache issues
  - Root cause: ADOX operations create separate connections, leaving OleDb with stale metadata
  - Solution: Added `RefreshConnectionAfterAdoxOperation()` method
  - Applied to: `AlterTable`, `RenameTable`, `CreateIndex`, `DropIndex`
  - Test improvement: 484/501 → 489/501 passing (96.6% → 97.6%)
- **Sprint 2: Test Fixes** - Multiple test failure resolutions
  - Fixed assertion format mismatches in integration tests
  - Fixed ADOX COM parameter type errors
  - Fixed SQL syntax issues (Access SQL reserved keywords)
  - Fixed DropIndex race condition with GC collection and timing delays
- **Bootstrap Script** - Corrected binary path for win-x64 RID
- **Repository URLs** - Updated all GitHub URLs to correct location

### Changed
- Test pass rate: 484/501 (96.6%) → 492/501 (98.2%)
- 9 VBA tests intentionally skip without VBA project access enabled
- All repository references updated to `fieldcommissioner/Claude-access-mcp`

## [1.0.1] - 2025-10-09

### Fixed
- **CRITICAL:** Removed `ILogger` parameter from all 50 MCP tool methods
  - `ILogger` was exposed as a tool parameter, causing JSON deserialization failures
  - All tools were non-functional due to: `System.NotSupportedException: Deserialization of interface types is not supported. Type 'Microsoft.Extensions.Logging.ILogger'`
  - Logging is now handled internally via constructor dependency injection in service classes
  - This was a design flaw that prevented any tool from being invoked via MCP protocol

### Added
- **McpSchemaValidationTests**: New test suite to prevent infrastructure types from leaking into tool schemas
  - Validates no ILogger, IConfiguration, or IServiceProvider parameters in tools
  - Ensures all tools return CallToolResult
  - Verifies tool count (50 tools)
  - Validates parameter serializability
- **DatabaseAdminToolsTests**: Complete unit test coverage for database administration tools

### Changed
- Updated all tool classes to remove ILogger parameters from method signatures
- Updated all unit tests to remove ILogger mock dependencies
- Updated integration tests to remove ILogger usage

## [1.0.0] - 2025-10-07

### Added
- Initial release of Microsoft Access MCP Server
- 50 MCP tools across 5 phases:
  - Phase 1: Core Data Operations (15 tools)
  - Phase 2: Schema Management (10 tools)
  - Phase 3: VBA Code Manipulation (10 tools)
  - Phase 4: Forms and Reports Automation (8 tools)
  - Phase 5: Advanced Database Administration (7 tools)
- Support for .accdb and .mdb databases
- OleDb-based data operations
- ADOX-based schema management
- COM Interop for VBA and UI automation
- Connection pooling and management
- Comprehensive error handling
- MCPB packaging for Claude Desktop integration

[1.1.0]: https://github.com/fieldcommissioner/Claude-access-mcp/compare/v1.0.5...v1.1.0
[1.0.5]: https://github.com/fieldcommissioner/Claude-access-mcp/compare/v1.0.3...v1.0.5
[1.0.3]: https://github.com/fieldcommissioner/Claude-access-mcp/compare/v1.0.1...v1.0.3
[1.0.1]: https://github.com/fieldcommissioner/Claude-access-mcp/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/fieldcommissioner/Claude-access-mcp/releases/tag/v1.0.0
