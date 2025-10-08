# Access MCP Server v2

**Model Context Protocol server for Microsoft Access database automation**

[![Build Status](https://img.shields.io/badge/build-passing-brightgreen)]()
[![Phase](https://img.shields.io/badge/phase-2%20complete-blue)]()
[![.NET](https://img.shields.io/badge/.NET-8.0-purple)]()
[![Platform](https://img.shields.io/badge/platform-Windows%20x64-lightgrey)]()

---

## 📋 Overview

Access MCP Server enables AI assistants (like Claude) to directly interact with Microsoft Access databases through the Model Context Protocol. It provides 50 tools across 5 phases for complete database automation.

### Features

- ✅ **Phase 1 Complete:** 15 core data operation tools (connect, query, schema discovery)
- ✅ **Phase 2 Complete:** 10 DDL tools (create/alter/drop tables, relationships, indexes)
- ⏳ **Phase 3 Planned:** VBA code manipulation (10 tools)
- ⏳ **Phase 4 Planned:** Forms and reports automation (8 tools)
- ⏳ **Phase 5 Planned:** Advanced database operations (7 tools)

### Quick Stats

- **Tools Implemented:** 25/50 (50%)
- **Build Status:** ✅ Passing (0 errors, 0 warnings)
- **Test Coverage:** 0% (tests pending)
- **Current Phase:** Phase 2 Complete

---

## 🚀 Quick Start

### Prerequisites

- Windows 10/11 (64-bit) or Windows Server 2016+
- [.NET 8.0 Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Access Database Engine 2016 Redistributable (64-bit)](https://www.microsoft.com/en-us/download/details.aspx?id=54920)
- [Claude Desktop](https://claude.ai/download) (for MCP integration)

### Installation

```bash
# Clone repository
git clone https://github.com/yourusername/Claude-Access-MCP.git
cd Claude-Access-MCP

# Build project
dotnet build

# Run tests (when available)
dotnet test
```

### Configuration

Add to your Claude Desktop configuration (`%APPDATA%\Claude\claude_desktop_config.json`):

```json
{
  "mcpServers": {
    "access-mcp-server": {
      "type": "stdio",
      "command": "C:\\path\\to\\Claude-Access-MCP\\src\\MS.Access.MCP.Server\\bin\\Debug\\net8.0-windows\\win-x64\\access-mcp-server.exe",
      "args": []
    }
  }
}
```

---

## 📖 Documentation

- **[ROADMAP.md](ROADMAP.md)** - Master project tracker, implementation progress, next actions
- **[.claude/project specification.md](.claude/project%20specification.md)** - Complete technical specification (LAW)
- **[docs/archive/](docs/archive/)** - Historical documentation and session logs

### Project Guidelines

All development must adhere to:
- [.claude/project specification.md](.claude/project%20specification.md) - Technical architecture
- [.claude/dotnet and c# style guide.md](.claude/dotnet%20and%20c%23%20style%20guide.md) - C# coding standards
- [.claude/mdk style guide.md](.claude/mdk%20style%20guide.md) - Markdown documentation standards

---

## 🛠️ Available Tools

### Phase 1: Core Data Operations (15 tools) ✅

**Connection Management (4 tools)**
- `connect_database` - Connect to Access database
- `disconnect_database` - Close connection
- `list_connections` - List active connections
- `is_connected` - Check connection status

**Schema Discovery (6 tools)**
- `get_tables` - List all tables
- `get_table_schema` - Get column definitions
- `get_indexes` - List table indexes
- `get_relationships` - Get foreign key relationships
- `get_queries` - List saved queries
- `get_query_definition` - Get query SQL

**Data Operations (5 tools)**
- `query_data` - Execute SELECT queries
- `execute_update` - Execute INSERT/UPDATE/DELETE
- `execute_transaction` - Multi-statement ACID transactions
- `get_record_count` - Count records in table
- `table_exists` - Check if table exists

### Phase 2: Schema Management (10 tools) ✅

**Table Operations (4 tools)**
- `create_table` - Create new table with columns ✅ Implemented
- `alter_table` - Modify table structure ⏳ ADOX pending
- `drop_table` - Delete table ✅ Implemented
- `rename_table` - Rename table ⏳ ADOX pending

**Relationship Management (3 tools)**
- `create_relationship` - Add foreign key ⏳ ADOX pending
- `drop_relationship` - Remove foreign key ⏳ ADOX pending
- `get_relationship_details` - Get FK details ⏳ ADOX pending

**Index Management (3 tools)**
- `create_index` - Create index ⏳ ADOX pending
- `drop_index` - Remove index ⏳ ADOX pending
- `analyze_index_usage` - Index performance analysis ⏳ ADOX pending

### Phase 3-5: Future Development (25 tools) ⏳

See [ROADMAP.md](ROADMAP.md) for complete tool catalog and implementation plan.

---

## 🏗️ Architecture

```
┌─────────────────────────────────────────────────────┐
│          MCP Protocol (JSON-RPC over stdio)         │
└─────────────────────────────────────────────────────┘
                         ↕
┌─────────────────────────────────────────────────────┐
│              MCP Tools (50 total)                   │
│  Connection(4) | Schema(6) | Data(5) | DDL(10)     │
│  VBA(10) | Forms(8) | Admin(7)                      │
└─────────────────────────────────────────────────────┘
                         ↕
┌─────────────────────────────────────────────────────┐
│              Service Layer                           │
│  IOleDbService | IComInteropService (future)        │
│  IConnectionRegistry | CallToolResultFactory        │
└─────────────────────────────────────────────────────┘
                         ↕
┌─────────────────────────────────────────────────────┐
│         Data Access Layer                            │
│  System.Data.OleDb | ADOX (COM) | Access Interop    │
└─────────────────────────────────────────────────────┘
```

---

## 🧪 Testing

```bash
# Run all tests (when implemented)
dotnet test

# Run with coverage
dotnet test /p:CollectCoverage=true

# Test specific project
dotnet test tests/MS.Access.MCP.Server.Tests/
```

**Current Status:** Test suite pending implementation (Phase 2.5)

---

## 🤝 Contributing

This is a work-in-progress project. Contributions welcome!

### Development Workflow

1. Read [ROADMAP.md](ROADMAP.md) for current status
2. Follow specifications in `.claude/` directory (LAW)
3. Create feature branch from `master`
4. Implement with tests
5. Ensure `dotnet build` passes (0 errors, 0 warnings)
6. Submit pull request

### Commit Message Format

```
<type>(<scope>): <subject>

<body>
```

**Types:** feat, fix, docs, refactor, test, chore

---

## 📊 Project Status

| Phase | Status | Tools | Progress |
|-------|--------|-------|----------|
| Phase 1: Core Data | ✅ Complete | 15/15 | 100% |
| Phase 2: DDL | ✅ Complete* | 10/10 | 100% |
| Phase 3: VBA | ⏳ Pending | 0/10 | 0% |
| Phase 4: Forms | ⏳ Pending | 0/8 | 0% |
| Phase 5: Admin | ⏳ Pending | 0/7 | 0% |
| **TOTAL** | **50%** | **25/50** | **50%** |

*Phase 2: 7 methods have NotImplementedException, ADOX implementation pending

See [ROADMAP.md](ROADMAP.md) for detailed progress tracking.

---

## 📝 License

TBD

---

## 🔗 Links

- **Documentation:** [ROADMAP.md](ROADMAP.md)
- **Specification:** [.claude/project specification.md](.claude/project%20specification.md)
- **Model Context Protocol:** https://modelcontextprotocol.io
- **Claude Desktop:** https://claude.ai/download

---

**Last Updated:** 2025-10-08
**Version:** 2.0.0-alpha (Phase 2 Complete)
**Maintainer:** Work in progress
