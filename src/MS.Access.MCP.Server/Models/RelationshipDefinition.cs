namespace MS.Access.MCP.Server.Models;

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
