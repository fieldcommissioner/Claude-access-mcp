namespace MS.Access.MCP.Server.Models;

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
