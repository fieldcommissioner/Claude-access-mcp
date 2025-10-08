using System.Collections.Concurrent;

namespace MS.Access.MCP.Server.Services;

/// <summary>
/// Thread-safe registry for tracking active database connections.
/// </summary>
public class ConnectionRegistry : IConnectionRegistry
{
    private readonly ConcurrentDictionary<string, string> _connections = new();

    /// <inheritdoc/>
    public void Register(string key, string databasePath)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Connection key cannot be null or empty", nameof(key));
        
        if (string.IsNullOrWhiteSpace(databasePath))
            throw new ArgumentException("Database path cannot be null or empty", nameof(databasePath));

        if (!_connections.TryAdd(key, databasePath))
            throw new InvalidOperationException($"Connection with key '{key}' already exists");
    }

    /// <inheritdoc/>
    public void Unregister(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Connection key cannot be null or empty", nameof(key));

        if (!_connections.TryRemove(key, out _))
            throw new InvalidOperationException($"Connection with key '{key}' not found");
    }

    /// <inheritdoc/>
    public bool IsConnected(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return false;

        return _connections.ContainsKey(key);
    }

    /// <inheritdoc/>
    public IEnumerable<string> GetActiveConnections()
    {
        return _connections.Keys.ToList();
    }

    /// <inheritdoc/>
    public string? GetDatabasePath(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return null;

        return _connections.TryGetValue(key, out var path) ? path : null;
    }
}
