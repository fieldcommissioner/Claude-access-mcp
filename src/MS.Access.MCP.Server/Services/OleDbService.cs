using System.Data;
using System.Data.OleDb;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MS.Access.MCP.Server.Configuration;

namespace MS.Access.MCP.Server.Services;

/// <summary>
/// OleDb implementation for Access database operations.
/// </summary>
public class OleDbService : IOleDbService, IDisposable
{
    private readonly IConnectionRegistry _registry;
    private readonly AccessMcpOptions _options;
    private readonly ILogger<OleDbService> _logger;
    private readonly Dictionary<string, OleDbConnection> _connections = new();
    private readonly SemaphoreSlim _semaphore;
    private bool _disposed;

    public OleDbService(
        IConnectionRegistry registry,
        IOptions<AccessMcpOptions> options,
        ILogger<OleDbService> logger)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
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

    /// <inheritdoc/>
    public bool TableExists(string key, string tableName)
    {
        if (string.IsNullOrWhiteSpace(tableName))
            return false;

        var tables = GetTables(key, excludeSystem: false);
        return tables.Contains(tableName, StringComparer.OrdinalIgnoreCase);
    }

    private OleDbConnection GetConnection(string key)
    {
        if (!_connections.TryGetValue(key, out var connection))
            throw new InvalidOperationException($"Connection '{key}' not found");

        if (connection.State != ConnectionState.Open)
            throw new InvalidOperationException($"Connection '{key}' is not open");

        return connection;
    }

    private string BuildConnectionString(string path, bool enablePooling)
    {
        var builder = new OleDbConnectionStringBuilder
        {
            Provider = "Microsoft.ACE.OLEDB.12.0",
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
}
