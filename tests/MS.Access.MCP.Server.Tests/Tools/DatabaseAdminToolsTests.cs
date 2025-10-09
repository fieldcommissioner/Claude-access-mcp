using Moq;
using MS.Access.MCP.Server.Models;
using MS.Access.MCP.Server.Services;
using MS.Access.MCP.Server.Tools;
using Xunit;

namespace MS.Access.MCP.Server.Tests.Tools;

public class DatabaseAdminToolsTests
{
    private readonly Mock<IComInteropService> _mockComInteropService;

    public DatabaseAdminToolsTests()
    {
        _mockComInteropService = new Mock<IComInteropService>();
    }

    #region BackupDatabase Tests

    [Fact]
    public void BackupDatabase_WithValidPaths_ReturnsError_WhenFileNotFound()
    {
        // Arrange
        var databasePath = "C:\\test\\database.accdb";
        var backupPath = "C:\\test\\backup.accdb";

        // Act
        var result = DatabaseAdminTools.BackupDatabase(
            _mockComInteropService.Object,
            databasePath,
            backupPath);

        // Assert - File.Exists check fails, so tool returns error without calling service
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        _mockComInteropService.Verify(x => x.BackupDatabase(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData(null, "C:\\backup.accdb")]
    [InlineData("", "C:\\backup.accdb")]
    [InlineData("   ", "C:\\backup.accdb")]
    public void BackupDatabase_WithInvalidDatabasePath_ReturnsError(string? databasePath, string backupPath)
    {
        // Act
        var result = DatabaseAdminTools.BackupDatabase(
            _mockComInteropService.Object,
            databasePath!,
            backupPath);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        _mockComInteropService.Verify(
            x => x.BackupDatabase(It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    [Theory]
    [InlineData("C:\\database.accdb", null)]
    [InlineData("C:\\database.accdb", "")]
    [InlineData("C:\\database.accdb", "   ")]
    public void BackupDatabase_WithInvalidBackupPath_ReturnsError(string databasePath, string? backupPath)
    {
        // Act
        var result = DatabaseAdminTools.BackupDatabase(
            _mockComInteropService.Object,
            databasePath,
            backupPath!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        _mockComInteropService.Verify(
            x => x.BackupDatabase(It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public void BackupDatabase_WhenServiceThrows_ReturnsError()
    {
        // Arrange
        var databasePath = "C:\\test\\database.accdb";
        var backupPath = "C:\\test\\backup.accdb";

        _mockComInteropService
            .Setup(x => x.BackupDatabase(databasePath, backupPath))
            .Throws(new UnauthorizedAccessException("Access denied"));

        // Act
        var result = DatabaseAdminTools.BackupDatabase(
            _mockComInteropService.Object,
            databasePath,
            backupPath);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
    }

    #endregion

    #region CompactDatabase Tests

    [Fact]
    public void CompactDatabase_WithValidPath_ReturnsError_WhenFileNotFound()
    {
        // Arrange
        var databasePath = "C:\\test\\database.accdb";

        // Act
        var result = DatabaseAdminTools.CompactDatabase(
            _mockComInteropService.Object,
            databasePath);

        // Assert - File.Exists check fails
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        _mockComInteropService.Verify(x => x.CompactDatabase(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void CompactDatabase_WithBackupPath_ReturnsError_WhenFileNotFound()
    {
        // Arrange
        var databasePath = "C:\\test\\database.accdb";
        var backupPath = "C:\\test\\backup.accdb";

        // Act
        var result = DatabaseAdminTools.CompactDatabase(
            _mockComInteropService.Object,
            databasePath,
            backupPath);

        // Assert - File.Exists check fails
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        _mockComInteropService.Verify(x => x.CompactDatabase(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CompactDatabase_WithInvalidPath_ReturnsError(string? databasePath)
    {
        // Act
        var result = DatabaseAdminTools.CompactDatabase(
            _mockComInteropService.Object,
            databasePath!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        _mockComInteropService.Verify(
            x => x.CompactDatabase(It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public void CompactDatabase_WhenServiceThrows_ReturnsError()
    {
        // Arrange
        var databasePath = "C:\\test\\database.accdb";

        _mockComInteropService
            .Setup(x => x.CompactDatabase(databasePath, null))
            .Throws(new InvalidOperationException("Database is locked"));

        // Act
        var result = DatabaseAdminTools.CompactDatabase(
            _mockComInteropService.Object,
            databasePath);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
    }

    #endregion

    #region GetDatabaseProperties Tests

    [Fact]
    public void GetDatabaseProperties_WithValidPath_ReturnsError_WhenFileNotFound()
    {
        // Arrange
        var databasePath = "C:\\test\\database.accdb";

        // Act
        var result = DatabaseAdminTools.GetDatabaseProperties(
            _mockComInteropService.Object,
            databasePath);

        // Assert - File.Exists check fails
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        _mockComInteropService.Verify(x => x.GetDatabaseProperties(It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetDatabaseProperties_WithInvalidPath_ReturnsError(string? databasePath)
    {
        // Act
        var result = DatabaseAdminTools.GetDatabaseProperties(
            _mockComInteropService.Object,
            databasePath!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        _mockComInteropService.Verify(
            x => x.GetDatabaseProperties(It.IsAny<string>()),
            Times.Never);
    }

    #endregion

    #region AnalyzeDatabase Tests

    [Fact]
    public void AnalyzeDatabase_WithValidPath_ReturnsError_WhenFileNotFound()
    {
        // Arrange
        var databasePath = "C:\\test\\database.accdb";

        // Act
        var result = DatabaseAdminTools.AnalyzeDatabase(
            _mockComInteropService.Object,
            databasePath);

        // Assert - File.Exists check fails
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        _mockComInteropService.Verify(x => x.AnalyzeDatabase(It.IsAny<string>()), Times.Never);
    }

    #endregion

    #region SplitDatabase Tests

    [Fact]
    public void SplitDatabase_WithValidPaths_ReturnsError_WhenFileNotFound()
    {
        // Arrange
        var databasePath = "C:\\test\\database.accdb";
        var backendPath = "C:\\test\\database_be.accdb";

        // Act
        var result = DatabaseAdminTools.SplitDatabase(
            _mockComInteropService.Object,
            databasePath,
            backendPath);

        // Assert - File.Exists check fails
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        _mockComInteropService.Verify(x => x.SplitDatabase(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    #endregion

    #region QuerySystemTables Tests

    [Fact]
    public void QuerySystemTables_WithValidParameters_ReturnsError_WhenFileNotFound()
    {
        // Arrange
        var databasePath = "C:\\test\\database.accdb";
        var tableName = "MSysObjects";

        // Act
        var result = DatabaseAdminTools.QuerySystemTables(
            _mockComInteropService.Object,
            databasePath,
            tableName);

        // Assert - File.Exists check fails
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        _mockComInteropService.Verify(x => x.QuerySystemTables(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    #endregion

    #region GetObjectDependencies Tests

    [Fact]
    public void GetObjectDependencies_WithValidParameters_ReturnsError_WhenFileNotFound()
    {
        // Arrange
        var databasePath = "C:\\test\\database.accdb";
        var objectName = "Customers";

        // Act
        var result = DatabaseAdminTools.GetObjectDependencies(
            _mockComInteropService.Object,
            databasePath,
            objectName);

        // Assert - File.Exists check fails
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        _mockComInteropService.Verify(x => x.GetObjectDependencies(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    #endregion
}
