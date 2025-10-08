using System.ComponentModel;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Services;

namespace MS.Access.MCP.Server.Tools;

/// <summary>
/// MCP tools for managing database connections.
/// </summary>
[McpServerToolType]
public static class ConnectionTools
{
    /// <summary>
    /// Connect to an Access database with a unique key identifier.
    /// </summary>
    [McpServerTool]
    [Description("Connect to a Microsoft Access database (.accdb or .mdb file) with a unique connection key")]
    public static CallToolResult ConnectDatabase(
        IOleDbService oleDbService,
        ILogger logger,
        string path,
        string key,
        bool? enablePooling = true)
    {
        try
        {
            logger.LogInformation(
                "Attempting to connect to database at {Path} with key {Key}", 
                path, key);

            // Validate parameters
            if (string.IsNullOrWhiteSpace(path))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Database path cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Connection key cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            // Defensive: handle nullable parameter
            bool pooling = enablePooling ?? true;

            // Attempt connection
            oleDbService.Connect(key, path, pooling);

            logger.LogInformation(
                "Successfully connected to {Path} with key {Key}", 
                path, key);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Successfully connected to database\n" +
                               $"Key: {key}\n" +
                               $"Path: {path}\n" +
                               $"Connection pooling: {(pooling ? "Enabled" : "Disabled")}",
                        Type = "text"
                    }
                ]
            };
        }
        catch (FileNotFoundException ex)
        {
            logger.LogError(ex, "Database file not found: {Path}", path);
            
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Database file not found\n" +
                               $"Path: {path}\n\n" +
                               $"💡 Tip: Verify the file path is correct and the file exists",
                        Type = "text"
                    }
                ]
            };
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("already exists"))
        {
            logger.LogWarning("Connection key {Key} already in use", key);
            
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Connection key '{key}' is already in use\n\n" +
                               $"💡 Tip: Use list_connections to see active connections, " +
                               $"or use disconnect_database to close the existing connection first",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to connect to database");
            
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error connecting to database: {ex.Message}\n\n" +
                               $"💡 Tip: Ensure the Access Database Engine is installed and " +
                               $"the database file is not locked by another application",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Disconnect from a database and release resources.
    /// </summary>
    [McpServerTool]
    [Description("Disconnect from an Access database and release the connection")]
    public static CallToolResult DisconnectDatabase(
        IOleDbService oleDbService,
        ILogger logger,
        string key)
    {
        try
        {
            logger.LogInformation("Attempting to disconnect database with key {Key}", key);

            // Validate parameter
            if (string.IsNullOrWhiteSpace(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Connection key cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            // Attempt disconnection
            oleDbService.Disconnect(key);

            logger.LogInformation("Successfully disconnected database with key {Key}", key);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Successfully disconnected database\nKey: {key}",
                        Type = "text"
                    }
                ]
            };
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            logger.LogWarning("Connection key {Key} not found", key);
            
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Connection '{key}' not found\n\n" +
                               $"💡 Tip: Use list_connections to see active connections",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to disconnect database");
            
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error disconnecting database: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// List all active database connections.
    /// </summary>
    [McpServerTool]
    [Description("List all active database connections with their keys, paths, and connection times")]
    public static CallToolResult ListConnections(
        IConnectionRegistry registry,
        ILogger logger)
    {
        try
        {
            logger.LogDebug("Retrieving list of active connections");

            var connections = registry.GetAllConnections().ToList();

            if (connections.Count == 0)
            {
                return new CallToolResult
                {
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "No active database connections\n\n" +
                                   "💡 Tip: Use connect_database to establish a connection",
                            Type = "text"
                        }
                    ]
                };
            }

            // Format connections as JSON for better readability
            var connectionsJson = JsonSerializer.Serialize(
                connections, 
                new JsonSerializerOptions 
                { 
                    WriteIndented = true 
                });

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Active database connections ({connections.Count}):\n\n{connectionsJson}",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to retrieve connection list");
            
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error retrieving connections: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Check if a database connection is active.
    /// </summary>
    [McpServerTool]
    [Description("Check if a specific database connection is active and ready")]
    public static CallToolResult IsConnected(
        IOleDbService oleDbService,
        ILogger logger,
        string key)
    {
        try
        {
            logger.LogDebug("Checking connection status for key {Key}", key);

            // Validate parameter
            if (string.IsNullOrWhiteSpace(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Connection key cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            bool isActive = oleDbService.IsConnected(key);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = isActive 
                            ? $"✓ Connection '{key}' is active and ready"
                            : $"✗ Connection '{key}' is not active\n\n" +
                              $"💡 Tip: Use connect_database to establish a connection",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to check connection status");
            
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error checking connection status: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }
}
