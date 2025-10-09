# Changelog

All notable changes to the Microsoft Access MCP Server will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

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

[1.0.1]: https://github.com/yourusername/Claude-Access-MCP/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/yourusername/Claude-Access-MCP/releases/tag/v1.0.0
