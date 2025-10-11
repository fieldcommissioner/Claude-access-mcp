using MS.Access.MCP.Server.Models;

namespace MS.Access.MCP.Server.Services;

/// <summary>
/// Service for audit trail, security management, and database health operations
/// on Microsoft Access databases.
/// </summary>
public interface IAuditSecurityService
{
    #region Audit Trail Methods

    /// <summary>
    /// Create audit table mirroring source table structure with audit metadata.
    /// Supports comprehensive (Allen Browne) and simplified audit methods.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="sourceTableName">Table to audit</param>
    /// <param name="auditTableName">Name for audit table (default: [sourceName]_Audit)</param>
    /// <param name="auditMethod">Method: "comprehensive" (Allen Browne) or "simplified" (default: "comprehensive")</param>
    /// <returns>Audit table information</returns>
    Task<AuditTableInfo> CreateAuditTableAsync(
        string key,
        string sourceTableName,
        string? auditTableName = null,
        string auditMethod = "comprehensive");

    /// <summary>
    /// Add standard audit fields to existing table.
    /// Adds CreateBy, CreateDate, ModBy, ModDate fields for simplified auditing.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="tableName">Table to add audit fields to</param>
    /// <param name="includeCreate">Add CreateBy/CreateDate fields (default: true)</param>
    /// <param name="includeModify">Add ModBy/ModDate fields (default: true)</param>
    /// <returns">List of fields added</returns>
    Task<List<string>> AddAuditFieldsAsync(
        string key,
        string tableName,
        bool includeCreate = true,
        bool includeModify = true);

    /// <summary>
    /// Create standardized error logging table.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="tableName">Name for error table (default: "tblErrorLog")</param>
    /// <returns>Error log table information</returns>
    Task<ErrorLogInfo> CreateErrorLogTableAsync(
        string key,
        string tableName = "tblErrorLog");

    /// <summary>
    /// Manually log audit event to audit table.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="auditTableName">Audit table name</param>
    /// <param name="auditType">Type: "Insert", "EditFrom", "EditTo", "Delete"</param>
    /// <param name="userName">User performing action</param>
    /// <param name="recordData">Field/value pairs for the record</param>
    /// <returns>Audit record ID</returns>
    Task<int> LogAuditEventAsync(
        string key,
        string auditTableName,
        string auditType,
        string userName,
        Dictionary<string, object?> recordData);

    /// <summary>
    /// Query audit history for specific records.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="auditTableName">Audit table name</param>
    /// <param name="filters">Optional field filters</param>
    /// <param name="startDate">Optional start date</param>
    /// <param name="endDate">Optional end date</param>
    /// <param name="auditType">Optional audit type filter</param>
    /// <returns>List of audit records</returns>
    Task<List<AuditRecord>> QueryAuditTrailAsync(
        string key,
        string auditTableName,
        Dictionary<string, object?>? filters = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        string? auditType = null);

    /// <summary>
    /// Verify audit trail integrity (continuous IDs, no gaps).
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="auditTableName">Audit table name</param>
    /// <returns>Validation result with any issues</returns>
    Task<AuditValidationResult> ValidateAuditTrailAsync(
        string key,
        string auditTableName);

    #endregion

    #region Security Management Methods

    /// <summary>
    /// Create standard security tables (tblUsers, tblRoles, tblPermissions, etc.).
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="includeLoginHistory">Create tblLoginHistory table (default: true)</param>
    /// <returns>Security schema information</returns>
    Task<SecuritySchemaInfo> CreateSecuritySchemaAsync(
        string key,
        bool includeLoginHistory = true);

    /// <summary>
    /// Create user in security schema.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="userName">Username (unique)</param>
    /// <param name="fullName">Full name (optional)</param>
    /// <param name="email">Email address (optional)</param>
    /// <param name="roles">Role names to assign (optional)</param>
    /// <returns>User ID</returns>
    Task<int> CreateUserAsync(
        string key,
        string userName,
        string? fullName = null,
        string? email = null,
        string[]? roles = null);

    /// <summary>
    /// Assign role to user.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="userName">Username</param>
    /// <param name="roleName">Role name</param>
    /// <returns>True if assignment successful</returns>
    Task<bool> AssignRoleAsync(
        string key,
        string userName,
        string roleName);

    /// <summary>
    /// Set object permission for role.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="roleName">Role name</param>
    /// <param name="objectName">Object name (table, query, form, report)</param>
    /// <param name="objectType">Object type: "Table", "Query", "Form", "Report"</param>
    /// <param name="canRead">Allow read access (default: true)</param>
    /// <param name="canCreate">Allow create access (default: false)</param>
    /// <param name="canUpdate">Allow update access (default: false)</param>
    /// <param name="canDelete">Allow delete access (default: false)</param>
    /// <returns>Permission ID</returns>
    Task<int> SetPermissionAsync(
        string key,
        string roleName,
        string objectName,
        string objectType,
        bool canRead = true,
        bool canCreate = false,
        bool canUpdate = false,
        bool canDelete = false);

    /// <summary>
    /// Verify user has permission for operation.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="userName">Username</param>
    /// <param name="objectName">Object name</param>
    /// <param name="operation">Operation: "Read", "Create", "Update", "Delete"</param>
    /// <returns>Permission check result with details</returns>
    Task<PermissionCheckResult> CheckUserPermissionAsync(
        string key,
        string userName,
        string objectName,
        string operation);

    #endregion

    #region Database Health & Validation Methods

    /// <summary>
    /// Detect records with invalid foreign keys (orphaned records).
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="childTableName">Child table name</param>
    /// <param name="foreignKeyField">Foreign key field in child table</param>
    /// <param name="parentTableName">Parent table name</param>
    /// <param name="primaryKeyField">Primary key field in parent table</param>
    /// <returns>List of orphaned records</returns>
    Task<List<OrphanedRecord>> FindOrphanedRecordsAsync(
        string key,
        string childTableName,
        string foreignKeyField,
        string parentTableName,
        string primaryKeyField);

    /// <summary>
    /// Check all relationships for integrity violations.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="tableName">Optional: check specific table (default: all)</param>
    /// <returns>Integrity validation result</returns>
    Task<IntegrityValidationResult> ValidateReferentialIntegrityAsync(
        string key,
        string? tableName = null);

    /// <summary>
    /// Comprehensive database health assessment.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <returns>Database health report</returns>
    Task<DatabaseHealthReport> AnalyzeDatabaseHealthAsync(string key);

    /// <summary>
    /// Retrieve database performance metrics.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <returns>Performance metrics</returns>
    Task<DatabaseMetrics> GetDatabaseMetricsAsync(string key);

    /// <summary>
    /// Check for data type misuse (numbers in text fields, etc.).
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="tableName">Optional: check specific table (default: all)</param>
    /// <returns>Data type validation result</returns>
    Task<DataTypeValidationResult> ValidateDataTypesAsync(
        string key,
        string? tableName = null);

    #endregion
}
