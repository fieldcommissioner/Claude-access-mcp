# MCPB Packaging Guide

**Access MCP Server - Claude Desktop Distribution**

Version 1.0.1 | Last Updated: 2025-10-09

## Overview

This document describes the MCPB (MCP Bundle) packaging infrastructure for distributing Access MCP Server as a one-click installable package for Claude Desktop.

## What is MCPB?

MCPB files (.mcpb) are Desktop Extensions that bundle an entire MCP server—including all dependencies—into a single installable package. They are zip archives containing:

- Complete server implementation (self-contained .NET runtime + dependencies)
- `manifest.json` describing the server and its capabilities
- User documentation
- Optional assets (icon, etc.)

## Package Details

**File:** `access-mcp-server-1.0.1.mcpb`
**Size:** 35.8 MB (compressed), 79.5 MB (unpacked)
**Total Files:** 231
**Format:** ZIP archive with MCPB manifest

### Contents

- **manifest.json** - MCPB metadata and configuration
- **README.md** - User-facing installation and usage guide
- **server/** - Self-contained .NET 8.0 build
  - `access-mcp-server.exe` - Main executable
  - .NET 8.0 runtime libraries (~227 DLLs)
  - MCP SDK and dependencies
  - Configuration files
- **scripts/** - Build and packaging automation

## Build Infrastructure

### Directory Structure

```
packaging/
├── manifest.json           # MCPB manifest (version 0.2)
├── README.md              # User-facing documentation
├── scripts/
│   ├── build.ps1         # Build automation (publish self-contained)
│   └── pack.ps1          # MCPB packaging automation
└── server/               # Published output (auto-generated)
    ├── access-mcp-server.exe
    ├── *.dll (227 files)
    └── appsettings.json
```

### Manifest Schema (v0.2)

```json
{
  "manifest_version": "0.2",
  "name": "access-mcp-server",
  "display_name": "Microsoft Access MCP Server",
  "version": "1.0.0",
  "description": "...",
  "long_description": "...",
  "author": { ... },
  "license": "MIT",
  "keywords": [...],
  "server": {
    "type": "binary",
    "entry_point": "server/access-mcp-server.exe",
    "mcp_config": {
      "command": "${__dirname}/server/access-mcp-server.exe",
      "args": [],
      "env": {}
    }
  },
  "user_config": { ... }
}
```

### Build Configuration

**.csproj Settings:**

```xml
<PropertyGroup>
  <SelfContained>true</SelfContained>
  <PublishSingleFile>false</PublishSingleFile>
  <PublishReadyToRun>true</PublishReadyToRun>
  <PublishTrimmed>false</PublishTrimmed>
  <IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>
</PropertyGroup>
```

**Rationale:**
- `SelfContained=true` - Bundles .NET runtime (no external dependencies)
- `PublishSingleFile=false` - Multiple files (better compatibility)
- `PublishReadyToRun=true` - AOT compilation for faster startup
- `PublishTrimmed=false` - Keep all assemblies (avoid COM Interop issues)

## Build Process

### Prerequisites

1. **MCPB CLI:**
   ```bash
   npm install -g @anthropic-ai/mcpb
   ```

2. **.NET 8.0 SDK:**
   - Required for building the project

### Building the Bundle

**Step 1: Build and publish server**

```powershell
.\packaging\scripts\build.ps1
```

This script:
- Cleans previous builds
- Restores NuGet packages
- Builds in Release configuration
- Publishes self-contained to `packaging/server/`
- Verifies output (~79 MB, 227 files)

**Step 2: Create MCPB bundle**

```powershell
.\packaging\scripts\pack.ps1
```

This script:
- Validates prerequisites (MCPB CLI, server build)
- Updates manifest version
- Runs `mcpb pack` to create bundle
- Outputs to `dist/access-mcp-server-v1.0.0.mcpb`
- Displays installation instructions

### One-Command Build

To build and package in one step:

```powershell
.\packaging\scripts\build.ps1 && .\packaging\scripts\pack.ps1
```

## Installation

### For End Users

1. **Download** the `.mcpb` file from [GitHub Releases](https://github.com/fieldcommissioner/Claude-access-mcp/releases)

2. **Install in Claude Desktop:**
   - Open Claude Desktop
   - Go to Settings > Developer > MCP Servers
   - Click "Install from file"
   - Select the downloaded `.mcpb` file
   - Wait for installation to complete
   - Restart Claude Desktop

3. **Verify:**
   - The Access MCP Server should appear in MCP servers list
   - All 50 tools should be available
   - No configuration required (stdio transport auto-configured)

### System Requirements

**Required:**
- Windows 10/11 (64-bit) or Windows Server 2016+
- Access Database Engine 2016 Redistributable (64-bit)
- Claude Desktop

**Optional:**
- Microsoft Access (for VBA, forms/reports automation)

## Distribution

### GitHub Releases

The recommended distribution method is GitHub Releases:

1. Create a new release tag (e.g., `v1.0.0`)
2. Upload `access-mcp-server-v1.0.0.mcpb` as a release asset
3. Include release notes describing features and system requirements
4. Link to installation guide

### Direct Distribution

Alternatively, the `.mcpb` file can be distributed via:
- Direct download from web server
- Internal package repository
- Email/shared drive (for enterprise)

## Technical Details

### Self-Contained Deployment

The bundle uses .NET 8.0 self-contained deployment:

**Advantages:**
- No .NET runtime installation required
- Version isolation (no conflicts with other .NET apps)
- Predictable behavior across systems

**Trade-offs:**
- Larger bundle size (~36 MB vs ~50 KB framework-dependent)
- Includes full .NET runtime

### Binary vs Framework-Dependent

| Aspect | Self-Contained (Current) | Framework-Dependent |
|--------|--------------------------|---------------------|
| Bundle Size | 35.8 MB | ~5-10 MB |
| Prerequisites | None (.NET bundled) | .NET 8.0 Runtime required |
| User Experience | One-click install | Must install .NET first |
| Deployment | Single artifact | Smaller but requires setup |

**Decision:** Self-contained for best user experience.

### COM Interop Considerations

The server uses COM Interop for:
- **ADOX** - Schema management (Phase 2)
- **DAO** - Database compacting (Phase 5)
- **Access Automation** - VBA/Forms manipulation (Phases 3-4)

**Build Settings:**
- `PublishTrimmed=false` - Prevents trimming of reflection-based COM code
- Dynamic invocation via `Type.GetTypeFromProgID` - No PIA dependencies

**Runtime Requirements:**
- Access Database Engine must be installed on target system
- Microsoft Access optional (for Phases 3-4 only)

## Versioning

### Semantic Versioning

The bundle follows SemVer:
- **Major.Minor.Patch** (e.g., 1.0.0)
- Synchronized with .csproj version

### Update Strategy

For new releases:

1. Update version in `src/MS.Access.MCP.Server/MS.Access.MCP.Server.csproj`:
   ```xml
   <Version>1.1.0</Version>
   ```

2. Run build and pack scripts:
   ```powershell
   .\packaging\scripts\build.ps1
   .\packaging\scripts\pack.ps1 -Version "1.1.0"
   ```

3. Bundle will be created as `access-mcp-server-v1.1.0.mcpb`

## Testing

### Local Testing

Before distribution, test the bundle:

1. **Generate bundle** (as described above)

2. **Install in Claude Desktop:**
   - Use "Install from file" feature
   - Select generated `.mcpb` file

3. **Verify functionality:**
   - Server appears in MCP servers list
   - Connect to test database
   - Run representative tools from each phase
   - Check error handling

4. **Test prerequisites:**
   - Verify Access Database Engine detection
   - Test without Access (VBA/Forms should fail gracefully)

### Integration Testing

Test scenarios:
- Fresh Windows 10/11 install (no .NET)
- System with Access Database Engine only
- System with Microsoft Access installed
- Various Access database formats (.accdb, .mdb)

## Troubleshooting

### Build Issues

**Error: "dotnet publish failed"**
- Ensure .NET 8.0 SDK is installed
- Check project builds with `dotnet build`
- Verify no syntax errors in .csproj

**Error: "MCPB CLI not found"**
- Install: `npm install -g @anthropic-ai/mcpb`
- Verify: `mcpb --version`

### Packaging Issues

**Error: "Manifest version mismatch"**
- Manifest must use version 0.2
- Check `manifest_version` field in manifest.json

**Error: "Server directory not found"**
- Run `build.ps1` before `pack.ps1`
- Check `packaging/server/` exists

### Installation Issues

**Bundle won't install in Claude Desktop**
- Verify `.mcpb` file is not corrupted (check file size ~36 MB)
- Check Claude Desktop version (must support MCPB)
- Review Claude Desktop logs for errors

**Server doesn't start**
- Verify Windows 10/11 x64
- Check Access Database Engine is installed
- Review server logs in Claude Desktop

## Future Enhancements

### Planned Improvements

1. **Automated CI/CD:**
   - GitHub Actions workflow for automated builds
   - Automatic release creation on version tags
   - Build matrix for different configurations

2. **Dual Distribution:**
   - Self-contained bundle (current)
   - Framework-dependent bundle (smaller, requires .NET)

3. **Icon Asset:**
   - Custom icon for better branding
   - Include in bundle (icon.png)

4. **Update Mechanism:**
   - Check for updates functionality
   - Auto-update capability
   - Version migration scripts

5. **Package Registry:**
   - Submit to MCP package registry (if available)
   - Enable discovery via Claude Desktop UI

## References

- **MCPB Specification:** https://github.com/anthropics/mcpb
- **MCP Protocol:** https://modelcontextprotocol.io
- **.NET Publishing:** https://learn.microsoft.com/en-us/dotnet/core/deploying/
- **Project Roadmap:** [ROADMAP.md](../ROADMAP.md)

---

**Last Updated:** 2025-10-08
**Version:** 1.0.0
**Status:** Production Ready
