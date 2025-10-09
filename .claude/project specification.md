# Access MCP Server v2 - Technical Specification

**Document Type:** Technical Implementation Guide  
**Target Audience:** Software Engineers, Solution Architects  
**Version:** 1.0  
**Last Updated:** October 7, 2025

---

## Table of Contents

1. [System Architecture](#system-architecture)
2. [Project Structure](#project-structure)
3. [Core Components](#core-components)
4. [Tool Implementation Patterns](#tool-implementation-patterns)
5. [Service Layer Design](#service-layer-design)
6. [Error Handling Strategy](#error-handling-strategy)
7. [Configuration Management](#configuration-management)
8. [Testing Framework](#testing-framework)
9. [Build and Deployment](#build-and-deployment)
10. [Code Standards](#code-standards)

---

## System Architecture

### Layered Architecture Overview

```
â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”
â”‚                        Presentation Layer                        â”‚
â”‚                    (MCP Protocol Interface)                      â”‚
â”‚  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”  â”‚
â”‚  â”‚        MCP SDK v0.3.0-preview.3 (ModelContextProtocol)   â”‚  â”‚
â”‚  â”‚  â€¢ StdioServerTransport                                  â”‚  â”‚
â”‚  â”‚  â€¢ JSON-RPC Protocol Handling                            â”‚  â”‚
â”‚  â”‚  â€¢ CallToolResult Formatting                             â”‚  â”‚
â”‚  â”‚  â€¢ Dependency Injection Container                        â”‚  â”‚
â”‚  â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜  â”‚
â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜
                              â†•
â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”
â”‚                         Application Layer                        â”‚
â”‚                          (MCP Tools)                             â”‚
â”‚  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â” â”‚
â”‚  â”‚ Connection Mgmt â”‚  â”‚  Schema Tools   â”‚  â”‚   Data Tools   â”‚ â”‚
â”‚  â”‚   (4 tools)     â”‚  â”‚   (16 tools)    â”‚  â”‚   (11 tools)   â”‚ â”‚
â”‚  â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜  â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜  â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜ â”‚
â”‚  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â” â”‚
â”‚  â”‚   VBA Tools     â”‚  â”‚   Form Tools    â”‚  â”‚  Admin Tools   â”‚ â”‚
â”‚  â”‚   (10 tools)    â”‚  â”‚   (8 tools)     â”‚  â”‚   (7 tools)    â”‚ â”‚
â”‚  â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜  â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜  â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜ â”‚
â”‚                                                                  â”‚
â”‚  All tools use: [McpServerTool] attribute                       â”‚
â”‚  Return: CallToolResult with ContentBlock[]                     â”‚
â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜
                              â†•
â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”
â”‚                         Service Layer                            â”‚
â”‚                    (Business Logic)                              â”‚
â”‚  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”  â”‚
â”‚  â”‚               IOleDbService                               â”‚  â”‚
â”‚  â”‚  â€¢ Connection pooling management                          â”‚  â”‚
â”‚  â”‚  â€¢ Parameterized query execution                          â”‚  â”‚
â”‚  â”‚  â€¢ Transaction coordination                               â”‚  â”‚
â”‚  â”‚  â€¢ Schema metadata retrieval                              â”‚  â”‚
â”‚  â”‚  â€¢ ADOX integration for DDL                               â”‚  â”‚
â”‚  â”‚  Lifetime: Singleton                                      â”‚  â”‚
â”‚  â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜  â”‚
â”‚                                                                  â”‚
â”‚  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”  â”‚
â”‚  â”‚            IComInteropService                             â”‚  â”‚
â”‚  â”‚  â€¢ Access.Application lifecycle                           â”‚  â”‚
â”‚  â”‚  â€¢ VBE (Visual Basic Editor) automation                   â”‚  â”‚
â”‚  â”‚  â€¢ Form/Report object manipulation                        â”‚  â”‚
â”‚  â”‚  â€¢ Compact and repair operations                          â”‚  â”‚
â”‚  â”‚  Lifetime: Scoped (per-tool invocation)                   â”‚  â”‚
â”‚  â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜  â”‚
â”‚                                                                  â”‚
â”‚  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”  â”‚
â”‚  â”‚           IConnectionRegistry                             â”‚  â”‚
â”‚  â”‚  â€¢ Active connection tracking                             â”‚  â”‚
â”‚  â”‚  â€¢ Connection string management                           â”‚  â”‚
â”‚  â”‚  â€¢ Lifetime management                                    â”‚  â”‚
â”‚  â”‚  Lifetime: Singleton                                      â”‚  â”‚
â”‚  â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜  â”‚
â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜
                              â†•
â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”
â”‚                         Data Access Layer                        â”‚
â”‚  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”  â”‚
â”‚  â”‚              System.Data.OleDb                            â”‚  â”‚
â”‚  â”‚  â€¢ OleDbConnection                                        â”‚  â”‚
â”‚  â”‚  â€¢ OleDbCommand                                           â”‚  â”‚
â”‚  â”‚  â€¢ OleDbDataReader                                        â”‚  â”‚
â”‚  â”‚  â€¢ OleDbTransaction                                       â”‚  â”‚
â”‚  â”‚  â€¢ GetOleDbSchemaTable                                    â”‚  â”‚
â”‚  â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜  â”‚
â”‚                                                                  â”‚
â”‚  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”  â”‚
â”‚  â”‚        Microsoft.Office.Interop.Access (Optional)         â”‚  â”‚
â”‚  â”‚  â€¢ Application                                            â”‚  â”‚
â”‚  â”‚  â€¢ VBProject, VBComponent, CodeModule                     â”‚  â”‚
â”‚  â”‚  â€¢ DoCmd (database operations)                            â”‚  â”‚
â”‚  â”‚  â€¢ Form, Report, Control objects                          â”‚  â”‚
â”‚  â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜  â”‚
â”‚                                                                  â”‚
â”‚  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”  â”‚
â”‚  â”‚              ADOX (Optional)                              â”‚  â”‚
â”‚  â”‚  â€¢ Catalog (schema container)                             â”‚  â”‚
â”‚  â”‚  â€¢ Table, Column, Key, Index                              â”‚  â”‚
â”‚  â”‚  â€¢ Advanced property manipulation                         â”‚  â”‚
â”‚  â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜  â”‚
â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜
                              â†•
â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”
â”‚                     Infrastructure Layer                         â”‚
â”‚  â€¢ Access Database Engine 2016 (OLEDB Provider)                 â”‚
â”‚  â€¢ .accdb / .mdb file system                                    â”‚
â”‚  â€¢ Windows OS (COM infrastructure)                              â”‚
â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜
```

### Technology Stack Details

**Primary Framework:**
- **Target Framework:** net8.0-windows
- **Language:** C# 12
- **Runtime:** .NET 8.0 (Windows-specific)
- **Platform Target:** x64 (enforced)

**Core Dependencies:**
```xml
<PackageReference Include="ModelContextProtocol" Version="0.3.0-preview.3" />
<PackageReference Include="Microsoft.Extensions.Hosting" Version="8.0.0" />
<PackageReference Include="Microsoft.Extensions.Logging" Version="8.0.0" />
<PackageReference Include="Microsoft.Extensions.Configuration" Version="8.0.0" />
<PackageReference Include="Microsoft.Extensions.Configuration.Json" Version="8.0.0" />
<PackageReference Include="System.Data.OleDb" Version="9.0.0" />
```

**Optional Dependencies (Phase 3+):**
```xml
<Reference Include="Microsoft.Office.Interop.Access" />
<!-- Requires: Microsoft.Office.Interop.Access.dll from Office installation -->
<!-- Alternative: Embed interop types or distribute with application -->
```

---

## Project Structure

### Solution Organization

```
MS.Access.MCP.Server/
â”œâ”€â”€ MS.Access.MCP.Server.sln
â”œâ”€â”€ README.md
â”œâ”€â”€ LICENSE
â”œâ”€â”€ .gitignore
â”œâ”€â”€ .github/
â”‚   â””â”€â”€ workflows/
â”‚       â”œâ”€â”€ build.yml
â”‚       â””â”€â”€ test.yml
â”‚
â”œâ”€â”€ src/
â”‚   â”œâ”€â”€ MS.Access.MCP.Server/
â”‚   â”‚   â”œâ”€â”€ MS.Access.MCP.Server.csproj
â”‚   â”‚   â”œâ”€â”€ Program.cs
â”‚   â”‚   â”œâ”€â”€ appsettings.json
â”‚   â”‚   â”œâ”€â”€ appsettings.Development.json
â”‚   â”‚   â”‚
â”‚   â”‚   â”œâ”€â”€ Tools/                         # All MCP tools
â”‚   â”‚   â”‚   â”œâ”€â”€ ConnectionTools.cs         # Phase 1: Connection management
â”‚   â”‚   â”‚   â”œâ”€â”€ SchemaDiscoveryTools.cs    # Phase 1: Schema reading
â”‚   â”‚   â”‚   â”œâ”€â”€ DataOperationTools.cs      # Phase 1: CRUD operations
â”‚   â”‚   â”‚   â”œâ”€â”€ TableManagementTools.cs    # Phase 2: DDL for tables
â”‚   â”‚   â”‚   â”œâ”€â”€ RelationshipTools.cs       # Phase 2: Foreign keys
â”‚   â”‚   â”‚   â”œâ”€â”€ IndexTools.cs              # Phase 2: Index management
â”‚   â”‚   â”‚   â”œâ”€â”€ VbaTools.cs                # Phase 3: VBA automation
â”‚   â”‚   â”‚   â”œâ”€â”€ FormReportTools.cs         # Phase 4: Forms/reports
â”‚   â”‚   â”‚   â””â”€â”€ AdminTools.cs              # Phase 5: Maintenance
â”‚   â”‚   â”‚
â”‚   â”‚   â”œâ”€â”€ Services/                      # Business logic services
â”‚   â”‚   â”‚   â”œâ”€â”€ IOleDbService.cs
â”‚   â”‚   â”‚   â”œâ”€â”€ OleDbService.cs
â”‚   â”‚   â”‚   â”œâ”€â”€ IComInteropService.cs
â”‚   â”‚   â”‚   â”œâ”€â”€ ComInteropService.cs
â”‚   â”‚   â”‚   â”œâ”€â”€ IConnectionRegistry.cs
â”‚   â”‚   â”‚   â””â”€â”€ ConnectionRegistry.cs
â”‚   â”‚   â”‚
â”‚   â”‚   â”œâ”€â”€ Models/                        # DTOs and domain models
â”‚   â”‚   â”‚   â”œâ”€â”€ ConnectionInfo.cs
â”‚   â”‚   â”‚   â”œâ”€â”€ TableDefinition.cs
â”‚   â”‚   â”‚   â”œâ”€â”€ ColumnDefinition.cs
â”‚   â”‚   â”‚   â”œâ”€â”€ RelationshipDefinition.cs
â”‚   â”‚   â”‚   â”œâ”€â”€ IndexDefinition.cs
â”‚   â”‚   â”‚   â””â”€â”€ VbaModuleInfo.cs
â”‚   â”‚   â”‚
â”‚   â”‚   â”œâ”€â”€ Configuration/                 # Settings classes
â”‚   â”‚   â”‚   â”œâ”€â”€ AccessMcpOptions.cs
â”‚   â”‚   â”‚   â””â”€â”€ DatabaseSettings.cs
â”‚   â”‚   â”‚
â”‚   â”‚   â””â”€â”€ Utilities/                     # Helper classes
â”‚   â”‚       â”œâ”€â”€ CallToolResultFactory.cs
â”‚   â”‚       â”œâ”€â”€ AccessSqlHelper.cs
â”‚   â”‚       â””â”€â”€ ValidationHelper.cs
â”‚   â”‚
â”‚   â””â”€â”€ MS.Access.MCP.Interop/            # Optional: .NET Framework wrapper
â”‚       â”œâ”€â”€ MS.Access.MCP.Interop.csproj  # Target: net48
â”‚       â”œâ”€â”€ ComInteropBridge.cs
â”‚       â””â”€â”€ VbaAutomation.cs
â”‚
â”œâ”€â”€ tests/
â”‚   â”œâ”€â”€ MS.Access.MCP.Server.Tests/
â”‚   â”‚   â”œâ”€â”€ MS.Access.MCP.Server.Tests.csproj
â”‚   â”‚   â”œâ”€â”€ Tools/
â”‚   â”‚   â”‚   â”œâ”€â”€ ConnectionToolsTests.cs
â”‚   â”‚   â”‚   â”œâ”€â”€ SchemaDiscoveryToolsTests.cs
â”‚   â”‚   â”‚   â””â”€â”€ DataOperationToolsTests.cs
â”‚   â”‚   â”œâ”€â”€ Services/
â”‚   â”‚   â”‚   â”œâ”€â”€ OleDbServiceTests.cs
â”‚   â”‚   â”‚   â””â”€â”€ ConnectionRegistryTests.cs
â”‚   â”‚   â””â”€â”€ Integration/
â”‚   â”‚       â”œâ”€â”€ ProtocolComplianceTests.cs
â”‚   â”‚       â””â”€â”€ EndToEndTests.cs
â”‚   â”‚
â”‚   â””â”€â”€ TestDatabases/
â”‚       â”œâ”€â”€ Minimal.accdb              # Basic schema for unit tests
â”‚       â”œâ”€â”€ Northwind.accdb            # Complex relationships
â”‚       â”œâ”€â”€ Large.accdb                # Performance testing (~1.5GB)
â”‚       â”œâ”€â”€ VbaSample.accdb            # VBA code samples
â”‚       â””â”€â”€ FormsSample.accdb          # Forms and reports
â”‚
â”œâ”€â”€ docs/
â”‚   â”œâ”€â”€ README.md
â”‚   â”œâ”€â”€ INSTALLATION.md
â”‚   â”œâ”€â”€ API_REFERENCE.md
â”‚   â”œâ”€â”€ ARCHITECTURE.md
â”‚   â”œâ”€â”€ TROUBLESHOOTING.md
â”‚   â”œâ”€â”€ MIGRATION_GUIDE.md
â”‚   â”œâ”€â”€ CHANGELOG.md
â”‚   â””â”€â”€ examples/
â”‚       â”œâ”€â”€ claude_desktop_config.json
â”‚       â””â”€â”€ sample_queries.md
â”‚
â””â”€â”€ scripts/
    â”œâ”€â”€ install-dependencies.ps1
    â”œâ”€â”€ run-mcp-inspector.ps1
    â”œâ”€â”€ build-release.ps1
    â””â”€â”€ verify-environment.ps1
```

---

## Core Components

### Program.cs - Application Entry Point

```csharp
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Services;
using MS.Access.MCP.Server.Configuration;

namespace MS.Access.MCP.Server;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);

        // CRITICAL: All logging must go to stderr, not stdout
        // stdout is reserved for JSON-RPC protocol
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole(options =>
        {
            options.LogToStandardErrorThreshold = LogLevel.Trace;
        });

        // Load configuration
        builder.Configuration.AddJsonFile("appsettings.json", optional: false);
        builder.Configuration.AddJsonFile(
            $"appsettings.{builder.Environment.EnvironmentName}.json", 
            optional: true);
        builder.Configuration.AddEnvironmentVariables("ACCESS_MCP_");

        // Register configuration
        builder.Services.Configure<AccessMcpOptions>(
            builder.Configuration.GetSection("AccessMcp"));

        // Register services
        builder.Services.AddSingleton<IConnectionRegistry, ConnectionRegistry>();
        builder.Services.AddSingleton<IOleDbService, OleDbService>();
        builder.Services.AddScoped<IComInteropService, ComInteropService>();

        // Configure MCP server
        builder.Services
            .AddMcpServer()
            .WithStdioServerTransport()
            .WithToolsFromAssembly(); // Automatic tool discovery

        // Build and run
        var host = builder.Build();
        await host.RunAsync();
    }
}
```

### Configuration Models

**appsettings.json:**
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft": "Warning",
      "MS.Access.MCP.Server": "Debug"
    }
  },
  "AccessMcp": {
    "MaxConnections": 10,
    "DefaultConnectionTimeout": 30,
    "EnableConnectionPooling": true,
    "ConnectionPoolSize": 5,
    "DefaultDatabasePath": null,
    "AllowComInterop": true,
    "ComInteropUseDotNetFramework": false,
    "CompactOnConnect": false,
    "BackupBeforeModifications": true
  }
}
```

**AccessMcpOptions.cs:**
```csharp
namespace MS.Access.MCP.Server.Configuration;

public class AccessMcpOptions
{
    public int MaxConnections { get; set; } = 10;
    public int DefaultConnectionTimeout { get; set; } = 30;
    public bool EnableConnectionPooling { get; set; } = true;
    public int ConnectionPoolSize { get; set; } = 5;
    public string? DefaultDatabasePath { get; set; }
    public bool AllowComInterop { get; set; } = true;
    public bool ComInteropUseDotNetFramework { get; set; } = false;
    public bool CompactOnConnect { get; set; } = false;
    public bool BackupBeforeModifications { get; set; } = true;
}
```

---

## Tool Implementation Patterns

### Pattern 1: Simple String Return (Automatic Wrapping)

Best for: Quick information retrieval, simple calculations

```csharp
using System.ComponentModel;
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Services;

namespace MS.Access.MCP.Server.Tools;

[McpServerToolType]
public static class ConnectionTools
{
    [McpServerTool]
    [Description("Check if a database connection is active")]
    public static string IsConnected(
        IConnectionRegistry registry,
        string key)
    {
        var isActive = registry.IsConnected(key);
        return isActive 
            ? $"Connection '{key}' is active and ready" 
            : $"Connection '{key}' is not active";
    }
}
```

**SDK Behavior:** Automatically wraps return value in:
```csharp
new CallToolResult
{
    Content = 
    [
        new TextContentBlock 
        { 
            Text = "Connection 'db1' is active and ready",
            Type = "text"
        }
    ]
}
```

### Pattern 2: Explicit CallToolResult (Full Control)

Best for: Complex responses, error handling, multi-content blocks

```csharp
using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Services;

namespace MS.Access.MCP.Server.Tools;

[McpServerToolType]
public static class SchemaDiscoveryTools
{
    [McpServerTool]
    [Description("Get detailed table schema including columns, types, and constraints")]
    public static CallToolResult GetTableSchema(
        IOleDbService oleDbService,
        ILogger<SchemaDiscoveryTools> logger,
        string key,
        string tableName)
    {
        try
        {
            logger.LogInformation(
                "Getting schema for table {TableName} on connection {Key}", 
                tableName, key);

            var schema = oleDbService.GetTableSchema(key, tableName);
            
            if (schema == null)
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content = 
                    [
                        new TextContentBlock
                        {
                            Text = $"Table '{tableName}' not found in database '{key}'",
                            Type = "text"
                        }
                    ]
                };
            }

            var schemaJson = JsonSerializer.Serialize(schema, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            return new CallToolResult
            {
                Content = 
                [
                    new TextContentBlock
                    {
                        Text = $"Schema for table '{tableName}':\n\n{schemaJson}",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting table schema");
            
            return new CallToolResult
            {
                IsError = true,
                Content = 
                [
                    new TextContentBlock
                    {
                        Text = $"Error getting table schema: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }
}
```

### Pattern 3: Transaction Operations

Best for: Multi-step operations requiring atomicity

```csharp
[McpServerTool]
[Description("Execute multiple SQL statements in a transaction")]
public static CallToolResult ExecuteTransaction(
    IOleDbService oleDbService,
    ILogger<DataOperationTools> logger,
    string key,
    string[] sqlStatements,
    Dictionary<string, object>[]? parameters = null)
{
    try
    {
        var results = oleDbService.ExecuteTransaction(key, sqlStatements, parameters);
        
        return new CallToolResult
        {
            Content = 
            [
                new TextContentBlock
                {
                    Text = $"Transaction completed successfully. " +
                           $"Executed {sqlStatements.Length} statements. " +
                           $"Rows affected: {results.Sum()}",
                    Type = "text"
                }
            ]
        };
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Transaction failed and was rolled back");
        
        return new CallToolResult
        {
            IsError = true,
            Content = 
            [
                new TextContentBlock
                {
                    Text = $"Transaction failed and was rolled back: {ex.Message}",
                    Type = "text"
                }
            ]
        };
    }
}
```

### Pattern 4: Async Operations

Best for: Long-running operations, I/O bound tasks

```csharp
[McpServerTool]
[Description("Compact and repair an Access database")]
public static async Task<CallToolResult> CompactDatabase(
    IComInteropService comService,
    ILogger<AdminTools> logger,
    string key,
    CancellationToken cancellationToken = default)
{
    try
    {
        logger.LogInformation("Starting compact operation for database {Key}", key);
        
        var result = await comService.CompactAndRepairAsync(key, cancellationToken);
        
        return new CallToolResult
        {
            Content = 
            [
                new TextContentBlock
                {
                    Text = $"Database compacted successfully.\n" +
                           $"Original size: {result.OriginalSizeMB:F2} MB\n" +
                           $"New size: {result.NewSizeMB:F2} MB\n" +
                           $"Space saved: {result.SpaceSavedMB:F2} MB",
                    Type = "text"
                }
            ]
        };
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Compact operation failed");
        
        return new CallToolResult
        {
            IsError = true,
            Content = 
            [
                new TextContentBlock
                {
                    Text = $"Compact operation failed: {ex.Message}",
                    Type = "text"
                }
            ]
        };
    }
}
```

---

## Service Layer Design

### IOleDbService Interface

```csharp
namespace MS.Access.MCP.Server.Services;

public interface IOleDbService
{
    // Connection Management
    void Connect(string key, string databasePath, bool enablePooling = true);
    void Disconnect(string key);
    bool IsConnected(string key);
    IEnumerable<string> GetActiveConnections();

    // Schema Discovery
    IEnumerable<string> GetTables(string key, bool excludeSystem = true);
    TableDefinition? GetTableSchema(string key, string tableName);
    IEnumerable<IndexDefinition> GetIndexes(string key, string tableName);
    IEnumerable<RelationshipDefinition> GetRelationships(string key);
    IEnumerable<string> GetQueries(string key);
    QueryDefinition? GetQueryDefinition(string key, string queryName);

    // Data Operations
    DataTable ExecuteQuery(string key, string sql, Dictionary<string, object>? parameters = null);
    int ExecuteNonQuery(string key, string sql, Dictionary<string, object>? parameters = null);
    int[] ExecuteTransaction(string key, string[] sqlStatements, Dictionary<string, object>[]? parameters = null);
    long GetRecordCount(string key, string tableName, string? whereClause = null);
    bool TableExists(string key, string tableName);

    // DDL Operations (requires ADOX)
    void CreateTable(string key, TableDefinition definition);
    void AlterTable(string key, string tableName, TableModification[] modifications);
    void DropTable(string key, string tableName);
    void RenameTable(string key, string oldName, string newName);
    void CreateRelationship(string key, RelationshipDefinition definition);
    void DropRelationship(string key, string relationshipName);
    void CreateIndex(string key, string tableName, IndexDefinition definition);
    void DropIndex(string key, string indexName);
}
```

### OleDbService Implementation Skeleton

```csharp
using System.Data;
using System.Data.OleDb;
using Microsoft.Extensions.Options;
using MS.Access.MCP.Server.Configuration;
using MS.Access.MCP.Server.Models;

namespace MS.Access.MCP.Server.Services;

public class OleDbService : IOleDbService, IDisposable
{
    private readonly IConnectionRegistry _registry;
    private readonly AccessMcpOptions _options;
    private readonly ILogger<OleDbService> _logger;
    private readonly Dictionary<string, OleDbConnection> _connections = new();
    private readonly SemaphoreSlim _semaphore;

    public OleDbService(
        IConnectionRegistry registry,
        IOptions<AccessMcpOptions> options,
        ILogger<OleDbService> logger)
    {
        _registry = registry;
        _options = options.Value;
        _logger = logger;
        _semaphore = new SemaphoreSlim(_options.MaxConnections);
    }

    public void Connect(string key, string databasePath, bool enablePooling = true)
    {
        if (!File.Exists(databasePath))
            throw new FileNotFoundException($"Database file not found: {databasePath}");

        if (_connections.ContainsKey(key))
            throw new InvalidOperationException($"Connection '{key}' already exists");

        _semaphore.Wait();
        try
        {
            var connectionString = BuildConnectionString(databasePath, enablePooling);
            var connection = new OleDbConnection(connectionString);
            connection.Open();

            _connections[key] = connection;
            _registry.Register(key, databasePath);

            _logger.LogInformation(
                "Connected to database {Path} with key {Key}", 
                databasePath, key);
        }
        catch
        {
            _semaphore.Release();
            throw;
        }
    }

    public void Disconnect(string key)
    {
        if (!_connections.TryGetValue(key, out var connection))
            throw new InvalidOperationException($"Connection '{key}' not found");

        try
        {
            connection.Close();
            connection.Dispose();
            _connections.Remove(key);
            _registry.Unregister(key);

            _logger.LogInformation("Disconnected database with key {Key}", key);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public DataTable ExecuteQuery(
        string key, 
        string sql, 
        Dictionary<string, object>? parameters = null)
    {
        var connection = GetConnection(key);
        
        using var command = new OleDbCommand(sql, connection);
        AddParameters(command, parameters);

        using var adapter = new OleDbDataAdapter(command);
        var dataTable = new DataTable();
        adapter.Fill(dataTable);

        _logger.LogDebug(
            "Query executed on {Key}: {Sql}, Rows returned: {Count}", 
            key, sql, dataTable.Rows.Count);

        return dataTable;
    }

    public int[] ExecuteTransaction(
        string key, 
        string[] sqlStatements, 
        Dictionary<string, object>[]? parameters = null)
    {
        var connection = GetConnection(key);
        var results = new int[sqlStatements.Length];

        using var transaction = connection.BeginTransaction();
        try
        {
            for (int i = 0; i < sqlStatements.Length; i++)
            {
                using var command = new OleDbCommand(sqlStatements[i], connection, transaction);
                AddParameters(command, parameters?[i]);
                results[i] = command.ExecuteNonQuery();
            }

            transaction.Commit();
            _logger.LogInformation(
                "Transaction committed on {Key}: {Count} statements executed", 
                key, sqlStatements.Length);

            return results;
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            _logger.LogError(ex, "Transaction rolled back on {Key}", key);
            throw;
        }
    }

    private OleDbConnection GetConnection(string key)
    {
        if (!_connections.TryGetValue(key, out var connection))
            throw new InvalidOperationException($"Connection '{key}' not found");

        if (connection.State != ConnectionState.Open)
            throw new InvalidOperationException($"Connection '{key}' is not open");

        return connection;
    }

    private string BuildConnectionString(string path, bool enablePooling)
    {
        var builder = new OleDbConnectionStringBuilder
        {
            Provider = "Microsoft.ACE.OLEDB.12.0",
            DataSource = path,
            PersistSecurityInfo = false
        };

        // Enable connection pooling if requested
        if (enablePooling && _options.EnableConnectionPooling)
        {
            builder["OLE DB Services"] = -1; // Enable all pooling services
        }
        else
        {
            builder["OLE DB Services"] = 0; // Disable pooling
        }

        return builder.ConnectionString;
    }

    private void AddParameters(
        OleDbCommand command, 
        Dictionary<string, object>? parameters)
    {
        if (parameters == null) return;

        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }
    }

    public void Dispose()
    {
        foreach (var connection in _connections.Values)
        {
            connection.Close();
            connection.Dispose();
        }
        _connections.Clear();
        _semaphore.Dispose();
    }
}
```

---

## Error Handling Strategy

### Error Categories

```csharp
namespace MS.Access.MCP.Server.Models;

public enum ErrorCategory
{
    // Connection errors
    ConnectionNotFound,
    ConnectionFailed,
    DatabaseNotFound,
    
    // Schema errors
    TableNotFound,
    ColumnNotFound,
    InvalidSchema,
    
    // Data errors
    QueryFailed,
    TransactionFailed,
    ConstraintViolation,
    
    // VBA errors
    VbaAccessDenied,
    CompilationFailed,
    ModuleNotFound,
    
    // System errors
    InsufficientPermissions,
    DatabaseCorrupted,
    DiskSpaceExhausted,
    
    // Configuration errors
    InvalidConfiguration,
    FeatureNotEnabled
}
```

### Standardized Error Response

```csharp
namespace MS.Access.MCP.Server.Utilities;

public static class CallToolResultFactory
{
    public static CallToolResult Success(string message, object? data = null)
    {
        var text = message;
        if (data != null)
        {
            var json = JsonSerializer.Serialize(data, new JsonSerializerOptions 
            { 
                WriteIndented = true 
            });
            text += $"\n\n{json}";
        }

        return new CallToolResult
        {
            Content = 
            [
                new TextContentBlock
                {
                    Text = text,
                    Type = "text"
                }
            ]
        };
    }

    public static CallToolResult Error(
        ErrorCategory category,
        string message,
        Exception? exception = null,
        string? helpText = null)
    {
        var errorText = $"âŒ Error ({category}): {message}";
        
        if (exception != null)
        {
            errorText += $"\n\nDetails: {exception.Message}";
            
            // Include inner exception if present
            if (exception.InnerException != null)
            {
                errorText += $"\n\nInner Exception: {exception.InnerException.Message}";
            }
        }

        if (!string.IsNullOrEmpty(helpText))
        {
            errorText += $"\n\nðŸ’¡ Help: {helpText}";
        }

        return new CallToolResult
        {
            IsError = true,
            Content = 
            [
                new TextContentBlock
                {
                    Text = errorText,
                    Type = "text"
                }
            ]
        };
    }

    public static CallToolResult Warning(string message, string? details = null)
    {
        var text = $"âš ï¸ Warning: {message}";
        if (!string.IsNullOrEmpty(details))
        {
            text += $"\n\n{details}";
        }

        return new CallToolResult
        {
            Content = 
            [
                new TextContentBlock
                {
                    Text = text,
                    Type = "text"
                }
            ]
        };
    }
}
```

### Usage Example

```csharp
[McpServerTool]
public static CallToolResult GetTable(IOleDbService service, string key, string tableName)
{
    try
    {
        if (!service.TableExists(key, tableName))
        {
            return CallToolResultFactory.Error(
                ErrorCategory.TableNotFound,
                $"Table '{tableName}' does not exist in database '{key}'",
                helpText: "Use get_tables tool to list available tables");
        }

        var schema = service.GetTableSchema(key, tableName);
        return CallToolResultFactory.Success(
            $"Schema for table '{tableName}'",
            schema);
    }
    catch (OleDbException ex) when (ex.Errors[0].NativeError == -2147467259)
    {
        return CallToolResultFactory.Error(
            ErrorCategory.ConnectionFailed,
            "Database connection failed",
            ex,
            "Ensure the database file exists and is not locked by another process");
    }
    catch (Exception ex)
    {
        return CallToolResultFactory.Error(
            ErrorCategory.QueryFailed,
            "Unexpected error retrieving table schema",
            ex);
    }
}
```

---

## Configuration Management

### Multi-Environment Support

```csharp
// Program.cs
builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", 
                 optional: true, reloadOnChange: true)
    .AddEnvironmentVariables("ACCESS_MCP_")
    .AddCommandLine(args);
```

**appsettings.Development.json:**
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "MS.Access.MCP.Server": "Trace"
    }
  },
  "AccessMcp": {
    "DefaultDatabasePath": "C:\\Dev\\TestDatabases\\Development.accdb",
    "BackupBeforeModifications": true,
    "CompactOnConnect": false
  }
}
```

**appsettings.Production.json:**
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Warning",
      "MS.Access.MCP.Server": "Information"
    }
  },
  "AccessMcp": {
    "DefaultDatabasePath": null,
    "BackupBeforeModifications": true,
    "CompactOnConnect": true
  }
}
```

### Environment Variable Override

```bash
# Override via environment variables
export ACCESS_MCP_MaxConnections=20
export ACCESS_MCP_EnableConnectionPooling=true
export ACCESS_MCP_DefaultDatabasePath="/data/production.accdb"
```

---

## Testing Framework

### Unit Test Structure

```csharp
using Xunit;
using Moq;
using Microsoft.Extensions.Logging;
using MS.Access.MCP.Server.Services;
using MS.Access.MCP.Server.Tools;

namespace MS.Access.MCP.Server.Tests.Tools;

public class SchemaDiscoveryToolsTests
{
    private readonly Mock<IOleDbService> _mockOleDbService;
    private readonly Mock<ILogger<SchemaDiscoveryTools>> _mockLogger;

    public SchemaDiscoveryToolsTests()
    {
        _mockOleDbService = new Mock<IOleDbService>();
        _mockLogger = new Mock<ILogger<SchemaDiscoveryTools>>();
    }

    [Fact]
    public void GetTables_ReturnsTableList_WhenConnectionExists()
    {
        // Arrange
        var expectedTables = new[] { "Customers", "Orders", "Products" };
        _mockOleDbService
            .Setup(s => s.GetTables("test_db", true))
            .Returns(expectedTables);

        // Act
        var result = SchemaDiscoveryTools.GetTables(
            _mockOleDbService.Object,
            _mockLogger.Object,
            "test_db");

        // Assert
        Assert.NotNull(result);
        Assert.False(result.IsError);
        Assert.Single(result.Content);
        Assert.Contains("Customers", result.Content[0].Text);
        Assert.Contains("Orders", result.Content[0].Text);
        Assert.Contains("Products", result.Content[0].Text);
    }

    [Fact]
    public void GetTables_ReturnsError_WhenConnectionNotFound()
    {
        // Arrange
        _mockOleDbService
            .Setup(s => s.GetTables("invalid_key", true))
            .Throws(new InvalidOperationException("Connection 'invalid_key' not found"));

        // Act
        var result = SchemaDiscoveryTools.GetTables(
            _mockOleDbService.Object,
            _mockLogger.Object,
            "invalid_key");

        // Assert
        Assert.NotNull(result);
        Assert.True(result.IsError);
        Assert.Contains("Connection 'invalid_key' not found", result.Content[0].Text);
    }
}
```

### Integration Test with Real Database

```csharp
using Xunit;
using System.IO;
using MS.Access.MCP.Server.Services;

namespace MS.Access.MCP.Server.Tests.Integration;

public class OleDbServiceIntegrationTests : IDisposable
{
    private readonly string _testDbPath;
    private readonly OleDbService _service;
    private const string TestKey = "test_integration";

    public OleDbServiceIntegrationTests()
    {
        // Copy test database to temporary location
        _testDbPath = Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid()}.accdb");
        File.Copy("TestDatabases/Minimal.accdb", _testDbPath);

        // Initialize service
        var registry = new ConnectionRegistry();
        var options = Options.Create(new AccessMcpOptions());
        var logger = new Mock<ILogger<OleDbService>>().Object;
        _service = new OleDbService(registry, options, logger);
    }

    [Fact]
    public void CanConnectAndQueryDatabase()
    {
        // Arrange & Act
        _service.Connect(TestKey, _testDbPath);
        var tables = _service.GetTables(TestKey);

        // Assert
        Assert.NotEmpty(tables);
        Assert.True(_service.IsConnected(TestKey));
    }

    [Fact]
    public void CanExecuteParameterizedQuery()
    {
        // Arrange
        _service.Connect(TestKey, _testDbPath);
        var sql = "SELECT * FROM Customers WHERE Country = ?";
        var parameters = new Dictionary<string, object> { { "@Country", "USA" } };

        // Act
        var result = _service.ExecuteQuery(TestKey, sql, parameters);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Rows.Count >= 0);
    }

    [Fact]
    public void TransactionCommitsSuccessfully()
    {
        // Arrange
        _service.Connect(TestKey, _testDbPath);
        var statements = new[]
        {
            "INSERT INTO TestTable (Name) VALUES (?)",
            "INSERT INTO TestTable (Name) VALUES (?)"
        };
        var parameters = new[]
        {
            new Dictionary<string, object> { { "@Name", "Test1" } },
            new Dictionary<string, object> { { "@Name", "Test2" } }
        };

        // Act
        var results = _service.ExecuteTransaction(TestKey, statements, parameters);

        // Assert
        Assert.Equal(2, results.Length);
        Assert.All(results, r => Assert.Equal(1, r));
    }

    public void Dispose()
    {
        _service.Dispose();
        if (File.Exists(_testDbPath))
            File.Delete(_testDbPath);
    }
}
```

### Protocol Compliance Test

```csharp
using Xunit;
using System.Text.Json;
using ModelContextProtocol.Protocol;

namespace MS.Access.MCP.Server.Tests.Integration;

public class ProtocolComplianceTests
{
    [Fact]
    public void AllToolsReturnValidCallToolResult()
    {
        // Get all tool methods via reflection
        var toolTypes = typeof(Program).Assembly.GetTypes()
            .Where(t => t.GetCustomAttributes(typeof(McpServerToolTypeAttribute), false).Any());

        foreach (var type in toolTypes)
        {
            var methods = type.GetMethods()
                .Where(m => m.GetCustomAttributes(typeof(McpServerToolAttribute), false).Any());

            foreach (var method in methods)
            {
                // Verify return type
                var returnType = method.ReturnType;
                if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(Task<>))
                {
                    returnType = returnType.GetGenericArguments()[0];
                }

                Assert.True(
                    returnType == typeof(CallToolResult) || 
                    returnType == typeof(string) ||
                    returnType.IsPrimitive,
                    $"Tool {type.Name}.{method.Name} must return CallToolResult or auto-convertible type");
            }
        }
    }

    [Fact]
    public void CallToolResultSerializesCorrectly()
    {
        // Arrange
        var result = new CallToolResult
        {
            Content = 
            [
                new TextContentBlock
                {
                    Text = "Test content",
                    Type = "text"
                }
            ],
            IsError = false
        };

        // Act
        var json = JsonSerializer.Serialize(result);
        var deserialized = JsonSerializer.Deserialize<CallToolResult>(json);

        // Assert
        Assert.NotNull(deserialized);
        Assert.False(deserialized.IsError);
        Assert.Single(deserialized.Content);
        Assert.Equal("text", deserialized.Content[0].Type);
        Assert.Equal("Test content", ((TextContentBlock)deserialized.Content[0]).Text);
    }
}
```

---

## Build and Deployment

### .csproj Configuration

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0-windows</TargetFramework>
    <PlatformTarget>x64</PlatformTarget>
    <RuntimeIdentifier>win-x64</RuntimeIdentifier>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <LangVersion>12</LangVersion>
    
    <!-- Assembly metadata -->
    <AssemblyName>access-mcp-server</AssemblyName>
    <Version>2.0.0</Version>
    <Authors>Your Name</Authors>
    <Company>Your Organization</Company>
    <Product>Access MCP Server</Product>
    <Description>Model Context Protocol server for Microsoft Access database automation</Description>
    <Copyright>Copyright Â© 2025</Copyright>
    <PackageLicenseExpression>MIT</PackageLicenseExpression>
    <RepositoryUrl>https://github.com/fieldcommissioner/Claude-access-mcp</RepositoryUrl>
    <RepositoryType>git</RepositoryType>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="ModelContextProtocol" Version="0.3.0-preview.3" />
    <PackageReference Include="Microsoft.Extensions.Hosting" Version="8.0.0" />
    <PackageReference Include="Microsoft.Extensions.Logging.Console" Version="8.0.0" />
    <PackageReference Include="Microsoft.Extensions.Configuration.Json" Version="8.0.0" />
    <PackageReference Include="Microsoft.Extensions.Configuration.EnvironmentVariables" Version="8.0.0" />
    <PackageReference Include="Microsoft.Extensions.Configuration.CommandLine" Version="8.0.0" />
    <PackageReference Include="System.Data.OleDb" Version="9.0.0" />
  </ItemGroup>

  <!-- Optional: Include COM Interop reference if installed -->
  <ItemGroup Condition="Exists('$(MSBuildProgramFiles32)\Microsoft Visual Studio\2022\Professional\Visual Studio Tools for Office\PIA\Office15\Microsoft.Office.Interop.Access.dll')">
    <Reference Include="Microsoft.Office.Interop.Access">
      <HintPath>$(MSBuildProgramFiles32)\Microsoft Visual Studio\2022\Professional\Visual Studio Tools for Office\PIA\Office15\Microsoft.Office.Interop.Access.dll</HintPath>
      <EmbedInteropTypes>true</EmbedInteropTypes>
    </Reference>
  </ItemGroup>

  <!-- Copy appsettings.json to output -->
  <ItemGroup>
    <None Update="appsettings.json">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </None>
    <None Update="appsettings.*.json">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
      <DependentUpon>appsettings.json</DependentUpon>
    </None>
  </ItemGroup>
</Project>
```

### Build Scripts

**build-release.ps1:**
```powershell
#!/usr/bin/env pwsh
# Build release package for Access MCP Server

param(
    [string]$Version = "2.0.0",
    [string]$Configuration = "Release",
    [string]$OutputDir = "./publish"
)

Write-Host "Building Access MCP Server v$Version..." -ForegroundColor Green

# Clean previous builds
if (Test-Path $OutputDir) {
    Remove-Item $OutputDir -Recurse -Force
}

# Restore dependencies
Write-Host "Restoring dependencies..." -ForegroundColor Yellow
dotnet restore

# Build project
Write-Host "Building project..." -ForegroundColor Yellow
dotnet build --configuration $Configuration --no-restore

# Run tests
Write-Host "Running tests..." -ForegroundColor Yellow
dotnet test --configuration $Configuration --no-build --verbosity normal

if ($LASTEXITCODE -ne 0) {
    Write-Host "Tests failed! Aborting build." -ForegroundColor Red
    exit 1
}

# Publish self-contained executable
Write-Host "Publishing self-contained executable..." -ForegroundColor Yellow
dotnet publish `
    --configuration $Configuration `
    --runtime win-x64 `
    --self-contained true `
    --output "$OutputDir/win-x64" `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:Version=$Version

# Copy documentation
Write-Host "Copying documentation..." -ForegroundColor Yellow
Copy-Item -Path "./docs/*" -Destination "$OutputDir/docs" -Recurse
Copy-Item -Path "./README.md" -Destination "$OutputDir/"
Copy-Item -Path "./LICENSE" -Destination "$OutputDir/"

# Create example configuration
$exampleConfig = @{
    "mcpServers" = @{
        "access-mcp-server" = @{
            "type" = "stdio"
            "command" = "C:\path\to\access-mcp-server.exe"
            "args" = @()
        }
    }
} | ConvertTo-Json -Depth 10

$exampleConfig | Out-File -FilePath "$OutputDir/claude_desktop_config.example.json" -Encoding UTF8

Write-Host "Build complete! Output in $OutputDir" -ForegroundColor Green
Write-Host "Executable: $OutputDir/win-x64/access-mcp-server.exe" -ForegroundColor Cyan
```

### Deployment Checklist

**deployment_checklist.md:**
```markdown
# Access MCP Server Deployment Checklist

## Prerequisites
- [ ] Windows 10/11 (64-bit) or Windows Server 2016+
- [ ] .NET 8.0 Runtime installed
- [ ] Access Database Engine 2016 Redistributable (64-bit) installed
- [ ] Sufficient disk space (minimum 100MB)
- [ ] NTFS permissions on database folders (Read, Write, Create, Delete)

## Installation Steps
1. [ ] Download latest release from GitHub
2. [ ] Extract to installation directory (e.g., C:\Program Files\AccessMCPServer)
3. [ ] Copy appsettings.json to installation directory
4. [ ] Edit appsettings.json with your configuration
5. [ ] Run verify-environment.ps1 to check prerequisites
6. [ ] Test with MCP Inspector: `npx @modelcontextprotocol/inspector ./access-mcp-server.exe`
7. [ ] Configure Claude Desktop (see claude_desktop_config.example.json)
8. [ ] Restart Claude Desktop
9. [ ] Verify tools appear in Claude Desktop

## Configuration
- [ ] Set DefaultDatabasePath if desired
- [ ] Configure MaxConnections based on usage
- [ ] Enable/disable COM Interop based on requirements
- [ ] Configure logging levels appropriately
- [ ] Set up backup paths if BackupBeforeModifications=true

## Testing
- [ ] Connect to test database
- [ ] Execute sample queries
- [ ] Test schema operations
- [ ] Verify error handling
- [ ] Check log output (should be stderr only)

## Security
- [ ] Ensure database files have appropriate NTFS permissions
- [ ] Review connection string security
- [ ] Configure firewall rules if needed
- [ ] Set appropriate logging levels for production

## Post-Deployment
- [ ] Monitor logs for errors
- [ ] Test database operations with Claude
- [ ] Verify performance metrics
- [ ] Document any custom configuration
- [ ] Schedule regular database compacts if needed
```

---

## Code Standards

### Naming Conventions

- **Classes:** PascalCase (`OleDbService`, `ConnectionRegistry`)
- **Interfaces:** IPascalCase (`IOleDbService`, `IConnectionRegistry`)
- **Methods:** PascalCase (`GetTables`, `ExecuteQuery`)
- **Parameters:** camelCase (`databasePath`, `tableName`)
- **Private fields:** _camelCase (`_connectionRegistry`, `_logger`)
- **Constants:** PascalCase (`MaxConnectionTimeout`)
- **Tool names:** snake_case (`get_tables`, `execute_transaction`)

### Documentation Standards

```csharp
/// <summary>
/// Executes a parameterized query against the specified database connection.
/// </summary>
/// <param name="key">The connection identifier</param>
/// <param name="sql">The SQL query to execute (must be SELECT statement)</param>
/// <param name="parameters">Optional named parameters for the query</param>
/// <returns>DataTable containing query results</returns>
/// <exception cref="InvalidOperationException">
/// Thrown when the connection key is not found or connection is not open
/// </exception>
/// <exception cref="OleDbException">
/// Thrown when the SQL execution fails
/// </exception>
/// <remarks>
/// This method uses positional parameters (?) in Access SQL.
/// Parameter names are for readability only; order matters.
/// </remarks>
/// <example>
/// <code>
/// var sql = "SELECT * FROM Customers WHERE Country = ?";
/// var parameters = new Dictionary&lt;string, object&gt; { { "@Country", "USA" } };
/// var result = service.ExecuteQuery("db1", sql, parameters);
/// </code>
/// </example>
public DataTable ExecuteQuery(
    string key, 
    string sql, 
    Dictionary<string, object>? parameters = null)
{
    // Implementation
}
```

### Logging Guidelines

```csharp
// CORRECT: All logging to stderr via ILogger
_logger.LogInformation("Connected to database {Path} with key {Key}", dbPath, key);
_logger.LogWarning("Connection pooling disabled for connection {Key}", key);
_logger.LogError(ex, "Failed to execute query on connection {Key}: {Sql}", key, sql);

// INCORRECT: Direct console writes (breaks JSON-RPC protocol)
Console.WriteLine("Connected to database"); // âŒ NEVER DO THIS
Console.Error.WriteLine("Error occurred"); // âŒ Use ILogger instead
Debug.WriteLine("Debug message"); // âŒ Use ILogger.LogDebug
```

### Error Handling Guidelines

```csharp
// CORRECT: Catch specific exceptions, return IsError=true
try
{
    var result = _service.GetTables(key);
    return CallToolResultFactory.Success("Tables retrieved", result);
}
catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
{
    return CallToolResultFactory.Error(
        ErrorCategory.ConnectionNotFound,
        $"Connection '{key}' not found",
        ex,
        "Use list_connections to see active connections");
}
catch (OleDbException ex)
{
    return CallToolResultFactory.Error(
        ErrorCategory.QueryFailed,
        "Database query failed",
        ex);
}

// INCORRECT: Throwing exceptions to protocol layer
try
{
    return _service.GetTables(key); // âŒ Unhandled exceptions break protocol
}
catch (Exception)
{
    throw; // âŒ Don't rethrow to MCP SDK
}
```

---

## Appendix: Complete Tool Catalog

### Phase 1: Core Data Operations (15 tools)

**Connection Management (4):**
1. `connect_database(path, key, enablePooling?)` - Connect to database
2. `disconnect_database(key)` - Close connection
3. `list_connections()` - Show active connections
4. `is_connected(key)` - Check connection status

**Schema Discovery (6):**
5. `get_tables(key, excludeSystem?)` - List tables
6. `get_table_schema(key, tableName)` - Get column definitions
7. `get_indexes(key, tableName)` - List indexes
8. `get_relationships(key)` - Get foreign keys
9. `get_queries(key)` - List saved queries
10. `get_query_definition(key, queryName)` - Get query SQL

**Data Operations (5):**
11. `query_data(key, sql, params?)` - Execute SELECT
12. `execute_update(key, sql, params?)` - Execute INSERT/UPDATE/DELETE
13. `execute_transaction(key, operations[])` - Multi-statement transaction
14. `get_record_count(key, tableName, where?)` - Count records
15. `table_exists(key, tableName)` - Check existence

### Phase 2: Schema Management (10 tools)

**Table Operations (4):**
16. `create_table(key, definition)` - Create table
17. `alter_table(key, tableName, modifications)` - Modify table
18. `drop_table(key, tableName)` - Delete table
19. `rename_table(key, oldName, newName)` - Rename table

**Relationship Management (3):**
20. `create_relationship(key, definition)` - Add foreign key
21. `drop_relationship(key, relationshipName)` - Remove foreign key
22. `get_relationship_details(key, relationshipName)` - Get details

**Index Management (3):**
23. `create_index(key, tableName, fields[], unique?, primary?)` - Create index
24. `drop_index(key, indexName)` - Remove index
25. `analyze_index_usage(key, tableName)` - Index statistics

### Phase 3: VBA Code Manipulation (10 tools)

26. `list_vba_modules(key)` - Enumerate modules
27. `get_vba_code(key, moduleName)` - Read module source
28. `set_vba_code(key, moduleName, code)` - Write module source
29. `add_vba_procedure(key, moduleName, procedureCode)` - Append procedure
30. `export_vba_to_files(key, outputDir)` - Version control export
31. `import_vba_from_files(key, inputDir)` - Import from files
32. `get_vba_references(key)` - List library references
33. `check_broken_references(key)` - Detect broken references
34. `compile_vba(key)` - Trigger compilation
35. `get_vba_project_properties(key)` - Get project metadata

### Phase 4: Forms and Reports (8 tools)

36. `list_forms(key)` - Get form names
37. `list_reports(key)` - Get report names
38. `get_form_controls(key, formName)` - Read control hierarchy
39. `get_control_properties(key, formName, controlName)` - Get properties
40. `export_form_to_text(key, formName)` - Version control export
41. `import_form_from_text(key, formData)` - Import from version control
42. `export_report_to_text(key, reportName)` - Version control export
43. `import_report_from_text(key, reportData)` - Import from version control

### Phase 5: Advanced Operations (7 tools)

44. `compact_database(key)` - Compact and repair
45. `analyze_database(key)` - Performance analysis
46. `get_database_properties(key)` - Get file metadata
47. `backup_database(key, backupPath)` - Create backup
48. `split_database(key, backendPath)` - Front-end/back-end split
49. `query_system_tables(key, tableName, filter?)` - Read MSysObjects
50. `get_object_dependencies(key, objectName)` - Dependency graph

---

**Document Version:** 1.0  
**Last Updated:** October 7, 2025  
**Status:** Ready for Implementation