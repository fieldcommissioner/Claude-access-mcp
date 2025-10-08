using System.Text.Json;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using Moq;
using MS.Access.MCP.Server.Models;
using MS.Access.MCP.Server.Services;
using MS.Access.MCP.Server.Tools;
using Xunit;

namespace MS.Access.MCP.Server.Tests.Tools;

public class IndexToolsTests
{
    private readonly Mock<IOleDbService> _mockOleDbService;
    private readonly Mock<ILogger> _mockLogger;

    public IndexToolsTests()
    {
        _mockOleDbService = new Mock<IOleDbService>();
        _mockLogger = new Mock<ILogger>();
    }

    private static string GetTextFromResult(CallToolResult result)
    {
        return ((TextContentBlock)result.Content[0]).Text;
    }

    #region CreateIndex Tests

    [Fact]
    public void CreateIndex_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var indexName = "IX_TestTable_Name";
        var columnsJson = JsonSerializer.Serialize(new[] { "Name" });

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.CreateIndex(key, tableName, It.IsAny<IndexDefinition>()))
            .Verifiable();

        // Act
        var result = IndexTools.CreateIndex(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            indexName,
            columnsJson);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Successfully created index", GetTextFromResult(result));

        _mockOleDbService.Verify(x => x.CreateIndex(key, tableName, It.IsAny<IndexDefinition>()), Times.Once);
    }

    [Fact]
    public void CreateIndex_WithMultipleColumns_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var indexName = "IX_TestTable_NameEmail";
        var columnsJson = JsonSerializer.Serialize(new[] { "Name", "Email" });

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.CreateIndex(key, tableName, It.IsAny<IndexDefinition>()))
            .Verifiable();

        // Act
        var result = IndexTools.CreateIndex(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            indexName,
            columnsJson);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);

        _mockOleDbService.Verify(x => x.CreateIndex(key, tableName,
            It.Is<IndexDefinition>(i => i.Columns.Count == 2)), Times.Once);
    }

    [Fact]
    public void CreateIndex_WithUniqueFlag_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var indexName = "UX_TestTable_Email";
        var columnsJson = JsonSerializer.Serialize(new[] { "Email" });

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.CreateIndex(key, tableName, It.IsAny<IndexDefinition>()))
            .Verifiable();

        // Act
        var result = IndexTools.CreateIndex(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            indexName,
            columnsJson,
            unique: true);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);

        _mockOleDbService.Verify(x => x.CreateIndex(key, tableName,
            It.Is<IndexDefinition>(i => i.IsUnique)), Times.Once);
    }

    [Fact]
    public void CreateIndex_WithPrimaryKeyFlag_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var indexName = "PK_TestTable";
        var columnsJson = JsonSerializer.Serialize(new[] { "ID" });

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.CreateIndex(key, tableName, It.IsAny<IndexDefinition>()))
            .Verifiable();

        // Act
        var result = IndexTools.CreateIndex(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            indexName,
            columnsJson,
            unique: true,
            primary: true);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);

        _mockOleDbService.Verify(x => x.CreateIndex(key, tableName,
            It.Is<IndexDefinition>(i => i.IsPrimaryKey && i.IsUnique)), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateIndex_WithEmptyKey_ReturnsError(string? key)
    {
        // Arrange
        var tableName = "TestTable";
        var indexName = "IX_Test";
        var columnsJson = "[\"Name\"]";

        // Act
        var result = IndexTools.CreateIndex(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!,
            tableName,
            indexName,
            columnsJson);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Connection key", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateIndex_WithEmptyTableName_ReturnsError(string? tableName)
    {
        // Arrange
        var key = "test_connection";
        var indexName = "IX_Test";
        var columnsJson = "[\"Name\"]";

        // Act
        var result = IndexTools.CreateIndex(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName!,
            indexName,
            columnsJson);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Table name", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateIndex_WithEmptyIndexName_ReturnsError(string? indexName)
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var columnsJson = "[\"Name\"]";

        // Act
        var result = IndexTools.CreateIndex(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            indexName!,
            columnsJson);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Index name", GetTextFromResult(result));
    }

    [Fact]
    public void CreateIndex_WhenTableNotFound_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "NonExistentTable";
        var indexName = "IX_Test";
        var columnsJson = "[\"Name\"]";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(false);

        // Act
        var result = IndexTools.CreateIndex(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            indexName,
            columnsJson);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void CreateIndex_WithInvalidJson_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var indexName = "IX_Test";
        var columnsJson = "{ invalid json }";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        // Act
        var result = IndexTools.CreateIndex(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            indexName,
            columnsJson);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Invalid JSON", GetTextFromResult(result));
    }

    [Fact]
    public void CreateIndex_WithEmptyColumnsArray_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var indexName = "IX_Test";
        var columnsJson = "[]";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        // Act
        var result = IndexTools.CreateIndex(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            indexName,
            columnsJson);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("At least one column", GetTextFromResult(result));
    }

    [Fact]
    public void CreateIndex_PrimaryWithoutUnique_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var indexName = "PK_Test";
        var columnsJson = "[\"ID\"]";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        // Act
        var result = IndexTools.CreateIndex(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            indexName,
            columnsJson,
            unique: false,
            primary: true);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Primary key indexes must be unique", GetTextFromResult(result));
    }

    [Fact]
    public void CreateIndex_WithConnectionNotFound_ReturnsError()
    {
        // Arrange
        var key = "nonexistent_connection";
        var tableName = "TestTable";
        var indexName = "IX_Test";
        var columnsJson = "[\"Name\"]";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Throws(new InvalidOperationException("Connection key not found"));

        // Act
        var result = IndexTools.CreateIndex(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            indexName,
            columnsJson);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void CreateIndex_WithServiceException_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var indexName = "IX_Test";
        var columnsJson = "[\"NonExistentColumn\"]";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.CreateIndex(key, tableName, It.IsAny<IndexDefinition>()))
            .Throws(new Exception("Column does not exist"));

        // Act
        var result = IndexTools.CreateIndex(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            indexName,
            columnsJson);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Error creating index", GetTextFromResult(result));
    }

    #endregion

    #region DropIndex Tests

    [Fact]
    public void DropIndex_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var indexName = "IX_TestTable_Name";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.DropIndex(key, tableName, indexName))
            .Verifiable();

        // Act
        var result = IndexTools.DropIndex(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            indexName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Successfully dropped index", GetTextFromResult(result));

        _mockOleDbService.Verify(x => x.DropIndex(key, tableName, indexName), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void DropIndex_WithEmptyKey_ReturnsError(string? key)
    {
        // Act
        var result = IndexTools.DropIndex(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!,
            "TestTable",
            "IX_Test");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Connection key", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void DropIndex_WithEmptyTableName_ReturnsError(string? tableName)
    {
        // Act
        var result = IndexTools.DropIndex(
            _mockOleDbService.Object,
            _mockLogger.Object,
            "test_connection",
            tableName!,
            "IX_Test");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Table name", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void DropIndex_WithEmptyIndexName_ReturnsError(string? indexName)
    {
        // Act
        var result = IndexTools.DropIndex(
            _mockOleDbService.Object,
            _mockLogger.Object,
            "test_connection",
            "TestTable",
            indexName!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Index name", GetTextFromResult(result));
    }

    [Fact]
    public void DropIndex_WhenTableNotFound_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "NonExistentTable";
        var indexName = "IX_Test";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(false);

        // Act
        var result = IndexTools.DropIndex(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            indexName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void DropIndex_WithConnectionNotFound_ReturnsError()
    {
        // Arrange
        var key = "nonexistent_connection";

        _mockOleDbService
            .Setup(x => x.TableExists(key, It.IsAny<string>()))
            .Throws(new InvalidOperationException("Connection key not found"));

        // Act
        var result = IndexTools.DropIndex(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            "TestTable",
            "IX_Test");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void DropIndex_WithServiceException_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var indexName = "PK_TestTable";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.DropIndex(key, tableName, indexName))
            .Throws(new Exception("Cannot drop primary key index"));

        // Act
        var result = IndexTools.DropIndex(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            indexName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Error dropping index", GetTextFromResult(result));
    }

    #endregion

    #region AnalyzeIndexUsage Tests

    [Fact]
    public void AnalyzeIndexUsage_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var analysisResult = new Dictionary<string, object>
        {
            { "IndexCount", 3 },
            { "Recommendations", new[] { "Consider adding index on Email column" } }
        };

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.AnalyzeIndexUsage(key, tableName))
            .Returns(analysisResult);

        // Act
        var result = IndexTools.AnalyzeIndexUsage(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Index Analysis", GetTextFromResult(result));

        _mockOleDbService.Verify(x => x.AnalyzeIndexUsage(key, tableName), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AnalyzeIndexUsage_WithEmptyKey_ReturnsError(string? key)
    {
        // Act
        var result = IndexTools.AnalyzeIndexUsage(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!,
            "TestTable");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Connection key", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AnalyzeIndexUsage_WithEmptyTableName_ReturnsError(string? tableName)
    {
        // Act
        var result = IndexTools.AnalyzeIndexUsage(
            _mockOleDbService.Object,
            _mockLogger.Object,
            "test_connection",
            tableName!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Table name", GetTextFromResult(result));
    }

    [Fact]
    public void AnalyzeIndexUsage_WhenTableNotFound_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "NonExistentTable";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(false);

        // Act
        var result = IndexTools.AnalyzeIndexUsage(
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
    public void AnalyzeIndexUsage_WithConnectionNotFound_ReturnsError()
    {
        // Arrange
        var key = "nonexistent_connection";

        _mockOleDbService
            .Setup(x => x.TableExists(key, It.IsAny<string>()))
            .Throws(new InvalidOperationException("Connection key not found"));

        // Act
        var result = IndexTools.AnalyzeIndexUsage(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            "TestTable");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void AnalyzeIndexUsage_WithServiceException_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.AnalyzeIndexUsage(key, tableName))
            .Throws(new Exception("Database error"));

        // Act
        var result = IndexTools.AnalyzeIndexUsage(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Error analyzing indexes", GetTextFromResult(result));
    }

    #endregion
}
