# ADR-004: stdio Transport for MCP Protocol

**Status:** Accepted

**Date:** 2025-10-07

**Deciders:** Project Lead, Development Team

**Technical Story:** Initial Architecture - MCP Integration

---

## Context

The Model Context Protocol (MCP) SDK supports multiple transport mechanisms for communication between clients (like Claude Desktop) and servers. We need to choose the appropriate transport for the Access MCP Server.

### Problem

MCP servers can communicate via:
- **stdio** (Standard Input/Output)
- **HTTP/WebSocket** (Network-based)
- **Named Pipes** (Windows IPC)

Each has different characteristics for security, deployment, and complexity.

### Constraints

- Must work with Claude Desktop (primary client)
- Should be simple to deploy for end users
- Must be secure (no unauthorized access)
- Should work on Windows (Access is Windows-only)
- Must support JSON-RPC protocol

## Considered Options

### Option 1: stdio (Standard Input/Output)

**Description:**
Communicate via process standard input and output streams

**Pros:**
- **Simple:** No network configuration
- **Secure:** No network exposure
- **Fast:** Direct IPC, no network overhead
- **Isolated:** Each client gets own server process
- **Native MCP:** Primary transport for MCP
- **Claude Desktop:** Fully supported

**Cons:**
- **Process per client:** Can't share across multiple clients
- **No remote access:** Client must be local
- **Stateful:** Server dies with client

### Option 2: HTTP/WebSocket

**Description:**
Run as HTTP server with WebSocket upgrade for MCP

**Pros:**
- **Multi-client:** Can serve multiple clients
- **Remote access:** Can connect from anywhere
- **Familiar:** Standard web protocols
- **Scalable:** Can run on server

**Cons:**
- **Security complex:** Requires authentication, TLS
- **Network exposure:** Open port, firewall rules
- **Deployment complexity:** Must manage service
- **Overkill:** Access databases are local files
- **Configuration:** Port conflicts, binding issues

### Option 3: Named Pipes

**Description:**
Use Windows named pipes for IPC

**Pros:**
- **Multi-client:** Can share server
- **Local only:** No network exposure
- **Windows native:** Good Windows integration

**Cons:**
- **Windows-specific:** Not portable (but we're Windows-only anyway)
- **Complex permissions:** ACL management required
- **MCP support:** Less common, may need custom implementation
- **Claude Desktop:** May not support natively

## Decision

**We chose Option 1: stdio Transport**

### Rationale

1. **Claude Desktop Compatibility:**
   - stdio is the primary transport for Claude Desktop MCP servers
   - Native support, no configuration needed
   - Proven pattern with existing MCP servers

2. **Security:**
   - No network exposure
   - No open ports or firewall rules
   - Process isolation (user permissions only)
   - Client controls server lifetime

3. **Simplicity:**
   - Zero configuration
   - No port conflicts
   - No authentication needed
   - No TLS certificates

4. **Use Case Fit:**
   - Access databases are local files
   - No need for remote access
   - Desktop application (Claude Desktop)
   - Single user scenario

5. **Deployment:**
   - Simple MCPB packaging
   - No service installation
   - No administrator privileges required
   - Works out of box

## Consequences

### Positive

- **Zero Configuration:** Works immediately after installation
- **Secure by Default:** No network attack surface
- **Simple Deployment:** No service management or port configuration
- **Fast Performance:** Direct IPC, minimal overhead
- **Process Isolation:** Each user gets own server instance
- **No Conflicts:** Can't have port conflicts

### Negative

- **No Multi-Client:** Can't share server across multiple Claude instances
  - **Mitigation:** Not needed for typical use case
  - **Impact:** Minimal (users typically run one Claude instance)

- **No Remote Access:** Can't connect from other machines
  - **Mitigation:** Access databases are local files anyway
  - **Impact:** None for intended use case

- **Process Overhead:** Each client spawns server process
  - **Mitigation:** .NET startup is fast, servers are lightweight
  - **Impact:** Negligible (~50MB RAM per server)

- **Debugging:** Harder to attach debugger to stdio process
  - **Mitigation:** Can run standalone for debugging
  - **Mitigation:** Logging to file for troubleshooting

### Neutral

- **Stateful:** Server state lives in process
  - For us: Connections stored in-memory (acceptable)
- **Lifetime:** Server dies with client
  - For us: Desired behavior (cleanup automatic)

## Implementation

### Program.cs Configuration

```csharp
var builder = WebApplication.CreateBuilder(args);

// Register MCP services
builder.Services.AddMcpServer();

// Register stdio transport
builder.Services.AddStdioServerTransport();

var app = builder.Build();

// Use stdio transport
app.UseStdioServerTransport();

app.Run();
```

### Client Configuration (Claude Desktop)

```json
{
  "mcpServers": {
    "access-mcp-server": {
      "type": "stdio",
      "command": "C:\\path\\to\\access-mcp-server.exe",
      "args": []
    }
  }
}
```

### Communication Flow

```
Claude Desktop (Client)
    |
    | JSON-RPC over stdio
    ↓
access-mcp-server.exe (Server)
    |
    | stdin: Reads JSON-RPC requests
    | stdout: Writes JSON-RPC responses
    | stderr: Writes diagnostic logs
```

### Logging Considerations

Since stdout is used for MCP protocol:
- **DO NOT** write to Console.WriteLine (pollutes protocol)
- **DO** use ILogger (writes to configured sinks)
- **DO** log to file or debug output
- **DO** use stderr for critical diagnostics

```csharp
// Bad - breaks stdio protocol
Console.WriteLine("Debug message");

// Good - uses logging infrastructure
_logger.LogInformation("Debug message");
```

### Migration Path

Future: If multi-client or remote access becomes needed, could add HTTP transport as optional mode. Would require:
- Additional configuration
- Authentication implementation
- TLS certificate management
- Service hosting setup

Not currently planned.

## Related Decisions

- None yet (this was the first architectural decision)

## References

- [Model Context Protocol Specification](https://modelcontextprotocol.io)
- [MCP SDK Documentation](https://github.com/anthropics/mcp-sdk-dotnet)
- [Claude Desktop MCP Configuration](https://claude.ai/docs/mcp)

---

**Last Updated:** 2025-10-09
