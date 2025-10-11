using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Services;

namespace MS.Access.MCP.Server.Tools;

/// <summary>
/// MCP tools for audit trail, security management, and database health operations.
/// </summary>
[McpServerToolType]
public static class AuditSecurityTools
{
    #region Audit Trail Tools

    /// <summary>
    /// Create audit table mirroring source table structure with audit metadata.
    /// </summary>
    [McpServerTool]
    [Description("Create audit table mirroring source table structure with audit metadata (Allen Browne method)")]
    public static async Task<CallToolResult> CreateAuditTable(
        IAuditSecurityService auditSecurityService,
        string key,
        string sourceTableName,
        string? auditTableName = null,
        string auditMethod = "comprehensive")
    {
        try
        {
            var result = await auditSecurityService.CreateAuditTableAsync(
                key, sourceTableName, auditTableName, auditMethod);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = JsonSerializer.Serialize(result, new JsonSerializerOptions
                        {
                            WriteIndented = true
                        }),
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
                        Text = $"Error creating audit table: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Add standard audit fields to existing table.
    /// </summary>
    [McpServerTool]
    [Description("Add standard audit fields (CreateBy, CreateDate, ModBy, ModDate) to existing table")]
    public static async Task<CallToolResult> AddAuditFields(
        IAuditSecurityService auditSecurityService,
        string key,
        string tableName,
        bool? includeCreate = true,
        bool? includeModify = true)
    {
        try
        {
            var result = await auditSecurityService.AddAuditFieldsAsync(
                key, tableName, includeCreate ?? true, includeModify ?? true);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = JsonSerializer.Serialize(result, new JsonSerializerOptions
                        {
                            WriteIndented = true
                        }),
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
                        Text = $"Error adding audit fields: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Create standardized error logging table.
    /// </summary>
    [McpServerTool]
    [Description("Create standardized error logging table with fields for error tracking")]
    public static async Task<CallToolResult> CreateErrorLogTable(
        IAuditSecurityService auditSecurityService,
        string key,
        string tableName = "tblErrorLog")
    {
        try
        {
            var result = await auditSecurityService.CreateErrorLogTableAsync(key, tableName);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = JsonSerializer.Serialize(result, new JsonSerializerOptions
                        {
                            WriteIndented = true
                        }),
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
                        Text = $"Error creating error log table: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Manually log audit event to audit table.
    /// </summary>
    [McpServerTool]
    [Description("Manually log audit event (Insert, EditFrom, EditTo, Delete) to audit table")]
    public static async Task<CallToolResult> LogAuditEvent(
        IAuditSecurityService auditSecurityService,
        string key,
        string auditTableName,
        string auditType,
        string userName,
        string recordDataJson)
    {
        try
        {
            var recordData = JsonSerializer.Deserialize<Dictionary<string, object?>>(recordDataJson)
                ?? new Dictionary<string, object?>();

            var auditId = await auditSecurityService.LogAuditEventAsync(
                key, auditTableName, auditType, userName, recordData);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = JsonSerializer.Serialize(new { AuditId = auditId }, new JsonSerializerOptions
                        {
                            WriteIndented = true
                        }),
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
                        Text = $"Error logging audit event: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Query audit history for specific records.
    /// </summary>
    [McpServerTool]
    [Description("Query audit history with optional filters, date range, and audit type")]
    public static async Task<CallToolResult> QueryAuditTrail(
        IAuditSecurityService auditSecurityService,
        string key,
        string auditTableName,
        string? filtersJson = null,
        string? startDate = null,
        string? endDate = null,
        string? auditType = null)
    {
        try
        {
            Dictionary<string, object?>? filters = null;
            if (!string.IsNullOrWhiteSpace(filtersJson))
            {
                filters = JsonSerializer.Deserialize<Dictionary<string, object?>>(filtersJson);
            }

            DateTime? start = string.IsNullOrWhiteSpace(startDate) ? null : DateTime.Parse(startDate);
            DateTime? end = string.IsNullOrWhiteSpace(endDate) ? null : DateTime.Parse(endDate);

            var result = await auditSecurityService.QueryAuditTrailAsync(
                key, auditTableName, filters, start, end, auditType);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = JsonSerializer.Serialize(result, new JsonSerializerOptions
                        {
                            WriteIndented = true
                        }),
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
                        Text = $"Error querying audit trail: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Verify audit trail integrity.
    /// </summary>
    [McpServerTool]
    [Description("Verify audit trail integrity (continuous IDs, no gaps) and report any issues")]
    public static async Task<CallToolResult> ValidateAuditTrail(
        IAuditSecurityService auditSecurityService,
        string key,
        string auditTableName)
    {
        try
        {
            var result = await auditSecurityService.ValidateAuditTrailAsync(key, auditTableName);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = JsonSerializer.Serialize(result, new JsonSerializerOptions
                        {
                            WriteIndented = true
                        }),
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
                        Text = $"Error validating audit trail: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    #endregion

    #region Security Management Tools

    /// <summary>
    /// Create standard security tables.
    /// </summary>
    [McpServerTool]
    [Description("Create standard security tables (tblUsers, tblRoles, tblUserRoles, tblPermissions, tblLoginHistory)")]
    public static async Task<CallToolResult> CreateSecuritySchema(
        IAuditSecurityService auditSecurityService,
        string key,
        bool? includeLoginHistory = true)
    {
        try
        {
            var result = await auditSecurityService.CreateSecuritySchemaAsync(
                key, includeLoginHistory ?? true);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = JsonSerializer.Serialize(result, new JsonSerializerOptions
                        {
                            WriteIndented = true
                        }),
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
                        Text = $"Error creating security schema: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Create user in security schema.
    /// </summary>
    [McpServerTool]
    [Description("Create user in security schema with optional full name, email, and role assignments")]
    public static async Task<CallToolResult> CreateUser(
        IAuditSecurityService auditSecurityService,
        string key,
        string userName,
        string? fullName = null,
        string? email = null,
        string? rolesJson = null)
    {
        try
        {
            string[]? roles = null;
            if (!string.IsNullOrWhiteSpace(rolesJson))
            {
                roles = JsonSerializer.Deserialize<string[]>(rolesJson);
            }

            var userId = await auditSecurityService.CreateUserAsync(
                key, userName, fullName, email, roles);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = JsonSerializer.Serialize(new { UserId = userId }, new JsonSerializerOptions
                        {
                            WriteIndented = true
                        }),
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
                        Text = $"Error creating user: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Assign role to user.
    /// </summary>
    [McpServerTool]
    [Description("Assign role to user in security schema")]
    public static async Task<CallToolResult> AssignRole(
        IAuditSecurityService auditSecurityService,
        string key,
        string userName,
        string roleName)
    {
        try
        {
            var success = await auditSecurityService.AssignRoleAsync(key, userName, roleName);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = JsonSerializer.Serialize(new { Success = success }, new JsonSerializerOptions
                        {
                            WriteIndented = true
                        }),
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
                        Text = $"Error assigning role: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Set object permission for role.
    /// </summary>
    [McpServerTool]
    [Description("Set object permission for role (Table, Query, Form, Report) with CRUD flags")]
    public static async Task<CallToolResult> SetPermission(
        IAuditSecurityService auditSecurityService,
        string key,
        string roleName,
        string objectName,
        string objectType,
        bool? canRead = true,
        bool? canCreate = false,
        bool? canUpdate = false,
        bool? canDelete = false)
    {
        try
        {
            var permissionId = await auditSecurityService.SetPermissionAsync(
                key, roleName, objectName, objectType,
                canRead ?? true, canCreate ?? false,
                canUpdate ?? false, canDelete ?? false);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = JsonSerializer.Serialize(new { PermissionId = permissionId }, new JsonSerializerOptions
                        {
                            WriteIndented = true
                        }),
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
                        Text = $"Error setting permission: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Verify user has permission for operation.
    /// </summary>
    [McpServerTool]
    [Description("Verify user has permission for operation (Read, Create, Update, Delete) on an object")]
    public static async Task<CallToolResult> CheckUserPermission(
        IAuditSecurityService auditSecurityService,
        string key,
        string userName,
        string objectName,
        string operation)
    {
        try
        {
            var result = await auditSecurityService.CheckUserPermissionAsync(
                key, userName, objectName, operation);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = JsonSerializer.Serialize(result, new JsonSerializerOptions
                        {
                            WriteIndented = true
                        }),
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
                        Text = $"Error checking permission: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    #endregion

    #region Database Health & Validation Tools

    /// <summary>
    /// Detect records with invalid foreign keys.
    /// </summary>
    [McpServerTool]
    [Description("Detect records with invalid foreign keys (orphaned records) between two tables")]
    public static async Task<CallToolResult> FindOrphanedRecords(
        IAuditSecurityService auditSecurityService,
        string key,
        string childTableName,
        string foreignKeyField,
        string parentTableName,
        string primaryKeyField)
    {
        try
        {
            var result = await auditSecurityService.FindOrphanedRecordsAsync(
                key, childTableName, foreignKeyField, parentTableName, primaryKeyField);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = JsonSerializer.Serialize(result, new JsonSerializerOptions
                        {
                            WriteIndented = true
                        }),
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
                        Text = $"Error finding orphaned records: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Check all relationships for integrity violations.
    /// </summary>
    [McpServerTool]
    [Description("Check all relationships for integrity violations (orphaned records, missing parents)")]
    public static async Task<CallToolResult> ValidateReferentialIntegrity(
        IAuditSecurityService auditSecurityService,
        string key,
        string? tableName = null)
    {
        try
        {
            var result = await auditSecurityService.ValidateReferentialIntegrityAsync(key, tableName);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = JsonSerializer.Serialize(result, new JsonSerializerOptions
                        {
                            WriteIndented = true
                        }),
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
                        Text = $"Error validating referential integrity: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Comprehensive database health assessment.
    /// </summary>
    [McpServerTool]
    [Description("Comprehensive database health assessment with warnings and recommendations")]
    public static async Task<CallToolResult> AnalyzeDatabaseHealth(
        IAuditSecurityService auditSecurityService,
        string key)
    {
        try
        {
            var result = await auditSecurityService.AnalyzeDatabaseHealthAsync(key);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = JsonSerializer.Serialize(result, new JsonSerializerOptions
                        {
                            WriteIndented = true
                        }),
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
                        Text = $"Error analyzing database health: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Retrieve database performance metrics.
    /// </summary>
    [McpServerTool]
    [Description("Retrieve database performance metrics (size, object counts, fragmentation)")]
    public static async Task<CallToolResult> GetDatabaseMetrics(
        IAuditSecurityService auditSecurityService,
        string key)
    {
        try
        {
            var result = await auditSecurityService.GetDatabaseMetricsAsync(key);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = JsonSerializer.Serialize(result, new JsonSerializerOptions
                        {
                            WriteIndented = true
                        }),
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
                        Text = $"Error getting database metrics: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Check for data type misuse.
    /// </summary>
    [McpServerTool]
    [Description("Check for data type misuse (numbers in text fields, dates in text, etc.)")]
    public static async Task<CallToolResult> ValidateDataTypes(
        IAuditSecurityService auditSecurityService,
        string key,
        string? tableName = null)
    {
        try
        {
            var result = await auditSecurityService.ValidateDataTypesAsync(key, tableName);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = JsonSerializer.Serialize(result, new JsonSerializerOptions
                        {
                            WriteIndented = true
                        }),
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
                        Text = $"Error validating data types: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    #endregion
}
