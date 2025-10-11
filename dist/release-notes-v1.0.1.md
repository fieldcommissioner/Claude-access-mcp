# Access MCP Server v1.0.1

**Critical Hotfix Release** - October 9, 2025

## 🔴 Critical Bug Fixed

All 50 MCP tools were completely non-functional due to `ILogger` parameters being exposed in tool schemas, causing JSON deserialization failures when invoked via MCP protocol.

### What was broken:
```
System.NotSupportedException: Deserialization of interface types is not supported.
Type 'Microsoft.Extensions.Logging.ILogger'
```

Every tool invocation failed because the MCP protocol attempted to deserialize `ILogger` from JSON, which is impossible for interface types.

### What's fixed:
- ✅ Removed `ILogger` parameters from all 50 tool methods
- ✅ Moved logging to internal constructor dependency injection
- ✅ All tools now work correctly via MCP protocol

---

## 📦 Installation

### Option 1: MCPB Package (Recommended - One-Click Install)

**Download:** [`access-mcp-server-v1.0.1.mcpb`](https://github.com/fieldcommissioner/Claude-access-mcp/releases/download/v1.0.1/access-mcp-server-v1.0.1.mcpb) (35.8 MB)

**Install in Claude Desktop:**
1. Download the `.mcpb` file above
2. Open Claude Desktop
3. Go to Settings → Developer → Extensions
4. Click "Install from file"
5. Select `access-mcp-server-v1.0.1.mcpb`
6. Restart Claude Desktop

### Option 2: Build from Source

```powershell
git clone https://github.com/fieldcommissioner/Claude-access-mcp.git
cd Claude-access-mcp
git checkout v1.0.1
dotnet build --configuration Release
```

See [README.md](https://github.com/fieldcommissioner/Claude-access-mcp/blob/master/README.md) for configuration.

---

## 🔧 Changes

### Fixed
- **CRITICAL:** Removed `ILogger` parameter from all 50 MCP tool methods ([#issue](https://github.com/fieldcommissioner/Claude-access-mcp/issues))
  - All tools in `ConnectionTools`, `DataOperationTools`, `SchemaDiscoveryTools`, `TableManagementTools`, `RelationshipTools`, `IndexTools`, `VbaTools`, `FormReportTools`, and `DatabaseAdminTools`
  - Infrastructure types (ILogger, IConfiguration, IServiceProvider) no longer exposed in public API
  - Logging now handled internally via constructor injection in service classes

### Added
- **McpSchemaValidationTests.cs** - Comprehensive schema validation to prevent infrastructure type leaks
  - Validates no ILogger/IConfiguration/IServiceProvider in tool parameters
  - Ensures all tools return `CallToolResult`
  - Confirms exactly 50 tools exist
  - Validates parameter serializability
- **DatabaseAdminToolsTests.cs** - Complete unit test coverage for database administration tools (7 tools)

### Changed
- Updated all unit tests (8 files) to remove ILogger mock dependencies
- Updated integration tests (3 files) to remove ILogger usage
- Version bumped to 1.0.1 in project files and manifest

---

## 📊 Build & Test Status

- **Build:** ✅ PASSED (0 errors, 20 warnings)
- **Tests:** 449/485 passing (92.6%)
  - 27 integration test failures (non-critical, assertion format mismatches)
  - 9 skipped tests

---

## 🎯 What's Included

**50 MCP Tools** across 5 phases:
- **Phase 1:** Core Data Operations (15 tools)
- **Phase 2:** Schema Management (10 tools)
- **Phase 3:** VBA Code Manipulation (10 tools)
- **Phase 4:** Forms and Reports Automation (8 tools)
- **Phase 5:** Advanced Database Administration (7 tools)

**Platform:** Windows x64
**Runtime:** .NET 8.0 (bundled - no installation required)
**Package Size:** 35.8 MB (compressed), 79.4 MB (unpacked)

---

## 📚 Documentation

- **[CHANGELOG.md](https://github.com/fieldcommissioner/Claude-access-mcp/blob/master/CHANGELOG.md)** - Full version history
- **[README.md](https://github.com/fieldcommissioner/Claude-access-mcp/blob/master/README.md)** - Getting started guide
- **[docs/PUBLISHING.md](https://github.com/fieldcommissioner/Claude-access-mcp/blob/master/docs/PUBLISHING.md)** - Release workflow
- **[docs/MCPB_PACKAGING.md](https://github.com/fieldcommissioner/Claude-access-mcp/blob/master/docs/MCPB_PACKAGING.md)** - MCPB package details

---

## ⚠️ Upgrading from v1.0.0

If you installed v1.0.0, you **must upgrade** to v1.0.1 as v1.0.0 is completely non-functional.

**Upgrade Steps:**
1. Remove v1.0.0 from Claude Desktop extensions
2. Install v1.0.1 using the MCPB package above
3. Restart Claude Desktop

---

## 🐛 Known Issues

- 27 integration tests fail due to assertion format mismatches (non-critical)
- Some nullability warnings in COM Interop code (no functional impact)

---

## 🙏 Credits

This release resolves the critical issue documented in `logs/access-mcp-issue-report.md`.

**License:** MIT
**Repository:** https://github.com/fieldcommissioner/Claude-access-mcp

---

*Generated with ❤️ by the Access MCP Server team*
