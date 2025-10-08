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
            if (!ValidationHelper.ValidateRequired(key, "Connection key", out var keyError))
            {
                return CallToolResultFactory.Error("ConnectionNotFound", keyError!);
            }

            if (!ValidationHelper.ValidateTableName(tableName, out var tableError))
            {
                return CallToolResultFactory.Error("InvalidSchema", tableError!);
            }

            if (!ValidationHelper.ValidateRequired(indexName, "Index name", out var indexError))
            {
                return CallToolResultFactory.Error("InvalidSchema", indexError!);
            }

            // Check if table exists
            if (!oleDbService.TableExists(key, tableName))
            {
                return CallToolResultFactory.Error(
                    "TableNotFound",
                    $"Table '{tableName}' not found",
                    helpText: "Use get_tables to see available tables");
            }

            // Parse columns JSON
            List<string>? columns;
            try
            {
                columns = JsonSerializer.Deserialize<List<string>>(columnsJson);
                if (columns == null || columns.Count == 0)
                {
                    return CallToolResultFactory.Error(
                        "InvalidSchema",
                        "At least one column is required for an index");
                }
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "Failed to parse columns JSON for index {IndexName}", indexName);
                return CallToolResultFactory.Error(
                    "InvalidSchema",
                    "Invalid JSON format for columns",
                    ex,
                    "Provide columns as JSON array of strings");
            }

            // Validate primary key constraint
            if ((primary ?? false) && (unique ?? false) == false)
            {
                return CallToolResultFactory.Error(
                    "InvalidSchema",
                    "Primary key indexes must be unique",
                    helpText: "Set unique=true for primary key indexes");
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
            var indexData = new
            {
                indexDef.IndexName,
                tableName,
                Columns = columns,
                indexDef.IsUnique,
                indexDef.IsPrimaryKey,
                indexDef.IgnoreNulls
            };

            return CallToolResultFactory.Success(
                "Successfully created index",
                indexData);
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
                "Index creation not yet implemented",
                helpText: "This feature requires ADOX integration (Phase 2 in progress)");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to create index {IndexName} on table {TableName}", indexName, tableName);
            return CallToolResultFactory.Error(
                "InvalidSchema",
                "Error creating index",
                ex,
                "Ensure all specified columns exist in the table");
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
            if (!ValidationHelper.ValidateRequired(key, "Connection key", out var keyError))
            {
                return CallToolResultFactory.Error("ConnectionNotFound", keyError!);
            }

            if (!ValidationHelper.ValidateTableName(tableName, out var tableError))
            {
                return CallToolResultFactory.Error("InvalidSchema", tableError!);
            }

            if (!ValidationHelper.ValidateRequired(indexName, "Index name", out var indexError))
            {
                return CallToolResultFactory.Error("InvalidSchema", indexError!);
            }

            // Check if table exists
            if (!oleDbService.TableExists(key, tableName))
            {
                return CallToolResultFactory.Error(
                    "TableNotFound",
                    $"Table '{tableName}' not found",
                    helpText: "Use get_tables to see available tables");
            }

            // Drop index via service
            oleDbService.DropIndex(key, tableName, indexName);

            logger.LogInformation(
                "Successfully dropped index {IndexName} from table {TableName}",
                indexName, tableName);

            return CallToolResultFactory.Success(
                $"Successfully dropped index '{indexName}' from table '{tableName}'. Warning: Queries using this index may perform slower");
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
                "Index deletion not yet implemented",
                helpText: "This feature requires ADOX integration (Phase 2 in progress)");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to drop index {IndexName} from table {TableName}", indexName, tableName);
            return CallToolResultFactory.Error(
                "ConstraintViolation",
                "Error dropping index",
                ex,
                "Cannot drop primary key indexes or indexes used by relationships");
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

            // Analyze via service
            var analysis = oleDbService.AnalyzeIndexUsage(key, tableName);

            logger.LogInformation(
                "Analyzed index usage for table {TableName} on connection {Key}",
                tableName, key);

            return CallToolResultFactory.Success(
                $"Index Analysis for table '{tableName}'",
                analysis);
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
                "Index analysis not yet implemented",
                helpText: "This feature requires ADOX integration (Phase 2 in progress)");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to analyze indexes for table {TableName}", tableName);
            return CallToolResultFactory.Error(
                "QueryFailed",
                "Error analyzing indexes",
                ex);
        }
    }
}
