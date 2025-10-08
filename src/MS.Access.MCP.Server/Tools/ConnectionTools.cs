using System.ComponentModel;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Configuration;
using MS.Access.MCP.Server.Services;

namespace MS.Access.MCP.Server.Tools;

/// <summary>
/// MCP tools for managing Access database connections
/// </summary>
[McpServerToolType]
public static class ConnectionTools
{
    /// <summary>
    /// Connect to an Access database (.accdb or .mdb file)
    /// </summary>
    [McpServerTool]
    [Description("Connect to a Microsoft Access database file. Provide a unique key to identify this connection for future operations. Optionally enable connection pooling for better performance.")]
    public static CallToolResult ConnectDatabase(
        IOleDbService oleDbService,
        IConnectionRegistry registry,
        IOptions<AccessMcpOptions> options,
        ILogger logger,
        string key,
        string? path = null,
        bool enablePooling = true)
    {
        try
        {
            // Validate key parameter
            if (string.IsNullOrWhiteSpace(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Connection key cannot be empty.\n\n" +
                                   "💡 Provide a unique identifier for this connection (e.g., 'main_db', 'backup_db').",
                            Type = "text"
                        }
                    ]
                };
            }

            // Check if key already exists
            if (registry.IsConnected(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: Connection with key '{key}' already exists.\n\n" +
                                   "💡 Use a different key or disconnect the existing connection first with disconnect_database.",
                            Type = "text"
                        }
                    ]
                };
            }

            // Resolve database path
            string databasePath;
            if (!string.IsNullOrWhiteSpace(path))
            {
                databasePath = path;
            }
            else if (!string.IsNullOrWhiteSpace(options.Value.DefaultDatabasePath))
            {
                databasePath = options.Value.DefaultDatabasePath;
                logger.LogInformation(
                    "No path provided for key {Key}, using default path from configuration", 
                    key);
            }
            else
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: No database path provided and no default path configured.\n\n" +
                                   "💡 Either:\n" +
                                   "  1. Provide the 'path' parameter with the full path to your .accdb or .mdb file\n" +
                                   "  2. Configure 'DefaultDatabasePath' in appsettings.json",
                            Type = "text"
                        }
                    ]
                };
            }

            // Validate file exists
            if (!File.Exists(databasePath))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: Database file not found at path: {databasePath}\n\n" +
                                   "💡 Verify the file path is correct and the file exists.",
                            Type = "text"
                        }
                    ]
                };
            }

            // Validate file extension
            string extension = Path.GetExtension(databasePath).ToLowerInvariant();
            if (extension != ".accdb" && extension != ".mdb")
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: Invalid file type '{extension}'. Expected .accdb or .mdb file.\n\n" +
                                   "💡 Provide a valid Microsoft Access database file.",
                            Type = "text"
                        }
                    ]
                };
            }

            // Attempt connection
            oleDbService.Connect(key, databasePath, enablePooling);

            logger.LogInformation(
                "Successfully connected to database at {Path} with key {Key} (Pooling: {Pooling})",
                databasePath,
                key,
                enablePooling);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Successfully connected to database\n\n" +
                               $"Key: {key}\n" +
                               $"Path: {databasePath}\n" +
                               $"Connection Pooling: {(enablePooling ? "Enabled" : "Disabled")}\n\n" +
                               $"Use this key ('{key}') for all future operations on this database.",
                        Type = "text"
                    }
                ]
            };
        }
        catch (UnauthorizedAccessException ex)
        {
            logger.LogError(ex, "Access denied to database file for key {Key}", key);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Access denied to database file.\n\n" +
                               $"Details: {ex.Message}\n\n" +
                               "💡 Ensure you have read/write permissions on the database file and its directory.",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to connect to database with key {Key}", key);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Failed to connect to database.\n\n" +
                               $"Details: {ex.Message}\n\n" +
                               "💡 Common causes:\n" +
                               "  - Database file is locked by another process (Access, Excel, etc.)\n" +
                               "  - Database is corrupted\n" +
                               "  - Access Database Engine not installed\n" +
                               "  - Insufficient permissions on database folder",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Disconnect from an Access database
    /// </summary>
    [McpServerTool]
    [Description("Close and disconnect from an Access database connection. Use the same key that was provided when connecting.")]
    public static CallToolResult DisconnectDatabase(
        IOleDbService oleDbService,
        IConnectionRegistry registry,
        ILogger logger,
        string key)
    {
        try
        {
            // Validate key parameter
            if (string.IsNullOrWhiteSpace(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Connection key cannot be empty.\n\n" +
                                   "💡 Provide the key of the connection to disconnect.",
                            Type = "text"
                        }
                    ]
                };
            }

            // Check if connection exists
            if (!registry.IsConnected(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: No active connection found with key '{key}'.\n\n" +
                                   "💡 Use list_connections to see all active connections.",
                            Type = "text"
                        }
                    ]
                };
            }

            // Get path before disconnecting (for logging)
            string? path = registry.GetDatabasePath(key);

            // Disconnect
            oleDbService.Disconnect(key);

            logger.LogInformation(
                "Successfully disconnected database with key {Key} (was connected to {Path})",
                key,
                path ?? "unknown");

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Successfully disconnected from database\n\n" +
                               $"Key: {key}\n" +
                               $"Path: {path ?? "unknown"}\n\n" +
                               "Connection closed and resources released.",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to disconnect database with key {Key}", key);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Failed to disconnect from database.\n\n" +
                               $"Details: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// List all active database connections
    /// </summary>
    [McpServerTool]
    [Description("Get a list of all currently active database connections with their keys and file paths.")]
    public static CallToolResult ListConnections(
        IConnectionRegistry registry,
        ILogger logger)
    {
        try
        {
            var connections = registry.GetAllConnections();

            if (!connections.Any())
            {
                return new CallToolResult
                {
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "No active database connections.\n\n" +
                                   "💡 Use connect_database to establish a connection first.",
                            Type = "text"
                        }
                    ]
                };
            }

            var connectionList = string.Join("\n", 
                connections.Select((conn, index) => 
                    $"{index + 1}. Key: '{conn.Key}'\n" +
                    $"   Path: {conn.Path}\n" +
                    $"   Connected: {conn.ConnectedAt:yyyy-MM-dd HH:mm:ss}"));

            logger.LogDebug("Listed {Count} active connection(s)", connections.Count());

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Active Database Connections ({connections.Count()}):\n\n{connectionList}",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to list connections");
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Failed to list connections.\n\n" +
                               $"Details: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Check if a database connection is active
    /// </summary>
    [McpServerTool]
    [Description("Check whether a database connection with the specified key is currently active and ready for operations.")]
    public static CallToolResult IsConnected(
        IConnectionRegistry registry,
        ILogger logger,
        string key)
    {
        try
        {
            // Validate key parameter
            if (string.IsNullOrWhiteSpace(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Connection key cannot be empty.\n\n" +
                                   "💡 Provide the key of the connection to check.",
                            Type = "text"
                        }
                    ]
                };
            }

            bool isConnected = registry.IsConnected(key);
            string? path = isConnected ? registry.GetDatabasePath(key) : null;

            logger.LogDebug("Connection status check for key {Key}: {IsConnected}", key, isConnected);

            if (isConnected)
            {
                return new CallToolResult
                {
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"✓ Connection '{key}' is ACTIVE\n\n" +
                                   $"Path: {path ?? "unknown"}\n\n" +
                                   "This connection is ready for database operations.",
                            Type = "text"
                        }
                    ]
                };
            }
            else
            {
                return new CallToolResult
                {
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"✗ Connection '{key}' is NOT ACTIVE\n\n" +
                                   "💡 Use connect_database to establish a connection with this key.",
                            Type = "text"
                        }
                    ]
                };
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to check connection status for key {Key}", key);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Failed to check connection status.\n\n" +
                               $"Details: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }
}