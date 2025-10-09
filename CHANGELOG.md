# Changelog

All notable changes to the Microsoft Access MCP Server will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Planned
- Documentation improvements and reorganization
- User-focused guides and tutorials
- Architecture Decision Records (ADRs)

## [1.0.2] - 2025-10-09

### Fixed
- **ADOX Schema Caching**: Resolved stale schema cache issues affecting ADOX operations
  - Root cause: ADOX operations create separate connections, leaving OleDb connection with stale schema metadata
  - Solution: Added `RefreshConnectionAfterAdoxOperation()` method that disposes and recreates connection object
  - Applied to: `AlterTable`, `RenameTable`, `CreateIndex`, `DropIndex`
  - Test improvement: 484/501 → 489/501 passing (96.6% → 97.6%)
- **Bootstrap Script**: Corrected binary path from `net8.0\MS.Access.MCP.Server.exe` to `net8.0-windows\win-x64\access-mcp-server.exe`
- **SQLite Bootstrap**: Added NuGet package location detection for `System.Data.SQLite.dll`
  - Searches both solution `packages/` and user `.nuget/packages/` directories
  - Provides clear error message with installation instructions
- **ADOX Operation Type Parsing**: Added support for snake_case operation types (`add_column`, `modify_column`, etc.)
- **Test Assertions**: Fixed CreateTable output format and AlterTable JSON structure expectations
- **DropIndex Race Condition**: Added GC collection and timing delays to resolve test race condition

### Added
- **VBA Test Documentation**: Comprehensive guides for enabling VBA project access
  - `docs/ENABLING_VBA_TESTS.md` - Complete security and setup guide
  - `docs/QUICK_START_VBA_TESTS.md` - Quick reference for developers
- **Edge Case Investigation**: Documented remaining test edge cases in `docs/EDGE_CASE_INVESTIGATION.md`

### Known Issues
- 9 Phase 3 VBA tests skip without VBA project access enabled (492/501 passing = 98.2%)
- 3 edge case tests require further investigation (all non-blocking)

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

[1.0.2]: https://github.com/fieldcommissioner/Claude-access-mcp/compare/v1.0.1...v1.0.2
[1.0.1]: https://github.com/fieldcommissioner/Claude-access-mcp/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/fieldcommissioner/Claude-access-mcp/releases/tag/v1.0.0
