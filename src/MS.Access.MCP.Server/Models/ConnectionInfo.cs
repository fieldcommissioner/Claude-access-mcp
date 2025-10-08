namespace MS.Access.MCP.Server.Models;

/// <summary>
/// Information about an active database connection
/// </summary>
public class ConnectionInfo
{
    /// <summary>
    /// Unique identifier for this connection
    /// </summary>
    public required string Key { get; init; }

    /// <summary>
    /// Full file path to the database
    /// </summary>
    public required string Path { get; init; }

    /// <summary>
    /// Timestamp when the connection was established
    /// </summary>
    public DateTime ConnectedAt { get; init; }
}