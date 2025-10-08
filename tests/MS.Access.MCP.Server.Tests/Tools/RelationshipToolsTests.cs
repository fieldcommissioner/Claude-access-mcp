using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using Moq;
using MS.Access.MCP.Server.Models;
using MS.Access.MCP.Server.Services;
using MS.Access.MCP.Server.Tools;
using Xunit;

namespace MS.Access.MCP.Server.Tests.Tools;

public class RelationshipToolsTests
{
    private readonly Mock<IOleDbService> _mockOleDbService;
    private readonly Mock<ILogger> _mockLogger;

    public RelationshipToolsTests()
    {
        _mockOleDbService = new Mock<IOleDbService>();
        _mockLogger = new Mock<ILogger>();
    }

    private static string GetTextFromResult(CallToolResult result)
    {
        return ((TextContentBlock)result.Content[0]).Text;
    }

    #region CreateRelationship Tests

    [Fact]
    public void CreateRelationship_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var relationshipName = "FK_Orders_Customers";
        var tableName = "Orders";
        var columnName = "CustomerID";
        var referencedTable = "Customers";
        var referencedColumn = "ID";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.TableExists(key, referencedTable))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.CreateRelationship(key, It.IsAny<RelationshipDefinition>()))
            .Verifiable();

        // Act
        var result = RelationshipTools.CreateRelationship(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            relationshipName,
            tableName,
            columnName,
            referencedTable,
            referencedColumn);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Successfully created", GetTextFromResult(result));

        _mockOleDbService.Verify(x => x.CreateRelationship(key, It.IsAny<RelationshipDefinition>()), Times.Once);
    }

    [Fact]
    public void CreateRelationship_WithCascadeRules_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var relationshipName = "FK_Orders_Customers";
        var tableName = "Orders";
        var columnName = "CustomerID";
        var referencedTable = "Customers";
        var referencedColumn = "ID";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.TableExists(key, referencedTable))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.CreateRelationship(key, It.IsAny<RelationshipDefinition>()))
            .Verifiable();

        // Act
        var result = RelationshipTools.CreateRelationship(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            relationshipName,
            tableName,
            columnName,
            referencedTable,
            referencedColumn,
            "Cascade",
            "Cascade");

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);

        _mockOleDbService.Verify(x => x.CreateRelationship(key,
            It.Is<RelationshipDefinition>(r => r.UpdateRule == "Cascade" && r.DeleteRule == "Cascade")), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateRelationship_WithEmptyKey_ReturnsError(string? key)
    {
        // Act
        var result = RelationshipTools.CreateRelationship(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!,
            "FK_Test",
            "Table1",
            "Col1",
            "Table2",
            "Col2");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Connection key", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateRelationship_WithEmptyRelationshipName_ReturnsError(string? name)
    {
        // Act
        var result = RelationshipTools.CreateRelationship(
            _mockOleDbService.Object,
            _mockLogger.Object,
            "test_connection",
            name!,
            "Table1",
            "Col1",
            "Table2",
            "Col2");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Relationship name", GetTextFromResult(result));
    }

    [Theory]
    [InlineData("InvalidRule")]
    [InlineData("Delete")]
    [InlineData("CASCADE")] // case-sensitive
    public void CreateRelationship_WithInvalidUpdateRule_ReturnsError(string updateRule)
    {
        // Arrange
        var key = "test_connection";

        // Act
        var result = RelationshipTools.CreateRelationship(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            "FK_Test",
            "Table1",
            "Col1",
            "Table2",
            "Col2",
            updateRule);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Invalid update rule", GetTextFromResult(result));
    }

    [Theory]
    [InlineData("InvalidRule")]
    [InlineData("Delete")]
    public void CreateRelationship_WithInvalidDeleteRule_ReturnsError(string deleteRule)
    {
        // Arrange
        var key = "test_connection";

        // Act
        var result = RelationshipTools.CreateRelationship(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            "FK_Test",
            "Table1",
            "Col1",
            "Table2",
            "Col2",
            "None",
            deleteRule);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Invalid delete rule", GetTextFromResult(result));
    }

    [Fact]
    public void CreateRelationship_WhenTableNotFound_ReturnsError()
    {
        // Arrange
        var key = "test_connection";

        _mockOleDbService
            .Setup(x => x.TableExists(key, "NonExistentTable"))
            .Returns(false);

        // Act
        var result = RelationshipTools.CreateRelationship(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            "FK_Test",
            "NonExistentTable",
            "Col1",
            "Table2",
            "Col2");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void CreateRelationship_WhenReferencedTableNotFound_ReturnsError()
    {
        // Arrange
        var key = "test_connection";

        _mockOleDbService
            .Setup(x => x.TableExists(key, "Table1"))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.TableExists(key, "NonExistentTable"))
            .Returns(false);

        // Act
        var result = RelationshipTools.CreateRelationship(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            "FK_Test",
            "Table1",
            "Col1",
            "NonExistentTable",
            "Col2");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void CreateRelationship_WithConnectionNotFound_ReturnsError()
    {
        // Arrange
        var key = "nonexistent_connection";

        _mockOleDbService
            .Setup(x => x.TableExists(key, It.IsAny<string>()))
            .Throws(new InvalidOperationException("Connection key not found"));

        // Act
        var result = RelationshipTools.CreateRelationship(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            "FK_Test",
            "Table1",
            "Col1",
            "Table2",
            "Col2");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void CreateRelationship_WithServiceException_ReturnsError()
    {
        // Arrange
        var key = "test_connection";

        _mockOleDbService
            .Setup(x => x.TableExists(key, It.IsAny<string>()))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.CreateRelationship(key, It.IsAny<RelationshipDefinition>()))
            .Throws(new Exception("Referenced column must have unique index"));

        // Act
        var result = RelationshipTools.CreateRelationship(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            "FK_Test",
            "Table1",
            "Col1",
            "Table2",
            "Col2");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Error creating relationship", GetTextFromResult(result));
    }

    #endregion

    #region DropRelationship Tests

    [Fact]
    public void DropRelationship_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var relationshipName = "FK_Orders_Customers";

        _mockOleDbService
            .Setup(x => x.DropRelationship(key, relationshipName))
            .Verifiable();

        // Act
        var result = RelationshipTools.DropRelationship(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            relationshipName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Successfully dropped", GetTextFromResult(result));

        _mockOleDbService.Verify(x => x.DropRelationship(key, relationshipName), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void DropRelationship_WithEmptyKey_ReturnsError(string? key)
    {
        // Act
        var result = RelationshipTools.DropRelationship(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!,
            "FK_Test");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Connection key", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void DropRelationship_WithEmptyRelationshipName_ReturnsError(string? name)
    {
        // Act
        var result = RelationshipTools.DropRelationship(
            _mockOleDbService.Object,
            _mockLogger.Object,
            "test_connection",
            name!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Relationship name", GetTextFromResult(result));
    }

    [Fact]
    public void DropRelationship_WithConnectionNotFound_ReturnsError()
    {
        // Arrange
        var key = "nonexistent_connection";

        _mockOleDbService
            .Setup(x => x.DropRelationship(key, It.IsAny<string>()))
            .Throws(new InvalidOperationException("Connection key not found"));

        // Act
        var result = RelationshipTools.DropRelationship(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            "FK_Test");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void DropRelationship_WithServiceException_ReturnsError()
    {
        // Arrange
        var key = "test_connection";

        _mockOleDbService
            .Setup(x => x.DropRelationship(key, It.IsAny<string>()))
            .Throws(new Exception("Relationship not found"));

        // Act
        var result = RelationshipTools.DropRelationship(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            "FK_NonExistent");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Error dropping relationship", GetTextFromResult(result));
    }

    #endregion

    #region GetRelationshipDetails Tests

    [Fact]
    public void GetRelationshipDetails_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var relationshipName = "FK_Orders_Customers";
        var relationship = new RelationshipInfo
        {
            RelationshipName = relationshipName,
            TableName = "Orders",
            ColumnName = "CustomerID",
            ReferencedTable = "Customers",
            ReferencedColumn = "ID",
            CascadeUpdate = true,
            CascadeDelete = false
        };

        _mockOleDbService
            .Setup(x => x.GetRelationshipDetails(key, relationshipName))
            .Returns(relationship);

        // Act
        var result = RelationshipTools.GetRelationshipDetails(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            relationshipName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Relationship Details", GetTextFromResult(result));

        _mockOleDbService.Verify(x => x.GetRelationshipDetails(key, relationshipName), Times.Once);
    }

    [Fact]
    public void GetRelationshipDetails_WhenNotFound_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var relationshipName = "FK_NonExistent";

        _mockOleDbService
            .Setup(x => x.GetRelationshipDetails(key, relationshipName))
            .Returns((RelationshipInfo?)null);

        // Act
        var result = RelationshipTools.GetRelationshipDetails(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            relationshipName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetRelationshipDetails_WithEmptyKey_ReturnsError(string? key)
    {
        // Act
        var result = RelationshipTools.GetRelationshipDetails(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!,
            "FK_Test");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Connection key", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetRelationshipDetails_WithEmptyRelationshipName_ReturnsError(string? name)
    {
        // Act
        var result = RelationshipTools.GetRelationshipDetails(
            _mockOleDbService.Object,
            _mockLogger.Object,
            "test_connection",
            name!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Relationship name", GetTextFromResult(result));
    }

    [Fact]
    public void GetRelationshipDetails_WithConnectionNotFound_ReturnsError()
    {
        // Arrange
        var key = "nonexistent_connection";

        _mockOleDbService
            .Setup(x => x.GetRelationshipDetails(key, It.IsAny<string>()))
            .Throws(new InvalidOperationException("Connection key not found"));

        // Act
        var result = RelationshipTools.GetRelationshipDetails(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            "FK_Test");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void GetRelationshipDetails_WithServiceException_ReturnsError()
    {
        // Arrange
        var key = "test_connection";

        _mockOleDbService
            .Setup(x => x.GetRelationshipDetails(key, It.IsAny<string>()))
            .Throws(new Exception("Database error"));

        // Act
        var result = RelationshipTools.GetRelationshipDetails(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            "FK_Test");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Error getting relationship details", GetTextFromResult(result));
    }

    #endregion
}
