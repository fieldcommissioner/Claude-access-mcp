namespace MS.Access.MCP.Server.Services;

/// <summary>
/// Registry for tracking active database connections.
/// </summary>
public interface IConnectionRegistry
{
    /// <summary>
    /// Register a new database connection.
    /// </summary>
    void Register(string key, string databasePath);
    
    /// <summary>
    /// Unregister a database connection.
    /// </summary>
    void Unregister(string key);
    
    /// <summary>
    /// Check if a connection is registered.
    /// </summary>
    bool IsConnected(string key);
    
    /// <summary>
    /// Get all registered connection keys.
    /// </summary>
    IEnumerable<string> GetActiveConnections();
    
    /// <summary>
    /// Get the database path for a connection key.
    /// </summary>
    string? GetDatabasePath(string key);
    
    /// <summary>
    /// Get all active connections with their metadata.
    /// </summary>
    IEnumerable<Models.ConnectionInfo> GetAllConnections();
}
