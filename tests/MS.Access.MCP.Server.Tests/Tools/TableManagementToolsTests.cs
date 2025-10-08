using System.Text.Json;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using Moq;
using MS.Access.MCP.Server.Models;
using MS.Access.MCP.Server.Services;
using MS.Access.MCP.Server.Tools;
using Xunit;

namespace MS.Access.MCP.Server.Tests.Tools;

public class TableManagementToolsTests
{
    private readonly Mock<IOleDbService> _mockOleDbService;
    private readonly Mock<ILogger> _mockLogger;

    public TableManagementToolsTests()
    {
        _mockOleDbService = new Mock<IOleDbService>();
        _mockLogger = new Mock<ILogger>();
    }

    private static string GetTextFromResult(CallToolResult result)
    {
        return ((TextContentBlock)result.Content[0]).Text;
    }

    #region CreateTable Tests

    [Fact]
    public void CreateTable_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var columnsJson = JsonSerializer.Serialize(new[]
        {
            new ColumnDefinition
            {
                Name = "ID",
                DataType = "INTEGER",
                IsPrimaryKey = true,
                IsAutoIncrement = true
            },
            new ColumnDefinition
            {
                Name = "Name",
                DataType = "VARCHAR",
                Size = 255,
                IsNullable = false
            }
        });

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(false);

        _mockOleDbService
            .Setup(x => x.CreateTable(key, It.IsAny<TableDefinition>()))
            .Verifiable();

        // Act
        var result = TableManagementTools.CreateTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            columnsJson);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Successfully created table", GetTextFromResult(result));
        Assert.Contains("2 column(s)", GetTextFromResult(result));

        _mockOleDbService.Verify(x => x.CreateTable(key, It.IsAny<TableDefinition>()), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateTable_WithEmptyKey_ReturnsError(string? key)
    {
        // Arrange
        var tableName = "TestTable";
        var columnsJson = "[{\"Name\":\"ID\",\"DataType\":\"INTEGER\"}]";

        // Act
        var result = TableManagementTools.CreateTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!,
            tableName,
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
    public void CreateTable_WithEmptyTableName_ReturnsError(string? tableName)
    {
        // Arrange
        var key = "test_connection";
        var columnsJson = "[{\"Name\":\"ID\",\"DataType\":\"INTEGER\"}]";

        // Act
        var result = TableManagementTools.CreateTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName!,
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
    public void CreateTable_WithEmptyColumnsJson_ReturnsError(string? columnsJson)
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";

        // Act
        var result = TableManagementTools.CreateTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            columnsJson!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Columns definition", GetTextFromResult(result));
    }

    [Fact]
    public void CreateTable_WithInvalidJson_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var columnsJson = "{ invalid json }";

        // Act
        var result = TableManagementTools.CreateTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            columnsJson);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Invalid JSON", GetTextFromResult(result));
    }

    [Fact]
    public void CreateTable_WithEmptyColumnsArray_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var columnsJson = "[]";

        // Act
        var result = TableManagementTools.CreateTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            columnsJson);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("At least one column", GetTextFromResult(result));
    }

    [Fact]
    public void CreateTable_WhenTableExists_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "ExistingTable";
        var columnsJson = "[{\"Name\":\"ID\",\"DataType\":\"INTEGER\"}]";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        // Act
        var result = TableManagementTools.CreateTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            columnsJson);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("already exists", GetTextFromResult(result));
    }

    [Fact]
    public void CreateTable_WithConnectionNotFound_ReturnsError()
    {
        // Arrange
        var key = "nonexistent_connection";
        var tableName = "TestTable";
        var columnsJson = "[{\"Name\":\"ID\",\"DataType\":\"INTEGER\"}]";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Throws(new InvalidOperationException("Connection key not found"));

        // Act
        var result = TableManagementTools.CreateTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            columnsJson);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void CreateTable_WithServiceException_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var columnsJson = "[{\"Name\":\"ID\",\"DataType\":\"INTEGER\"}]";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(false);

        _mockOleDbService
            .Setup(x => x.CreateTable(key, It.IsAny<TableDefinition>()))
            .Throws(new Exception("Database error"));

        // Act
        var result = TableManagementTools.CreateTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            columnsJson);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Error creating table", GetTextFromResult(result));
    }

    #endregion

    #region AlterTable Tests

    [Fact]
    public void AlterTable_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var modificationsJson = JsonSerializer.Serialize(new[]
        {
            new TableModification
            {
                OperationType = "ADD",
                ColumnName = "Email",
                NewColumnDefinition = new ColumnDefinition
                {
                    Name = "Email",
                    DataType = "VARCHAR",
                    Size = 255
                }
            }
        });

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.AlterTable(key, tableName, It.IsAny<TableModification[]>()))
            .Verifiable();

        // Act
        var result = TableManagementTools.AlterTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            modificationsJson);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Successfully altered table", GetTextFromResult(result));
        Assert.Contains("1 modification(s)", GetTextFromResult(result));

        _mockOleDbService.Verify(x => x.AlterTable(key, tableName, It.IsAny<TableModification[]>()), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AlterTable_WithEmptyKey_ReturnsError(string? key)
    {
        // Arrange
        var tableName = "TestTable";
        var modificationsJson = "[{\"OperationType\":\"ADD\",\"ColumnName\":\"Email\"}]";

        // Act
        var result = TableManagementTools.AlterTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!,
            tableName,
            modificationsJson);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Connection key", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AlterTable_WithEmptyTableName_ReturnsError(string? tableName)
    {
        // Arrange
        var key = "test_connection";
        var modificationsJson = "[{\"OperationType\":\"ADD\",\"ColumnName\":\"Email\"}]";

        // Act
        var result = TableManagementTools.AlterTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName!,
            modificationsJson);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Table name", GetTextFromResult(result));
    }

    [Fact]
    public void AlterTable_WhenTableNotFound_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "NonExistentTable";
        var modificationsJson = "[{\"OperationType\":\"ADD\",\"ColumnName\":\"Email\"}]";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(false);

        // Act
        var result = TableManagementTools.AlterTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            modificationsJson);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void AlterTable_WithInvalidJson_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var modificationsJson = "{ invalid json }";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        // Act
        var result = TableManagementTools.AlterTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            modificationsJson);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Invalid JSON", GetTextFromResult(result));
    }

    [Fact]
    public void AlterTable_WithEmptyModificationsArray_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var modificationsJson = "[]";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        // Act
        var result = TableManagementTools.AlterTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            modificationsJson);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("At least one modification", GetTextFromResult(result));
    }

    [Fact]
    public void AlterTable_WithConnectionNotFound_ReturnsError()
    {
        // Arrange
        var key = "nonexistent_connection";
        var tableName = "TestTable";
        var modificationsJson = "[{\"OperationType\":\"ADD\",\"ColumnName\":\"Email\"}]";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Throws(new InvalidOperationException("Connection key not found"));

        // Act
        var result = TableManagementTools.AlterTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            modificationsJson);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void AlterTable_WithServiceException_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var modificationsJson = "[{\"OperationType\":\"ADD\",\"ColumnName\":\"Email\"}]";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.AlterTable(key, tableName, It.IsAny<TableModification[]>()))
            .Throws(new Exception("Database error"));

        // Act
        var result = TableManagementTools.AlterTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName,
            modificationsJson);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Error altering table", GetTextFromResult(result));
    }

    #endregion

    #region DropTable Tests

    [Fact]
    public void DropTable_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";
        var recordCount = 42L;

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.GetRecordCount(key, tableName, null))
            .Returns(recordCount);

        _mockOleDbService
            .Setup(x => x.DropTable(key, tableName))
            .Verifiable();

        // Act
        var result = TableManagementTools.DropTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Successfully dropped table", GetTextFromResult(result));
        Assert.Contains("42", GetTextFromResult(result));

        _mockOleDbService.Verify(x => x.DropTable(key, tableName), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void DropTable_WithEmptyKey_ReturnsError(string? key)
    {
        // Arrange
        var tableName = "TestTable";

        // Act
        var result = TableManagementTools.DropTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Connection key", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void DropTable_WithEmptyTableName_ReturnsError(string? tableName)
    {
        // Arrange
        var key = "test_connection";

        // Act
        var result = TableManagementTools.DropTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Table name", GetTextFromResult(result));
    }

    [Fact]
    public void DropTable_WhenTableNotFound_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "NonExistentTable";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(false);

        // Act
        var result = TableManagementTools.DropTable(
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
    public void DropTable_WithConnectionNotFound_ReturnsError()
    {
        // Arrange
        var key = "nonexistent_connection";
        var tableName = "TestTable";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Throws(new InvalidOperationException("Connection key not found"));

        // Act
        var result = TableManagementTools.DropTable(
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
    public void DropTable_WithServiceException_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.GetRecordCount(key, tableName, null))
            .Returns(10L);

        _mockOleDbService
            .Setup(x => x.DropTable(key, tableName))
            .Throws(new Exception("Foreign key constraint violation"));

        // Act
        var result = TableManagementTools.DropTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Error dropping table", GetTextFromResult(result));
    }

    [Fact]
    public void DropTable_WithEmptyTable_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "EmptyTable";
        var recordCount = 0L;

        _mockOleDbService
            .Setup(x => x.TableExists(key, tableName))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.GetRecordCount(key, tableName, null))
            .Returns(recordCount);

        _mockOleDbService
            .Setup(x => x.DropTable(key, tableName))
            .Verifiable();

        // Act
        var result = TableManagementTools.DropTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("0", GetTextFromResult(result));
    }

    #endregion

    #region RenameTable Tests

    [Fact]
    public void RenameTable_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";
        var oldName = "OldTable";
        var newName = "NewTable";

        _mockOleDbService
            .Setup(x => x.TableExists(key, oldName))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.TableExists(key, newName))
            .Returns(false);

        _mockOleDbService
            .Setup(x => x.RenameTable(key, oldName, newName))
            .Verifiable();

        // Act
        var result = TableManagementTools.RenameTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            oldName,
            newName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Successfully renamed table", GetTextFromResult(result));
        Assert.Contains(oldName, GetTextFromResult(result));
        Assert.Contains(newName, GetTextFromResult(result));

        _mockOleDbService.Verify(x => x.RenameTable(key, oldName, newName), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RenameTable_WithEmptyKey_ReturnsError(string? key)
    {
        // Arrange
        var oldName = "OldTable";
        var newName = "NewTable";

        // Act
        var result = TableManagementTools.RenameTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!,
            oldName,
            newName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Connection key", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RenameTable_WithEmptyOldName_ReturnsError(string? oldName)
    {
        // Arrange
        var key = "test_connection";
        var newName = "NewTable";

        // Act
        var result = TableManagementTools.RenameTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            oldName!,
            newName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Table name", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RenameTable_WithEmptyNewName_ReturnsError(string? newName)
    {
        // Arrange
        var key = "test_connection";
        var oldName = "OldTable";

        // Act
        var result = TableManagementTools.RenameTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            oldName,
            newName!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Table name", GetTextFromResult(result));
    }

    [Fact]
    public void RenameTable_WhenOldTableNotFound_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var oldName = "NonExistentTable";
        var newName = "NewTable";

        _mockOleDbService
            .Setup(x => x.TableExists(key, oldName))
            .Returns(false);

        // Act
        var result = TableManagementTools.RenameTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            oldName,
            newName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void RenameTable_WhenNewNameExists_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var oldName = "OldTable";
        var newName = "ExistingTable";

        _mockOleDbService
            .Setup(x => x.TableExists(key, oldName))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.TableExists(key, newName))
            .Returns(true);

        // Act
        var result = TableManagementTools.RenameTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            oldName,
            newName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("already exists", GetTextFromResult(result));
    }

    [Fact]
    public void RenameTable_WithConnectionNotFound_ReturnsError()
    {
        // Arrange
        var key = "nonexistent_connection";
        var oldName = "OldTable";
        var newName = "NewTable";

        _mockOleDbService
            .Setup(x => x.TableExists(key, oldName))
            .Throws(new InvalidOperationException("Connection key not found"));

        // Act
        var result = TableManagementTools.RenameTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            oldName,
            newName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void RenameTable_WithServiceException_ReturnsError()
    {
        // Arrange
        var key = "test_connection";
        var oldName = "OldTable";
        var newName = "NewTable";

        _mockOleDbService
            .Setup(x => x.TableExists(key, oldName))
            .Returns(true);

        _mockOleDbService
            .Setup(x => x.TableExists(key, newName))
            .Returns(false);

        _mockOleDbService
            .Setup(x => x.RenameTable(key, oldName, newName))
            .Throws(new Exception("Database error"));

        // Act
        var result = TableManagementTools.RenameTable(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key,
            oldName,
            newName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Error renaming table", GetTextFromResult(result));
    }

    #endregion
}
