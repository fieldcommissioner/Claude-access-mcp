using System.ComponentModel;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Models;
using MS.Access.MCP.Server.Services;
using MS.Access.MCP.Server.Utilities;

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
            if (!ValidationHelper.ValidateRequired(key, "Connection key", out var keyError))
            {
                return CallToolResultFactory.Error("ConnectionNotFound", keyError!);
            }

            if (!ValidationHelper.ValidateTableName(tableName, out var tableError))
            {
                return CallToolResultFactory.Error("InvalidSchema", tableError!);
            }

            if (!ValidationHelper.ValidateRequired(columnsJson, "Columns definition", out var columnsError))
            {
                return CallToolResultFactory.Error(
                    "InvalidSchema",
                    columnsError!,
                    helpText: "Provide column definitions as JSON array");
            }

            // Parse columns JSON
            List<ColumnDefinition>? columns;
            try
            {
                columns = JsonSerializer.Deserialize<List<ColumnDefinition>>(columnsJson);
                if (columns == null || columns.Count == 0)
                {
                    return CallToolResultFactory.Error(
                        "InvalidSchema",
                        "At least one column definition is required");
                }
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "Failed to parse columns JSON for table {TableName}", tableName);
                return CallToolResultFactory.Error(
                    "InvalidSchema",
                    "Invalid JSON format for columns",
                    ex,
                    "Ensure JSON is properly formatted array of column definitions");
            }

            // Check if table already exists
            if (oleDbService.TableExists(key, tableName))
            {
                return CallToolResultFactory.Error(
                    "InvalidSchema",
                    $"Table '{tableName}' already exists",
                    helpText: "Use a different table name or drop the existing table first");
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
            var columnsData = columns.Select(c => new
            {
                c.Name,
                c.DataType,
                c.Size,
                c.IsNullable,
                c.IsPrimaryKey,
                c.IsAutoIncrement
            });

            return CallToolResultFactory.Success(
                $"Successfully created table '{tableName}' with {columns.Count} column(s)",
                columnsData);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            logger.LogWarning(ex, "Connection not found: {Key}", key);
            return CallToolResultFactory.Error(
                "ConnectionNotFound",
                $"Connection '{key}' not found",
                helpText: "Use list_connections to see active connections");
        }
        catch (NotImplementedException)
        {
            return CallToolResultFactory.Error(
                "FeatureNotEnabled",
                "Table creation not yet implemented",
                helpText: "This feature requires ADOX integration (Phase 2 in progress)");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to create table {TableName} on connection {Key}", tableName, key);
            return CallToolResultFactory.Error(
                "InvalidSchema",
                "Error creating table",
                ex,
                "Verify column data types and sizes are valid for Access");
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
            if (!ValidationHelper.ValidateRequired(key, "Connection key", out var keyError))
            {
                return CallToolResultFactory.Error("ConnectionNotFound", keyError!);
            }

            if (!ValidationHelper.ValidateTableName(tableName, out var tableError))
            {
                return CallToolResultFactory.Error("InvalidSchema", tableError!);
            }

            // Check if table exists
            if (!oleDbService.TableExists(key, tableName))
            {
                return CallToolResultFactory.Error(
                    "TableNotFound",
                    $"Table '{tableName}' not found",
                    helpText: "Use get_tables to see available tables");
            }

            // Parse modifications JSON
            TableModification[]? modifications;
            try
            {
                modifications = JsonSerializer.Deserialize<TableModification[]>(modificationsJson);
                if (modifications == null || modifications.Length == 0)
                {
                    return CallToolResultFactory.Error(
                        "InvalidSchema",
                        "At least one modification is required");
                }
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "Failed to parse modifications JSON for table {TableName}", tableName);
                return CallToolResultFactory.Error(
                    "InvalidSchema",
                    "Invalid JSON format for modifications",
                    ex);
            }

            // Alter table via service
            oleDbService.AlterTable(key, tableName, modifications);

            logger.LogInformation(
                "Successfully altered table {TableName} on connection {Key} with {Count} modifications",
                tableName, key, modifications.Length);

            // Format success response
            var modificationsData = modifications.Select(m => new
            {
                Type = m.OperationType,
                m.ColumnName
            });

            return CallToolResultFactory.Success(
                $"Successfully altered table '{tableName}' with {modifications.Length} modification(s)",
                modificationsData);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            logger.LogWarning(ex, "Connection not found: {Key}", key);
            return CallToolResultFactory.Error(
                "ConnectionNotFound",
                $"Connection '{key}' not found",
                helpText: "Use list_connections to see active connections");
        }
        catch (NotImplementedException)
        {
            return CallToolResultFactory.Error(
                "FeatureNotEnabled",
                "Table alteration not yet implemented",
                helpText: "This feature requires ADOX integration (Phase 2 in progress)");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to alter table {TableName} on connection {Key}", tableName, key);
            return CallToolResultFactory.Error(
                "InvalidSchema",
                "Error altering table",
                ex,
                "Some modifications may not be allowed on tables with data");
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
            if (!ValidationHelper.ValidateRequired(key, "Connection key", out var keyError))
            {
                return CallToolResultFactory.Error("ConnectionNotFound", keyError!);
            }

            if (!ValidationHelper.ValidateTableName(tableName, out var tableError))
            {
                return CallToolResultFactory.Error("InvalidSchema", tableError!);
            }

            // Check if table exists
            if (!oleDbService.TableExists(key, tableName))
            {
                return CallToolResultFactory.Error(
                    "TableNotFound",
                    $"Table '{tableName}' not found",
                    helpText: "Use get_tables to see available tables");
            }

            // Get record count before deletion
            long recordCount = oleDbService.GetRecordCount(key, tableName);

            // Drop table via service
            oleDbService.DropTable(key, tableName);

            logger.LogInformation(
                "Successfully dropped table {TableName} from connection {Key} (had {Count} records)",
                tableName, key, recordCount);

            return CallToolResultFactory.Success(
                $"Successfully dropped table '{tableName}'. Deleted {recordCount:N0} record(s). Warning: This operation cannot be undone");
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            logger.LogWarning(ex, "Connection not found: {Key}", key);
            return CallToolResultFactory.Error(
                "ConnectionNotFound",
                $"Connection '{key}' not found",
                helpText: "Use list_connections to see active connections");
        }
        catch (NotImplementedException)
        {
            return CallToolResultFactory.Error(
                "FeatureNotEnabled",
                "Table deletion not yet implemented",
                helpText: "This feature requires ADOX integration (Phase 2 in progress)");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to drop table {TableName} on connection {Key}", tableName, key);
            return CallToolResultFactory.Error(
                "QueryFailed",
                "Error dropping table",
                ex,
                "Table may have foreign key relationships preventing deletion");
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
            if (!ValidationHelper.ValidateRequired(key, "Connection key", out var keyError))
            {
                return CallToolResultFactory.Error("ConnectionNotFound", keyError!);
            }

            if (!ValidationHelper.ValidateTableName(oldName, out var oldNameError))
            {
                return CallToolResultFactory.Error("InvalidSchema", $"Old table name: {oldNameError}");
            }

            if (!ValidationHelper.ValidateTableName(newName, out var newNameError))
            {
                return CallToolResultFactory.Error("InvalidSchema", $"New table name: {newNameError}");
            }

            // Check if old table exists
            if (!oleDbService.TableExists(key, oldName))
            {
                return CallToolResultFactory.Error(
                    "TableNotFound",
                    $"Table '{oldName}' not found",
                    helpText: "Use get_tables to see available tables");
            }

            // Check if new table name already exists
            if (oleDbService.TableExists(key, newName))
            {
                return CallToolResultFactory.Error(
                    "InvalidSchema",
                    $"Table '{newName}' already exists",
                    helpText: "Choose a different name or drop the existing table first");
            }

            // Rename table via service
            oleDbService.RenameTable(key, oldName, newName);

            logger.LogInformation(
                "Successfully renamed table from {OldName} to {NewName} on connection {Key}",
                oldName, newName, key);

            return CallToolResultFactory.Success(
                $"Successfully renamed table from '{oldName}' to '{newName}'. Update any queries or relationships that reference this table");
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            logger.LogWarning(ex, "Connection not found: {Key}", key);
            return CallToolResultFactory.Error(
                "ConnectionNotFound",
                $"Connection '{key}' not found",
                helpText: "Use list_connections to see active connections");
        }
        catch (NotImplementedException)
        {
            return CallToolResultFactory.Error(
                "FeatureNotEnabled",
                "Table rename not yet implemented",
                helpText: "This feature requires ADOX integration (Phase 2 in progress)");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to rename table from {OldName} to {NewName} on connection {Key}", oldName, newName, key);
            return CallToolResultFactory.Error(
                "QueryFailed",
                "Error renaming table",
                ex);
        }
    }
}