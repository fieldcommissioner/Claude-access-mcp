using System.ComponentModel;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Services;

namespace MS.Access.MCP.Server.Tools;

/// <summary>
/// MCP tools for discovering database schema information.
/// </summary>
[McpServerToolType]
public static class SchemaDiscoveryTools
{
    /// <summary>
    /// Get list of tables in the database.
    /// </summary>
    [McpServerTool]
    [Description("Get list of all user tables in the database (excludes system tables by default)")]
    public static CallToolResult GetTables(
        IOleDbService oleDbService,
        ILogger logger,
        string key,
        bool? excludeSystem = true)
    {
        try
        {
            logger.LogInformation("Retrieving table list for connection {Key}", key);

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

            // Defensive: handle nullable parameter
            bool exclude = excludeSystem ?? true;

            // Get tables
            var tables = oleDbService.GetTables(key, exclude).ToList();

            if (tables.Count == 0)
            {
                return new CallToolResult
                {
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "No tables found in database\n\n" +
                                   "💡 Tip: If you expected tables, verify the connection is to the correct database",
                            Type = "text"
                        }
                    ]
                };
            }

            // Format as JSON for consistency
            var tablesJson = JsonSerializer.Serialize(
                tables,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

            logger.LogInformation(
                "Retrieved {Count} tables for connection {Key}",
                tables.Count, key);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Found {tables.Count} table(s)\n\n{tablesJson}",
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
            logger.LogError(ex, "Failed to retrieve table list");

            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error retrieving tables: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Get detailed schema for a specific table.
    /// </summary>
    [McpServerTool]
    [Description("Get detailed schema for a table including columns, data types, constraints, and primary keys")]
    public static CallToolResult GetTableSchema(
        IOleDbService oleDbService,
        ILogger logger,
        string key,
        string tableName)
    {
        try
        {
            logger.LogInformation(
                "Retrieving schema for table {TableName} on connection {Key}",
                tableName, key);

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
                            Text = "Error: Connection key cannot be empty",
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
                            Text = "Error: Table name cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            // Get schema
            var schema = oleDbService.GetTableSchema(key, tableName);

            if (schema == null || schema.Columns.Count == 0)
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: Table '{tableName}' not found\n\n" +
                                   $"💡 Tip: Use get_tables to see available tables",
                            Type = "text"
                        }
                    ]
                };
            }

            // Format as JSON
            var schemaJson = JsonSerializer.Serialize(
                schema,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

            logger.LogInformation(
                "Retrieved schema for table {TableName} with {ColumnCount} columns",
                tableName, schema.Columns.Count);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Schema for table '{tableName}' ({schema.Columns.Count} columns)\n\n{schemaJson}",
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
            logger.LogError(ex, "Failed to retrieve table schema");

            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error retrieving table schema: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Get all indexes for a specific table.
    /// </summary>
    [McpServerTool]
    [Description("Get all indexes defined on a table including primary key and unique constraints")]
    public static CallToolResult GetIndexes(
        IOleDbService oleDbService,
        ILogger logger,
        string key,
        string tableName)
    {
        try
        {
            logger.LogInformation(
                "Retrieving indexes for table {TableName} on connection {Key}",
                tableName, key);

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
                            Text = "Error: Connection key cannot be empty",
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
                            Text = "Error: Table name cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            // Get indexes
            var indexes = oleDbService.GetIndexes(key, tableName).ToList();

            if (indexes.Count == 0)
            {
                return new CallToolResult
                {
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"No indexes found on table '{tableName}'\n\n" +
                                   $"💡 Tip: Tables without indexes may have slower query performance",
                            Type = "text"
                        }
                    ]
                };
            }

            // Format as JSON
            var indexesJson = JsonSerializer.Serialize(
                indexes,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

            logger.LogInformation(
                "Retrieved {Count} indexes for table {TableName}",
                indexes.Count, tableName);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Found {indexes.Count} index(es) on table '{tableName}'\n\n{indexesJson}",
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
            logger.LogError(ex, "Failed to retrieve indexes");

            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error retrieving indexes: {ex.Message}\n\n" +
                               $"💡 Tip: Verify that table '{tableName}' exists using get_tables",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Get all foreign key relationships in the database.
    /// </summary>
    [McpServerTool]
    [Description("Get all foreign key relationships in the database including cascade rules")]
    public static CallToolResult GetRelationships(
        IOleDbService oleDbService,
        ILogger logger,
        string key)
    {
        try
        {
            logger.LogInformation("Retrieving relationships for connection {Key}", key);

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

            // Get relationships
            var relationships = oleDbService.GetRelationships(key).ToList();

            if (relationships.Count == 0)
            {
                return new CallToolResult
                {
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "No foreign key relationships found in database\n\n" +
                                   "💡 Tip: Foreign keys enforce referential integrity between tables",
                            Type = "text"
                        }
                    ]
                };
            }

            // Format as JSON
            var relationshipsJson = JsonSerializer.Serialize(
                relationships,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

            logger.LogInformation(
                "Retrieved {Count} relationships for connection {Key}",
                relationships.Count, key);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Found {relationships.Count} relationship(s)\n\n{relationshipsJson}",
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
            logger.LogError(ex, "Failed to retrieve relationships");

            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error retrieving relationships: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Get list of saved queries in the database.
    /// </summary>
    [McpServerTool]
    [Description("Get list of all saved queries in the database with their types and dates")]
    public static CallToolResult GetQueries(
        IOleDbService oleDbService,
        ILogger logger,
        string key)
    {
        try
        {
            logger.LogInformation("Retrieving queries for connection {Key}", key);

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

            // Get queries
            var queries = oleDbService.GetQueries(key).ToList();

            if (queries.Count == 0)
            {
                return new CallToolResult
                {
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "No saved queries found in database\n\n" +
                                   "💡 Tip: Saved queries can simplify complex or frequently-used SQL operations",
                            Type = "text"
                        }
                    ]
                };
            }

            // Format as JSON
            var queriesJson = JsonSerializer.Serialize(
                queries,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

            logger.LogInformation(
                "Retrieved {Count} queries for connection {Key}",
                queries.Count, key);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Found {queries.Count} saved quer{(queries.Count == 1 ? "y" : "ies")}\n\n{queriesJson}",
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
            logger.LogError(ex, "Failed to retrieve queries");

            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error retrieving queries: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Get definition for a specific saved query.
    /// </summary>
    [McpServerTool]
    [Description("Get the SQL definition and parameters for a specific saved query")]
    public static CallToolResult GetQueryDefinition(
        IOleDbService oleDbService,
        ILogger logger,
        string key,
        string queryName)
    {
        try
        {
            logger.LogInformation(
                "Retrieving definition for query {QueryName} on connection {Key}",
                queryName, key);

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
                            Text = "Error: Connection key cannot be empty",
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
                            Text = "Error: Query name cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            // Get query definition (nullable return)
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
                            Text = $"Error: Query '{queryName}' not found\n\n" +
                                   $"💡 Tip: Use get_queries to see available saved queries",
                            Type = "text"
                        }
                    ]
                };
            }

            // Format as JSON
            var definitionJson = JsonSerializer.Serialize(
                definition,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

            logger.LogInformation(
                "Retrieved definition for query {QueryName}",
                queryName);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Definition for query '{queryName}'\n\n{definitionJson}",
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
            logger.LogError(ex, "Failed to retrieve query definition");

            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error retrieving query definition: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }
}
