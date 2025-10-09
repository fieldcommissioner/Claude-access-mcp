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
    public void BackupDatabase_WithValidPaths_ReturnsSuccess()
    {
        // Arrange
        var databasePath = "C:\\test\\database.accdb";
        var backupPath = "C:\\test\\backup.accdb";

        _mockComInteropService
            .Setup(x => x.BackupDatabase(databasePath, backupPath))
            .Verifiable();

        // Act
        var result = DatabaseAdminTools.BackupDatabase(
            _mockComInteropService.Object,
            databasePath,
            backupPath);

        // Assert
        Assert.NotNull(result);
        _mockComInteropService.Verify(x => x.BackupDatabase(databasePath, backupPath), Times.Once);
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
    public void CompactDatabase_WithValidPath_ReturnsSuccess()
    {
        // Arrange
        var databasePath = "C:\\test\\database.accdb";

        _mockComInteropService
            .Setup(x => x.CompactDatabase(databasePath, null))
            .Verifiable();

        // Act
        var result = DatabaseAdminTools.CompactDatabase(
            _mockComInteropService.Object,
            databasePath);

        // Assert
        Assert.NotNull(result);
        _mockComInteropService.Verify(x => x.CompactDatabase(databasePath, null), Times.Once);
    }

    [Fact]
    public void CompactDatabase_WithBackupPath_CreatesBackupAndCompacts()
    {
        // Arrange
        var databasePath = "C:\\test\\database.accdb";
        var backupPath = "C:\\test\\backup.accdb";

        _mockComInteropService
            .Setup(x => x.CompactDatabase(databasePath, backupPath))
            .Verifiable();

        // Act
        var result = DatabaseAdminTools.CompactDatabase(
            _mockComInteropService.Object,
            databasePath,
            backupPath);

        // Assert
        Assert.NotNull(result);
        _mockComInteropService.Verify(x => x.CompactDatabase(databasePath, backupPath), Times.Once);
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
    public void GetDatabaseProperties_WithValidPath_ReturnsProperties()
    {
        // Arrange
        var databasePath = "C:\\test\\database.accdb";
        var expectedProperties = new Dictionary<string, object>
        {
            { "File.Name", "database.accdb" },
            { "File.SizeMB", 2.5 },
            { "Objects.TableCount", 10 },
            { "Objects.QueryCount", 5 }
        };

        _mockComInteropService
            .Setup(x => x.GetDatabaseProperties(databasePath))
            .Returns(expectedProperties);

        // Act
        var result = DatabaseAdminTools.GetDatabaseProperties(
            _mockComInteropService.Object,
            databasePath);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        _mockComInteropService.Verify(x => x.GetDatabaseProperties(databasePath), Times.Once);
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
    public void AnalyzeDatabase_WithValidPath_ReturnsAnalysis()
    {
        // Arrange
        var databasePath = "C:\\test\\database.accdb";
        var expectedAnalysis = new DatabaseAnalysisResult
        {
            FileSize = 1024 * 1024 * 10, // 10MB
            TableCount = 15,
            FormCount = 5,
            ReportCount = 3,
            ModuleCount = 2,
            QueryCount = 8,
            DataSize = 1024 * 1024 * 7,
            FreeSpace = 1024 * 1024 * 3,
            Warnings = new List<string>(),
            Recommendations = new List<string> { "Compact database to reclaim 3MB" }
        };

        _mockComInteropService
            .Setup(x => x.AnalyzeDatabase(databasePath))
            .Returns(expectedAnalysis);

        // Act
        var result = DatabaseAdminTools.AnalyzeDatabase(
            _mockComInteropService.Object,
            databasePath);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        _mockComInteropService.Verify(x => x.AnalyzeDatabase(databasePath), Times.Once);
    }

    #endregion

    #region SplitDatabase Tests

    [Fact]
    public void SplitDatabase_WithValidPaths_ReturnsSplitResult()
    {
        // Arrange
        var databasePath = "C:\\test\\database.accdb";
        var backendPath = "C:\\test\\database_be.accdb";
        var expectedResult = new DatabaseSplitResult
        {
            Success = true,
            FrontendPath = databasePath,
            BackendPath = backendPath,
            TablesLinked = 10,
            Messages = new List<string> { "Database split successfully" }
        };

        _mockComInteropService
            .Setup(x => x.SplitDatabase(databasePath, backendPath))
            .Returns(expectedResult);

        // Act
        var result = DatabaseAdminTools.SplitDatabase(
            _mockComInteropService.Object,
            databasePath,
            backendPath);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        _mockComInteropService.Verify(x => x.SplitDatabase(databasePath, backendPath), Times.Once);
    }

    #endregion

    #region QuerySystemTables Tests

    [Fact]
    public void QuerySystemTables_WithValidParameters_ReturnsData()
    {
        // Arrange
        var databasePath = "C:\\test\\database.accdb";
        var tableName = "MSysObjects";
        var expectedData = new List<Dictionary<string, object>>
        {
            new() { { "Name", "Table1" }, { "Type", 1 } },
            new() { { "Name", "Table2" }, { "Type", 1 } }
        };

        _mockComInteropService
            .Setup(x => x.QuerySystemTables(databasePath, tableName))
            .Returns(expectedData);

        // Act
        var result = DatabaseAdminTools.QuerySystemTables(
            _mockComInteropService.Object,
            databasePath,
            tableName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        _mockComInteropService.Verify(x => x.QuerySystemTables(databasePath, tableName), Times.Once);
    }

    #endregion

    #region GetObjectDependencies Tests

    [Fact]
    public void GetObjectDependencies_WithValidParameters_ReturnsDependencies()
    {
        // Arrange
        var databasePath = "C:\\test\\database.accdb";
        var objectName = "Customers";
        var expectedDependencies = new ObjectDependencyInfo
        {
            ObjectName = objectName,
            ObjectType = "Table",
            Dependencies = new List<DependencyItem>(),
            Dependents = new List<DependencyItem>
            {
                new() { Name = "Orders", Type = "Table", RelationshipType = "ForeignKey" }
            }
        };

        _mockComInteropService
            .Setup(x => x.GetObjectDependencies(databasePath, objectName))
            .Returns(expectedDependencies);

        // Act
        var result = DatabaseAdminTools.GetObjectDependencies(
            _mockComInteropService.Object,
            databasePath,
            objectName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        _mockComInteropService.Verify(x => x.GetObjectDependencies(databasePath, objectName), Times.Once);
    }

    #endregion
}
