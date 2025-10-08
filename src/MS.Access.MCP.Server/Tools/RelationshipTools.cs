using System.ComponentModel;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Models;
using MS.Access.MCP.Server.Services;

namespace MS.Access.MCP.Server.Tools;

/// <summary>
/// MCP tools for managing foreign key relationships
/// </summary>
[McpServerToolType]
public static class RelationshipTools
{
    /// <summary>
    /// Create a foreign key relationship between two tables with cascade options.
    /// </summary>
    [McpServerTool]
    [Description("Create a foreign key relationship between two tables with optional cascade rules")]
    public static CallToolResult CreateRelationship(
        IOleDbService oleDbService,
        ILogger logger,
        string key,
        string relationshipName,
        string tableName,
        string columnName,
        string referencedTable,
        string referencedColumn,
        string? updateRule = "None",
        string? deleteRule = "None",
        bool? enforceRI = true)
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

            if (string.IsNullOrWhiteSpace(relationshipName))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Relationship name cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            if (string.IsNullOrWhiteSpace(tableName) || string.IsNullOrWhiteSpace(columnName) ||
                string.IsNullOrWhiteSpace(referencedTable) || string.IsNullOrWhiteSpace(referencedColumn))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Table names and column names cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            // Validate cascade rules
            var validRules = new[] { "None", "Cascade", "SetNull", "SetDefault" };
            var update = updateRule ?? "None";
            var delete = deleteRule ?? "None";

            if (!validRules.Contains(update))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: Invalid update rule '{update}'\n\n💡 Valid options: None, Cascade, SetNull, SetDefault",
                            Type = "text"
                        }
                    ]
                };
            }

            if (!validRules.Contains(delete))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: Invalid delete rule '{delete}'\n\n💡 Valid options: None, Cascade, SetNull, SetDefault",
                            Type = "text"
                        }
                    ]
                };
            }

            // Check if both tables exist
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

            if (!oleDbService.TableExists(key, referencedTable))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: Referenced table '{referencedTable}' not found\n\n💡 Tip: Use get_tables to see available tables",
                            Type = "text"
                        }
                    ]
                };
            }

            // Create relationship definition
            var relationshipDef = new RelationshipDefinition
            {
                RelationshipName = relationshipName,
                TableName = tableName,
                ColumnName = columnName,
                ReferencedTable = referencedTable,
                ReferencedColumn = referencedColumn,
                UpdateRule = update,
                DeleteRule = delete,
                EnforceReferentialIntegrity = enforceRI ?? true
            };

            // Create relationship via service
            oleDbService.CreateRelationship(key, relationshipDef);

            logger.LogInformation(
                "Successfully created relationship {Name}: {Table}.{Column} -> {RefTable}.{RefColumn}",
                relationshipName, tableName, columnName, referencedTable, referencedColumn);

            // Format success response
            var relationshipJson = JsonSerializer.Serialize(
                new
                {
                    relationshipDef.RelationshipName,
                    Foreign = $"{relationshipDef.TableName}.{relationshipDef.ColumnName}",
                    Primary = $"{relationshipDef.ReferencedTable}.{relationshipDef.ReferencedColumn}",
                    relationshipDef.UpdateRule,
                    relationshipDef.DeleteRule,
                    relationshipDef.EnforceReferentialIntegrity
                },
                new JsonSerializerOptions { WriteIndented = true }
            );

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Successfully created foreign key relationship\n\n{relationshipJson}\n\n💡 Use get_relationships to see all database relationships",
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
                        Text = "Error: Relationship creation not yet implemented\n\n💡 This feature requires ADOX integration (Phase 2 in progress)",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to create relationship {Name} on connection {Key}", relationshipName, key);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error creating relationship: {ex.Message}\n\n💡 Tip: Ensure referenced column has a unique index or is a primary key",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Drop (delete) a foreign key relationship.
    /// </summary>
    [McpServerTool]
    [Description("Delete a foreign key relationship from the database")]
    public static CallToolResult DropRelationship(
        IOleDbService oleDbService,
        ILogger logger,
        string key,
        string relationshipName)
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

            if (string.IsNullOrWhiteSpace(relationshipName))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Relationship name cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            // Drop relationship via service
            oleDbService.DropRelationship(key, relationshipName);

            logger.LogInformation(
                "Successfully dropped relationship {Name} from connection {Key}",
                relationshipName, key);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Successfully dropped relationship '{relationshipName}'\n\n💡 This does not delete any data, only removes the foreign key constraint",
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
                        Text = "Error: Relationship deletion not yet implemented\n\n💡 This feature requires ADOX integration (Phase 2 in progress)",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to drop relationship {Name} on connection {Key}", relationshipName, key);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error dropping relationship: {ex.Message}\n\n💡 Tip: Verify the relationship name is correct using get_relationships",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Get detailed information about a specific relationship including cascade rules.
    /// </summary>
    [McpServerTool]
    [Description("Get detailed information about a specific foreign key relationship")]
    public static CallToolResult GetRelationshipDetails(
        IOleDbService oleDbService,
        ILogger logger,
        string key,
        string relationshipName)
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

            if (string.IsNullOrWhiteSpace(relationshipName))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Relationship name cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            // Get relationship details via service
            var relationship = oleDbService.GetRelationshipDetails(key, relationshipName);

            if (relationship == null)
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: Relationship '{relationshipName}' not found\n\n💡 Tip: Use get_relationships to see all relationships",
                            Type = "text"
                        }
                    ]
                };
            }

            logger.LogInformation(
                "Retrieved details for relationship {Name} on connection {Key}",
                relationshipName, key);

            // Format response
            var relationshipJson = JsonSerializer.Serialize(
                new
                {
                    relationship.RelationshipName,
                    ForeignKey = $"{relationship.TableName}.{relationship.ColumnName}",
                    PrimaryKey = $"{relationship.ReferencedTable}.{relationship.ReferencedColumn}",
                    relationship.CascadeUpdate,
                    relationship.CascadeDelete
                },
                new JsonSerializerOptions { WriteIndented = true }
            );

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Relationship Details:\n\n{relationshipJson}",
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
                        Text = "Error: Relationship details not yet implemented\n\n💡 This feature requires ADOX integration (Phase 2 in progress)",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get relationship details for {Name} on connection {Key}", relationshipName, key);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error getting relationship details: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }
}