using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Services;
using MS.Access.MCP.Server.Utilities;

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
        string path,
        string key,
        bool? enablePooling = true)
    {
        try
        {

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

            // Validate database compatibility with installed ACE version (only if file exists)
            if (File.Exists(path))
            {
                var compatibilityResult = AceVersionDetector.ValidateDatabaseCompatibility(path);
                if (!compatibilityResult.IsCompatible)
                {
                    var errorMessage = $"Error: Database compatibility issue\n\n" +
                                     $"{compatibilityResult.ErrorMessage}\n\n" +
                                     $"Database: {path}\n" +
                                     $"Required: {compatibilityResult.RequiredVersion}\n" +
                                     $"Installed: {compatibilityResult.InstalledVersion}";

                    if (compatibilityResult.DetectedFormat != null)
                    {
                        errorMessage += $"\nDetected Format: {compatibilityResult.DetectedFormat}";
                    }

                    if (compatibilityResult.RemediationSteps != null)
                    {
                        errorMessage += "\n\nHow to fix:\n" + string.Join("\n", compatibilityResult.RemediationSteps);
                    }

                    return new CallToolResult
                    {
                        IsError = true,
                        Content =
                        [
                            new TextContentBlock
                            {
                                Text = errorMessage,
                                Type = "text"
                            }
                        ]
                    };
                }
            }

            // Defensive: handle nullable parameter
            bool pooling = enablePooling ?? true;

            // Attempt connection
            oleDbService.Connect(key, path, pooling);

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
        IConnectionRegistry registry,
        IComInteropService comInteropService,
        string key)
    {
        try
        {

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

            // Get the database path before disconnecting so we can close COM connections
            string? databasePath = null;
            var connection = registry.GetAllConnections().FirstOrDefault(c => c.Key == key);
            if (connection != null)
            {
                databasePath = connection.Path;
            }

            // Attempt disconnection (ADO.NET)
            oleDbService.Disconnect(key);

            // Also close any COM Interop connections (MSACCESS.EXE processes)
            // This ensures file locks are fully released
            if (!string.IsNullOrEmpty(databasePath))
            {
                try
                {
                    // This will terminate any MSACCESS.EXE process associated with this database
                    // using the enhanced process termination logic from BUG-010 fix
                    comInteropService.CloseDatabase(databasePath);
                }
                catch (Exception ex)
                {
                    // If there's no COM connection, it's fine - just log and continue
                    // The main ADO.NET disconnection already succeeded
                    System.Diagnostics.Debug.WriteLine($"Note: No COM connection to close for {databasePath}: {ex.Message}");
                }
            }

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Successfully disconnected database\nKey: {key}\n\n" +
                               $"All connections (ADO.NET and COM Interop) have been closed and file locks released.",
                        Type = "text"
                    }
                ]
            };
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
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
        IConnectionRegistry registry)
    {
        try
        {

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
        string key)
    {
        try
        {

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
