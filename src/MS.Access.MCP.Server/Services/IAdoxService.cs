using MS.Access.MCP.Server.Models;

namespace MS.Access.MCP.Server.Services;

/// <summary>
/// Service interface for ADOX-based schema operations on Access databases.
/// ADOX (ActiveX Data Objects Extensions) provides DDL and security capabilities.
/// </summary>
public interface IAdoxService
{
    /// <summary>
    /// Alter an existing table structure using ADOX.
    /// </summary>
    /// <param name="connectionString">OleDb connection string to the database</param>
    /// <param name="tableName">Name of the table to alter</param>
    /// <param name="modifications">Array of modifications to apply</param>
    void AlterTable(string connectionString, string tableName, TableModification[] modifications);

    /// <summary>
    /// Rename a table using ADOX Catalog.
    /// </summary>
    /// <param name="connectionString">OleDb connection string to the database</param>
    /// <param name="oldName">Current table name</param>
    /// <param name="newName">New table name</param>
    void RenameTable(string connectionString, string oldName, string newName);

    /// <summary>
    /// Create a foreign key relationship using ADOX.
    /// </summary>
    /// <param name="connectionString">OleDb connection string to the database</param>
    /// <param name="definition">Relationship definition</param>
    void CreateRelationship(string connectionString, RelationshipDefinition definition);

    /// <summary>
    /// Drop a foreign key relationship using ADOX.
    /// </summary>
    /// <param name="connectionString">OleDb connection string to the database</param>
    /// <param name="relationshipName">Name of the relationship to drop</param>
    void DropRelationship(string connectionString, string relationshipName);

    /// <summary>
    /// Get detailed information about a relationship using ADOX.
    /// </summary>
    /// <param name="connectionString">OleDb connection string to the database</param>
    /// <param name="relationshipName">Name of the relationship</param>
    /// <returns>Relationship definition with details, or null if not found</returns>
    RelationshipDefinition? GetRelationshipDetails(string connectionString, string relationshipName);

    /// <summary>
    /// Create an index on a table using ADOX.
    /// </summary>
    /// <param name="connectionString">OleDb connection string to the database</param>
    /// <param name="tableName">Name of the table</param>
    /// <param name="definition">Index definition</param>
    void CreateIndex(string connectionString, string tableName, IndexDefinition definition);

    /// <summary>
    /// Drop an index from a table using ADOX.
    /// </summary>
    /// <param name="connectionString">OleDb connection string to the database</param>
    /// <param name="tableName">Name of the table</param>
    /// <param name="indexName">Name of the index to drop</param>
    void DropIndex(string connectionString, string tableName, string indexName);

    /// <summary>
    /// Analyze index usage for a table.
    /// </summary>
    /// <param name="connectionString">OleDb connection string to the database</param>
    /// <param name="tableName">Name of the table</param>
    /// <returns>Index usage analysis results</returns>
    object AnalyzeIndexUsage(string connectionString, string tableName);
}
