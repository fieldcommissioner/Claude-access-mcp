using System.ComponentModel;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Services;

namespace MS.Access.MCP.Server.Tools;

/// <summary>
/// MCP tools for discovering Access database schema
/// </summary>
[McpServerToolType]
public static class SchemaDiscoveryTools
{
    /// <summary>
    /// Get list of tables in the database
    /// </summary>
    [McpServerTool]
    [Description("Get a list of all tables in an Access database. Optionally exclude system tables.")]
    public static CallToolResult GetTables(
        IOleDbService oleDbService,
        IConnectionRegistry registry,
        ILogger logger,
        string key,
        bool excludeSystem = true)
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
                                   "💡 Provide the key of an active database connection.",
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
                                   "💡 Use connect_database first to establish a connection.",
                            Type = "text"
                        }
                    ]
                };
            }

            // Get tables
            var tables = oleDbService.GetTables(key, excludeSystem).ToList();

            if (!tables.Any())
            {
                return new CallToolResult
                {
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"No tables found in database '{key}'.\n\n" +
                                   (excludeSystem 
                                       ? "💡 Try with excludeSystem=false to see system tables." 
                                       : "This database contains no tables."),
                            Type = "text"
                        }
                    ]
                };
            }

            var tableList = string.Join("\n", tables.Select((t, i) => $"{i + 1}. {t}"));

            logger.LogDebug("Listed {Count} table(s) for connection {Key}", tables.Count, key);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Tables in database '{key}' ({tables.Count} found):\n\n{tableList}",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get tables for connection {Key}", key);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Failed to retrieve tables.\n\n" +
                               $"Details: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Get detailed schema for a specific table
    /// </summary>
    [McpServerTool]
    [Description("Get detailed schema information for a specific table including columns, data types, and constraints.")]
    public static CallToolResult GetTableSchema(
        IOleDbService oleDbService,
        IConnectionRegistry registry,
        ILogger logger,
        string key,
        string tableName)
    {
        try
        {
            // Validate parameters
            if (string.IsNullOrWhiteSpace(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Connection key cannot be empty.",
                            Type = "text"
                        }
                    ]
                };
            }

            if (string.IsNullOrWhiteSpace(tableName))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Table name cannot be empty.\n\n" +
                                   "💡 Use get_tables to see available tables.",
                            Type = "text"
                        }
                    ]
                };
            }

            // Check connection
            if (!registry.IsConnected(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: No active connection found with key '{key}'.",
                            Type = "text"
                        }
                    ]
                };
            }

            // Check if table exists
            if (!oleDbService.TableExists(key, tableName))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: Table '{tableName}' not found in database '{key}'.\n\n" +
                                   "💡 Use get_tables to see available tables.",
                            Type = "text"
                        }
                    ]
                };
            }

            // Get schema
            var schema = oleDbService.GetTableSchema(key, tableName);

            var schemaJson = JsonSerializer.Serialize(schema, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            logger.LogDebug("Retrieved schema for table {TableName} on connection {Key}", tableName, key);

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
            logger.LogError(ex, "Failed to get schema for table {TableName} on connection {Key}", tableName, key);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Failed to retrieve table schema.\n\n" +
                               $"Details: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Get indexes for a specific table
    /// </summary>
    [McpServerTool]
    [Description("Get all indexes defined on a specific table including primary keys and unique constraints.")]
    public static CallToolResult GetIndexes(
        IOleDbService oleDbService,
        IConnectionRegistry registry,
        ILogger logger,
        string key,
        string tableName)
    {
        try
        {
            // Validate parameters
            if (string.IsNullOrWhiteSpace(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Connection key cannot be empty.",
                            Type = "text"
                        }
                    ]
                };
            }

            if (string.IsNullOrWhiteSpace(tableName))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Table name cannot be empty.",
                            Type = "text"
                        }
                    ]
                };
            }

            // Check connection
            if (!registry.IsConnected(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: No active connection found with key '{key}'.",
                            Type = "text"
                        }
                    ]
                };
            }

            // Check if table exists
            if (!oleDbService.TableExists(key, tableName))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: Table '{tableName}' not found in database '{key}'.",
                            Type = "text"
                        }
                    ]
                };
            }

            // Get indexes
            var indexes = oleDbService.GetIndexes(key, tableName).ToList();

            if (!indexes.Any())
            {
                return new CallToolResult
                {
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"No indexes found for table '{tableName}'.",
                            Type = "text"
                        }
                    ]
                };
            }

            var indexesJson = JsonSerializer.Serialize(indexes, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            logger.LogDebug("Retrieved {Count} index(es) for table {TableName} on connection {Key}", 
                indexes.Count, tableName, key);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Indexes for table '{tableName}' ({indexes.Count} found):\n\n{indexesJson}",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get indexes for table {TableName} on connection {Key}", tableName, key);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Failed to retrieve indexes.\n\n" +
                               $"Details: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Get all relationships (foreign keys) in the database
    /// </summary>
    [McpServerTool]
    [Description("Get all foreign key relationships in the database including cascade rules.")]
    public static CallToolResult GetRelationships(
        IOleDbService oleDbService,
        IConnectionRegistry registry,
        ILogger logger,
        string key)
    {
        try
        {
            // Validate key
            if (string.IsNullOrWhiteSpace(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Connection key cannot be empty.",
                            Type = "text"
                        }
                    ]
                };
            }

            // Check connection
            if (!registry.IsConnected(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: No active connection found with key '{key}'.",
                            Type = "text"
                        }
                    ]
                };
            }

            // Get relationships
            var relationships = oleDbService.GetRelationships(key).ToList();

            if (!relationships.Any())
            {
                return new CallToolResult
                {
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"No relationships found in database '{key}'.\n\n" +
                                   "This database has no foreign key constraints defined.",
                            Type = "text"
                        }
                    ]
                };
            }

            var relationshipsJson = JsonSerializer.Serialize(relationships, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            logger.LogDebug("Retrieved {Count} relationship(s) for connection {Key}", relationships.Count, key);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Relationships in database '{key}' ({relationships.Count} found):\n\n{relationshipsJson}",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get relationships for connection {Key}", key);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Failed to retrieve relationships.\n\n" +
                               $"Details: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Get list of saved queries in the database
    /// </summary>
    [McpServerTool]
    [Description("Get a list of all saved queries in the Access database.")]
    public static CallToolResult GetQueries(
        IOleDbService oleDbService,
        IConnectionRegistry registry,
        ILogger logger,
        string key)
    {
        try
        {
            // Validate key
            if (string.IsNullOrWhiteSpace(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Connection key cannot be empty.",
                            Type = "text"
                        }
                    ]
                };
            }

            // Check connection
            if (!registry.IsConnected(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: No active connection found with key '{key}'.",
                            Type = "text"
                        }
                    ]
                };
            }

            // Get queries
            var queries = oleDbService.GetQueries(key).ToList();

            if (!queries.Any())
            {
                return new CallToolResult
                {
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"No saved queries found in database '{key}'.",
                            Type = "text"
                        }
                    ]
                };
            }

            var queriesJson = JsonSerializer.Serialize(queries, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            logger.LogDebug("Retrieved {Count} quer(ies) for connection {Key}", queries.Count, key);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Queries in database '{key}' ({queries.Count} found):\n\n{queriesJson}",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get queries for connection {Key}", key);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Failed to retrieve queries.\n\n" +
                               $"Details: {ex.Message}\n\n" +
                               "💡 Note: Reading saved queries requires access to system tables (MSysObjects).",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Get definition for a specific saved query
    /// </summary>
    [McpServerTool]
    [Description("Get the SQL definition and parameters for a specific saved query.")]
    public static CallToolResult GetQueryDefinition(
        IOleDbService oleDbService,
        IConnectionRegistry registry,
        ILogger logger,
        string key,
        string queryName)
    {
        try
        {
            // Validate parameters
            if (string.IsNullOrWhiteSpace(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Connection key cannot be empty.",
                            Type = "text"
                        }
                    ]
                };
            }

            if (string.IsNullOrWhiteSpace(queryName))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Query name cannot be empty.\n\n" +
                                   "💡 Use get_queries to see available queries.",
                            Type = "text"
                        }
                    ]
                };
            }

            // Check connection
            if (!registry.IsConnected(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: No active connection found with key '{key}'.",
                            Type = "text"
                        }
                    ]
                };
            }

            // Get query definition
            var definition = oleDbService.GetQueryDefinition(key, queryName);

            if (definition == null)
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: Query '{queryName}' not found in database '{key}'.\n\n" +
                                   "💡 Use get_queries to see available queries.",
                            Type = "text"
                        }
                    ]
                };
            }

            var definitionJson = JsonSerializer.Serialize(definition, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            logger.LogDebug("Retrieved definition for query {QueryName} on connection {Key}", queryName, key);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Definition for query '{queryName}':\n\n{definitionJson}\n\n" +
                               "💡 Note: Full SQL text extraction requires DAO library. Query is executable via query_data tool.",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get definition for query {QueryName} on connection {Key}", queryName, key);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Failed to retrieve query definition.\n\n" +
                               $"Details: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }
}