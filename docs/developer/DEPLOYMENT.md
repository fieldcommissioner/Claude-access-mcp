# Access MCP Server - Deployment Guide

**Version:** 1.0.2
**Last Updated:** 2025-10-09
**Audience:** Developers, System Administrators

---

## Overview

This guide covers production deployment of the Access MCP Server for organizational use, including packaging, distribution, configuration management, security considerations, and monitoring.

## Table of Contents

1. [Deployment Options](#deployment-options)
2. [Building for Production](#building-for-production)
3. [MCPB Packaging](#mcpb-packaging)
4. [Distribution Methods](#distribution-methods)
5. [Configuration Management](#configuration-management)
6. [Security Considerations](#security-considerations)
7. [Monitoring and Logging](#monitoring-and-logging)
8. [Backup and Recovery](#backup-and-recovery)
9. [Troubleshooting Deployment](#troubleshooting-deployment)

---

## Deployment Options

### Option 1: MCPB Bundle Distribution (Recommended)

**Best for:**
- End-user deployment
- Claude Desktop integration
- Simple installation

**Pros:**
- One-click installation
- Automatic registration in Claude Desktop
- Version management built-in

**Cons:**
- Requires Claude Desktop
- Windows-only
- Limited customization

### Option 2: Direct Binary Distribution

**Best for:**
- Advanced users
- Custom MCP clients
- Automation scenarios

**Pros:**
- Works with any MCP client
- Highly customizable
- Can be automated

**Cons:**
- Manual configuration required
- More complex setup
- User must understand MCP protocol

### Option 3: Source Distribution

**Best for:**
- Developers
- Custom modifications
- Internal customization

**Pros:**
- Full control
- Can modify source
- Can add features

**Cons:**
- Requires build environment
- Must maintain builds
- More complex deployment

---

## Building for Production

### Prerequisites

- .NET 8.0 SDK (x64)
- Windows 10/11 or Windows Server 2016+
- Git (for source checkout)
- PowerShell 5.1+

### Release Build Steps

1. **Clean the environment:**
   ```powershell
   .\scripts\maintenance\clean-build.ps1 -All
   ```

2. **Build Release configuration:**
   ```powershell
   .\scripts\mcp-build.ps1 -Configuration Release -Clean
   ```

3. **Run full test suite:**
   ```powershell
   .\scripts\mcp-test.ps1 -Configuration Release
   ```

4. **Validate MCP protocol:**
   ```powershell
   .\scripts\validate-mcp.ps1 -Configuration Release
   ```

5. **Verify binary:**
   ```powershell
   $binary = "src\MS.Access.MCP.Server\bin\Release\net8.0-windows\win-x64\access-mcp-server.exe"
   Test-Path $binary  # Should return True
   & $binary --version
   ```

### Build Output Location

```
src/MS.Access.MCP.Server/bin/Release/net8.0-windows/win-x64/
├── access-mcp-server.exe           # Main executable
├── access-mcp-server.dll           # Application DLL
├── access-mcp-server.deps.json     # Dependency manifest
├── access-mcp-server.runtimeconfig.json
├── appsettings.json                # Configuration
├── ModelContextProtocol.Server.dll # MCP SDK
├── System.Data.OleDb.dll           # OleDb provider
└── [other dependencies...]
```

### Build Configurations

**Debug vs Release:**

| Aspect | Debug | Release |
|--------|-------|---------|
| Optimizations | Off | On |
| Debug symbols | Included | Optional |
| Size | Larger | Smaller |
| Performance | Slower | Faster |
| Logging | Verbose | Minimal |
| Use for | Development | Production |

---

## MCPB Packaging

### Creating an MCPB Bundle

See [MCPB_PACKAGING.md](MCPB_PACKAGING.md) for complete instructions.

**Quick summary:**

1. **Install MCPB CLI:**
   ```powershell
   npm install -g @anthropic-ai/mcpb
   ```

2. **Build release binaries:**
   ```powershell
   .\scripts\mcp-build.ps1 -Configuration Release
   ```

3. **Update manifest:**
   Edit `packaging/manifest.json` with version and metadata

4. **Create bundle:**
   ```powershell
   cd packaging
   mcpb pack --manifest manifest.json --output ../dist/access-mcp-server-v1.0.2.mcpb
   ```

### Manifest Configuration

Key fields in `packaging/manifest.json`:

```json
{
  "name": "access-mcp-server",
  "display_name": "Microsoft Access MCP Server",
  "version": "1.0.2",
  "description": "Brief description",
  "author": {
    "name": "Benjamin Toledo",
    "url": "https://github.com/fieldcommissioner/Claude-access-mcp"
  },
  "license": "MIT",
  "server": {
    "type": "stdio",
    "command": "access-mcp-server.exe",
    "args": []
  }
}
```

### Bundle Testing

Before distribution, test the bundle:

1. **Install in test environment:**
   - Fresh Claude Desktop installation
   - Install the .mcpb bundle
   - Verify installation

2. **Functional testing:**
   - Connect to test database
   - Run sample queries
   - Test all tool categories

3. **Version verification:**
   - Check reported version matches manifest
   - Verify upgrade from previous version works

---

## Distribution Methods

### Method 1: GitHub Releases

**Setup:**

1. **Create release on GitHub:**
   ```bash
   git tag v1.0.2
   git push origin v1.0.2
   ```

2. **Upload to GitHub Releases:**
   - Go to https://github.com/fieldcommissioner/Claude-access-mcp/releases
   - Create new release
   - Upload `.mcpb` file
   - Add release notes

3. **Users download:**
   - Navigate to releases page
   - Download `.mcpb` file
   - Install in Claude Desktop

**Pros:** Free, simple, version control
**Cons:** Public only (or private repo required)

### Method 2: Internal File Share

**Setup:**

1. **Create shared folder:**
   ```
   \\server\shares\software\access-mcp\
   ```

2. **Deploy versions:**
   ```
   access-mcp-server-v1.0.2.mcpb
   access-mcp-server-v1.0.1.mcpb
   CHANGELOG.md
   README.md
   ```

3. **User instructions:**
   - Map network drive
   - Copy `.mcpb` file locally
   - Install in Claude Desktop

**Pros:** Internal control, offline availability
**Cons:** Requires file server, manual updates

### Method 3: Package Management

**For organizations with package management:**

- Deploy via SCCM, Intune, or similar
- Create MSI wrapper around `.mcpb`
- Automate installation and updates
- Centralized deployment tracking

### Method 4: Direct Binary Distribution

**For advanced scenarios:**

1. **Zip release binaries:**
   ```powershell
   Compress-Archive -Path "src\MS.Access.MCP.Server\bin\Release\net8.0-windows\win-x64\*" `
                    -DestinationPath "dist\access-mcp-server-v1.0.2-binaries.zip"
   ```

2. **Distribute with instructions:**
   - Extract to permanent location
   - Configure Claude Desktop manually
   - Document configuration steps

---

## Configuration Management

### Environment-Specific Configuration

**appsettings.json structure:**

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft": "Warning"
    }
  },
  "McpServer": {
    "MaxConnections": 10,
    "ConnectionTimeout": 30,
    "EnableDetailedErrors": false
  }
}
```

### Environment Variables

Support configuration via environment variables:

```powershell
# Set log level
$env:ACCESSMCP_LOG_LEVEL = "Information"

# Set max connections
$env:ACCESSMCP_MAX_CONNECTIONS = "20"

# Enable detailed errors (dev only)
$env:ACCESSMCP_DETAILED_ERRORS = "true"
```

### Per-User Configuration

Claude Desktop configuration:
`%APPDATA%\Claude\claude_desktop_config.json`

```json
{
  "mcpServers": {
    "access-mcp-server": {
      "type": "stdio",
      "command": "C:\\Program Files\\Access-MCP\\access-mcp-server.exe",
      "args": [],
      "env": {
        "ACCESSMCP_LOG_LEVEL": "Warning"
      }
    }
  }
}
```

### Organizational Defaults

For organization-wide deployment:

1. **Create default config template**
2. **Distribute via GPO or configuration management**
3. **Document customization options**
4. **Provide override mechanism**

---

## Security Considerations

### File System Security

**Installation Directory:**
- Install to `%ProgramFiles%\Access-MCP\` (admin rights)
- Or `%LOCALAPPDATA%\Programs\Access-MCP\` (user rights)
- Set appropriate ACLs (read/execute only for users)

**Database Access:**
- Server runs with user privileges
- No elevation of privileges
- User must have database file access

**Log Files:**
- Store in user profile: `%LOCALAPPDATA%\Access-MCP\logs\`
- Rotate logs regularly
- Consider sensitive data in logs

### Network Security

**For networked databases:**
- Use UNC paths with authentication
- Consider VPN for remote access
- Monitor network database access
- Implement audit logging

**Firewall:**
- No inbound connections required
- Outbound: Claude Desktop communication only
- No remote management interface

### Data Protection

**At Rest:**
- Database files use NTFS permissions
- Consider BitLocker for sensitive systems
- Access database encryption (if supported)

**In Transit:**
- MCP protocol over stdio (local only)
- Network database access uses SMB encryption
- Claude communication uses TLS

**Access Control:**
- User-level security (database permissions)
- File system ACLs
- No server-level authentication (relies on Windows auth)

### Audit and Compliance

**Logging:**
- All database operations logged
- User actions traceable
- Errors and exceptions captured

**Compliance Considerations:**
- GDPR: Data processing logs
- HIPAA: Audit trail requirements
- SOX: Data integrity controls

---

## Monitoring and Logging

### Log Locations

**Default locations:**
```
%LOCALAPPDATA%\Access-MCP\logs\
├── access-mcp-YYYYMMDD.log     # Daily logs
├── errors.log                   # Error aggregation
└── audit.log                    # Audit trail
```

**Claude Desktop logs:**
```
%APPDATA%\Claude\logs\
└── mcp-servers.log              # MCP server output
```

### Log Levels

Configure via appsettings.json or environment variable:

- **Trace:** Detailed debugging (development only)
- **Debug:** Debugging information
- **Information:** General informational messages (default)
- **Warning:** Warnings and potential issues
- **Error:** Errors and exceptions
- **Critical:** Critical failures

### Metrics to Monitor

**Performance:**
- Query execution time
- Connection count
- Operation success/failure rate
- Memory usage

**Errors:**
- Connection failures
- Query errors
- COM exceptions
- File access errors

**Usage:**
- Daily active users
- Operations per user
- Most-used tools
- Database access patterns

### Monitoring Tools

**Windows Event Viewer:**
- Application errors appear in Event Log
- Can create custom event log source
- Integrate with SIEM

**PowerShell Monitoring:**
```powershell
# Check if server is running
Get-Process | Where-Object { $_.Name -eq "access-mcp-server" }

# Monitor log files
Get-Content -Path "$env:LOCALAPPDATA\Access-MCP\logs\errors.log" -Tail 50 -Wait

# Check for errors
Select-String -Path "$env:LOCALAPPDATA\Access-MCP\logs\*.log" -Pattern "ERROR"
```

### Alerting

Set up alerts for:
- Repeated connection failures
- COM exceptions (may indicate Access issues)
- File access denied errors
- Memory leaks (process memory growth)

---

## Backup and Recovery

### What to Back Up

**Before deployment:**
1. **Source code** (if customized)
2. **Build artifacts** (release binaries)
3. **Configuration files** (appsettings.json)
4. **Documentation** (deployment guides)

**During operation:**
1. **Configuration** (user settings, claude_desktop_config.json)
2. **Logs** (for audit trail)
3. **Databases** (users should backup regularly)

### Backup Strategies

**Version Control:**
- All source code in Git
- Tag releases
- Branch for customizations

**Binary Archives:**
```
dist/
├── v1.0.2/
│   ├── access-mcp-server-v1.0.2.mcpb
│   ├── binaries/
│   └── CHANGELOG.md
├── v1.0.1/
└── v1.0.0/
```

**Configuration Backups:**
```powershell
# Backup user config
Copy-Item "$env:APPDATA\Claude\claude_desktop_config.json" `
          "$env:USERPROFILE\Backups\claude_desktop_config_$(Get-Date -Format 'yyyyMMdd').json"
```

### Recovery Procedures

**Rollback to Previous Version:**
1. Uninstall current version from Claude Desktop
2. Install previous `.mcpb` from backup
3. Restore configuration if needed
4. Verify functionality

**Fresh Installation:**
1. Uninstall completely
2. Delete `%LOCALAPPDATA%\Access-MCP\`
3. Remove Claude Desktop config entry
4. Install fresh version
5. Reconfigure

**Database Recovery:**
- Users should maintain database backups
- Use built-in backup tool before major operations
- Keep backup retention policy (7-30 days)

---

## Troubleshooting Deployment

### Installation Issues

**"Installation failed"**
- Check .NET 8.0 Runtime installed
- Verify Access Database Engine installed
- Check disk space
- Review Claude Desktop logs

**"Server not appearing in Claude Desktop"**
- Restart Claude Desktop completely
- Check MCP servers configuration
- Verify `.mcpb` integrity
- Try manual installation

### Runtime Issues

**"Server not responding"**
- Check process is running
- Review error logs
- Restart Claude Desktop
- Reinstall if necessary

**"Database operations failing"**
- Verify Access Database Engine installed
- Check database file permissions
- Test database outside server
- Review operation logs

### Performance Issues

**Slow operations:**
- Check database size
- Verify network connectivity (network databases)
- Review query complexity
- Check available memory

**High memory usage:**
- Check for connection leaks
- Verify COM cleanup
- Monitor long-running operations
- Restart server if needed

---

## Production Checklist

### Pre-Deployment

- [ ] Release build tested
- [ ] All tests passing
- [ ] MCP protocol validated
- [ ] MCPB bundle created and tested
- [ ] Documentation updated
- [ ] CHANGELOG.md updated
- [ ] Release notes prepared
- [ ] Backup of previous version taken

### Deployment

- [ ] Version tagged in Git
- [ ] Release created on GitHub
- [ ] `.mcpb` uploaded to distribution point
- [ ] Installation instructions provided
- [ ] Support contacts documented
- [ ] Rollback procedure tested

### Post-Deployment

- [ ] Monitor installation success rate
- [ ] Check error logs for issues
- [ ] Gather user feedback
- [ ] Document common issues
- [ ] Update FAQ as needed
- [ ] Plan for next release

---

## Additional Resources

- **[MCPB Packaging Guide](MCPB_PACKAGING.md)** - Detailed packaging instructions
- **[API Reference](API_REFERENCE.md)** - Service and tool documentation
- **[Contributing Guide](../CONTRIBUTING.md)** - Development workflow
- **[User Guide](USER_GUIDE.md)** - End-user instructions

---

## Support

**Deployment Issues:**
- Check [FAQ](FAQ.md) for common problems
- Review [GitHub Issues](https://github.com/fieldcommissioner/Claude-access-mcp/issues)
- Open new issue with deployment logs

**Enterprise Support:**
- For organizational deployment assistance
- Custom packaging and distribution
- Training and documentation

---

**Last Updated:** 2025-10-09
**Version:** 1.0.2
**For:** System Administrators, DevOps Engineers
