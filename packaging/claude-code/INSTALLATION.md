# Access MCP Server - Claude Code Installation Guide

**Version:** 1.1.0
**Platform:** Windows x64
**Runtime:** .NET 8.0 (bundled)

---

## Installation Methods

There are **three ways** to install the Access MCP Server in Claude Code:

1. **CLI Installation** (Recommended - Easiest)
2. **Manual Configuration** (Advanced users)
3. **Plugin-based Installation** (For plugin developers)

---

## Method 1: CLI Installation (Recommended)

### Prerequisites

- **Windows 10/11** (x64)
- **Claude Code** installed
- **Access Database Engine 2016 Redistributable** (64-bit) - [Download](https://www.microsoft.com/en-us/download/details.aspx?id=54920)

### Installation Steps

\`\`\`bash
# 1. Extract the downloaded zip file
# Extract access-mcp-server-claude-code-v1.1.0.zip to a permanent location
# Example: C:\Program Files\Access-MCP-Server\

# 2. Open terminal in the extracted directory
cd "C:\Program Files\Access-MCP-Server"

# 3. Add MCP server to Claude Code (user scope)
claude mcp add access-mcp-server --scope user

# 4. Follow the wizard:
#    - Server type: binary
#    - Command: ./access-mcp-server.exe
#    - Args: (leave empty)
#    - Env: (leave empty)

# 5. Restart Claude Code
# Close and reopen Claude Code to load the server

# 6. Verify installation
# Open Claude Code and ask: "List available MCP servers"
# You should see "access-mcp-server" in the list
\`\`\`

### Verification

Ask Claude Code to test the server:

\`\`\`
"Connect to my Access database at C:\path\to\database.accdb and list all tables"
\`\`\`

Expected response: List of tables in your database.

---

## Method 2: Manual Configuration

### Prerequisites

Same as Method 1.

### Installation Steps

1. **Extract the zip file** to a permanent location
2. **Locate Claude Code config file:** \`%APPDATA%\Claude\claude_code_config.json\`
3. **Edit the config file**:

\`\`\`json
{
  "mcpServers": {
    "access-mcp-server": {
      "command": "C:\\Program Files\\Access-MCP-Server\\access-mcp-server.exe",
      "args": [],
      "env": {}
    }
  }
}
\`\`\`

4. **Save and restart Claude Code**

---

## System Requirements

### Required

- **OS:** Windows 10/11 (x64)
- **Runtime:** .NET 8.0 (bundled)
- **Access Database Engine:** 2016 Redistributable (64-bit)

### Optional

- **Microsoft Access 2016+** - For VBA/Forms tools

---

## Available Tools

**52 tools** across 5 phases:
- Core Data Operations (15 tools)
- Schema Management (10 tools)
- VBA Code Manipulation (10 tools) - Requires Access
- Forms and Reports (8 tools) - Requires Access
- Advanced Administration (7 tools)
- Diagnostic Tools (2 tools)

---

## Troubleshooting

See full installation guide for detailed troubleshooting steps.

---

**Version:** 1.1.0 | **License:** MIT
