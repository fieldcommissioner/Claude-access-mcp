using System.Collections.Concurrent;
using MS.Access.MCP.Server.Models;

namespace MS.Access.MCP.Server.Services;

/// <summary>
/// Thread-safe registry for tracking active database connections.
/// </summary>
public class ConnectionRegistry : IConnectionRegistry
{
    private readonly ConcurrentDictionary<string, ConnectionInfo> _connections = new();

    /// <inheritdoc/>
    public void Register(string key, string databasePath)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Connection key cannot be null or empty", nameof(key));
        
        if (string.IsNullOrWhiteSpace(databasePath))
            throw new ArgumentException("Database path cannot be null or empty", nameof(databasePath));

        var connectionInfo = new ConnectionInfo
        {
            Key = key,
            Path = databasePath,
            ConnectedAt = DateTime.Now
        };

        if (!_connections.TryAdd(key, connectionInfo))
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
    public IEnumerable<ConnectionInfo> GetAllConnections()
    {
        return _connections.Values.ToList();
    }

    /// <inheritdoc/>
    public string? GetDatabasePath(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return null;

        return _connections.TryGetValue(key, out var connectionInfo) ? connectionInfo.Path : null;
    }
}
