# Access MCP Server - Frequently Asked Questions (FAQ)

**Version:** 1.0.2
**Last Updated:** 2025-10-09

---

## Table of Contents

- [Installation & Setup](#installation--setup)
- [Compatibility](#compatibility)
- [Usage & Features](#usage--features)
- [Troubleshooting](#troubleshooting)
- [Security & Safety](#security--safety)
- [Performance](#performance)
- [Advanced Topics](#advanced-topics)

---

## Installation & Setup

### Q: Do I need Microsoft Access installed to use Access MCP Server?

**A:** No, for most operations. The Access Database Engine is sufficient for:
- Connecting to databases
- Querying data (SELECT)
- Modifying data (INSERT, UPDATE, DELETE)
- Creating and modifying tables
- Managing relationships and indexes

You **do** need Microsoft Access installed for:
- VBA code manipulation (Phase 3 tools)
- Forms and reports automation (Phase 4 tools)
- Some advanced database administration tasks

### Q: Which version of the Access Database Engine do I need?

**A:** We recommend **Access Database Engine 2016 or later (64-bit)** for full compatibility.

**Compatibility:**
- ✅ ACE 2016/2019/365: Full support, all database formats
- ⚠️ ACE 2010-2013: Limited support, some newer databases may fail
- ❌ ACE 2007 or earlier: Not recommended

### Q: Can I install this on a Mac or Linux?

**A:** No. Access MCP Server is Windows-only because:
- Microsoft Access databases require the Access Database Engine (Windows-only)
- VBA and Forms/Reports require Access COM automation (Windows-only)
- The .NET implementation uses Windows-specific libraries

### Q: How do I know if the installation was successful?

**A:** After installation:
1. Open Claude Desktop
2. Ask: "Are you connected to the Access MCP Server?"
3. Claude should confirm connection and list available tools

You can also check:
- Settings → Developer → MCP Servers
- Look for "access-mcp-server" with "Connected" status

### Q: The installation failed. What should I do?

**A:** Try these steps:
1. Make sure you have the 64-bit Access Database Engine installed
2. Restart Claude Desktop completely (File → Exit, then reopen)
3. Check Claude Desktop logs: `%APPDATA%\Claude\logs`
4. Try manual installation (see [packaging/README.md](../packaging/README.md))
5. Report the issue on [GitHub](https://github.com/fieldcommissioner/Claude-access-mcp/issues)

---

## Compatibility

### Q: What database formats are supported?

**A:** All Microsoft Access formats:
- ✅ `.accdb` (Access 2007-2019/365)
- ✅ `.mdb` (Access 97-2003)

Both formats are fully supported for all operations.

### Q: Can I work with SQL Server databases?

**A:** No. Access MCP Server is specifically designed for Microsoft Access databases. For SQL Server, you would need a different MCP server.

### Q: Can I work with password-protected databases?

**A:** Not currently. Password-protected Access databases are not supported in v1.0.2. This feature may be added in a future release.

### Q: My database says "requires a newer version of Access" - what does this mean?

**A:** Your database was created with a newer version of Access than your installed Access Database Engine supports.

**Solutions:**
1. **Upgrade your Access Database Engine** to 2016 or later
2. **Or** open the database in Access and save it in an older format

The server automatically detects version compatibility and will provide clear error messages.

### Q: Can I use this with Access web apps or SharePoint?

**A:** No. This server works with local Access database files (.accdb/.mdb) only. Web apps and SharePoint lists are not supported.

---

## Usage & Features

### Q: How many databases can I connect to at once?

**A:** Multiple! You can connect to several databases simultaneously. Each connection gets a unique key. Ask Claude to "list all active database connections" to see them.

### Q: Can Claude write SQL queries for me?

**A:** Yes! You don't need to know SQL. Just describe what you want in natural language, and Claude will generate and execute the appropriate SQL queries.

Example:
```
Show me customers from California who placed orders in 2024
```

Claude handles the SQL behind the scenes.

### Q: What's the difference between the 50 tools?

**A:** Tools are organized into 5 phases:

1. **Phase 1 (15 tools):** Core data operations - connecting, querying, basic CRUD
2. **Phase 2 (10 tools):** Schema management - creating/modifying tables, relationships, indexes
3. **Phase 3 (10 tools):** VBA manipulation - reading/writing Visual Basic code
4. **Phase 4 (8 tools):** Forms & reports - inspecting and exporting UI objects
5. **Phase 5 (7 tools):** Database administration - backup, compact, analyze, split

See [TOOLS_REFERENCE.md](TOOLS_REFERENCE.md) for complete details.

### Q: Can I undo changes made to my database?

**A:** Not automatically. Access databases don't have built-in undo. **Best practices:**

1. **Always backup first:**
   ```
   Create a backup before we make changes
   ```

2. **Use transactions for multiple operations:**
   ```
   Do these changes as a transaction so we can roll back if needed
   ```

3. **Test on a copy:**
   - Make a copy of your database
   - Test changes on the copy
   - Apply to original once verified

### Q: How do I see what SQL Claude is running?

**A:** Ask Claude:
```
Show me the SQL query you're about to run
```

Or after executing:
```
What SQL did you just execute?
```

Claude can explain the queries being generated.

### Q: Can I schedule automated tasks?

**A:** Not directly through the MCP server. However, you could:
- Use Windows Task Scheduler to run Claude Desktop with specific prompts
- Use the server programmatically (requires development knowledge)
- Manually run maintenance tasks periodically

---

## Troubleshooting

### Q: "Access Database Engine not found" error

**A:** The Access Database Engine is not installed or not detectable.

**Fix:**
1. Download from: https://www.microsoft.com/download/details.aspx?id=54920
2. Install the **64-bit version**
3. Restart Claude Desktop
4. Try connecting again

### Q: "Can't open database - file is locked" error

**A:** The database file is already open somewhere else.

**Fix:**
1. Close Microsoft Access if it's open with this database
2. Close any other programs using the database
3. Check for `.laccdb` or `.ldb` lock files next to your database - delete them if present
4. Restart your computer if the lock persists

### Q: Connection keeps dropping

**A:** Several possible causes:

**Network databases:**
- Check network connectivity
- Ensure network drive is mapped and accessible
- Use local databases when possible for stability

**Database issues:**
- Database file may be corrupted - try compact & repair
- Database may be too large - consider splitting it

**Server issues:**
- Restart Claude Desktop
- Check Claude Desktop logs for errors

### Q: VBA tools say "access denied"

**A:** VBA project access is not enabled.

**Fix:**
1. Open Microsoft Access
2. File → Options → Trust Center → Trust Center Settings
3. Macro Settings → Enable "Trust access to the VBA project object model"
4. Click OK

**Security warning:** Only enable this on development machines. See [ENABLING_VBA_TESTS.md](ENABLING_VBA_TESTS.md) for details.

### Q: Operations are very slow

**A:** Several factors affect performance:

**Database factors:**
- Large databases take longer
- Databases on network drives are slower
- Fragmented databases need compacting

**Query factors:**
- Complex queries take longer
- Missing indexes slow down searches
- Large result sets take time to transfer

**Improvements:**
```
Compact my database to improve performance
Create an index on [frequently-searched-column]
```

### Q: "Permission denied" error

**A:** You don't have write permissions to the database file.

**Fix:**
1. Check file properties - ensure you have write access
2. If on a network drive, check network permissions
3. Run Claude Desktop as administrator (not recommended as standard practice)
4. Move database to a folder where you have full permissions

---

## Security & Safety

### Q: Is it safe to let Claude access my database?

**A:** Yes, with normal precautions:

**What the server can do:**
- Read and modify data in connected databases
- Create and modify database structure
- Execute any SQL you approve through Claude

**What the server cannot do:**
- Access databases you haven't explicitly connected to
- Run operations without your approval (via Claude)
- Access other files on your computer
- Connect to remote databases without credentials

**Best practices:**
1. Always backup before significant changes
2. Use on copies of production databases when testing
3. Review changes before confirming deletions
4. Disconnect when not in use

### Q: Does the server send my data to Anthropic?

**A:** Claude processes your requests through Anthropic's servers, so database **queries and results** pass through Anthropic's systems following their [privacy policy](https://www.anthropic.com/privacy).

**The MCP server itself:**
- Runs locally on your computer
- Only accesses databases you explicitly connect to
- Doesn't send data anywhere except to Claude (via the MCP protocol)

**For sensitive data:**
- Use on non-production copies
- Avoid querying highly sensitive information
- Review Anthropic's data policies

### Q: Can someone else access my database through this?

**A:** No. The MCP server:
- Only runs on your local computer
- Only you can use it through your Claude Desktop
- No remote access or network exposure
- No web interface or API endpoints

### Q: What if I accidentally delete important data?

**A:** Unfortunately, Access doesn't have transaction logs for recovery. **Prevention is key:**

1. **Always backup:** Before any delete operations
2. **Preview first:** Ask Claude "what would be deleted?" before confirming
3. **Use WHERE clauses carefully:** Be specific about what to delete
4. **Test on copies:** Practice on a database copy first

If data is lost:
- Restore from your backup
- Check if you have shadow copies (Windows Previous Versions)
- Consider data recovery tools (may not work with Access)

---

## Performance

### Q: How fast is the server?

**A:** Typical performance:

- **Connection:** < 1 second
- **Simple queries:** 100-500ms
- **Complex queries:** 1-5 seconds
- **Schema modifications:** 500ms - 2 seconds
- **Large operations:** Depends on data size

**Factors:**
- Database size and complexity
- Network vs local database
- Available system resources
- Query complexity

### Q: Can I work with large databases (>2GB)?

**A:** Yes, but with considerations:

**Access limitations:**
- Maximum file size: 2GB
- If your database is approaching 2GB, consider splitting it

**Server performance:**
- Large databases work fine
- Operations may take longer
- Network databases especially affected

**Recommendations:**
- Keep databases compacted
- Create appropriate indexes
- Split into frontend/backend if needed

### Q: How many records can I query at once?

**A:** The server has no hard limit, but practical limits exist:

**Recommended:**
- Query result sets: < 10,000 records for display
- Use LIMIT/TOP clauses for large tables
- Use COUNT for totals instead of fetching all records

**Example:**
```
Show me the first 100 customers
How many total customers are there?
```

Instead of:
```
Show me all customers  (might be 100,000+ records!)
```

---

## Advanced Topics

### Q: Can I use this in my own applications?

**A:** The MCP server is designed for use with Claude Desktop, but:

**Possible uses:**
- Any MCP-compatible client can connect
- Could be used programmatically with MCP SDK
- Could be extended with additional tools

**License:** MIT License - see [LICENSE](../LICENSE) for terms

### Q: Can I contribute new features?

**A:** Yes! Contributions are welcome. See [CONTRIBUTING.md](../CONTRIBUTING.md) for:
- How to set up development environment
- Coding standards and guidelines
- Pull request process
- Feature request procedures

### Q: How do I package this for distribution to my team?

**A:** See [docs/MCPB_PACKAGING.md](MCPB_PACKAGING.md) for creating `.mcpb` bundles.

**For team deployment:**
1. Create a custom `.mcpb` bundle
2. Distribute to team members
3. Each installs in their Claude Desktop
4. Consider creating shared documentation for your specific use cases

### Q: Can I customize the tools?

**A:** Yes, if you're comfortable with C# and .NET development:

1. Clone the repository
2. Modify the tool implementations
3. Build your custom version
4. Package and distribute

See [.claude/project specification.md](../.claude/project%20specification.md) for architecture details.

### Q: Will this work with Access Runtime?

**A:** Yes, for most operations. Access Runtime provides the database engine needed for core operations.

**Limitations with Runtime:**
- No UI for design changes (but tools work)
- Some VBA restrictions may apply
- Forms/Reports tools may have limitations

### Q: Can I use this on a Windows Server?

**A:** Yes, Access MCP Server works on:
- Windows Server 2016 or later
- Requires Desktop Experience (GUI)
- Same prerequisites as Windows 10/11

**Not supported:**
- Windows Server Core (no GUI)
- Remote Desktop sessions may have limitations

### Q: What's the roadmap for future features?

**A:** See [ROADMAP.md](../ROADMAP.md) for:
- Current project status
- Planned features
- Technical debt
- Community requests

**Potential future features:**
- Password-protected database support
- Export to other formats (Excel, CSV)
- Advanced reporting capabilities
- Performance monitoring tools

---

## Still Have Questions?

### Documentation

- **[User Guide](USER_GUIDE.md)** - Complete usage guide
- **[Tutorial](TUTORIAL.md)** - Hands-on walkthrough
- **[Tools Reference](TOOLS_REFERENCE.md)** - All 50 tools documented
- **[Navigation Guide](NAVIGATION.md)** - Find any documentation quickly

### Support

- **[GitHub Issues](https://github.com/fieldcommissioner/Claude-access-mcp/issues)** - Report bugs, request features
- **[Bug Remediation Plan](BUG_REMEDIATION_PLAN.md)** - Known issues and fixes

### Community

- GitHub Discussions *(coming soon)*
- Share your use cases and examples
- Help other users

---

**Have a question not answered here?**

Open an issue on GitHub and tag it with "question" - we'll add it to this FAQ!

---

**Last Updated:** 2025-10-09
**Version:** 1.0.2
**Questions Answered:** 50+
