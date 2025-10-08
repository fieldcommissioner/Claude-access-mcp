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
            if (!ValidationHelper.ValidateRequired(key, "Connection key", out var keyError))
            {
                return CallToolResultFactory.Error("ConnectionNotFound", keyError!);
            }

            if (!ValidationHelper.ValidateRequired(relationshipName, "Relationship name", out var nameError))
            {
                return CallToolResultFactory.Error("InvalidSchema", nameError!);
            }

            if (string.IsNullOrWhiteSpace(tableName) || string.IsNullOrWhiteSpace(columnName) ||
                string.IsNullOrWhiteSpace(referencedTable) || string.IsNullOrWhiteSpace(referencedColumn))
            {
                return CallToolResultFactory.Error(
                    "InvalidSchema",
                    "Table names and column names cannot be empty");
            }

            // Validate cascade rules
            var validRules = new[] { "None", "Cascade", "SetNull", "SetDefault" };
            var update = updateRule ?? "None";
            var delete = deleteRule ?? "None";

            if (!validRules.Contains(update))
            {
                return CallToolResultFactory.Error(
                    "InvalidSchema",
                    $"Invalid update rule '{update}'",
                    helpText: "Valid options: None, Cascade, SetNull, SetDefault");
            }

            if (!validRules.Contains(delete))
            {
                return CallToolResultFactory.Error(
                    "InvalidSchema",
                    $"Invalid delete rule '{delete}'",
                    helpText: "Valid options: None, Cascade, SetNull, SetDefault");
            }

            // Check if both tables exist
            if (!oleDbService.TableExists(key, tableName))
            {
                return CallToolResultFactory.Error(
                    "TableNotFound",
                    $"Table '{tableName}' not found",
                    helpText: "Use get_tables to see available tables");
            }

            if (!oleDbService.TableExists(key, referencedTable))
            {
                return CallToolResultFactory.Error(
                    "TableNotFound",
                    $"Referenced table '{referencedTable}' not found",
                    helpText: "Use get_tables to see available tables");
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
            var relationshipData = new
            {
                relationshipDef.RelationshipName,
                Foreign = $"{relationshipDef.TableName}.{relationshipDef.ColumnName}",
                Primary = $"{relationshipDef.ReferencedTable}.{relationshipDef.ReferencedColumn}",
                relationshipDef.UpdateRule,
                relationshipDef.DeleteRule,
                relationshipDef.EnforceReferentialIntegrity
            };

            return CallToolResultFactory.Success(
                "Successfully created foreign key relationship",
                relationshipData);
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
                "Relationship creation not yet implemented",
                helpText: "This feature requires ADOX integration (Phase 2 in progress)");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to create relationship {Name} on connection {Key}", relationshipName, key);
            return CallToolResultFactory.Error(
                "ConstraintViolation",
                "Error creating relationship",
                ex,
                "Ensure referenced column has a unique index or is a primary key");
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
            if (!ValidationHelper.ValidateRequired(key, "Connection key", out var keyError))
            {
                return CallToolResultFactory.Error("ConnectionNotFound", keyError!);
            }

            if (!ValidationHelper.ValidateRequired(relationshipName, "Relationship name", out var nameError))
            {
                return CallToolResultFactory.Error("InvalidSchema", nameError!);
            }

            // Drop relationship via service
            oleDbService.DropRelationship(key, relationshipName);

            logger.LogInformation(
                "Successfully dropped relationship {Name} from connection {Key}",
                relationshipName, key);

            return CallToolResultFactory.Success(
                $"Successfully dropped relationship '{relationshipName}'. This does not delete any data, only removes the foreign key constraint");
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
                "Relationship deletion not yet implemented",
                helpText: "This feature requires ADOX integration (Phase 2 in progress)");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to drop relationship {Name} on connection {Key}", relationshipName, key);
            return CallToolResultFactory.Error(
                "ConstraintViolation",
                "Error dropping relationship",
                ex,
                "Verify the relationship name is correct using get_relationships");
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
            if (!ValidationHelper.ValidateRequired(key, "Connection key", out var keyError))
            {
                return CallToolResultFactory.Error("ConnectionNotFound", keyError!);
            }

            if (!ValidationHelper.ValidateRequired(relationshipName, "Relationship name", out var nameError))
            {
                return CallToolResultFactory.Error("InvalidSchema", nameError!);
            }

            // Get relationship details via service
            var relationship = oleDbService.GetRelationshipDetails(key, relationshipName);

            if (relationship == null)
            {
                return CallToolResultFactory.Error(
                    "TableNotFound",
                    $"Relationship '{relationshipName}' not found",
                    helpText: "Use get_relationships to see all relationships");
            }

            logger.LogInformation(
                "Retrieved details for relationship {Name} on connection {Key}",
                relationshipName, key);

            // Format response
            var relationshipData = new
            {
                relationship.RelationshipName,
                ForeignKey = $"{relationship.TableName}.{relationship.ColumnName}",
                PrimaryKey = $"{relationship.ReferencedTable}.{relationship.ReferencedColumn}",
                relationship.CascadeUpdate,
                relationship.CascadeDelete
            };

            return CallToolResultFactory.Success(
                "Relationship Details",
                relationshipData);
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
                "Relationship details not yet implemented",
                helpText: "This feature requires ADOX integration (Phase 2 in progress)");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get relationship details for {Name} on connection {Key}", relationshipName, key);
            return CallToolResultFactory.Error(
                "QueryFailed",
                "Error getting relationship details",
                ex);
        }
    }
}