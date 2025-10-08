namespace MS.Access.MCP.Server.Models;

/// <summary>
/// Represents a complete table definition for CREATE TABLE operations
/// </summary>
public class TableDefinition
{
    public string TableName { get; set; } = string.Empty;
    public List<ColumnDefinition> Columns { get; set; } = new();
    public string? Description { get; set; }
}

/// <summary>
/// Detailed column definition with Access-specific properties
/// </summary>
public class ColumnDefinition
{
    public string Name { get; set; } = string.Empty;
    public string DataType { get; set; } = string.Empty; // "Text", "Number", "Memo", etc.
    public int? Size { get; set; } // For Text(255), Number size
    public bool IsNullable { get; set; } = true;
    public bool AllowZeroLength { get; set; } = false; // Access-specific
    public string? DefaultValue { get; set; }
    public string? ValidationRule { get; set; } // e.g., ">0"
    public string? ValidationText { get; set; } // Error message for validation
    public string? Description { get; set; }
    public bool IsAutoIncrement { get; set; } = false;
    public bool IsPrimaryKey { get; set; } = false;
    public int? DecimalPlaces { get; set; } // For Number type
}

/// <summary>
/// Table modification operation for ALTER TABLE
/// </summary>
public class TableModification
{
    public string OperationType { get; set; } = string.Empty; // "AddColumn", "ModifyColumn", "DropColumn"
    public string ColumnName { get; set; } = string.Empty;
    public ColumnDefinition? NewColumnDefinition { get; set; } // For Add/Modify
    public string? NewColumnName { get; set; } // For Rename
}

/// <summary>
/// Foreign key relationship definition with cascade rules
/// </summary>
public class RelationshipDefinition
{
    public string RelationshipName { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public string ColumnName { get; set; } = string.Empty;
    public string ReferencedTable { get; set; } = string.Empty;
    public string ReferencedColumn { get; set; } = string.Empty;
    public string UpdateRule { get; set; } = "NO ACTION"; // CASCADE, SET NULL, SET DEFAULT, NO ACTION
    public string DeleteRule { get; set; } = "NO ACTION"; // CASCADE, SET NULL, SET DEFAULT, NO ACTION
    public bool EnforceReferentialIntegrity { get; set; } = true;
}

/// <summary>
/// Enhanced index definition for CREATE INDEX operations
/// </summary>
public class IndexDefinition
{
    public string IndexName { get; set; } = string.Empty;
    public List<string> Columns { get; set; } = new();
    public bool IsUnique { get; set; } = false;
    public bool IsPrimaryKey { get; set; } = false;
    public bool IgnoreNulls { get; set; } = false;
}