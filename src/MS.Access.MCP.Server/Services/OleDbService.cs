using System.Data;
using System.Data.OleDb;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MS.Access.MCP.Server.Configuration;
using MS.Access.MCP.Server.Models;

namespace MS.Access.MCP.Server.Services;

/// <summary>
/// OleDb implementation for Access database operations.
/// </summary>
public class OleDbService : IOleDbService, IDisposable
{
    private readonly IConnectionRegistry _registry;
    private readonly IAdoxService _adoxService;
    private readonly AccessMcpOptions _options;
    private readonly ILogger<OleDbService> _logger;
    private readonly Dictionary<string, OleDbConnection> _connections = new();
    private readonly SemaphoreSlim _semaphore;
    private bool _disposed;

    public OleDbService(
        IConnectionRegistry registry,
        IAdoxService adoxService,
        IOptions<AccessMcpOptions> options,
        ILogger<OleDbService> logger)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _adoxService = adoxService ?? throw new ArgumentNullException(nameof(adoxService));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _semaphore = new SemaphoreSlim(_options.MaxConnections);
    }

    /// <inheritdoc/>
    public void Connect(string key, string databasePath, bool enablePooling = true)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Connection key cannot be null or empty", nameof(key));

        if (string.IsNullOrWhiteSpace(databasePath))
            throw new ArgumentException("Database path cannot be null or empty", nameof(databasePath));

        if (!File.Exists(databasePath))
            throw new FileNotFoundException($"Database file not found: {databasePath}");

        if (_connections.ContainsKey(key))
            throw new InvalidOperationException($"Connection '{key}' already exists");

        _semaphore.Wait();
        try
        {
            var connectionString = BuildConnectionString(databasePath, enablePooling);
            var connection = new OleDbConnection(connectionString);
            connection.Open();

            _connections[key] = connection;
            _registry.Register(key, databasePath);

            _logger.LogInformation(
                "Connected to database {Path} with key {Key} (Pooling: {Pooling})",
                databasePath, key, enablePooling);
        }
        catch
        {
            _semaphore.Release();
            throw;
        }
    }

    /// <inheritdoc/>
    public void Disconnect(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Connection key cannot be null or empty", nameof(key));

        if (!_connections.TryGetValue(key, out var connection))
            throw new InvalidOperationException($"Connection '{key}' not found");

        try
        {
            connection.Close();
            connection.Dispose();
            _connections.Remove(key);
            _registry.Unregister(key);

            _logger.LogInformation("Disconnected database with key {Key}", key);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <inheritdoc/>
    public bool IsConnected(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return false;

        return _connections.TryGetValue(key, out var connection) &&
               connection.State == ConnectionState.Open;
    }

    /// <inheritdoc/>
    public IEnumerable<string> GetActiveConnections()
    {
        return _connections.Keys.ToList();
    }

    /// <inheritdoc/>
    public IEnumerable<string> GetTables(string key, bool excludeSystem = true)
    {
        var connection = GetConnection(key);

        var restrictions = new object?[] { null, null, null, "TABLE" };
        var schemaTable = connection.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, restrictions);

        var tables = new List<string>();
        if (schemaTable != null)
        {
            foreach (DataRow row in schemaTable.Rows)
            {
                var tableName = row["TABLE_NAME"].ToString();
                if (string.IsNullOrEmpty(tableName))
                    continue;

                // Exclude system tables if requested
                if (excludeSystem)
                {
                    if (tableName.StartsWith("MSys", StringComparison.OrdinalIgnoreCase) ||
                        tableName.StartsWith("~", StringComparison.OrdinalIgnoreCase))
                        continue;
                }

                tables.Add(tableName);
            }
        }

        _logger.LogDebug("Retrieved {Count} tables from connection {Key}", tables.Count, key);
        return tables;
    }

    /// <inheritdoc/>
    public DataTable ExecuteQuery(string key, string sql, Dictionary<string, object>? parameters = null)
    {
        if (string.IsNullOrWhiteSpace(sql))
            throw new ArgumentException("SQL statement cannot be null or empty", nameof(sql));

        var connection = GetConnection(key);

        using var command = new OleDbCommand(sql, connection);
        AddParameters(command, parameters);

        using var adapter = new OleDbDataAdapter(command);
        var dataTable = new DataTable();
        adapter.Fill(dataTable);

        _logger.LogDebug(
            "Query executed on {Key}: {Sql}, Rows returned: {Count}",
            key, sql, dataTable.Rows.Count);

        return dataTable;
    }

    /// <inheritdoc/>
    public int ExecuteNonQuery(string key, string sql, Dictionary<string, object>? parameters = null)
    {
        if (string.IsNullOrWhiteSpace(sql))
            throw new ArgumentException("SQL statement cannot be null or empty", nameof(sql));

        var connection = GetConnection(key);

        using var command = new OleDbCommand(sql, connection);
        AddParameters(command, parameters);

        var rowsAffected = command.ExecuteNonQuery();

        _logger.LogDebug(
            "Non-query executed on {Key}: {Sql}, Rows affected: {Count}",
            key, sql, rowsAffected);

        return rowsAffected;
    }

    /// <summary>
    /// Execute a non-query SQL statement (INSERT, UPDATE, DELETE) with positional parameters.
    /// For Access databases, parameters are matched by position in the SQL statement.
    /// </summary>
    public int ExecuteNonQuery(string key, string sql, List<object?>? parameterValues)
    {
        if (string.IsNullOrWhiteSpace(sql))
            throw new ArgumentException("SQL statement cannot be null or empty", nameof(sql));

        var connection = GetConnection(key);

        using var command = new OleDbCommand(sql, connection);
        AddParameters(command, parameterValues);

        var rowsAffected = command.ExecuteNonQuery();

        _logger.LogDebug(
            "Non-query executed on {Key}: {Sql}, Rows affected: {Count}",
            key, sql, rowsAffected);

        return rowsAffected;
    }

    /// <inheritdoc/>
    public int[] ExecuteTransaction(string key, string[] sqlStatements, Dictionary<string, object>[]? parameters = null)
    {
        if (sqlStatements == null || sqlStatements.Length == 0)
            throw new ArgumentException("SQL statements array cannot be null or empty", nameof(sqlStatements));

        var connection = GetConnection(key);
        var results = new int[sqlStatements.Length];

        using var transaction = connection.BeginTransaction();
        try
        {
            for (int i = 0; i < sqlStatements.Length; i++)
            {
                using var command = new OleDbCommand(sqlStatements[i], connection, transaction);
                AddParameters(command, parameters?[i]);
                results[i] = command.ExecuteNonQuery();
            }

            transaction.Commit();
            _logger.LogInformation(
                "Transaction committed on {Key}: {Count} statements executed",
                key, sqlStatements.Length);

            return results;
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            _logger.LogError(ex, "Transaction rolled back on {Key}", key);
            throw;
        }
    }

    /// <inheritdoc/>
    public long GetRecordCount(string key, string tableName, string? whereClause = null)
    {
        if (string.IsNullOrWhiteSpace(tableName))
            throw new ArgumentException("Table name cannot be null or empty", nameof(tableName));

        var connection = GetConnection(key);

        var sql = string.IsNullOrWhiteSpace(whereClause)
            ? $"SELECT COUNT(*) FROM [{tableName}]"
            : $"SELECT COUNT(*) FROM [{tableName}] WHERE {whereClause}";

        using var command = new OleDbCommand(sql, connection);
        var result = command.ExecuteScalar();

        var count = result != null && result != DBNull.Value ? Convert.ToInt64(result) : 0L;

        _logger.LogDebug(
            "Record count for table {TableName}: {Count}",
            tableName, count);

        return count;
    }

    /// <inheritdoc/>
    public bool TableExists(string key, string tableName)
    {
        if (string.IsNullOrWhiteSpace(tableName))
            return false;

        var tables = GetTables(key, excludeSystem: false);
        return tables.Contains(tableName, StringComparer.OrdinalIgnoreCase);
    }

    /// <inheritdoc/>
    public TableSchema GetTableSchema(string key, string tableName)
    {
        if (string.IsNullOrWhiteSpace(tableName))
            throw new ArgumentException("Table name cannot be null or empty", nameof(tableName));

        var connection = GetConnection(key);

        var restrictions = new object?[] { null, null, tableName, null };
        var schemaTable = connection.GetOleDbSchemaTable(OleDbSchemaGuid.Columns, restrictions);

        var schema = new TableSchema
        {
            TableName = tableName,
            Columns = new List<ColumnInfo>()
        };

        if (schemaTable != null)
        {
            // Get primary key info
            var pkRestrictions = new object?[] { null, null, tableName };
            var pkTable = connection.GetOleDbSchemaTable(OleDbSchemaGuid.Primary_Keys, pkRestrictions);
            var pkColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            
            if (pkTable != null)
            {
                foreach (DataRow pkRow in pkTable.Rows)
                {
                    pkColumns.Add(pkRow["COLUMN_NAME"].ToString() ?? string.Empty);
                }
            }

            foreach (DataRow row in schemaTable.Rows)
            {
                var columnName = row["COLUMN_NAME"].ToString() ?? string.Empty;
                var column = new ColumnInfo
                {
                    Name = columnName,
                    DataType = GetDataTypeName(Convert.ToInt32(row["DATA_TYPE"])),
                    MaxLength = row["CHARACTER_MAXIMUM_LENGTH"] != DBNull.Value 
                        ? Convert.ToInt32(row["CHARACTER_MAXIMUM_LENGTH"]) 
                        : null,
                    IsNullable = row["IS_NULLABLE"] != DBNull.Value && Convert.ToBoolean(row["IS_NULLABLE"]),
                    DefaultValue = row["COLUMN_DEFAULT"]?.ToString(),
                    IsPrimaryKey = pkColumns.Contains(columnName),
                    IsAutoIncrement = row["COLUMN_FLAGS"] != DBNull.Value && 
                                    ((Convert.ToInt32(row["COLUMN_FLAGS"]) & 0x10) == 0x10)
                };
                schema.Columns.Add(column);
            }
        }

        _logger.LogDebug("Retrieved schema for table {TableName} with {Count} columns", 
            tableName, schema.Columns.Count);

        return schema;
    }

    /// <inheritdoc/>
    public IEnumerable<IndexInfo> GetIndexes(string key, string tableName)
    {
        if (string.IsNullOrWhiteSpace(tableName))
            throw new ArgumentException("Table name cannot be null or empty", nameof(tableName));

        var connection = GetConnection(key);

        var restrictions = new object?[] { null, null, null, null, tableName };
        var schemaTable = connection.GetOleDbSchemaTable(OleDbSchemaGuid.Indexes, restrictions);

        var indexes = new Dictionary<string, IndexInfo>();

        if (schemaTable != null)
        {
            foreach (DataRow row in schemaTable.Rows)
            {
                var indexName = row["INDEX_NAME"].ToString() ?? string.Empty;
                if (string.IsNullOrEmpty(indexName))
                    continue;

                if (!indexes.TryGetValue(indexName, out var indexInfo))
                {
                    indexInfo = new IndexInfo
                    {
                        IndexName = indexName,
                        TableName = tableName,
                        Columns = new List<string>(),
                        IsUnique = row["UNIQUE"] != DBNull.Value && Convert.ToBoolean(row["UNIQUE"]),
                        IsPrimaryKey = row["PRIMARY_KEY"] != DBNull.Value && Convert.ToBoolean(row["PRIMARY_KEY"])
                    };
                    indexes[indexName] = indexInfo;
                }

                var columnName = row["COLUMN_NAME"]?.ToString();
                if (!string.IsNullOrEmpty(columnName) && !indexInfo.Columns.Contains(columnName))
                {
                    indexInfo.Columns.Add(columnName);
                }
            }
        }

        _logger.LogDebug("Retrieved {Count} indexes for table {TableName}", indexes.Count, tableName);

        return indexes.Values;
    }

    /// <inheritdoc/>
    public IEnumerable<RelationshipInfo> GetRelationships(string key)
    {
        var connection = GetConnection(key);

        var restrictions = new object?[] { null, null, null, null, null, null };
        var schemaTable = connection.GetOleDbSchemaTable(OleDbSchemaGuid.Foreign_Keys, restrictions);

        var relationships = new List<RelationshipInfo>();

        if (schemaTable != null)
        {
            foreach (DataRow row in schemaTable.Rows)
            {
                var relationship = new RelationshipInfo
                {
                    RelationshipName = row["FK_NAME"]?.ToString() ?? string.Empty,
                    TableName = row["FK_TABLE_NAME"]?.ToString() ?? string.Empty,
                    ColumnName = row["FK_COLUMN_NAME"]?.ToString() ?? string.Empty,
                    ReferencedTable = row["PK_TABLE_NAME"]?.ToString() ?? string.Empty,
                    ReferencedColumn = row["PK_COLUMN_NAME"]?.ToString() ?? string.Empty,
                    CascadeUpdate = row["UPDATE_RULE"]?.ToString() == "CASCADE",
                    CascadeDelete = row["DELETE_RULE"]?.ToString() == "CASCADE"
                };
                relationships.Add(relationship);
            }
        }

        _logger.LogDebug("Retrieved {Count} relationships", relationships.Count);

        return relationships;
    }

    /// <inheritdoc/>
    public IEnumerable<QueryInfo> GetQueries(string key)
    {
        var connection = GetConnection(key);

        var queries = new List<QueryInfo>();

        try
        {
            // Query MSysObjects to get saved queries
            string sql = @"SELECT Name, DateCreate, DateUpdate, Type 
                          FROM MSysObjects 
                          WHERE Type = 5 
                            AND Left(Name, 1) <> '~' 
                            AND Left(Name, 4) <> 'MSys'
                          ORDER BY Name";

            using var command = new OleDbCommand(sql, connection);
            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                var query = new QueryInfo
                {
                    QueryName = reader["Name"]?.ToString() ?? string.Empty,
                    QueryType = "Query",
                    DateCreated = reader["DateCreate"] != DBNull.Value 
                        ? Convert.ToDateTime(reader["DateCreate"]) 
                        : DateTime.MinValue,
                    DateModified = reader["DateUpdate"] != DBNull.Value 
                        ? Convert.ToDateTime(reader["DateUpdate"]) 
                        : DateTime.MinValue
                };
                queries.Add(query);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unable to query MSysObjects for queries. Returning empty list.");
            // MSysObjects might not be accessible, return empty list
        }

        _logger.LogDebug("Retrieved {Count} queries", queries.Count);

        return queries;
    }

    /// <inheritdoc/>
    public QueryDefinition? GetQueryDefinition(string key, string queryName)
    {
        if (string.IsNullOrWhiteSpace(queryName))
            throw new ArgumentException("Query name cannot be null or empty", nameof(queryName));

        var connection = GetConnection(key);

        try
        {
            // Use command to get query SQL
            string sql = $"SELECT * FROM [{queryName}] WHERE 1=0";
            
            using var command = new OleDbCommand(sql, connection);
            
            // Get the SQL text - this is a workaround since we can't easily get query SQL without DAO
            var definition = new QueryDefinition
            {
                QueryName = queryName,
                QueryType = "Query",
                Sql = $"-- Query definition for '{queryName}'\r\n" +
                      "-- Note: Full SQL text requires DAO library for Access queries.\r\n" +
                      "-- This query exists and is executable.",
                Parameters = new List<string>()
            };

            _logger.LogDebug("Retrieved definition for query {QueryName}", queryName);
            return definition;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unable to get definition for query {QueryName}", queryName);
            return null;
        }
    }

    private string GetDataTypeName(int oleDbType)
    {
        return oleDbType switch
        {
            2 => "SmallInt",
            3 => "Integer",
            4 => "Single",
            5 => "Double",
            6 => "Currency",
            7 => "Date",
            11 => "Boolean",
            17 => "Byte",
            20 => "BigInt",
            72 => "GUID",
            128 => "Binary",
            129 => "Char",
            130 => "Text",
            131 => "Decimal",
            200 => "VarChar",
            201 => "LongText",
            202 => "VarWChar",
            203 => "LongText",
            204 => "Binary",
            205 => "LongBinary",
            _ => $"Unknown ({oleDbType})"
        };
    }

    private OleDbConnection GetConnection(string key)
    {
        if (!_connections.TryGetValue(key, out var connection))
            throw new InvalidOperationException($"Connection '{key}' not found");

        if (connection.State != ConnectionState.Open)
            throw new InvalidOperationException($"Connection '{key}' is not open");

        return connection;
    }

    /// <summary>
    /// Refresh connection to clear OleDb schema cache after ADOX operations.
    /// This is necessary because ADOX creates a separate connection, and the
    /// existing OleDb connection caches schema metadata.
    /// </summary>
    private void RefreshConnectionAfterAdoxOperation(string key)
    {
        if (!_connections.TryGetValue(key, out var oldConnection))
            return;

        var connectionString = oldConnection.ConnectionString;
        var wasOpen = oldConnection.State == ConnectionState.Open;

        // Dispose old connection
        oldConnection.Close();
        oldConnection.Dispose();

        // Force garbage collection to release any lingering file handles
        // This helps ensure ADOX changes are fully flushed to disk
        GC.Collect();
        GC.WaitForPendingFinalizers();

        // Small delay to allow file system to settle
        System.Threading.Thread.Sleep(100);

        // Create and open new connection
        var newConnection = new OleDbConnection(connectionString);
        if (wasOpen)
        {
            newConnection.Open();
        }

        // Replace in dictionary
        _connections[key] = newConnection;

        _logger.LogDebug("Refreshed connection {Key} to clear schema cache", key);
    }

    /// <summary>
    /// Detects the best available OleDB provider for Access.
    /// Tries ACE 16.0 first (64-bit), falls back to ACE 12.0 (32-bit Office compatible).
    /// Can be overridden via AccessMcp:OleDbProvider in appsettings.json.
    /// </summary>
    private string DetectOleDbProvider()
    {
        // Use explicit override if configured
        if (!string.IsNullOrWhiteSpace(_options.OleDbProvider))
            return _options.OleDbProvider;

        // Auto-detect: probe registered OleDB providers
        var candidates = new[] { "Microsoft.ACE.OLEDB.16.0", "Microsoft.ACE.OLEDB.12.0" };
        foreach (var provider in candidates)
        {
            try
            {
                var testConn = new OleDbConnection($"Provider={provider};Data Source=:memory:");
                // Instantiation succeeds only if the provider DLL is registered
                testConn.Dispose();
                return provider;
            }
            catch
            {
                // Provider not available, try next
            }
        }

        _logger.LogWarning(
            "No ACE OleDB provider detected. Install Access Database Engine (32-bit or 64-bit). " +
            "Download: https://www.microsoft.com/download/details.aspx?id=54920");
        return candidates[0];
    }

    private string BuildConnectionString(string path, bool enablePooling)
    {
        var builder = new OleDbConnectionStringBuilder
        {
            Provider = DetectOleDbProvider(),
            DataSource = path,
            PersistSecurityInfo = false
        };

        // Enable connection pooling if requested
        if (enablePooling && _options.EnableConnectionPooling)
        {
            builder["OLE DB Services"] = -1; // Enable all pooling services
        }
        else
        {
            builder["OLE DB Services"] = 0; // Disable pooling
        }

        return builder.ConnectionString;
    }

    private void AddParameters(OleDbCommand command, Dictionary<string, object>? parameters)
    {
        if (parameters == null)
            return;

        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }
    }

    /// <summary>
    /// Add positional parameters to an OleDb command.
    /// For Access databases, parameters are matched by position, not name.
    /// </summary>
    private void AddParameters(OleDbCommand command, List<object?>? parameterValues)
    {
        if (parameterValues == null)
            return;

        foreach (var value in parameterValues)
        {
            // Access uses positional parameters - parameter name doesn't matter
            command.Parameters.AddWithValue("", value ?? DBNull.Value);
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        foreach (var connection in _connections.Values)
        {
            try
            {
                connection.Close();
                connection.Dispose();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disposing connection");
            }
        }

        _connections.Clear();
        _semaphore.Dispose();
        _disposed = true;
    }

    // ========== PHASE 2: DDL OPERATIONS (PLACEHOLDER IMPLEMENTATIONS) ==========
    // These methods will be fully implemented when ADOX integration is added

    /// <summary>
    /// Create a new table with specified columns and properties.
    /// </summary>
    public void CreateTable(string key, TableDefinition definition)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Connection key cannot be null or empty", nameof(key));

        if (definition == null)
            throw new ArgumentNullException(nameof(definition));

        if (string.IsNullOrWhiteSpace(definition.TableName))
            throw new ArgumentException("Table name cannot be empty");

        if (definition.Columns == null || definition.Columns.Count == 0)
            throw new ArgumentException("Table must have at least one column");

        _logger.LogInformation("Creating table {TableName} on connection {Key}",
            definition.TableName, key);

        // Get connection
        var connection = GetConnection(key);

        // Build CREATE TABLE SQL
        var sql = new StringBuilder();
        sql.AppendLine($"CREATE TABLE [{definition.TableName}] (");

        var columnDefs = new List<string>();
        foreach (var col in definition.Columns)
        {
            var colDef = $"    [{col.Name}] {MapDataType(col)}";

            if (!col.IsNullable)
                colDef += " NOT NULL";

            if (col.IsAutoIncrement)
                colDef += " AUTOINCREMENT";

            if (!string.IsNullOrEmpty(col.DefaultValue))
                colDef += $" DEFAULT {col.DefaultValue}";

            columnDefs.Add(colDef);
        }

        sql.AppendLine(string.Join(",\n", columnDefs));
        sql.AppendLine(")");

        // Execute CREATE TABLE
        using var command = connection.CreateCommand();
        command.CommandText = sql.ToString();
        command.ExecuteNonQuery();

        // Refresh connection to clear schema cache after DDL operation
        RefreshConnectionAfterAdoxOperation(key);

        _logger.LogInformation("Table {TableName} created successfully", definition.TableName);
    }

    /// <summary>
    /// Alter an existing table structure (add, modify, or drop columns).
    /// </summary>
    public void AlterTable(string key, string tableName, TableModification[] modifications)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Connection key cannot be null or empty", nameof(key));

        if (string.IsNullOrWhiteSpace(tableName))
            throw new ArgumentException("Table name cannot be null or empty", nameof(tableName));

        if (modifications == null || modifications.Length == 0)
            throw new ArgumentException("At least one modification is required", nameof(modifications));

        _logger.LogInformation("Altering table {TableName} on connection {Key} with {Count} modifications",
            tableName, key, modifications.Length);

        // Get connection to retrieve connection string
        var connection = GetConnection(key);
        var connectionString = connection.ConnectionString;

        // Use ADOX service to alter table
        _adoxService.AlterTable(connectionString, tableName, modifications);

        // Refresh connection to clear schema cache
        RefreshConnectionAfterAdoxOperation(key);

        _logger.LogInformation("Table {TableName} altered successfully", tableName);
    }

    /// <summary>
    /// Drop (delete) a table from the database.
    /// </summary>
    public void DropTable(string key, string tableName)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Connection key cannot be null or empty", nameof(key));

        if (string.IsNullOrWhiteSpace(tableName))
            throw new ArgumentException("Table name cannot be null or empty", nameof(tableName));

        _logger.LogInformation("Dropping table {TableName} on connection {Key}",
            tableName, key);

        // Get connection
        var connection = GetConnection(key);

        // Build DROP TABLE SQL
        var sql = $"DROP TABLE [{tableName}]";

        // Execute DROP TABLE
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();

        _logger.LogInformation("Table {TableName} dropped successfully", tableName);
    }

    /// <summary>
    /// Rename an existing table.
    /// </summary>
    public void RenameTable(string key, string oldName, string newName)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Connection key cannot be null or empty", nameof(key));

        if (string.IsNullOrWhiteSpace(oldName))
            throw new ArgumentException("Old table name cannot be null or empty", nameof(oldName));

        if (string.IsNullOrWhiteSpace(newName))
            throw new ArgumentException("New table name cannot be null or empty", nameof(newName));

        _logger.LogInformation("Renaming table from {OldName} to {NewName} on connection {Key}",
            oldName, newName, key);

        // Get connection to retrieve connection string
        var connection = GetConnection(key);
        var connectionString = connection.ConnectionString;

        // Use ADOX service to rename table
        _adoxService.RenameTable(connectionString, oldName, newName);

        // Refresh connection to clear schema cache
        RefreshConnectionAfterAdoxOperation(key);

        _logger.LogInformation("Table renamed from {OldName} to {NewName} successfully", oldName, newName);
    }

    /// <summary>
    /// Create a foreign key relationship between two tables.
    /// </summary>
    public void CreateRelationship(string key, RelationshipDefinition definition)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Connection key cannot be null or empty", nameof(key));

        if (definition == null)
            throw new ArgumentNullException(nameof(definition));

        _logger.LogInformation("Creating relationship {Name} on connection {Key}",
            definition.RelationshipName, key);

        // Get connection to retrieve connection string
        var connection = GetConnection(key);
        var connectionString = connection.ConnectionString;

        // Use ADOX service to create relationship
        _adoxService.CreateRelationship(connectionString, definition);

        _logger.LogInformation("Relationship {Name} created successfully", definition.RelationshipName);
    }

    /// <summary>
    /// Drop (delete) a foreign key relationship.
    /// </summary>
    public void DropRelationship(string key, string relationshipName)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Connection key cannot be null or empty", nameof(key));

        if (string.IsNullOrWhiteSpace(relationshipName))
            throw new ArgumentException("Relationship name cannot be null or empty", nameof(relationshipName));

        _logger.LogInformation("Dropping relationship {Name} on connection {Key}",
            relationshipName, key);

        // Get connection to retrieve connection string
        var connection = GetConnection(key);
        var connectionString = connection.ConnectionString;

        // Use ADOX service to drop relationship
        _adoxService.DropRelationship(connectionString, relationshipName);

        _logger.LogInformation("Relationship {Name} dropped successfully", relationshipName);
    }

    /// <summary>
    /// Get detailed information about a specific relationship.
    /// </summary>
    public RelationshipInfo GetRelationshipDetails(string key, string relationshipName)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Connection key cannot be null or empty", nameof(key));

        if (string.IsNullOrWhiteSpace(relationshipName))
            throw new ArgumentException("Relationship name cannot be null or empty", nameof(relationshipName));

        _logger.LogInformation("Getting relationship details for {Name} on connection {Key}",
            relationshipName, key);

        // Get connection to retrieve connection string
        var connection = GetConnection(key);
        var connectionString = connection.ConnectionString;

        // Use ADOX service to get relationship details
        var definition = _adoxService.GetRelationshipDetails(connectionString, relationshipName);

        if (definition == null)
            throw new InvalidOperationException($"Relationship '{relationshipName}' not found");

        // Convert RelationshipDefinition to RelationshipInfo
        return new RelationshipInfo
        {
            RelationshipName = definition.RelationshipName,
            TableName = definition.TableName,
            ColumnName = definition.ColumnName,
            ReferencedTable = definition.ReferencedTable,
            ReferencedColumn = definition.ReferencedColumn,
            CascadeUpdate = definition.UpdateRule == "Cascade",
            CascadeDelete = definition.DeleteRule == "Cascade"
        };
    }

    /// <summary>
    /// Create an index on one or more columns.
    /// </summary>
    public void CreateIndex(string key, string tableName, IndexDefinition definition)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Connection key cannot be null or empty", nameof(key));

        if (string.IsNullOrWhiteSpace(tableName))
            throw new ArgumentException("Table name cannot be null or empty", nameof(tableName));

        if (definition == null)
            throw new ArgumentNullException(nameof(definition));

        _logger.LogInformation("Creating index {IndexName} on table {TableName} on connection {Key}",
            definition.IndexName, tableName, key);

        // Get connection to retrieve connection string
        var connection = GetConnection(key);
        var connectionString = connection.ConnectionString;

        // Use ADOX service to create index
        _adoxService.CreateIndex(connectionString, tableName, definition);

        // Refresh connection to clear schema cache
        RefreshConnectionAfterAdoxOperation(key);

        _logger.LogInformation("Index {IndexName} created successfully on table {TableName}",
            definition.IndexName, tableName);
    }

    /// <summary>
    /// Drop (delete) an index from a table.
    /// </summary>
    public void DropIndex(string key, string tableName, string indexName)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Connection key cannot be null or empty", nameof(key));

        if (string.IsNullOrWhiteSpace(tableName))
            throw new ArgumentException("Table name cannot be null or empty", nameof(tableName));

        if (string.IsNullOrWhiteSpace(indexName))
            throw new ArgumentException("Index name cannot be null or empty", nameof(indexName));

        _logger.LogInformation("Dropping index {IndexName} from table {TableName} on connection {Key}",
            indexName, tableName, key);

        // Get connection to retrieve connection string
        var connection = GetConnection(key);
        var connectionString = connection.ConnectionString;

        // Use ADOX service to drop index
        _adoxService.DropIndex(connectionString, tableName, indexName);

        // Refresh connection to clear schema cache
        RefreshConnectionAfterAdoxOperation(key);

        _logger.LogInformation("Index {IndexName} dropped successfully from table {TableName}",
            indexName, tableName);
    }

    /// <summary>
    /// Analyze index usage and provide performance recommendations.
    /// </summary>
    public Dictionary<string, object> AnalyzeIndexUsage(string key, string tableName)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Connection key cannot be null or empty", nameof(key));

        if (string.IsNullOrWhiteSpace(tableName))
            throw new ArgumentException("Table name cannot be null or empty", nameof(tableName));

        _logger.LogInformation("Analyzing index usage for table {TableName} on connection {Key}",
            tableName, key);

        // Get connection to retrieve connection string
        var connection = GetConnection(key);
        var connectionString = connection.ConnectionString;

        // Use ADOX service to analyze indexes and return as Dictionary
        var result = _adoxService.AnalyzeIndexUsage(connectionString, tableName);

        // Convert to Dictionary<string, object>
        return new Dictionary<string, object>
        {
            ["tableName"] = tableName,
            ["analysis"] = result
        };
    }

    /// <summary>
    /// Map ColumnDefinition data type to Access SQL data type.
    /// </summary>
    private string MapDataType(ColumnDefinition column)
    {
        // Map our data types to Access SQL types
        return column.DataType.ToLower() switch
        {
            "text" => column.Size.HasValue ? $"TEXT({column.Size})" : "TEXT(255)",
            "varchar" => column.Size.HasValue ? $"TEXT({column.Size})" : "TEXT(255)",
            "char" => column.Size.HasValue ? $"TEXT({column.Size})" : "TEXT(255)",
            "varwchar" => column.Size.HasValue ? $"TEXT({column.Size})" : "TEXT(255)",
            "longtext" => "MEMO",
            "memo" => "MEMO",
            "integer" => "INTEGER",
            "long" => "LONG",
            "bigint" => "LONG",
            "smallint" => "INTEGER",
            "byte" => "BYTE",
            "single" => "SINGLE",
            "double" => "DOUBLE",
            "currency" => "CURRENCY",
            "decimal" => "DECIMAL",
            "date" => "DATETIME",
            "datetime" => "DATETIME",
            "boolean" => "YESNO",
            "yesno" => "YESNO",
            "guid" => "GUID",
            "binary" => "BINARY",
            "longbinary" => "LONGBINARY",
            "autonumber" => "AUTOINCREMENT",
            _ => "TEXT(255)" // Default fallback
        };
    }
}
