namespace MS.Access.MCP.Server.Models;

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
