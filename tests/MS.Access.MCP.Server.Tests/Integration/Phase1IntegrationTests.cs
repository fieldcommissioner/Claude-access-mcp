using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Protocol;
using MS.Access.MCP.Server.Configuration;
using MS.Access.MCP.Server.Models;
using MS.Access.MCP.Server.Services;
using MS.Access.MCP.Server.Tools;
using Xunit;

namespace MS.Access.MCP.Server.Tests.Integration;

/// <summary>
/// Integration tests for Phase 1 tools using a real Access database.
/// These tests verify end-to-end functionality with actual OleDb connections.
/// </summary>
public class Phase1IntegrationTests : IDisposable
{
    private readonly string _testDatabasePath;
    private readonly IOleDbService _oleDbService;
    private readonly IConnectionRegistry _connectionRegistry;
    private readonly IComInteropService _comInteropService;
    private readonly string _testConnectionKey;

    public Phase1IntegrationTests()
    {
        // Path to test database
        _testDatabasePath = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "..", "..", "..", "..",
                "TestDatabases", "Minimal.accdb"
            )
        );

        // Verify database exists
        if (!File.Exists(_testDatabasePath))
        {
            throw new FileNotFoundException(
                $"Test database not found at: {_testDatabasePath}"
            );
        }

        // Initialize services
        _connectionRegistry = new ConnectionRegistry();
        var options = Options.Create(new AccessMcpOptions());
        var logger = NullLogger<OleDbService>.Instance;
        _oleDbService = new OleDbService(_connectionRegistry, new AdoxService(NullLogger<AdoxService>.Instance), options, logger);
        _comInteropService = new ComInteropService(NullLogger<ComInteropService>.Instance);
        _testConnectionKey = $"test_{Guid.NewGuid():N}";
    }

    private static string GetTextFromResult(CallToolResult result)
    {
        return ((TextContentBlock)result.Content[0]).Text;
    }

    public void Dispose()
    {
        // Clean up connections
        try
        {
            _oleDbService.Disconnect(_testConnectionKey);
        }
        catch
        {
            // Ignore cleanup errors
        }

        GC.SuppressFinalize(this);
    }

    #region Connection Management Tests

    [Fact]
    public void ConnectDatabase_WithRealDatabase_Succeeds()
    {
        // Act
        var result = ConnectionTools.ConnectDatabase(
            _oleDbService,
            _testDatabasePath,
            _testConnectionKey,
            enablePooling: false
        );

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotNull(result.Content);
        Assert.Single(result.Content);

        var text = GetTextFromResult(result);
        Assert.Contains("Successfully connected to database", text);
        Assert.Contains(_testConnectionKey, text);
    }

    [Fact]
    public void IsConnected_AfterConnect_ReturnsTrue()
    {
        // Arrange
        ConnectionTools.ConnectDatabase(
            _oleDbService,
            _testDatabasePath,
            _testConnectionKey,
            enablePooling: false
        );

        // Act
        var result = ConnectionTools.IsConnected(
            _oleDbService,
            _testConnectionKey
        );

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotNull(result.Content);
        Assert.Single(result.Content);

        var text = GetTextFromResult(result);
        Assert.Contains("Connection", text);
        Assert.Contains("is active", text);
    }

    [Fact]
    public void DisconnectDatabase_AfterConnect_Succeeds()
    {
        // Arrange
        ConnectionTools.ConnectDatabase(
            _oleDbService,
            _testDatabasePath,
            _testConnectionKey,
            enablePooling: false
        );

        // Act
        var result = ConnectionTools.DisconnectDatabase(
            _oleDbService,
            _connectionRegistry,
            _comInteropService,
            _testConnectionKey
        );

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotNull(result.Content);
        Assert.Single(result.Content);

        var text = GetTextFromResult(result);
        Assert.Contains("Successfully disconnected database", text);
    }

    [Fact]
    public void ListConnections_AfterMultipleConnections_ReturnsAll()
    {
        // Arrange
        var key1 = $"test1_{Guid.NewGuid():N}";
        var key2 = $"test2_{Guid.NewGuid():N}";

        ConnectionTools.ConnectDatabase(
            _oleDbService,
            _testDatabasePath,
            key1,
            enablePooling: false
        );
        ConnectionTools.ConnectDatabase(
            _oleDbService,
            _testDatabasePath,
            key2,
            enablePooling: false
        );

        try
        {
            // Act
            var result = ConnectionTools.ListConnections(
                _connectionRegistry
            );

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual(true, result.IsError);
            Assert.NotNull(result.Content);
            Assert.Single(result.Content);

            var text = GetTextFromResult(result);
            Assert.Contains(key1, text);
            Assert.Contains(key2, text);
        }
        finally
        {
            // Cleanup
            _oleDbService.Disconnect(key1);
            _oleDbService.Disconnect(key2);
        }
    }

    #endregion

    #region Schema Discovery Tests

    [Fact]
    public void GetTables_WithRealDatabase_ReturnsSystemAndUserTables()
    {
        // Arrange
        ConnectionTools.ConnectDatabase(
            _oleDbService,
            _testDatabasePath,
            _testConnectionKey,
            enablePooling: false
        );

        // Act
        var result = SchemaDiscoveryTools.GetTables(
            _oleDbService,
            _testConnectionKey,
            excludeSystem: false
        );

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotNull(result.Content);
        Assert.Single(result.Content);

        var text = GetTextFromResult(result);
        Assert.Contains("found", text.ToLower());
        Assert.Contains("table", text.ToLower());
    }

    [Fact]
    public void GetTableSchema_ForExistingTable_ReturnsColumns()
    {
        // Arrange
        ConnectionTools.ConnectDatabase(
            _oleDbService,
            _testDatabasePath,
            _testConnectionKey,
            enablePooling: false
        );

        // First, create a test table
        var createResult = _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            "CREATE TABLE TestSchemaTable (ID AUTOINCREMENT PRIMARY KEY, Name TEXT(50), Age INTEGER)"
        );

        try
        {
            // Act
            var result = SchemaDiscoveryTools.GetTableSchema(
                _oleDbService,
                _testConnectionKey,
                "TestSchemaTable"
            );

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual(true, result.IsError);
            Assert.NotNull(result.Content);
            Assert.Single(result.Content);

            var text = GetTextFromResult(result);
            Assert.Contains("ID", text);
            Assert.Contains("Name", text);
            Assert.Contains("Age", text);
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.ExecuteNonQuery(_testConnectionKey, "DROP TABLE TestSchemaTable");
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public void GetIndexes_ForTableWithIndexes_ReturnsIndexInfo()
    {
        // Arrange
        ConnectionTools.ConnectDatabase(
            _oleDbService,
            _testDatabasePath,
            _testConnectionKey,
            enablePooling: false
        );

        // Create a test table with an index
        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            "CREATE TABLE TestIndexTable (ID INTEGER PRIMARY KEY, Email TEXT(100))"
        );
        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            "CREATE INDEX idx_email ON TestIndexTable (Email)"
        );

        try
        {
            // Act
            var result = SchemaDiscoveryTools.GetIndexes(
                _oleDbService,
                _testConnectionKey,
                "TestIndexTable"
            );

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual(true, result.IsError);
            Assert.NotNull(result.Content);
            Assert.Single(result.Content);

            var text = GetTextFromResult(result);
            Assert.Contains("index", text.ToLower());
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.ExecuteNonQuery(_testConnectionKey, "DROP TABLE TestIndexTable");
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    #endregion

    #region Data Operation Tests

    [Fact]
    public void QueryData_WithSimpleSelect_ReturnsData()
    {
        // Arrange
        ConnectionTools.ConnectDatabase(
            _oleDbService,
            _testDatabasePath,
            _testConnectionKey,
            enablePooling: false
        );

        // Create and populate a test table
        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            "CREATE TABLE TestQueryTable (ID AUTOINCREMENT PRIMARY KEY, Name TEXT(50))"
        );
        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            "INSERT INTO TestQueryTable (Name) VALUES ('Alice')"
        );
        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            "INSERT INTO TestQueryTable (Name) VALUES ('Bob')"
        );

        try
        {
            // Act
            var result = DataOperationTools.QueryData(
                _oleDbService,
                _testConnectionKey,
                "SELECT * FROM TestQueryTable ORDER BY ID"
            );

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual(true, result.IsError);
            Assert.NotNull(result.Content);
            Assert.Single(result.Content);

            var text = GetTextFromResult(result);
            Assert.Contains("Alice", text);
            Assert.Contains("Bob", text);
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.ExecuteNonQuery(_testConnectionKey, "DROP TABLE TestQueryTable");
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public void ExecuteUpdate_WithInsert_InsertsRow()
    {
        // Arrange
        ConnectionTools.ConnectDatabase(
            _oleDbService,
            _testDatabasePath,
            _testConnectionKey,
            enablePooling: false
        );

        // Create table using TableManagementTools to avoid SQL syntax issues
        var columnsJson = "[{\"Name\":\"ID\",\"DataType\":\"Long\"},{\"Name\":\"TestValue\",\"DataType\":\"Text\",\"Size\":50}]";
        TableManagementTools.CreateTable(_oleDbService, _testConnectionKey, "TestUpdateTable", columnsJson);

        try
        {
            // Act
            var result = DataOperationTools.ExecuteUpdate(
                _oleDbService,
                _testConnectionKey,
                "INSERT INTO TestUpdateTable (ID, TestValue) VALUES (1, 'TestData')"
            );

            // Assert
            Assert.NotNull(result);
            if (result.IsError == true)
            {
                var errorText = GetTextFromResult(result);
                throw new Exception($"ExecuteUpdate failed with error: {errorText}");
            }
            Assert.NotEqual(true, result.IsError);
            Assert.NotNull(result.Content);
            Assert.Single(result.Content);

            var text = GetTextFromResult(result);
            Assert.Contains("Rows affected: 1", text);

            // Verify the insert
            var queryResult = _oleDbService.ExecuteQuery(
                _testConnectionKey,
                "SELECT TestValue FROM TestUpdateTable"
            );
            Assert.NotEmpty(queryResult.Rows);
            Assert.Equal("TestData", queryResult.Rows[0]["TestValue"]);
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.ExecuteNonQuery(_testConnectionKey, "DROP TABLE TestUpdateTable");
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public void ExecuteTransaction_WithMultipleStatements_CommitsAll()
    {
        // Arrange
        ConnectionTools.ConnectDatabase(
            _oleDbService,
            _testDatabasePath,
            _testConnectionKey,
            enablePooling: false
        );

        // Create table using TableManagementTools to avoid SQL syntax issues
        var columnsJson = "[{\"Name\":\"ID\",\"DataType\":\"Long\"},{\"Name\":\"Amount\",\"DataType\":\"Long\"}]";
        TableManagementTools.CreateTable(_oleDbService, _testConnectionKey, "TestTransactionTable", columnsJson);

        try
        {
            var statements = new[]
            {
                "INSERT INTO TestTransactionTable (ID, Amount) VALUES (1, 100)",
                "INSERT INTO TestTransactionTable (ID, Amount) VALUES (2, 200)",
                "INSERT INTO TestTransactionTable (ID, Amount) VALUES (3, 300)"
            };

            // Act
            var result = DataOperationTools.ExecuteTransaction(
                _oleDbService,
                _testConnectionKey,
                statements
            );

            // Assert
            Assert.NotNull(result);
            if (result.IsError == true)
            {
                var errorText = GetTextFromResult(result);
                throw new Exception($"ExecuteTransaction failed with error: {errorText}");
            }
            Assert.NotEqual(true, result.IsError);
            Assert.NotNull(result.Content);
            Assert.Single(result.Content);

            var text = GetTextFromResult(result);
            Assert.Contains("Transaction committed successfully", text);
            Assert.Contains("Statements executed: 3", text);

            // Verify all rows were inserted
            var queryResult = _oleDbService.ExecuteQuery(
                _testConnectionKey,
                "SELECT COUNT(*) as RowCount FROM TestTransactionTable"
            );
            Assert.Equal(3, Convert.ToInt32(queryResult.Rows[0]["RowCount"]));
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.ExecuteNonQuery(_testConnectionKey, "DROP TABLE TestTransactionTable");
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public void GetRecordCount_ForPopulatedTable_ReturnsCorrectCount()
    {
        // Arrange
        ConnectionTools.ConnectDatabase(
            _oleDbService,
            _testDatabasePath,
            _testConnectionKey,
            enablePooling: false
        );

        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            "CREATE TABLE TestCountTable (ID AUTOINCREMENT PRIMARY KEY, Name TEXT(50))"
        );
        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            "INSERT INTO TestCountTable (Name) VALUES ('Row1')"
        );
        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            "INSERT INTO TestCountTable (Name) VALUES ('Row2')"
        );
        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            "INSERT INTO TestCountTable (Name) VALUES ('Row3')"
        );

        try
        {
            // Act
            var result = DataOperationTools.GetRecordCount(
                _oleDbService,
                _testConnectionKey,
                "TestCountTable"
            );

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual(true, result.IsError);
            Assert.NotNull(result.Content);
            Assert.Single(result.Content);

            var text = GetTextFromResult(result);
            Assert.Contains("count: 3", text.ToLower());
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.ExecuteNonQuery(_testConnectionKey, "DROP TABLE TestCountTable");
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public void TableExists_ForExistingTable_ReturnsTrue()
    {
        // Arrange
        ConnectionTools.ConnectDatabase(
            _oleDbService,
            _testDatabasePath,
            _testConnectionKey,
            enablePooling: false
        );

        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            "CREATE TABLE TestExistsTable (ID INTEGER PRIMARY KEY)"
        );

        try
        {
            // Act
            var result = DataOperationTools.TableExists(
                _oleDbService,
                _testConnectionKey,
                "TestExistsTable"
            );

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual(true, result.IsError);
            Assert.NotNull(result.Content);
            Assert.Single(result.Content);

            var text = GetTextFromResult(result);
            Assert.Contains("exists in the database", text.ToLower());
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.ExecuteNonQuery(_testConnectionKey, "DROP TABLE TestExistsTable");
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public void TableExists_ForNonExistentTable_ReturnsFalse()
    {
        // Arrange
        ConnectionTools.ConnectDatabase(
            _oleDbService,
            _testDatabasePath,
            _testConnectionKey,
            enablePooling: false
        );

        // Act
        var result = DataOperationTools.TableExists(
            _oleDbService,
            _testConnectionKey,
            "NonExistentTable"
        );

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotNull(result.Content);
        Assert.Single(result.Content);

        var text = GetTextFromResult(result);
        Assert.Contains("does not exist", text.ToLower());
    }

    #endregion
}
