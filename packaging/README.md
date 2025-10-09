# Access MCP Server - Installation Guide

**Version:** 1.0.3
**Platforms:** Claude Desktop and Claude Code

This server works with **both Claude Desktop (GUI) and Claude Code (CLI)**. Choose the installation method that matches your environment.

---

## 🎯 Choose Your Platform

### For Claude Desktop (MCPB Bundle)

**Best For:** Users who prefer GUI-based installation and one-click setup

👉 **[Claude Desktop Installation Guide](claude-desktop/INSTALLATION.md)**

**Quick Summary:**
1. Download `access-mcp-server-v1.0.3.mcpb` from [GitHub Releases](https://github.com/fieldcommissioner/Claude-access-mcp/releases)
2. Open Claude Desktop → Extensions → Install from file
3. Select the `.mcpb` file
4. Restart Claude Desktop
5. Start using the 50 Access database tools!

**Installation Time:** ~5 minutes

---

### For Claude Code (CLI Configuration)

**Best For:** Developers and CLI users who prefer command-line configuration

👉 **[Claude Code Installation Guide](claude-code/INSTALLATION.md)**

**Quick Summary:**
1. Download `access-mcp-server.exe` (standalone) from [GitHub Releases](https://github.com/fieldcommissioner/Claude-access-mcp/releases)
2. Run: `claude mcp add access-mcp-server "C:/path/to/access-mcp-server.exe"`
3. Verify: `claude mcp list`
4. Start using the 50 Access database tools!

**Installation Time:** ~2 minutes

---

## 📋 System Requirements

**Same for Both Platforms:**

- **Operating System:** Windows 10/11 (64-bit) or Windows Server 2016+
- **Runtime:** [.NET 8.0 Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (or use self-contained build)
- **Database Engine:** **[Access Database Engine 2016+ (64-bit)](https://www.microsoft.com/download/details.aspx?id=54920)** ⚠️ REQUIRED

**Optional (for VBA and Forms/Reports tools):**
- Microsoft Access 2016+ (for VBA code manipulation and Forms/Reports automation)

---

## 🔍 What's the Difference?

| Feature | Claude Desktop | Claude Code |
|---------|----------------|-------------|
| **Installation Method** | One-click MCPB bundle | CLI configuration |
| **Configuration** | GUI Extensions panel | `.mcp.json` file or CLI |
| **User Interface** | Desktop application | Terminal/CLI |
| **Use Case** | End users, GUI preference | Developers, CLI workflows |
| **Transport Protocol** | stdio | stdio |
| **Available Tools** | All 50 tools | All 50 tools |
| **Functionality** | Identical | Identical |
| **Performance** | Same | Same |

**Bottom Line:** Same server, same tools, same functionality. The only difference is how you install and configure it.

---

## 🚀 Available Tools

Both platforms provide **50 comprehensive tools**:

### Phase 1: Core Data Operations (15 tools)
- Connection Management (4 tools)
- Schema Discovery (6 tools)
- Data Operations (5 tools)

### Phase 2: Schema Management (10 tools)
- Table Operations (4 tools)
- Relationship Management (3 tools)
- Index Management (3 tools)

### Phase 3: VBA Code Manipulation (10 tools)
- Module Operations (4 tools)
- VBA Import/Export (2 tools)
- VBA Reference & Compilation (4 tools)

### Phase 4: Forms and Reports (8 tools)
- Forms Management (4 tools)
- Reports Management (4 tools)

### Phase 5: Advanced Database Administration (7 tools)
- Database Maintenance (3 tools)
- Database Management (4 tools)

**See complete tool reference:** [docs/reference/TOOLS_REFERENCE.md](../docs/reference/TOOLS_REFERENCE.md)

---

## 📖 Documentation

### Getting Started
- **[User Guide](../docs/user/USER_GUIDE.md)** - Complete usage guide for end users
- **[Tutorial](../docs/user/TUTORIAL.md)** - Hands-on 30-45 minute walkthrough
- **[FAQ](../docs/user/FAQ.md)** - Frequently asked questions

### Reference
- **[Tools Reference](../docs/reference/TOOLS_REFERENCE.md)** - Complete reference for all 50 tools
- **[API Reference](../docs/developer/API_REFERENCE.md)** - Developer API documentation

### Installation Guides
- **[Claude Desktop Installation](claude-desktop/INSTALLATION.md)** - MCPB bundle installation
- **[Claude Code Installation](claude-code/INSTALLATION.md)** - CLI configuration

---

## ⚠️ Important Notes

### Access Database Engine Required

The **Access Database Engine (ACE)** is **required** for this server to function. Without it, all database operations will fail.

- **Minimum Version:** ACE 2016 (recommended for best compatibility)
- **Architecture:** Must be 64-bit to match the server
- **Download:** [Microsoft Access Database Engine 2016 Redistributable](https://www.microsoft.com/download/details.aspx?id=54920)

**The server will check for ACE on startup and provide clear error messages if missing or outdated.**

### VBA Operations Require Microsoft Access

Tools that manipulate VBA code, forms, or reports require **Microsoft Access 2016+** to be installed:

**Requires Access:**
- All 10 VBA tools
- All 8 Forms/Reports tools
- Some admin tools (compact, analyze)

**Works Without Access:**
- All 15 Core Data Operations
- All 10 Schema Management tools
- Basic admin tools (backup, properties, system tables)

---

## ⚠️ Known Issues

**Version 1.0.3 Status:** **93% Compatibility** (42/45 tested tools working)

Three tools have known issues with workarounds:

1. **`analyze_database`** and **`get_object_dependencies`** - Use individual schema tools instead (`get_tables`, `get_relationships`, etc.)
2. **`create_table`** - Use raw SQL with `execute_update` instead
3. **`query_system_tables`** - Use standard schema discovery tools instead

**Fixes planned for v1.0.4 and v1.1.0**

See [Compatibility Test Report](../docs/project/CLAUDE_CODE_COMPATIBILITY_TEST_REPORT.md) for full details and workarounds.

---

## 🆘 Getting Help

**Choose your installation guide above, then:**

- If installation fails, see the **Troubleshooting** section in your guide
- If you have questions, check the **[FAQ](../docs/user/FAQ.md)**
- For usage help, see the **[User Guide](../docs/user/USER_GUIDE.md)**
- For issues, open a [GitHub Issue](https://github.com/fieldcommissioner/Claude-access-mcp/issues)

---

## 🔄 Version History

**v1.0.3** (2025-10-09)
- ✅ Added Claude Code installation support
- ✅ Created separate installation guides for both platforms
- ✅ Updated documentation for dual platform support
- ✅ Comprehensive compatibility testing (93% - 42/45 tools passing)
- ✅ Documented 3 known bugs with workarounds
- All 50 tools work identically on both platforms

**v1.0.2** (2025-10-09)
- Fixed ADOX schema caching issues
- Resolved test edge cases
- 98.2% test pass rate (492/501)

**v1.0.1** (2025-10-09)
- Fixed critical ILogger parameter bug
- Added VBA test documentation

**v1.0.0** (2025-10-08)
- Initial release with all 50 tools
- All 5 phases complete

---

**Last Updated:** 2025-10-09
**Version:** 1.0.3
**Supported Platforms:** Claude Desktop, Claude Code
