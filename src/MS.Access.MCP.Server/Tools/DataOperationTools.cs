using System.ComponentModel;
using System.Data;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Services;

namespace MS.Access.MCP.Server.Tools;

/// <summary>
/// MCP tools for executing queries and data operations.
/// </summary>
[McpServerToolType]
public static class DataOperationTools
{
    /// <summary>
    /// Execute a SELECT query and return results.
    /// </summary>
    [McpServerTool]
    [Description("Execute a SELECT query on the database and return results as JSON")]
    public static CallToolResult QueryData(
        IOleDbService oleDbService,
        ILogger logger,
        string key,
        string sql,
        Dictionary<string, object>? parameters = null)
    {
        try
        {
            logger.LogInformation(
                "Executing query on connection {Key}: {Sql}",
                key, sql);

            // Validate parameters
            if (string.IsNullOrWhiteSpace(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Connection key cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            if (string.IsNullOrWhiteSpace(sql))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: SQL query cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            // Execute query
            var dataTable = oleDbService.ExecuteQuery(key, sql, parameters);

            // Convert DataTable to JSON-friendly structure
            var results = new List<Dictionary<string, object?>>();
            foreach (DataRow row in dataTable.Rows)
            {
                var rowDict = new Dictionary<string, object?>();
                foreach (DataColumn col in dataTable.Columns)
                {
                    rowDict[col.ColumnName] = row[col] == DBNull.Value ? null : row[col];
                }
                results.Add(rowDict);
            }

            // Format as JSON
            var resultsJson = JsonSerializer.Serialize(
                new
                {
                    rowCount = results.Count,
                    columnCount = dataTable.Columns.Count,
                    columns = dataTable.Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToList(),
                    rows = results
                },
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

            logger.LogInformation(
                "Query executed successfully: {RowCount} rows returned",
                results.Count);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Query executed successfully\n" +
                               $"Rows returned: {results.Count}\n" +
                               $"Columns: {dataTable.Columns.Count}\n\n" +
                               $"{resultsJson}",
                        Type = "text"
                    }
                ]
            };
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            logger.LogWarning("Connection key {Key} not found", key);

            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Connection '{key}' not found\n\n" +
                               $"💡 Tip: Use list_connections to see active connections",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to execute query");

            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error executing query: {ex.Message}\n\n" +
                               $"💡 Tip: Verify your SQL syntax. Access uses ? for parameters in positional order.",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Execute INSERT, UPDATE, or DELETE statement.
    /// </summary>
    [McpServerTool]
    [Description("Execute INSERT, UPDATE, or DELETE statement and return rows affected")]
    public static CallToolResult ExecuteUpdate(
        IOleDbService oleDbService,
        ILogger logger,
        string key,
        string sql,
        Dictionary<string, object>? parameters = null)
    {
        try
        {
            logger.LogInformation(
                "Executing update on connection {Key}: {Sql}",
                key, sql);

            // Validate parameters
            if (string.IsNullOrWhiteSpace(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Connection key cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            if (string.IsNullOrWhiteSpace(sql))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: SQL statement cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            // Execute statement
            var rowsAffected = oleDbService.ExecuteNonQuery(key, sql, parameters);

            logger.LogInformation(
                "Update executed successfully: {RowsAffected} rows affected",
                rowsAffected);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Statement executed successfully\n" +
                               $"Rows affected: {rowsAffected}",
                        Type = "text"
                    }
                ]
            };
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            logger.LogWarning("Connection key {Key} not found", key);

            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Connection '{key}' not found\n\n" +
                               $"💡 Tip: Use list_connections to see active connections",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to execute update");

            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error executing statement: {ex.Message}\n\n" +
                               $"💡 Tip: Check for constraint violations, data type mismatches, or invalid table/column names.",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Execute multiple SQL statements in an atomic transaction.
    /// </summary>
    [McpServerTool]
    [Description("Execute multiple SQL statements in an atomic transaction (all succeed or all rollback)")]
    public static CallToolResult ExecuteTransaction(
        IOleDbService oleDbService,
        ILogger logger,
        string key,
        string[] sqlStatements,
        Dictionary<string, object>[]? parameters = null)
    {
        try
        {
            logger.LogInformation(
                "Executing transaction on connection {Key}: {Count} statements",
                key, sqlStatements?.Length ?? 0);

            // Validate parameters
            if (string.IsNullOrWhiteSpace(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Connection key cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            if (sqlStatements == null || sqlStatements.Length == 0)
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: SQL statements array cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            // Execute transaction
            var results = oleDbService.ExecuteTransaction(key, sqlStatements, parameters);

            var totalRowsAffected = results.Sum();

            logger.LogInformation(
                "Transaction committed successfully: {Count} statements, {TotalRows} total rows affected",
                results.Length, totalRowsAffected);

            // Format results as JSON
            var detailsJson = JsonSerializer.Serialize(
                new
                {
                    statementCount = results.Length,
                    totalRowsAffected = totalRowsAffected,
                    statementResults = results.Select((rows, index) => new
                    {
                        statementNumber = index + 1,
                        rowsAffected = rows
                    }).ToList()
                },
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Transaction committed successfully\n" +
                               $"Statements executed: {results.Length}\n" +
                               $"Total rows affected: {totalRowsAffected}\n\n" +
                               $"{detailsJson}",
                        Type = "text"
                    }
                ]
            };
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            logger.LogWarning("Connection key {Key} not found", key);

            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Connection '{key}' not found\n\n" +
                               $"💡 Tip: Use list_connections to see active connections",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Transaction failed and was rolled back");

            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Transaction failed and was rolled back\n" +
                               $"Reason: {ex.Message}\n\n" +
                               $"💡 Tip: All statements in a transaction must succeed or they all fail. " +
                               $"Check for constraint violations, invalid SQL, or data issues.",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Get count of records in a table.
    /// </summary>
    [McpServerTool]
    [Description("Get count of records in a table, optionally filtered by WHERE clause")]
    public static CallToolResult GetRecordCount(
        IOleDbService oleDbService,
        ILogger logger,
        string key,
        string tableName,
        string? whereClause = null)
    {
        try
        {
            logger.LogInformation(
                "Getting record count for table {TableName} on connection {Key}",
                tableName, key);

            // Validate parameters
            if (string.IsNullOrWhiteSpace(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Connection key cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            if (string.IsNullOrWhiteSpace(tableName))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Table name cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            // Get count
            var count = oleDbService.GetRecordCount(key, tableName, whereClause);

            var whereInfo = string.IsNullOrWhiteSpace(whereClause)
                ? "all records"
                : $"filtered by: {whereClause}";

            logger.LogInformation(
                "Record count for {TableName}: {Count}",
                tableName, count);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"✓ Record count for table '{tableName}'\n" +
                               $"Count: {count:N0}\n" +
                               $"Filter: {whereInfo}",
                        Type = "text"
                    }
                ]
            };
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            logger.LogWarning("Connection key {Key} not found", key);

            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Connection '{key}' not found\n\n" +
                               $"💡 Tip: Use list_connections to see active connections",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get record count");

            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error getting record count: {ex.Message}\n\n" +
                               $"💡 Tip: Verify the table name exists using get_tables, " +
                               $"and check WHERE clause syntax if filtering.",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Check if a table exists in the database.
    /// </summary>
    [McpServerTool]
    [Description("Check if a table exists in the database")]
    public static CallToolResult TableExists(
        IOleDbService oleDbService,
        ILogger logger,
        string key,
        string tableName)
    {
        try
        {
            logger.LogDebug(
                "Checking if table {TableName} exists on connection {Key}",
                tableName, key);

            // Validate parameters
            if (string.IsNullOrWhiteSpace(key))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Connection key cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            if (string.IsNullOrWhiteSpace(tableName))
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content =
                    [
                        new TextContentBlock
                        {
                            Text = "Error: Table name cannot be empty",
                            Type = "text"
                        }
                    ]
                };
            }

            // Check existence
            var exists = oleDbService.TableExists(key, tableName);

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = exists
                            ? $"✓ Table '{tableName}' exists in the database"
                            : $"✗ Table '{tableName}' does not exist in the database\n\n" +
                              $"💡 Tip: Use get_tables to see available tables",
                        Type = "text"
                    }
                ]
            };
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            logger.LogWarning("Connection key {Key} not found", key);

            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error: Connection '{key}' not found\n\n" +
                               $"💡 Tip: Use list_connections to see active connections",
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to check table existence");

            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error checking table existence: {ex.Message}",
                        Type = "text"
                    }
                ]
            };
        }
    }
}
