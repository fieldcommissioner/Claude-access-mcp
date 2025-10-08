using System.Data;
using MS.Access.MCP.Server.Models;

namespace MS.Access.MCP.Server.Services;

/// <summary>
/// Service for OleDb database operations on Microsoft Access databases.
/// </summary>
public interface IOleDbService
{
    /// <summary>
    /// Connect to an Access database and register with a key.
    /// </summary>
    /// <param name="key">Unique identifier for this connection</param>
    /// <param name="databasePath">Full path to .accdb or .mdb file</param>
    /// <param name="enablePooling">Enable connection pooling (default: true)</param>
    void Connect(string key, string databasePath, bool enablePooling = true);

    /// <summary>
    /// Disconnect from database and release resources.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    void Disconnect(string key);

    /// <summary>
    /// Check if a connection is active.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <returns>True if connected and open</returns>
    bool IsConnected(string key);

    /// <summary>
    /// Get all active connection keys.
    /// </summary>
    /// <returns>Enumerable of connection keys</returns>
    IEnumerable<string> GetActiveConnections();

    /// <summary>
    /// Get list of user tables (excluding system tables).
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="excludeSystem">Exclude system tables (default: true)</param>
    /// <returns>List of table names</returns>
    IEnumerable<string> GetTables(string key, bool excludeSystem = true);

    /// <summary>
    /// Get detailed schema for a specific table.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="tableName">Table name</param>
    /// <returns>Table schema with columns</returns>
    TableSchema GetTableSchema(string key, string tableName);

    /// <summary>
    /// Get all indexes for a specific table.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="tableName">Table name</param>
    /// <returns>List of indexes</returns>
    IEnumerable<IndexInfo> GetIndexes(string key, string tableName);

    /// <summary>
    /// Get all foreign key relationships in the database.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <returns>List of relationships</returns>
    IEnumerable<RelationshipInfo> GetRelationships(string key);

    /// <summary>
    /// Get list of saved queries in the database.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <returns>List of queries</returns>
    IEnumerable<QueryInfo> GetQueries(string key);

    /// <summary>
    /// Get definition for a specific saved query.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="queryName">Query name</param>
    /// <returns>Query definition or null if not found</returns>
    QueryDefinition? GetQueryDefinition(string key, string queryName);

    /// <summary>
    /// Execute a SELECT query and return results.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="sql">SQL SELECT statement</param>
    /// <param name="parameters">Named parameters (optional)</param>
    /// <returns>DataTable with results</returns>
    DataTable ExecuteQuery(string key, string sql, Dictionary<string, object>? parameters = null);

    /// <summary>
    /// Execute INSERT/UPDATE/DELETE statement.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="sql">SQL DML statement</param>
    /// <param name="parameters">Named parameters (optional)</param>
    /// <returns>Number of rows affected</returns>
    int ExecuteNonQuery(string key, string sql, Dictionary<string, object>? parameters = null);

    /// <summary>
    /// Execute multiple SQL statements in an atomic transaction.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="sqlStatements">Array of SQL statements to execute</param>
    /// <param name="parameters">Optional array of parameter dictionaries (one per statement)</param>
    /// <returns>Array of rows affected per statement</returns>
    int[] ExecuteTransaction(string key, string[] sqlStatements, Dictionary<string, object>[]? parameters = null);

    /// <summary>
    /// Get count of records in a table with optional WHERE clause.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="tableName">Table name</param>
    /// <param name="whereClause">Optional WHERE clause (without WHERE keyword)</param>
    /// <returns>Number of records</returns>
    long GetRecordCount(string key, string tableName, string? whereClause = null);

    /// <summary>
    /// Check if a table exists.
    /// </summary>
    /// <param name="key">Connection identifier</param>
    /// <param name="tableName">Table name to check</param>
    /// <returns>True if table exists</returns>
    bool TableExists(string key, string tableName);
}
