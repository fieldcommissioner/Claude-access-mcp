namespace MS.Access.MCP.Server.Models;

/// <summary>
/// Represents a table column definition
/// </summary>
public class ColumnInfo
{
    public string Name { get; set; } = string.Empty;
    public string DataType { get; set; } = string.Empty;
    public int? MaxLength { get; set; }
    public bool IsNullable { get; set; }
    public string? DefaultValue { get; set; }
    public bool IsPrimaryKey { get; set; }
    public bool IsAutoIncrement { get; set; }
}

/// <summary>
/// Represents a table schema with columns
/// </summary>
public class TableSchema
{
    public string TableName { get; set; } = string.Empty;
    public List<ColumnInfo> Columns { get; set; } = new();
}

/// <summary>
/// Represents an index definition
/// </summary>
public class IndexInfo
{
    public string IndexName { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public List<string> Columns { get; set; } = new();
    public bool IsUnique { get; set; }
    public bool IsPrimaryKey { get; set; }
}

/// <summary>
/// Represents a foreign key relationship
/// </summary>
public class RelationshipInfo
{
    public string RelationshipName { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public string ColumnName { get; set; } = string.Empty;
    public string ReferencedTable { get; set; } = string.Empty;
    public string ReferencedColumn { get; set; } = string.Empty;
    public bool CascadeUpdate { get; set; }
    public bool CascadeDelete { get; set; }
}

/// <summary>
/// Represents a saved query
/// </summary>
public class QueryInfo
{
    public string QueryName { get; set; } = string.Empty;
    public string QueryType { get; set; } = string.Empty;
    public DateTime DateCreated { get; set; }
    public DateTime DateModified { get; set; }
}

/// <summary>
/// Represents a query definition with SQL and parameters
/// </summary>
public class QueryDefinition
{
    public string QueryName { get; set; } = string.Empty;
    public string Sql { get; set; } = string.Empty;
    public string QueryType { get; set; } = string.Empty;
    public List<string> Parameters { get; set; } = new();
}