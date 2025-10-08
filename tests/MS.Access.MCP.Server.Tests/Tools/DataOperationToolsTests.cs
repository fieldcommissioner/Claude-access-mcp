using System.Data;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using Moq;
using MS.Access.MCP.Server.Services;
using MS.Access.MCP.Server.Tools;
using Xunit;

namespace MS.Access.MCP.Server.Tests.Tools;

public class DataOperationToolsTests
{
    private readonly Mock<IOleDbService> _mockOleDbService;
    private readonly Mock<ILogger> _mockLogger;

    public DataOperationToolsTests()
    {
        _mockOleDbService = new Mock<IOleDbService>();
        _mockLogger = new Mock<ILogger>();
    }

    private static string GetTextFromResult(CallToolResult result)
    {
        return ((TextContentBlock)result.Content[0]).Text;
    }

    #region QueryData Tests

    [Fact]
    public void QueryData_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var sql = "SELECT * FROM TestTable";
        var dataTable = new DataTable();
        dataTable.Columns.Add("ID", typeof(int));
        dataTable.Columns.Add("Name", typeof(string));
        dataTable.Rows.Add(1, "Test1");
        dataTable.Rows.Add(2, "Test2");

        _mockOleDbService
            .Setup(x => x.ExecuteQuery(key, sql, null))
            .Returns(dataTable);

        // Act
        var result = DataOperationTools.QueryData(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            sql);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotNull(result.Content);
        Assert.Single(result.Content);
        Assert.Contains("2", GetTextFromResult(result));

        _mockOleDbService.Verify(x => x.ExecuteQuery(key, sql, null), Times.Once);
    }

    [Fact]
    public void QueryData_WithParameters_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var sql = "SELECT * FROM TestTable WHERE ID = ?";
        var parameters = new Dictionary<string, object> { { "id", 1 } };
        var dataTable = new DataTable();
        dataTable.Columns.Add("ID", typeof(int));
        dataTable.Columns.Add("Name", typeof(string));
        dataTable.Rows.Add(1, "Test1");

        _mockOleDbService
            .Setup(x => x.ExecuteQuery(key, sql, parameters))
            .Returns(dataTable);

        // Act
        var result = DataOperationTools.QueryData(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            sql,
            parameters);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("1", GetTextFromResult(result));

        _mockOleDbService.Verify(x => x.ExecuteQuery(key, sql, parameters), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void QueryData_WithEmptyKey_ReturnsError(string? key)
    {
        // Arrange
        var sql = "SELECT * FROM TestTable";

        // Act
        var result = DataOperationTools.QueryData(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!,
            sql);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Connection key cannot be empty", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void QueryData_WithEmptySql_ReturnsError(string? sql)
    {
        // Arrange
        var key = "test_connection";

        // Act
        var result = DataOperationTools.QueryData(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            sql!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("SQL query cannot be empty", GetTextFromResult(result));
    }

    [Fact]
    public void QueryData_WithConnectionNotFound_ReturnsError()
    {
        // Arrange
        var key = "nonexistent_connection";
        var sql = "SELECT * FROM TestTable";

        _mockOleDbService
            .Setup(x => x.ExecuteQuery(key, sql, null))
            .Throws(new InvalidOperationException("Connection key not found"));

        // Act
        var result = DataOperationTools.QueryData(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            sql);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void QueryData_WithSqlException_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var sql = "SELECT * FROM NonExistentTable";

        _mockOleDbService
            .Setup(x => x.ExecuteQuery(key, sql, null))
            .Throws(new Exception("SQL error: Table does not exist"));

        // Act
        var result = DataOperationTools.QueryData(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            sql);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Error executing query", GetTextFromResult(result));
    }

    [Fact]
    public void QueryData_WithEmptyResult_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var sql = "SELECT * FROM TestTable WHERE 1=0";
        var dataTable = new DataTable();
        dataTable.Columns.Add("ID", typeof(int));
        dataTable.Columns.Add("Name", typeof(string));

        _mockOleDbService
            .Setup(x => x.ExecuteQuery(key, sql, null))
            .Returns(dataTable);

        // Act
        var result = DataOperationTools.QueryData(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            sql);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("0", GetTextFromResult(result));
    }

    #endregion

    #region ExecuteUpdate Tests

    [Fact]
    public void ExecuteUpdate_WithValidInsert_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var sql = "INSERT INTO TestTable (Name) VALUES (?)";
        var parameters = new Dictionary<string, object> { { "name", "Test" } };
        var rowsAffected = 1;

        _mockOleDbService
            .Setup(x => x.ExecuteNonQuery(key, sql, parameters))
            .Returns(rowsAffected);

        // Act
        var result = DataOperationTools.ExecuteUpdate(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            sql,
            parameters);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("1", GetTextFromResult(result));

        _mockOleDbService.Verify(x => x.ExecuteNonQuery(key, sql, parameters), Times.Once);
    }

    [Fact]
    public void ExecuteUpdate_WithValidUpdate_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var sql = "UPDATE TestTable SET Name = ? WHERE ID = ?";
        var parameters = new Dictionary<string, object> { { "name", "Updated" }, { "id", 1 } };
        var rowsAffected = 1;

        _mockOleDbService
            .Setup(x => x.ExecuteNonQuery(key, sql, parameters))
            .Returns(rowsAffected);

        // Act
        var result = DataOperationTools.ExecuteUpdate(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            sql,
            parameters);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("1", GetTextFromResult(result));
    }

    [Fact]
    public void ExecuteUpdate_WithValidDelete_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var sql = "DELETE FROM TestTable WHERE ID = ?";
        var parameters = new Dictionary<string, object> { { "id", 1 } };
        var rowsAffected = 1;

        _mockOleDbService
            .Setup(x => x.ExecuteNonQuery(key, sql, parameters))
            .Returns(rowsAffected);

        // Act
        var result = DataOperationTools.ExecuteUpdate(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            sql,
            parameters);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("1", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ExecuteUpdate_WithEmptyKey_ReturnsError(string? key)
    {
        // Arrange
        var sql = "INSERT INTO TestTable (Name) VALUES (?)";

        // Act
        var result = DataOperationTools.ExecuteUpdate(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!,
            sql);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Connection key cannot be empty", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ExecuteUpdate_WithEmptySql_ReturnsError(string? sql)
    {
        // Arrange
        var key = "test_connection";

        // Act
        var result = DataOperationTools.ExecuteUpdate(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            sql!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("SQL statement cannot be empty", GetTextFromResult(result));
    }

    [Fact]
    public void ExecuteUpdate_WithConnectionNotFound_ReturnsError()
    {
        // Arrange
        var key = "nonexistent_connection";
        var sql = "INSERT INTO TestTable (Name) VALUES (?)";

        _mockOleDbService
            .Setup(x => x.ExecuteNonQuery(key, sql, null))
            .Throws(new InvalidOperationException("Connection key not found"));

        // Act
        var result = DataOperationTools.ExecuteUpdate(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            sql);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void ExecuteUpdate_WithConstraintViolation_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var sql = "INSERT INTO TestTable (ID, Name) VALUES (?, ?)";
        var parameters = new Dictionary<string, object> { { "id", 1 }, { "name", "Test" } };

        _mockOleDbService
            .Setup(x => x.ExecuteNonQuery(key, sql, parameters))
            .Throws(new Exception("Constraint violation: Duplicate primary key"));

        // Act
        var result = DataOperationTools.ExecuteUpdate(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            sql,
            parameters);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Error executing statement", GetTextFromResult(result));
    }

    [Fact]
    public void ExecuteUpdate_WithNoRowsAffected_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var sql = "UPDATE TestTable SET Name = ? WHERE ID = ?";
        var parameters = new Dictionary<string, object> { { "name", "Test" }, { "id", 999 } };
        var rowsAffected = 0;

        _mockOleDbService
            .Setup(x => x.ExecuteNonQuery(key, sql, parameters))
            .Returns(rowsAffected);

        // Act
        var result = DataOperationTools.ExecuteUpdate(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            sql,
            parameters);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("0", GetTextFromResult(result));
    }

    #endregion

    #region ExecuteTransaction Tests

    [Fact]
    public void ExecuteTransaction_WithValidStatements_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var sqlStatements = new[]
        {
            "INSERT INTO TestTable (Name) VALUES ('Test1')",
            "INSERT INTO TestTable (Name) VALUES ('Test2')",
            "UPDATE TestTable SET Name = 'Updated' WHERE Name = 'Test1'"
        };
        var results = new[] { 1, 1, 1 };

        _mockOleDbService
            .Setup(x => x.ExecuteTransaction(key, sqlStatements, null))
            .Returns(results);

        // Act
        var result = DataOperationTools.ExecuteTransaction(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            sqlStatements);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("3", GetTextFromResult(result));

        _mockOleDbService.Verify(x => x.ExecuteTransaction(key, sqlStatements, null), Times.Once);
    }

    [Fact]
    public void ExecuteTransaction_WithParameters_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var sqlStatements = new[]
        {
            "INSERT INTO TestTable (Name) VALUES (?)",
            "INSERT INTO TestTable (Name) VALUES (?)"
        };
        var parameters = new[]
        {
            new Dictionary<string, object> { { "name", "Test1" } },
            new Dictionary<string, object> { { "name", "Test2" } }
        };
        var results = new[] { 1, 1 };

        _mockOleDbService
            .Setup(x => x.ExecuteTransaction(key, sqlStatements, parameters))
            .Returns(results);

        // Act
        var result = DataOperationTools.ExecuteTransaction(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            sqlStatements,
            parameters);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("2", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ExecuteTransaction_WithEmptyKey_ReturnsError(string? key)
    {
        // Arrange
        var sqlStatements = new[] { "INSERT INTO TestTable (Name) VALUES ('Test')" };

        // Act
        var result = DataOperationTools.ExecuteTransaction(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!,
            sqlStatements);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Connection key cannot be empty", GetTextFromResult(result));
    }

    [Fact]
    public void ExecuteTransaction_WithNullStatements_ReturnsError()
    {
        // Arrange
        var key = "test_connection";

        // Act
        var result = DataOperationTools.ExecuteTransaction(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            null!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("SQL statements array cannot be empty", GetTextFromResult(result));
    }

    [Fact]
    public void ExecuteTransaction_WithEmptyStatements_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var sqlStatements = Array.Empty<string>();

        // Act
        var result = DataOperationTools.ExecuteTransaction(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            sqlStatements);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("SQL statements array cannot be empty", GetTextFromResult(result));
    }

    [Fact]
    public void ExecuteTransaction_WithConnectionNotFound_ReturnsError()
    {
        // Arrange
        var key = "nonexistent_connection";
        var sqlStatements = new[] { "INSERT INTO TestTable (Name) VALUES ('Test')" };

        _mockOleDbService
            .Setup(x => x.ExecuteTransaction(key, sqlStatements, null))
            .Throws(new InvalidOperationException("Connection key not found"));

        // Act
        var result = DataOperationTools.ExecuteTransaction(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            sqlStatements);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void ExecuteTransaction_WithRollback_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var sqlStatements = new[]
        {
            "INSERT INTO TestTable (Name) VALUES ('Test1')",
            "INSERT INTO InvalidTable (Name) VALUES ('Test2')"
        };

        _mockOleDbService
            .Setup(x => x.ExecuteTransaction(key, sqlStatements, null))
            .Throws(new Exception("Transaction failed: Invalid table name"));

        // Act
        var result = DataOperationTools.ExecuteTransaction(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            sqlStatements);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Transaction failed and was rolled back", GetTextFromResult(result));
    }

    #endregion

    #region GetRecordCount Tests

    [Fact]
    public void GetRecordCount_WithValidTable_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var count = 42;

        _mockOleDbService
            .Setup(x => x.GetRecordCount(key, tableName, null))
            .Returns(count);

        // Act
        var result = DataOperationTools.GetRecordCount(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("42", GetTextFromResult(result));

        _mockOleDbService.Verify(x => x.GetRecordCount(key, tableName, null), Times.Once);
    }

    [Fact]
    public void GetRecordCount_WithWhereClause_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var whereClause = "Status = 'Active'";
        var count = 15;

        _mockOleDbService
            .Setup(x => x.GetRecordCount(key, tableName, whereClause))
            .Returns(count);

        // Act
        var result = DataOperationTools.GetRecordCount(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            whereClause);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("15", GetTextFromResult(result));
        Assert.Contains(whereClause, GetTextFromResult(result));
    }

    [Fact]
    public void GetRecordCount_WithEmptyTable_ReturnsZero()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "EmptyTable";
        var count = 0;

        _mockOleDbService
            .Setup(x => x.GetRecordCount(key, tableName, null))
            .Returns(count);

        // Act
        var result = DataOperationTools.GetRecordCount(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("0", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetRecordCount_WithEmptyKey_ReturnsError(string? key)
    {
        // Arrange
        var tableName = "TestTable";

        // Act
        var result = DataOperationTools.GetRecordCount(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Connection key cannot be empty", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetRecordCount_WithEmptyTableName_ReturnsError(string? tableName)
    {
        // Arrange
        var key = "test_connection";

        // Act
        var result = DataOperationTools.GetRecordCount(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Table name cannot be empty", GetTextFromResult(result));
    }

    [Fact]
    public void GetRecordCount_WithConnectionNotFound_ReturnsError()
    {
        // Arrange
        var key = "nonexistent_connection";
        var tableName = "TestTable";

        _mockOleDbService
            .Setup(x => x.GetRecordCount(key, tableName, null))
            .Throws(new InvalidOperationException("Connection key not found"));

        // Act
        var result = DataOperationTools.GetRecordCount(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void GetRecordCount_WithInvalidTable_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "NonExistentTable";

        _mockOleDbService
            .Setup(x => x.GetRecordCount(key, tableName, null))
            .Throws(new Exception("Table does not exist"));

        // Act
        var result = DataOperationTools.GetRecordCount(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Error getting record count", GetTextFromResult(result));
    }

    #endregion

    #region TableExists Tests

    [Fact]
    public void TableExists_WithExistingTable_ReturnsTrue()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        // Act
        var result = DataOperationTools.TableExists(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("exists", GetTextFromResult(result));

        _mockOleDbService.Verify(x => x.TableExists(key, tableName), Times.Once);
    }

    [Fact]
    public void TableExists_WithNonExistingTable_ReturnsFalse()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "NonExistentTable";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(false);

        // Act
        var result = DataOperationTools.TableExists(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("does not exist", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TableExists_WithEmptyKey_ReturnsError(string? key)
    {
        // Arrange
        var tableName = "TestTable";

        // Act
        var result = DataOperationTools.TableExists(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Connection key cannot be empty", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TableExists_WithEmptyTableName_ReturnsError(string? tableName)
    {
        // Arrange
        var key = "test_connection";

        // Act
        var result = DataOperationTools.TableExists(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Table name cannot be empty", GetTextFromResult(result));
    }

    [Fact]
    public void TableExists_WithConnectionNotFound_ReturnsError()
    {
        // Arrange
        var key = "nonexistent_connection";
        var tableName = "TestTable";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Throws(new InvalidOperationException("Connection key not found"));

        // Act
        var result = DataOperationTools.TableExists(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void TableExists_WithException_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Throws(new Exception("Database error"));

        // Act
        var result = DataOperationTools.TableExists(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Error checking table existence", GetTextFromResult(result));
    }

    #endregion
}
