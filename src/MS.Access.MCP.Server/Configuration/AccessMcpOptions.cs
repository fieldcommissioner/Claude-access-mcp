namespace MS.Access.MCP.Server.Configuration;

public class AccessMcpOptions
{
    public int MaxConnections { get; set; } = 10;
    public int DefaultConnectionTimeout { get; set; } = 30;
    public bool EnableConnectionPooling { get; set; } = true;
    public int ConnectionPoolSize { get; set; } = 5;
    public string? DefaultDatabasePath { get; set; }
    public bool CompactOnConnect { get; set; } = false;
    public bool BackupBeforeModifications { get; set; } = true;
    /// <summary>
    /// OleDB provider name override. When null, auto-detected (tries ACE 16.0 then 12.0).
    /// Override example: "Microsoft.ACE.OLEDB.12.0" for 32-bit Office environments.
    /// </summary>
    public string? OleDbProvider { get; set; }
}
