using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using MS.Access.MCP.Server.Models;

namespace MS.Access.MCP.Server.Services;

/// <summary>
/// Service for ADOX-based schema operations on Access databases.
/// Uses dynamic COM Interop to avoid requiring Office PIAs at compile time.
/// </summary>
public class AdoxService : IAdoxService
{
    private readonly ILogger<AdoxService> _logger;

    public AdoxService(ILogger<AdoxService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Alter an existing table structure using ADOX.
    /// </summary>
    public void AlterTable(string connectionString, string tableName, TableModification[] modifications)
    {
        _logger.LogInformation("Altering table {TableName} with {Count} modifications via ADOX",
            tableName, modifications.Length);

        dynamic? catalog = null;
        try
        {
            // Create ADOX Catalog
            var adoxType = Type.GetTypeFromProgID("ADOX.Catalog");
            if (adoxType == null)
                throw new InvalidOperationException("ADOX is not installed. Install Access Database Engine 2016 Redistributable.");

            catalog = Activator.CreateInstance(adoxType);
            catalog.ActiveConnection = connectionString;

            // Get the table
            dynamic table = catalog.Tables[tableName];
            dynamic columns = table.Columns;

            foreach (var modification in modifications)
            {
                var operationType = modification.OperationType.ToLowerInvariant().Replace("_", "");
                switch (operationType)
                {
                    case "addcolumn":
                        AddColumn(columns, modification);
                        break;

                    case "modifycolumn":
                        ModifyColumn(columns, modification);
                        break;

                    case "dropcolumn":
                        DropColumn(columns, modification);
                        break;

                    default:
                        _logger.LogWarning("Unknown modification type: {Type}", modification.OperationType);
                        break;
                }
            }

            _logger.LogInformation("Table {TableName} altered successfully", tableName);
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error altering table {TableName}", tableName);
            throw new InvalidOperationException($"Failed to alter table '{tableName}': {ex.Message}", ex);
        }
        finally
        {
            if (catalog != null)
            {
                // Release COM object
                Marshal.ReleaseComObject(catalog);
            }
        }
    }

    /// <summary>
    /// Rename a table using ADOX Catalog.
    /// </summary>
    public void RenameTable(string connectionString, string oldName, string newName)
    {
        _logger.LogInformation("Renaming table from {OldName} to {NewName} via ADOX", oldName, newName);

        dynamic? catalog = null;
        try
        {
            // Create ADOX Catalog
            var adoxType = Type.GetTypeFromProgID("ADOX.Catalog");
            if (adoxType == null)
                throw new InvalidOperationException("ADOX is not installed. Install Access Database Engine 2016 Redistributable.");

            catalog = Activator.CreateInstance(adoxType);
            catalog.ActiveConnection = connectionString;

            // Get the table and rename it
            dynamic table = catalog.Tables[oldName];
            table.Name = newName;

            _logger.LogInformation("Table renamed from {OldName} to {NewName} successfully", oldName, newName);
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error renaming table from {OldName} to {NewName}", oldName, newName);
            throw new InvalidOperationException($"Failed to rename table from '{oldName}' to '{newName}': {ex.Message}", ex);
        }
        finally
        {
            if (catalog != null)
            {
                Marshal.ReleaseComObject(catalog);
            }
        }
    }

    /// <summary>
    /// Create a foreign key relationship using ADOX.
    /// </summary>
    public void CreateRelationship(string connectionString, RelationshipDefinition definition)
    {
        _logger.LogInformation("Creating relationship {Name} via ADOX", definition.RelationshipName);

        dynamic? catalog = null;
        dynamic? key = null;
        try
        {
            // Create ADOX Catalog
            var adoxType = Type.GetTypeFromProgID("ADOX.Catalog");
            if (adoxType == null)
                throw new InvalidOperationException("ADOX is not installed.");

            catalog = Activator.CreateInstance(adoxType);
            catalog.ActiveConnection = connectionString;

            // Create Key (Foreign Key)
            var keyType = Type.GetTypeFromProgID("ADOX.Key");
            key = Activator.CreateInstance(keyType);

            key.Name = definition.RelationshipName;
            key.Type = 2; // adKeyForeign
            key.RelatedTable = definition.ReferencedTable;

            // Add columns to the key
            // ADOX requires appending column by name only for foreign keys
            key.Columns.Append(definition.ColumnName); // Column in foreign table
            dynamic column = key.Columns[definition.ColumnName];
            column.RelatedColumn = definition.ReferencedColumn; // Column in referenced table

            // Set cascade rules if specified
            if (definition.UpdateRule != null && definition.UpdateRule != "None")
            {
                key.UpdateRule = MapCascadeRule(definition.UpdateRule);
            }

            if (definition.DeleteRule != null && definition.DeleteRule != "None")
            {
                key.DeleteRule = MapCascadeRule(definition.DeleteRule);
            }

            // Append key to table
            dynamic table = catalog.Tables[definition.TableName];
            table.Keys.Append(key);

            _logger.LogInformation("Relationship {Name} created successfully", definition.RelationshipName);
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error creating relationship {Name}", definition.RelationshipName);
            throw new InvalidOperationException($"Failed to create relationship '{definition.RelationshipName}': {ex.Message}", ex);
        }
        finally
        {
            if (key != null) Marshal.ReleaseComObject(key);
            if (catalog != null) Marshal.ReleaseComObject(catalog);
        }
    }

    /// <summary>
    /// Drop a foreign key relationship using ADOX.
    /// </summary>
    public void DropRelationship(string connectionString, string relationshipName)
    {
        _logger.LogInformation("Dropping relationship {Name} via ADOX", relationshipName);

        dynamic? catalog = null;
        try
        {
            var adoxType = Type.GetTypeFromProgID("ADOX.Catalog");
            if (adoxType == null)
                throw new InvalidOperationException("ADOX is not installed.");

            catalog = Activator.CreateInstance(adoxType);
            catalog.ActiveConnection = connectionString;

            // Find and delete the key
            // Note: We need to find which table contains this relationship
            bool found = false;
            foreach (dynamic table in catalog.Tables)
            {
                dynamic? keys = null;
                try
                {
                    keys = table.Keys;
                    keys.Delete(relationshipName);
                    found = true;
                    _logger.LogInformation("Relationship {Name} dropped successfully", relationshipName);
                    break;
                }
                catch (COMException)
                {
                    // Key not in this table, continue searching
                    continue;
                }
                finally
                {
                    if (keys != null) Marshal.ReleaseComObject(keys);
                    Marshal.ReleaseComObject(table);
                }
            }

            if (!found)
                throw new InvalidOperationException($"Relationship '{relationshipName}' not found");
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error dropping relationship {Name}", relationshipName);
            throw new InvalidOperationException($"Failed to drop relationship '{relationshipName}': {ex.Message}", ex);
        }
        finally
        {
            if (catalog != null) Marshal.ReleaseComObject(catalog);
        }
    }

    /// <summary>
    /// Get detailed information about a relationship using ADOX.
    /// </summary>
    public RelationshipDefinition? GetRelationshipDetails(string connectionString, string relationshipName)
    {
        _logger.LogInformation("Getting relationship details for {Name} via ADOX", relationshipName);

        dynamic? catalog = null;
        try
        {
            var adoxType = Type.GetTypeFromProgID("ADOX.Catalog");
            if (adoxType == null)
                throw new InvalidOperationException("ADOX is not installed.");

            catalog = Activator.CreateInstance(adoxType);
            catalog.ActiveConnection = connectionString;

            // Search for the relationship across all tables
            foreach (dynamic table in catalog.Tables)
            {
                dynamic? keys = null;
                try
                {
                    string tableName = table.Name;
                    keys = table.Keys;

                    foreach (dynamic key in keys)
                    {
                        dynamic? columns = null;
                        try
                        {
                            if (key.Name == relationshipName && key.Type == 2) // adKeyForeign
                            {
                                // Found it - build RelationshipDefinition
                                columns = key.Columns;
                                dynamic firstColumn = columns[0];

                                try
                                {
                                    var definition = new RelationshipDefinition
                                    {
                                        RelationshipName = key.Name,
                                        TableName = tableName,
                                        ReferencedTable = key.RelatedTable,
                                        ColumnName = firstColumn.Name,
                                        ReferencedColumn = firstColumn.RelatedColumn,
                                        UpdateRule = MapCascadeRuleToString(key.UpdateRule),
                                        DeleteRule = MapCascadeRuleToString(key.DeleteRule),
                                        EnforceReferentialIntegrity = true
                                    };

                                    return definition;
                                }
                                finally
                                {
                                    Marshal.ReleaseComObject(firstColumn);
                                }
                            }
                        }
                        finally
                        {
                            if (columns != null) Marshal.ReleaseComObject(columns);
                            Marshal.ReleaseComObject(key);
                        }
                    }
                }
                finally
                {
                    if (keys != null) Marshal.ReleaseComObject(keys);
                    Marshal.ReleaseComObject(table);
                }
            }

            return null; // Not found
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error getting relationship details for {Name}", relationshipName);
            throw new InvalidOperationException($"Failed to get relationship details for '{relationshipName}': {ex.Message}", ex);
        }
        finally
        {
            if (catalog != null) Marshal.ReleaseComObject(catalog);
        }
    }

    /// <summary>
    /// Create an index on a table using ADOX.
    /// </summary>
    public void CreateIndex(string connectionString, string tableName, IndexDefinition definition)
    {
        _logger.LogInformation("Creating index {IndexName} on table {TableName} via ADOX",
            definition.IndexName, tableName);

        dynamic? catalog = null;
        dynamic? index = null;
        try
        {
            var adoxType = Type.GetTypeFromProgID("ADOX.Catalog");
            if (adoxType == null)
                throw new InvalidOperationException("ADOX is not installed.");

            catalog = Activator.CreateInstance(adoxType);
            catalog.ActiveConnection = connectionString;

            // Create Index
            var indexType = Type.GetTypeFromProgID("ADOX.Index");
            index = Activator.CreateInstance(indexType);

            index.Name = definition.IndexName;
            index.PrimaryKey = definition.IsPrimaryKey;
            index.Unique = definition.IsUnique;
            index.IndexNulls = definition.IgnoreNulls ? 0 : 2; // adIndexNullsIgnore : adIndexNullsAllow

            // Add columns to index
            foreach (var columnName in definition.Columns)
            {
                // ADOX requires appending Column object by name only for indexes
                // The column must already exist in the table
                index.Columns.Append(columnName);
            }

            // Append index to table
            dynamic table = catalog.Tables[tableName];
            table.Indexes.Append(index);

            _logger.LogInformation("Index {IndexName} created successfully on table {TableName}",
                definition.IndexName, tableName);
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error creating index {IndexName} on table {TableName}",
                definition.IndexName, tableName);
            throw new InvalidOperationException($"Failed to create index '{definition.IndexName}': {ex.Message}", ex);
        }
        finally
        {
            if (index != null) Marshal.ReleaseComObject(index);
            if (catalog != null) Marshal.ReleaseComObject(catalog);
        }
    }

    /// <summary>
    /// Drop an index from a table using ADOX.
    /// </summary>
    public void DropIndex(string connectionString, string tableName, string indexName)
    {
        _logger.LogInformation("Dropping index {IndexName} from table {TableName} via ADOX",
            indexName, tableName);

        dynamic? catalog = null;
        try
        {
            var adoxType = Type.GetTypeFromProgID("ADOX.Catalog");
            if (adoxType == null)
                throw new InvalidOperationException("ADOX is not installed.");

            catalog = Activator.CreateInstance(adoxType);
            catalog.ActiveConnection = connectionString;

            // Get table and delete index
            dynamic table = catalog.Tables[tableName];
            table.Indexes.Delete(indexName);

            _logger.LogInformation("Index {IndexName} dropped successfully from table {TableName}",
                indexName, tableName);
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error dropping index {IndexName} from table {TableName}",
                indexName, tableName);
            throw new InvalidOperationException($"Failed to drop index '{indexName}': {ex.Message}", ex);
        }
        finally
        {
            if (catalog != null) Marshal.ReleaseComObject(catalog);
        }
    }

    /// <summary>
    /// Analyze index usage for a table.
    /// Note: ADOX doesn't provide usage statistics, this is a placeholder.
    /// </summary>
    public object AnalyzeIndexUsage(string connectionString, string tableName)
    {
        _logger.LogInformation("Analyzing index usage for table {TableName} via ADOX", tableName);

        dynamic? catalog = null;
        try
        {
            var adoxType = Type.GetTypeFromProgID("ADOX.Catalog");
            if (adoxType == null)
                throw new InvalidOperationException("ADOX is not installed.");

            catalog = Activator.CreateInstance(adoxType);
            catalog.ActiveConnection = connectionString;

            // Get table indexes
            dynamic? table = null;
            dynamic? tableIndexes = null;

            try
            {
                table = catalog.Tables[tableName];
                tableIndexes = table.Indexes;
                var indexes = new List<object>();

                foreach (dynamic index in tableIndexes)
                {
                    dynamic? columns = null;
                    try
                    {
                        columns = index.Columns;
                        var indexInfo = new
                        {
                            Name = (string)index.Name,
                            IsPrimaryKey = (bool)index.PrimaryKey,
                            IsUnique = (bool)index.Unique,
                            ColumnCount = (int)columns.Count,
                            Recommendation = "Usage statistics not available via ADOX"
                        };
                        indexes.Add(indexInfo);
                    }
                    finally
                    {
                        if (columns != null) Marshal.ReleaseComObject(columns);
                        Marshal.ReleaseComObject(index);
                    }
                }

                return new
                {
                    TableName = tableName,
                    IndexCount = indexes.Count,
                    Indexes = indexes,
                    Note = "ADOX does not provide index usage statistics. Consider using system tables for detailed analysis."
                };
            }
            finally
            {
                if (tableIndexes != null) Marshal.ReleaseComObject(tableIndexes);
                if (table != null) Marshal.ReleaseComObject(table);
            }
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error analyzing indexes for table {TableName}", tableName);
            throw new InvalidOperationException($"Failed to analyze indexes for table '{tableName}': {ex.Message}", ex);
        }
        finally
        {
            if (catalog != null) Marshal.ReleaseComObject(catalog);
        }
    }

    #region Helper Methods

    private void AddColumn(dynamic columns, TableModification modification)
    {
        if (modification.NewColumnDefinition == null)
            throw new ArgumentException("NewColumnDefinition is required for AddColumn operation");

        var columnDef = modification.NewColumnDefinition;
        dynamic? column = null;

        try
        {
            // Create Column
            var columnType = Type.GetTypeFromProgID("ADOX.Column");
            column = Activator.CreateInstance(columnType);

            column.Name = columnDef.Name;
            column.Type = MapDataTypeToAdox(columnDef.DataType);

            if (columnDef.Size.HasValue)
                column.DefinedSize = columnDef.Size.Value;

            column.Attributes = columnDef.IsNullable ? 2 : 1; // adColNullable : adColFixed

            if (columnDef.DefaultValue != null)
                column.Properties["Default"].Value = columnDef.DefaultValue;

            columns.Append(column);

            _logger.LogInformation("Added column {ColumnName} to table", columnDef.Name);
        }
        finally
        {
            if (column != null)
                Marshal.ReleaseComObject(column);
        }
    }

    private void ModifyColumn(dynamic columns, TableModification modification)
    {
        if (modification.NewColumnDefinition == null)
            throw new ArgumentException("NewColumnDefinition is required for ModifyColumn operation");

        var columnDef = modification.NewColumnDefinition;
        dynamic? column = null;

        try
        {
            column = columns[columnDef.Name];

            // Modify column properties
            if (columnDef.Size.HasValue)
                column.DefinedSize = columnDef.Size.Value;

            column.Attributes = columnDef.IsNullable ? 2 : 1;

            if (columnDef.DefaultValue != null)
                column.Properties["Default"].Value = columnDef.DefaultValue;

            _logger.LogInformation("Modified column {ColumnName}", columnDef.Name);
        }
        finally
        {
            if (column != null)
                Marshal.ReleaseComObject(column);
        }
    }

    private void DropColumn(dynamic columns, TableModification modification)
    {
        if (string.IsNullOrWhiteSpace(modification.ColumnName))
            throw new ArgumentException("ColumnName is required for DropColumn operation");

        columns.Delete(modification.ColumnName);

        _logger.LogInformation("Dropped column {ColumnName}", modification.ColumnName);
    }

    private int MapDataTypeToAdox(string dataType)
    {
        // ADOX DataTypeEnum constants
        return dataType.ToUpperInvariant() switch
        {
            "TEXT" or "VARCHAR" or "CHAR" => 202, // adVarWChar
            "MEMO" or "LONGTEXT" => 203, // adLongVarWChar
            "INTEGER" or "INT" or "LONG" => 3, // adInteger
            "SMALLINT" or "SHORT" => 2, // adSmallInt
            "BYTE" or "TINYINT" => 16, // adUnsignedTinyInt
            "SINGLE" or "FLOAT" => 4, // adSingle
            "DOUBLE" => 5, // adDouble
            "CURRENCY" => 6, // adCurrency
            "DATETIME" or "DATE" => 7, // adDate
            "BIT" or "BOOLEAN" or "YESNO" => 11, // adBoolean
            "BINARY" => 128, // adBinary
            "LONGBINARY" or "OLEOBJECT" => 205, // adLongVarBinary
            "DECIMAL" => 14, // adDecimal
            "NUMERIC" => 131, // adNumeric
            "GUID" or "REPLICATIONID" => 72, // adGUID
            _ => throw new ArgumentException($"Unsupported data type: {dataType}")
        };
    }

    private int MapCascadeRule(string rule)
    {
        // ADOX RuleEnum constants
        return rule.ToUpperInvariant() switch
        {
            "CASCADE" => 1, // adRICascade
            "SETNULL" => 2, // adRISetNull
            "SETDEFAULT" => 3, // adRISetDefault
            "NONE" => 0, // adRINone
            _ => 0
        };
    }

    private string MapCascadeRuleToString(int rule)
    {
        return rule switch
        {
            1 => "Cascade",
            2 => "SetNull",
            3 => "SetDefault",
            0 => "None",
            _ => "None"
        };
    }

    #endregion
}
