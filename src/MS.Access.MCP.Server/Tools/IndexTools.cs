using System.ComponentModel;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Models;
using MS.Access.MCP.Server.Services;

namespace MS.Access.MCP.Server.Tools;

/// <summary>
/// MCP tools for managing database indexes
/// </summary>
[McpServerToolType]
public static class IndexTools
{
    /// <summary>
    /// Create an index on one or more columns in a table.
    /// </summary>
    [McpServerTool]
    [Description("Create an index on a table to improve query performance")]
    public static CallToolResult CreateIndex(
        IOleDbService oleDbService,
        ILogger logger,
        string key,
        string tableName,
        string indexName,
        string columnsJson,
        bool? unique = false,
        bool? primary = false,
        bool? ignoreNulls = false)
    {
        try
        {
            // Parameter validation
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

            if (string.IsNullOrWhiteSpace(indexName))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Index name cannot be empty",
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
                            Text = $"Error: Table '{tableName}' not found\n\n💡 Tip: Use get_tables to see available tables",
                            Type = "text"
                        }
                    ]
                };
            }

            // Parse columns JSON
            List<string>? columns;
            try
            {
                columns = JsonSerializer.Deserialize<List<string>>(columnsJson);
                if (columns == null || columns.Count == 0)
                {
                    return new CallToolResult
                    {
                        IsError = true,
                        Content =
                        [
                            new TextContentBlock
                            {
                                Text = "Error: At least one column is required for an index",
                                Type = "text"
                            }
                        ]
                    };
                }
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "Failed to parse columns JSON for index {IndexName}", indexName);
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: Invalid JSON format for columns\n\nDetails: {ex.Message}\n\n💡 Tip: Provide columns as JSON array of strings",
                            Type = "text"
                        }
                    ]
                };
            }

            // Validate primary key constraint
            if ((primary ?? false) && (unique ?? false) == false)
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Primary key indexes must be unique\n\n💡 Tip: Set unique=true for primary key indexes",
                            Type = "text"
                        }
                    ]
                };
            }

            // Create index definition
            var indexDef = new IndexDefinition
            {
                IndexName = indexName,
                Columns = columns,
                IsUnique = unique ?? false,
                IsPrimaryKey = primary ?? false,
                IgnoreNulls = ignoreNulls ?? false
            };

            // Create index via service
            oleDbService.CreateIndex(key, tableName, indexDef);

            logger.LogInformation(
                "Successfully created index {IndexName} on table {TableName} ({ColumnCount} columns)",
                indexName, tableName, columns.Count);

            // Format success response
            var indexJson = JsonSerializer.Serialize(
                new
                {
                    indexDef.IndexName,
                    tableName,
                    Columns = columns,
                    indexDef.IsUnique,
                    indexDef.IsPrimaryKey,
                    indexDef.IgnoreNulls
                },
                new JsonSerializerOptions { WriteIndented = true }
            );

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Successfully created index\n\n{indexJson}\n\n💡 Use get_indexes to see all indexes on this table",
                        Type = "text"
                    }
                ]
            };
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            logger.LogWarning(ex, "Connection not found: {Key}", key);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Connection '{key}' not found\n\n💡 Tip: Use list_connections to see active connections",
                        Type = "text"
                    }
                ]
            };
        }
        catch (NotImplementedException)
        {
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = "Error: Index creation not yet implemented\n\n💡 This feature requires ADOX integration (Phase 2 in progress)",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to create index {IndexName} on table {TableName}", indexName, tableName);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error creating index: {ex.Message}\n\n💡 Tip: Ensure all specified columns exist in the table",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Drop (delete) an index from a table.
    /// </summary>
    [McpServerTool]
    [Description("Delete an index from a table")]
    public static CallToolResult DropIndex(
        IOleDbService oleDbService,
        ILogger logger,
        string key,
        string tableName,
        string indexName)
    {
        try
        {
            // Parameter validation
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

            if (string.IsNullOrWhiteSpace(indexName))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Index name cannot be empty",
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
                            Text = $"Error: Table '{tableName}' not found\n\n💡 Tip: Use get_tables to see available tables",
                            Type = "text"
                        }
                    ]
                };
            }

            // Drop index via service
            oleDbService.DropIndex(key, tableName, indexName);

            logger.LogInformation(
                "Successfully dropped index {IndexName} from table {TableName}",
                indexName, tableName);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Successfully dropped index '{indexName}' from table '{tableName}'\n\n⚠️ Warning: Queries using this index may perform slower",
                        Type = "text"
                    }
                ]
            };
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            logger.LogWarning(ex, "Connection not found: {Key}", key);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Connection '{key}' not found\n\n💡 Tip: Use list_connections to see active connections",
                        Type = "text"
                    }
                ]
            };
        }
        catch (NotImplementedException)
        {
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = "Error: Index deletion not yet implemented\n\n💡 This feature requires ADOX integration (Phase 2 in progress)",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to drop index {IndexName} from table {TableName}", indexName, tableName);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error dropping index: {ex.Message}\n\n💡 Tip: Cannot drop primary key indexes or indexes used by relationships",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Analyze index usage and provide performance recommendations.
    /// </summary>
    [McpServerTool]
    [Description("Analyze indexes on a table and provide performance recommendations")]
    public static CallToolResult AnalyzeIndexUsage(
        IOleDbService oleDbService,
        ILogger logger,
        string key,
        string tableName)
    {
        try
        {
            // Parameter validation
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
                            Text = $"Error: Table '{tableName}' not found\n\n💡 Tip: Use get_tables to see available tables",
                            Type = "text"
                        }
                    ]
                };
            }

            // Analyze via service
            var analysis = oleDbService.AnalyzeIndexUsage(key, tableName);

            logger.LogInformation(
                "Analyzed index usage for table {TableName} on connection {Key}",
                tableName, key);

            // Format analysis results
            var analysisJson = JsonSerializer.Serialize(
                analysis,
                new JsonSerializerOptions { WriteIndented = true }
            );

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Index Analysis for table '{tableName}':\n\n{analysisJson}",
                        Type = "text"
                    }
                ]
            };
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            logger.LogWarning(ex, "Connection not found: {Key}", key);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Connection '{key}' not found\n\n💡 Tip: Use list_connections to see active connections",
                        Type = "text"
                    }
                ]
            };
        }
        catch (NotImplementedException)
        {
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = "Error: Index analysis not yet implemented\n\n💡 This feature requires ADOX integration (Phase 2 in progress)",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to analyze indexes for table {TableName}", tableName);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error analyzing indexes: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }
}