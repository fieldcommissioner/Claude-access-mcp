using Microsoft.Extensions.Logging;
using Moq;
using MS.Access.MCP.Server.Models;
using MS.Access.MCP.Server.Services;
using MS.Access.MCP.Server.Tools;
using Xunit;

namespace MS.Access.MCP.Server.Tests.Tools;

public class SchemaDiscoveryToolsTests
{
    private readonly Mock<IOleDbService> _mockOleDbService;
    private readonly Mock<ILogger> _mockLogger;

    public SchemaDiscoveryToolsTests()
    {
        _mockOleDbService = new Mock<IOleDbService>();
        _mockLogger = new Mock<ILogger>();
    }

    #region GetTables Tests

    [Fact]
    public void GetTables_WithTables_ReturnsList()
    {
        // Arrange
        var key = "test_connection";
        var tables = new List<string> { "Users", "Orders", "Products" };

        _mockOleDbService
            .Setup(x => x.GetTables(key, true))
            .Returns(tables);

        // Act
        var result = SchemaDiscoveryTools.GetTables(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotNull(result.Content);
        Assert.Single(result.Content);
    }

    [Fact]
    public void GetTables_WithNoTables_ReturnsEmptyMessage()
    {
        // Arrange
        var key = "test_connection";
        var tables = new List<string>();

        _mockOleDbService
            .Setup(x => x.GetTables(key, true))
            .Returns(tables);

        // Act
        var result = SchemaDiscoveryTools.GetTables(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
    }

    [Fact]
    public void GetTables_WithExcludeSystemFalse_IncludesSystemTables()
    {
        // Arrange
        var key = "test_connection";
        var tables = new List<string> { "Users", "MSysObjects" };

        _mockOleDbService
            .Setup(x => x.GetTables(key, false))
            .Returns(tables);

        // Act
        var result = SchemaDiscoveryTools.GetTables(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            false);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);

        _mockOleDbService.Verify(x => x.GetTables(key, false), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetTables_WithEmptyKey_ReturnsError(string? key)
    {
        // Act
        var result = SchemaDiscoveryTools.GetTables(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);

        _mockOleDbService.Verify(x => x.GetTables(It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void GetTables_WhenConnectionNotFound_ReturnsError()
    {
        // Arrange
        var key = "invalid_connection";

        _mockOleDbService
            .Setup(x => x.GetTables(key, It.IsAny<bool>()))
            .Throws(new InvalidOperationException("Connection 'invalid_connection' not found"));

        // Act
        var result = SchemaDiscoveryTools.GetTables(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
    }

    #endregion

    #region GetTableSchema Tests

    [Fact]
    public void GetTableSchema_WithValidTable_ReturnsSchema()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "Users";
        var schema = new TableSchema
        {
            TableName = "Users",
            Columns = new List<ColumnInfo>
            {
                new() { Name = "ID", DataType = "INTEGER", IsNullable = false, IsPrimaryKey = true },
                new() { Name = "Name", DataType = "VARCHAR", IsNullable = false, MaxLength = 255 }
            }
        };

        _mockOleDbService
            .Setup(x => x.GetTableSchema(key, tableName))
            .Returns(schema);

        // Act
        var result = SchemaDiscoveryTools.GetTableSchema(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotNull(result.Content);
    }

    [Theory]
    [InlineData(null, "Users")]
    [InlineData("", "Users")]
    [InlineData("   ", "Users")]
    public void GetTableSchema_WithEmptyKey_ReturnsError(string? key, string tableName)
    {
        // Act
        var result = SchemaDiscoveryTools.GetTableSchema(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);

        _mockOleDbService.Verify(x => x.GetTableSchema(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData("test_connection", null)]
    [InlineData("test_connection", "")]
    [InlineData("test_connection", "   ")]
    public void GetTableSchema_WithEmptyTableName_ReturnsError(string key, string? tableName)
    {
        // Act
        var result = SchemaDiscoveryTools.GetTableSchema(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);

        _mockOleDbService.Verify(x => x.GetTableSchema(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void GetTableSchema_WhenTableNotFound_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "NonExistent";

        _mockOleDbService
            .Setup(x => x.GetTableSchema(key, tableName))
            .Throws(new InvalidOperationException("Table 'NonExistent' not found"));

        // Act
        var result = SchemaDiscoveryTools.GetTableSchema(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
    }

    #endregion

    #region GetIndexes Tests

    [Fact]
    public void GetIndexes_WithValidTable_ReturnsIndexes()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "Users";
        var indexes = new List<IndexInfo>
        {
            new() { IndexName = "PK_Users", TableName = "Users", IsPrimaryKey = true, IsUnique = true, Columns = new List<string> { "ID" } },
            new() { IndexName = "IX_Email", TableName = "Users", IsPrimaryKey = false, IsUnique = true, Columns = new List<string> { "Email" } }
        };

        _mockOleDbService
            .Setup(x => x.GetIndexes(key, tableName))
            .Returns(indexes);

        // Act
        var result = SchemaDiscoveryTools.GetIndexes(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotNull(result.Content);
    }

    [Fact]
    public void GetIndexes_WithNoIndexes_ReturnsEmptyMessage()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "Users";
        var indexes = new List<IndexInfo>();

        _mockOleDbService
            .Setup(x => x.GetIndexes(key, tableName))
            .Returns(indexes);

        // Act
        var result = SchemaDiscoveryTools.GetIndexes(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
    }

    [Theory]
    [InlineData(null, "Users")]
    [InlineData("", "Users")]
    [InlineData("   ", "Users")]
    public void GetIndexes_WithEmptyKey_ReturnsError(string? key, string tableName)
    {
        // Act
        var result = SchemaDiscoveryTools.GetIndexes(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);

        _mockOleDbService.Verify(x => x.GetIndexes(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData("test_connection", null)]
    [InlineData("test_connection", "")]
    [InlineData("test_connection", "   ")]
    public void GetIndexes_WithEmptyTableName_ReturnsError(string key, string? tableName)
    {
        // Act
        var result = SchemaDiscoveryTools.GetIndexes(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);

        _mockOleDbService.Verify(x => x.GetIndexes(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    #endregion

    #region GetRelationships Tests

    [Fact]
    public void GetRelationships_WithRelationships_ReturnsList()
    {
        // Arrange
        var key = "test_connection";
        var relationships = new List<RelationshipInfo>
        {
            new()
            {
                RelationshipName = "FK_Orders_Users",
                TableName = "Orders",
                ColumnName = "UserID",
                ReferencedTable = "Users",
                ReferencedColumn = "ID",
                CascadeUpdate = false,
                CascadeDelete = false
            }
        };

        _mockOleDbService
            .Setup(x => x.GetRelationships(key))
            .Returns(relationships);

        // Act
        var result = SchemaDiscoveryTools.GetRelationships(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotNull(result.Content);
    }

    [Fact]
    public void GetRelationships_WithNoRelationships_ReturnsEmptyMessage()
    {
        // Arrange
        var key = "test_connection";
        var relationships = new List<RelationshipInfo>();

        _mockOleDbService
            .Setup(x => x.GetRelationships(key))
            .Returns(relationships);

        // Act
        var result = SchemaDiscoveryTools.GetRelationships(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetRelationships_WithEmptyKey_ReturnsError(string? key)
    {
        // Act
        var result = SchemaDiscoveryTools.GetRelationships(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);

        _mockOleDbService.Verify(x => x.GetRelationships(It.IsAny<string>()), Times.Never);
    }

    #endregion

    #region GetQueries Tests

    [Fact]
    public void GetQueries_WithQueries_ReturnsList()
    {
        // Arrange
        var key = "test_connection";
        var queries = new List<QueryInfo>
        {
            new() { QueryName = "qryActiveUsers", QueryType = "SELECT", DateCreated = DateTime.Now, DateModified = DateTime.Now },
            new() { QueryName = "qryMonthlyReport", QueryType = "SELECT", DateCreated = DateTime.Now, DateModified = DateTime.Now }
        };

        _mockOleDbService
            .Setup(x => x.GetQueries(key))
            .Returns(queries);

        // Act
        var result = SchemaDiscoveryTools.GetQueries(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotNull(result.Content);
    }

    [Fact]
    public void GetQueries_WithNoQueries_ReturnsEmptyMessage()
    {
        // Arrange
        var key = "test_connection";
        var queries = new List<QueryInfo>();

        _mockOleDbService
            .Setup(x => x.GetQueries(key))
            .Returns(queries);

        // Act
        var result = SchemaDiscoveryTools.GetQueries(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetQueries_WithEmptyKey_ReturnsError(string? key)
    {
        // Act
        var result = SchemaDiscoveryTools.GetQueries(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);

        _mockOleDbService.Verify(x => x.GetQueries(It.IsAny<string>()), Times.Never);
    }

    #endregion

    #region GetQueryDefinition Tests

    [Fact]
    public void GetQueryDefinition_WithValidQuery_ReturnsDefinition()
    {
        // Arrange
        var key = "test_connection";
        var queryName = "qryActiveUsers";
        var queryDefinition = new QueryDefinition
        {
            QueryName = queryName,
            Sql = "SELECT * FROM Users WHERE Active = True",
            QueryType = "SELECT",
            Parameters = new List<string>()
        };

        _mockOleDbService
            .Setup(x => x.GetQueryDefinition(key, queryName))
            .Returns(queryDefinition);

        // Act
        var result = SchemaDiscoveryTools.GetQueryDefinition(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            queryName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotNull(result.Content);
    }

    [Theory]
    [InlineData(null, "qryTest")]
    [InlineData("", "qryTest")]
    [InlineData("   ", "qryTest")]
    public void GetQueryDefinition_WithEmptyKey_ReturnsError(string? key, string queryName)
    {
        // Act
        var result = SchemaDiscoveryTools.GetQueryDefinition(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!,
            queryName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);

        _mockOleDbService.Verify(x => x.GetQueryDefinition(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData("test_connection", null)]
    [InlineData("test_connection", "")]
    [InlineData("test_connection", "   ")]
    public void GetQueryDefinition_WithEmptyQueryName_ReturnsError(string key, string? queryName)
    {
        // Act
        var result = SchemaDiscoveryTools.GetQueryDefinition(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            queryName!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);

        _mockOleDbService.Verify(x => x.GetQueryDefinition(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void GetQueryDefinition_WhenQueryNotFound_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var queryName = "NonExistentQuery";

        _mockOleDbService
            .Setup(x => x.GetQueryDefinition(key, queryName))
            .Throws(new InvalidOperationException("Query 'NonExistentQuery' not found"));

        // Act
        var result = SchemaDiscoveryTools.GetQueryDefinition(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            queryName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
    }

    #endregion
}
