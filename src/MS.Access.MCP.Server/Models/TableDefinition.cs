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
