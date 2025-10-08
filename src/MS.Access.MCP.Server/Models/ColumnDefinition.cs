namespace MS.Access.MCP.Server.Models;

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
