namespace MS.Access.MCP.Server.Models;

/// <summary>
/// Represents audit trail configuration and structure
/// </summary>
public class AuditTableInfo
{
    public string AuditTableName { get; set; } = string.Empty;
    public string SourceTableName { get; set; } = string.Empty;
    public string AuditMethod { get; set; } = string.Empty;
    public List<string> AuditFields { get; set; } = new();
    public bool HasAutoNumber { get; set; }
}

/// <summary>
/// Represents an audit trail record
/// </summary>
public class AuditRecord
{
    public int AuditId { get; set; }
    public string AuditType { get; set; } = string.Empty;
    public DateTime AuditDate { get; set; }
    public string AuditUser { get; set; } = string.Empty;
    public Dictionary<string, object?> RecordData { get; set; } = new();
}

/// <summary>
/// Represents audit trail validation results
/// </summary>
public class AuditValidationResult
{
    public bool IsValid { get; set; }
    public int TotalRecords { get; set; }
    public List<int> MissingIds { get; set; } = new();
    public DateTime? EarliestDate { get; set; }
    public DateTime? LatestDate { get; set; }
    public List<string> Issues { get; set; } = new();
}

/// <summary>
/// Represents error log table structure
/// </summary>
public class ErrorLogInfo
{
    public string TableName { get; set; } = string.Empty;
    public List<string> Fields { get; set; } = new();
}

/// <summary>
/// Represents a user in the security schema
/// </summary>
public class UserInfo
{
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public List<string> Roles { get; set; } = new();
}

/// <summary>
/// Represents a security role
/// </summary>
public class RoleInfo
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public string? Description { get; set; }
}

/// <summary>
/// Represents a permission entry
/// </summary>
public class PermissionInfo
{
    public int PermissionId { get; set; }
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public string ObjectName { get; set; } = string.Empty;
    public string ObjectType { get; set; } = string.Empty;
    public bool CanRead { get; set; }
    public bool CanCreate { get; set; }
    public bool CanUpdate { get; set; }
    public bool CanDelete { get; set; }
}

/// <summary>
/// Represents permission check result
/// </summary>
public class PermissionCheckResult
{
    public bool HasPermission { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string ObjectName { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
    public string Reason { get; set; } = string.Empty;
}

/// <summary>
/// Represents security schema tables created
/// </summary>
public class SecuritySchemaInfo
{
    public Dictionary<string, List<string>> TablesCreated { get; set; } = new();
}

/// <summary>
/// Represents orphaned records found in referential integrity check
/// </summary>
public class OrphanedRecord
{
    public string ChildTable { get; set; } = string.Empty;
    public string ForeignKeyField { get; set; } = string.Empty;
    public object? ChildRecordId { get; set; }
    public object? InvalidForeignKey { get; set; }
    public string ParentTable { get; set; } = string.Empty;
}

/// <summary>
/// Represents referential integrity validation results
/// </summary>
public class IntegrityValidationResult
{
    public bool IsValid { get; set; }
    public int TotalRelationships { get; set; }
    public int ViolationsFound { get; set; }
    public List<IntegrityViolation> Violations { get; set; } = new();
}

/// <summary>
/// Represents a single integrity violation
/// </summary>
public class IntegrityViolation
{
    public string RelationshipName { get; set; } = string.Empty;
    public string ChildTable { get; set; } = string.Empty;
    public string ParentTable { get; set; } = string.Empty;
    public int OrphanedRecordCount { get; set; }
    public List<object> OrphanedRecordIds { get; set; } = new();
}

/// <summary>
/// Represents database health analysis results
/// </summary>
public class DatabaseHealthReport
{
    public long DatabaseSizeBytes { get; set; }
    public int TableCount { get; set; }
    public int QueryCount { get; set; }
    public int FormCount { get; set; }
    public int ReportCount { get; set; }
    public int ModuleCount { get; set; }
    public List<TableHealthInfo> TableHealth { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public List<string> Recommendations { get; set; } = new();
}

/// <summary>
/// Represents health information for a single table
/// </summary>
public class TableHealthInfo
{
    public string TableName { get; set; } = string.Empty;
    public long RecordCount { get; set; }
    public long SizeBytes { get; set; }
    public bool HasPrimaryKey { get; set; }
    public int IndexCount { get; set; }
    public List<string> Issues { get; set; } = new();
}

/// <summary>
/// Represents database performance metrics
/// </summary>
public class DatabaseMetrics
{
    public long DatabaseSizeBytes { get; set; }
    public int TableCount { get; set; }
    public int QueryCount { get; set; }
    public int FormCount { get; set; }
    public int ReportCount { get; set; }
    public int ModuleCount { get; set; }
    public int VbaLinesOfCode { get; set; }
    public DateTime? LastCompactDate { get; set; }
    public double EstimatedFragmentationPercent { get; set; }
}

/// <summary>
/// Represents data type validation results
/// </summary>
public class DataTypeValidationResult
{
    public bool IsValid { get; set; }
    public int TablesChecked { get; set; }
    public int IssuesFound { get; set; }
    public List<DataTypeIssue> Issues { get; set; } = new();
}

/// <summary>
/// Represents a single data type validation issue
/// </summary>
public class DataTypeIssue
{
    public string TableName { get; set; } = string.Empty;
    public string FieldName { get; set; } = string.Empty;
    public string CurrentDataType { get; set; } = string.Empty;
    public string IssueType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Recommendation { get; set; } = string.Empty;
    public int AffectedRecords { get; set; }
}
