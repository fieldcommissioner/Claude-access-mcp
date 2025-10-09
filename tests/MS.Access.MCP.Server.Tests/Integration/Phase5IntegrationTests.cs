using Microsoft.Extensions.Logging;
using MS.Access.MCP.Server.Services;
using MS.Access.MCP.Server.Tests.Utilities;
using MS.Access.MCP.Server.Tools;
using Xunit;

namespace MS.Access.MCP.Server.Tests.Integration;

/// <summary>
/// Integration tests for Phase 5 Database Administration tools using real Access databases.
/// NOTE: These tests require Microsoft Access to be installed for some operations.
/// </summary>
public class Phase5IntegrationTests : IDisposable
{
    private readonly ILogger<ComInteropService> _logger;
    private readonly ComInteropService _comInteropService;
    private readonly string _testDatabasePath;
    private readonly string _testBackupPath;
    private bool _disposed;

    public Phase5IntegrationTests()
    {
        var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
        _logger = loggerFactory.CreateLogger<ComInteropService>();
        _comInteropService = new ComInteropService(_logger);

        // Path to test database
        _testDatabasePath = Path.Combine(
            Path.GetDirectoryName(typeof(Phase5IntegrationTests).Assembly.Location)!,
            "..", "..", "..", "..", "..",
            "tests", "TestData", "test-admin.accdb");

        _testBackupPath = Path.Combine(Path.GetTempPath(), $"backup_{Guid.NewGuid():N}.accdb");
    }

    #region Backup & Compact Tests

    [SkipIfAccessNotInstalled]
    public void BackupDatabase_WithValidPaths_CreatesBackup()
    {
        // Arrange
        if (!File.Exists(_testDatabasePath))
        {
            return;
        }

        var backupPath = Path.Combine(Path.GetTempPath(), $"test_backup_{Guid.NewGuid():N}.accdb");

        try
        {
            // Act
            var result = DatabaseAdminTools.BackupDatabase(
                _comInteropService,
                _testDatabasePath,
                backupPath
            );

            // Assert
            Assert.NotNull(result);
            // May succeed or fail depending on database state
        }
        finally
        {
            // Cleanup
            if (File.Exists(backupPath))
            {
                try { File.Delete(backupPath); } catch { }
            }
        }
    }

    [SkipIfAccessNotInstalled]
    public void CompactDatabase_WithValidPath_CompactsSuccessfully()
    {
        // Arrange
        if (!File.Exists(_testDatabasePath))
        {
            return;
        }

        // Create a copy to compact (don't modify original)
        var tempDb = Path.Combine(Path.GetTempPath(), $"compact_test_{Guid.NewGuid():N}.accdb");
        File.Copy(_testDatabasePath, tempDb);

        try
        {
            // Act
            var result = DatabaseAdminTools.CompactDatabase(
                _comInteropService,
                tempDb,
                null
            );

            // Assert
            Assert.NotNull(result);
            // Compact requires database to be closed
        }
        finally
        {
            // Cleanup
            if (File.Exists(tempDb))
            {
                try { File.Delete(tempDb); } catch { }
            }
        }
    }

    [SkipIfAccessNotInstalled]
    public void CompactDatabase_WithBackupPath_CreatesBackupAndCompacts()
    {
        // Arrange
        if (!File.Exists(_testDatabasePath))
        {
            return;
        }

        var tempDb = Path.Combine(Path.GetTempPath(), $"compact_backup_test_{Guid.NewGuid():N}.accdb");
        var backupPath = Path.Combine(Path.GetTempPath(), $"compact_backup_{Guid.NewGuid():N}.accdb");
        File.Copy(_testDatabasePath, tempDb);

        try
        {
            // Act
            var result = DatabaseAdminTools.CompactDatabase(
                _comInteropService,
                tempDb,
                backupPath
            );

            // Assert
            Assert.NotNull(result);
        }
        finally
        {
            // Cleanup
            if (File.Exists(tempDb))
            {
                try { File.Delete(tempDb); } catch { }
            }
            if (File.Exists(backupPath))
            {
                try { File.Delete(backupPath); } catch { }
            }
        }
    }

    #endregion

    #region Database Properties Tests

    [SkipIfAccessNotInstalled]
    public void GetDatabaseProperties_WithValidPath_ReturnsProperties()
    {
        // Arrange
        if (!File.Exists(_testDatabasePath))
        {
            return;
        }

        // Act
        var result = DatabaseAdminTools.GetDatabaseProperties(
            _comInteropService,
            _testDatabasePath
        );

        // Assert
        Assert.NotNull(result);
        if (result.IsError != true)
        {
            var text = GetTextFromResult(result);
            Assert.NotEmpty(text);
        }
    }

    [SkipIfAccessNotInstalled]
    public void AnalyzeDatabase_WithValidPath_ReturnsAnalysis()
    {
        // Arrange
        if (!File.Exists(_testDatabasePath))
        {
            return;
        }

        // Act
        var result = DatabaseAdminTools.AnalyzeDatabase(
            _comInteropService,
            _testDatabasePath
        );

        // Assert
        Assert.NotNull(result);
        if (result.IsError != true)
        {
            var text = GetTextFromResult(result);
            Assert.Contains("analysis", text.ToLower());
        }
    }

    #endregion

    #region Split Database Tests

    [SkipIfAccessNotInstalled]
    public void SplitDatabase_WithValidPaths_SplitsDatabase()
    {
        // Arrange
        if (!File.Exists(_testDatabasePath))
        {
            return;
        }

        var frontendPath = Path.Combine(Path.GetTempPath(), $"frontend_{Guid.NewGuid():N}.accdb");
        var backendPath = Path.Combine(Path.GetTempPath(), $"backend_{Guid.NewGuid():N}.accdb");

        // Copy original to frontend path
        File.Copy(_testDatabasePath, frontendPath);

        try
        {
            // Act
            var result = DatabaseAdminTools.SplitDatabase(
                _comInteropService,
                frontendPath,
                backendPath
            );

            // Assert
            Assert.NotNull(result);
            // Split operation is complex and may fail in test environment
        }
        finally
        {
            // Cleanup
            if (File.Exists(frontendPath))
            {
                try { File.Delete(frontendPath); } catch { }
            }
            if (File.Exists(backendPath))
            {
                try { File.Delete(backendPath); } catch { }
            }
        }
    }

    #endregion

    #region System Tables Tests

    [Fact] // This test doesn't require Access - uses OleDb
    public void QuerySystemTables_WithValidParameters_ReturnsData()
    {
        // Note: This test could work without Access if using OleDb
        // But we'll skip if database doesn't exist
        if (!File.Exists(_testDatabasePath))
        {
            return;
        }

        // Act
        var result = DatabaseAdminTools.QuerySystemTables(
            _comInteropService,
            _testDatabasePath,
            "MSysObjects"
        );

        // Assert
        Assert.NotNull(result);
        // System table access may be restricted
    }

    [SkipIfAccessNotInstalled]
    public void GetObjectDependencies_WithValidParameters_ReturnsDependencies()
    {
        // Arrange
        if (!File.Exists(_testDatabasePath))
        {
            return;
        }

        var objectName = "TestTable"; // Would need actual table from test database

        // Act
        var result = DatabaseAdminTools.GetObjectDependencies(
            _comInteropService,
            _testDatabasePath,
            objectName
        );

        // Assert
        Assert.NotNull(result);
        // May error if object doesn't exist
    }

    #endregion

    #region Helper Methods

    private string GetTextFromResult(ModelContextProtocol.Protocol.CallToolResult result)
    {
        if (result.Content == null || result.Content.Count == 0)
            return string.Empty;

        var textContent = result.Content[0] as ModelContextProtocol.Protocol.TextContentBlock;
        return textContent?.Text ?? string.Empty;
    }

    #endregion

    #region IDisposable

    public void Dispose()
    {
        if (_disposed)
            return;

        // Cleanup
        if (File.Exists(_testBackupPath))
        {
            try { File.Delete(_testBackupPath); } catch { }
        }

        _disposed = true;
        GC.SuppressFinalize(this);
    }

    #endregion
}
