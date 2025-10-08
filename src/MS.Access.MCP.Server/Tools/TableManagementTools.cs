using System.ComponentModel;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Models;
using MS.Access.MCP.Server.Services;

namespace MS.Access.MCP.Server.Tools;

/// <summary>
/// MCP tools for table management operations (CREATE, ALTER, DROP, RENAME)
/// </summary>
[McpServerToolType]
public static class TableManagementTools
{
    /// <summary>
    /// Create a new table with columns, constraints, and validation rules.
    /// </summary>
    [McpServerTool]
    [Description("Create a new table in the database with specified columns and properties")]
    public static CallToolResult CreateTable(
        IOleDbService oleDbService,
        ILogger logger,
        string key,
        string tableName,
        string columnsJson)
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

            if (string.IsNullOrWhiteSpace(columnsJson))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Columns definition cannot be empty\n\n💡 Tip: Provide column definitions as JSON array",
                            Type = "text"
                        }
                    ]
                };
            }

            // Parse columns JSON
            List<ColumnDefinition>? columns;
            try
            {
                columns = JsonSerializer.Deserialize<List<ColumnDefinition>>(columnsJson);
                if (columns == null || columns.Count == 0)
                {
                    return new CallToolResult
                    {
                        IsError = true,
                        Content =
                        [
                            new TextContentBlock
                            {
                                Text = "Error: At least one column definition is required",
                                Type = "text"
                            }
                        ]
                    };
                }
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "Failed to parse columns JSON for table {TableName}", tableName);
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: Invalid JSON format for columns\n\nDetails: {ex.Message}\n\n💡 Tip: Ensure JSON is properly formatted array of column definitions",
                            Type = "text"
                        }
                    ]
                };
            }

            // Check if table already exists
            if (oleDbService.TableExists(key, tableName))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: Table '{tableName}' already exists\n\n💡 Tip: Use a different table name or drop the existing table first",
                            Type = "text"
                        }
                    ]
                };
            }

            // Create table definition
            var tableDefinition = new TableDefinition
            {
                TableName = tableName,
                Columns = columns
            };

            // Create table via service
            oleDbService.CreateTable(key, tableDefinition);

            logger.LogInformation("Successfully created table {TableName} on connection {Key}", tableName, key);

            // Format success response
            var columnsJsonFormatted = JsonSerializer.Serialize(
                columns.Select(c => new
                {
                    c.Name,
                    c.DataType,
                    c.Size,
                    c.IsNullable,
                    c.IsPrimaryKey,
                    c.IsAutoIncrement
                }),
                new JsonSerializerOptions { WriteIndented = true }
            );

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Successfully created table '{tableName}'\n\nColumns ({columns.Count}):\n{columnsJsonFormatted}\n\n💡 Use get_table_schema to verify the table structure",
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
                        Text = "Error: Table creation not yet implemented\n\n💡 This feature requires ADOX integration (Phase 2 in progress)",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to create table {TableName} on connection {Key}", tableName, key);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error creating table: {ex.Message}\n\n💡 Tip: Verify column data types and sizes are valid for Access",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Alter an existing table structure (add, modify, or drop columns).
    /// </summary>
    [McpServerTool]
    [Description("Modify an existing table by adding, modifying, or dropping columns")]
    public static CallToolResult AlterTable(
        IOleDbService oleDbService,
        ILogger logger,
        string key,
        string tableName,
        string modificationsJson)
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

            // Parse modifications JSON
            TableModification[]? modifications;
            try
            {
                modifications = JsonSerializer.Deserialize<TableModification[]>(modificationsJson);
                if (modifications == null || modifications.Length == 0)
                {
                    return new CallToolResult
                    {
                        IsError = true,
                        Content =
                        [
                            new TextContentBlock
                            {
                                Text = "Error: At least one modification is required",
                                Type = "text"
                            }
                        ]
                    };
                }
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "Failed to parse modifications JSON for table {TableName}", tableName);
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: Invalid JSON format for modifications\n\nDetails: {ex.Message}",
                            Type = "text"
                        }
                    ]
                };
            }

            // Alter table via service
            oleDbService.AlterTable(key, tableName, modifications);

            logger.LogInformation(
                "Successfully altered table {TableName} on connection {Key} with {Count} modifications",
                tableName, key, modifications.Length);

            // Format success response
            var modificationsFormatted = JsonSerializer.Serialize(
                modifications.Select(m => new
                {
                    Type = m.OperationType,
                    m.ColumnName
                }),
                new JsonSerializerOptions { WriteIndented = true }
            );

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Successfully altered table '{tableName}'\n\nModifications ({modifications.Length}):\n{modificationsFormatted}\n\n💡 Use get_table_schema to verify the updated structure",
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
                        Text = "Error: Table alteration not yet implemented\n\n💡 This feature requires ADOX integration (Phase 2 in progress)",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to alter table {TableName} on connection {Key}", tableName, key);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error altering table: {ex.Message}\n\n💡 Tip: Some modifications may not be allowed on tables with data",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Drop (delete) a table from the database.
    /// </summary>
    [McpServerTool]
    [Description("Delete a table from the database (WARNING: destroys all data)")]
    public static CallToolResult DropTable(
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

            // Get record count before deletion
            long recordCount = oleDbService.GetRecordCount(key, tableName);

            // Drop table via service
            oleDbService.DropTable(key, tableName);

            logger.LogInformation(
                "Successfully dropped table {TableName} from connection {Key} (had {Count} records)",
                tableName, key, recordCount);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Successfully dropped table '{tableName}'\n\nDeleted {recordCount:N0} record(s)\n\n⚠️ Warning: This operation cannot be undone",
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
                        Text = "Error: Table deletion not yet implemented\n\n💡 This feature requires ADOX integration (Phase 2 in progress)",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to drop table {TableName} on connection {Key}", tableName, key);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error dropping table: {ex.Message}\n\n💡 Tip: Table may have foreign key relationships preventing deletion",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Rename an existing table.
    /// </summary>
    [McpServerTool]
    [Description("Rename an existing table in the database")]
    public static CallToolResult RenameTable(
        IOleDbService oleDbService,
        ILogger logger,
        string key,
        string oldName,
        string newName)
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

            if (string.IsNullOrWhiteSpace(oldName))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Old table name cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            if (string.IsNullOrWhiteSpace(newName))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: New table name cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            // Check if old table exists
            if (!oleDbService.TableExists(key, oldName))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: Table '{oldName}' not found\n\n💡 Tip: Use get_tables to see available tables",
                            Type = "text"
                        }
                    ]
                };
            }

            // Check if new table name already exists
            if (oleDbService.TableExists(key, newName))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = $"Error: Table '{newName}' already exists\n\n💡 Tip: Choose a different name or drop the existing table first",
                            Type = "text"
                        }
                    ]
                };
            }

            // Rename table via service
            oleDbService.RenameTable(key, oldName, newName);

            logger.LogInformation(
                "Successfully renamed table from {OldName} to {NewName} on connection {Key}",
                oldName, newName, key);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Successfully renamed table\n\nOld name: {oldName}\nNew name: {newName}\n\n💡 Update any queries or relationships that reference this table",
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
                        Text = "Error: Table rename not yet implemented\n\n💡 This feature requires ADOX integration (Phase 2 in progress)",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to rename table from {OldName} to {NewName} on connection {Key}", oldName, newName, key);
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error renaming table: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }
}