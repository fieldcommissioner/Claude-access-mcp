using System.Text.Json;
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
/// Integration tests for Phase 2 DDL tools using a real Access database.
/// These tests verify end-to-end functionality with actual ADOX operations.
/// </summary>
public class Phase2IntegrationTests : IDisposable
{
    private readonly string _testDatabasePath;
    private readonly IOleDbService _oleDbService;
    private readonly IAdoxService _adoxService;
    private readonly IConnectionRegistry _connectionRegistry;
        private readonly string _testConnectionKey;

    public Phase2IntegrationTests()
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
        _adoxService = new AdoxService(NullLogger<AdoxService>.Instance);
        var options = Options.Create(new AccessMcpOptions());
        var logger = NullLogger<OleDbService>.Instance;
        _oleDbService = new OleDbService(_connectionRegistry, _adoxService, options, logger);        _testConnectionKey = $"test_{Guid.NewGuid():N}";

        // Connect to database
        _oleDbService.Connect(_testConnectionKey, _testDatabasePath, false);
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

    #region Table Management Tests

    [Fact]
    public void CreateTable_WithBasicColumns_CreatesTable()
    {
        // Arrange
        var tableName = $"TestCreate_{Guid.NewGuid():N}";
        var columns = new[]
        {
            new { Name = "ID", DataType = "Integer", IsPrimaryKey = true },
            new { Name = "Name", DataType = "Text", IsPrimaryKey = false },
            new { Name = "Age", DataType = "Integer", IsPrimaryKey = false }
        };
        var columnsJson = JsonSerializer.Serialize(columns);

        try
        {
            // Act
            var result = TableManagementTools.CreateTable(
                _oleDbService,
                _testConnectionKey,
                tableName,
                columnsJson
            );

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual(true, result.IsError);
            Assert.NotNull(result.Content);
            Assert.Single(result.Content);

            var text = GetTextFromResult(result);
            Assert.Contains($"Successfully created table '{tableName}'", text);

            // Verify table exists
            var tables = _oleDbService.GetTables(_testConnectionKey, excludeSystem: false);
            Assert.Contains(tableName, tables);
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.DropTable(_testConnectionKey, tableName);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public void AlterTable_AddColumn_AddsColumnSuccessfully()
    {
        // Arrange
        var tableName = $"TestAlter_{Guid.NewGuid():N}";
        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {tableName} (ID INTEGER PRIMARY KEY, Name TEXT(50))"
        );

        try
        {
            var operations = new[]
            {
                new
                {
                    OperationType = "add_column",
                    ColumnName = "Email",
                    NewColumnDefinition = new { Name = "Email", DataType = "TEXT", Size = 100 }
                }
            };
            var operationsJson = JsonSerializer.Serialize(operations);

            // Act
            var result = TableManagementTools.AlterTable(
                _oleDbService,
                _testConnectionKey,
                tableName,
                operationsJson
            );

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual(true, result.IsError);
            Assert.NotNull(result.Content);
            Assert.Single(result.Content);

            var text = GetTextFromResult(result);
            Assert.Contains("Successfully altered table", text);

            // Verify column was added
            var schema = _oleDbService.GetTableSchema(_testConnectionKey, tableName);
            Assert.Contains(schema.Columns, c => c.Name == "Email");
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.DropTable(_testConnectionKey, tableName);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public void DropTable_ForExistingTable_DropsSuccessfully()
    {
        // Arrange
        var tableName = $"TestDrop_{Guid.NewGuid():N}";
        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {tableName} (ID INTEGER PRIMARY KEY)"
        );

        // Act
        var result = TableManagementTools.DropTable(
            _oleDbService,
            _testConnectionKey,
            tableName
        );

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotNull(result.Content);
        Assert.Single(result.Content);

        var text = GetTextFromResult(result);
        Assert.Contains("Successfully dropped table", text);

        // Verify table no longer exists
        var tables = _oleDbService.GetTables(_testConnectionKey, excludeSystem: false);
        Assert.DoesNotContain(tableName, tables);
    }

    [Fact]
    public void RenameTable_ForExistingTable_RenamesSuccessfully()
    {
        // Arrange
        var oldName = $"TestRenameOld_{Guid.NewGuid():N}";
        var newName = $"TestRenameNew_{Guid.NewGuid():N}";
        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {oldName} (ID INTEGER PRIMARY KEY)"
        );

        try
        {
            // Act
            var result = TableManagementTools.RenameTable(
                _oleDbService,
                _testConnectionKey,
                oldName,
                newName
            );

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual(true, result.IsError);
            Assert.NotNull(result.Content);
            Assert.Single(result.Content);

            var text = GetTextFromResult(result);
            Assert.Contains("Successfully renamed table", text);

            // Verify old table doesn't exist and new table does
            var tables = _oleDbService.GetTables(_testConnectionKey, excludeSystem: false);
            Assert.DoesNotContain(oldName, tables);
            Assert.Contains(newName, tables);
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.DropTable(_testConnectionKey, newName);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    #endregion

    #region Relationship Management Tests

    [Fact]
    public void CreateRelationship_WithValidTables_CreatesSuccessfully()
    {
        // Arrange
        var parentTable = $"TestParent_{Guid.NewGuid():N}";
        var childTable = $"TestChild_{Guid.NewGuid():N}";
        var relationshipName = $"FK_{Guid.NewGuid():N}";

        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {parentTable} (ID INTEGER PRIMARY KEY, Name TEXT(50))"
        );
        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {childTable} (ID INTEGER PRIMARY KEY, ParentID INTEGER)"
        );

        try
        {
            // Act
            var result = RelationshipTools.CreateRelationship(
                _oleDbService,
                _testConnectionKey,
                relationshipName,
                childTable,
                "ParentID",
                parentTable,
                "ID",
                updateRule: "None",
                deleteRule: "None"
            );

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual(true, result.IsError);
            Assert.NotNull(result.Content);
            Assert.Single(result.Content);

            var text = GetTextFromResult(result);
            Assert.Contains("Successfully created foreign key relationship", text);

            // Verify relationship exists
            var relationships = _oleDbService.GetRelationships(_testConnectionKey);
            Assert.Contains(relationships, r => r.RelationshipName == relationshipName);
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.DropRelationship(_testConnectionKey, relationshipName);
            }
            catch
            {
                // Ignore cleanup errors
            }
            try
            {
                _oleDbService.DropTable(_testConnectionKey, childTable);
                _oleDbService.DropTable(_testConnectionKey, parentTable);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public void DropRelationship_ForExistingRelationship_DropsSuccessfully()
    {
        // Arrange
        var parentTable = $"TestParent_{Guid.NewGuid():N}";
        var childTable = $"TestChild_{Guid.NewGuid():N}";
        var relationshipName = $"FK_{Guid.NewGuid():N}";

        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {parentTable} (ID INTEGER PRIMARY KEY, Name TEXT(50))"
        );
        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {childTable} (ID INTEGER PRIMARY KEY, ParentID INTEGER)"
        );

        _oleDbService.CreateRelationship(
            _testConnectionKey,
            new RelationshipDefinition
            {
                RelationshipName = relationshipName,
                TableName = childTable,
                ColumnName = "ParentID",
                ReferencedTable = parentTable,
                ReferencedColumn = "ID",
                UpdateRule = "None",
                DeleteRule = "None"
            }
        );

        try
        {
            // Act
            var result = RelationshipTools.DropRelationship(
                _oleDbService,
                _testConnectionKey,
                relationshipName
            );

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual(true, result.IsError);
            Assert.NotNull(result.Content);
            Assert.Single(result.Content);

            var text = GetTextFromResult(result);
            Assert.Contains("Successfully dropped relationship", text);

            // Verify relationship no longer exists
            var relationships = _oleDbService.GetRelationships(_testConnectionKey);
            Assert.DoesNotContain(relationships, r => r.RelationshipName == relationshipName);
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.DropTable(_testConnectionKey, childTable);
                _oleDbService.DropTable(_testConnectionKey, parentTable);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public void GetRelationshipDetails_ForExistingRelationship_ReturnsDetails()
    {
        // Arrange
        var parentTable = $"TestParent_{Guid.NewGuid():N}";
        var childTable = $"TestChild_{Guid.NewGuid():N}";
        var relationshipName = $"FK_{Guid.NewGuid():N}";

        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {parentTable} (ID INTEGER PRIMARY KEY, Name TEXT(50))"
        );
        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {childTable} (ID INTEGER PRIMARY KEY, ParentID INTEGER)"
        );

        _oleDbService.CreateRelationship(
            _testConnectionKey,
            new RelationshipDefinition
            {
                RelationshipName = relationshipName,
                TableName = childTable,
                ColumnName = "ParentID",
                ReferencedTable = parentTable,
                ReferencedColumn = "ID",
                UpdateRule = "None",
                DeleteRule = "None"
            }
        );

        try
        {
            // Act
            var result = RelationshipTools.GetRelationshipDetails(
                _oleDbService,
                _testConnectionKey,
                relationshipName
            );

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual(true, result.IsError);
            Assert.NotNull(result.Content);
            Assert.Single(result.Content);

            var text = GetTextFromResult(result);
            Assert.Contains(relationshipName, text);
            Assert.Contains(parentTable, text);
            Assert.Contains(childTable, text);
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.DropRelationship(_testConnectionKey, relationshipName);
                _oleDbService.DropTable(_testConnectionKey, childTable);
                _oleDbService.DropTable(_testConnectionKey, parentTable);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    #endregion

    #region Index Management Tests

    [Fact]
    public void CreateIndex_WithSingleColumn_CreatesSuccessfully()
    {
        // Arrange
        var tableName = $"TestIndex_{Guid.NewGuid():N}";
        var indexName = $"idx_{Guid.NewGuid():N}";

        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {tableName} (ID INTEGER PRIMARY KEY, Email TEXT(100))"
        );

        try
        {
            var columnsJson = JsonSerializer.Serialize(new[] { "Email" });

            // Act
            var result = IndexTools.CreateIndex(
                _oleDbService,
                _testConnectionKey,
                tableName,
                indexName,
                columnsJson,
                unique: false,
                primary: false
            );

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual(true, result.IsError);
            Assert.NotNull(result.Content);
            Assert.Single(result.Content);

            var text = GetTextFromResult(result);
            Assert.Contains("Successfully created index", text);

            // Verify index exists
            var indexes = _oleDbService.GetIndexes(_testConnectionKey, tableName);
            Assert.Contains(indexes, i => i.IndexName == indexName);
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.DropIndex(_testConnectionKey, tableName, indexName);
                _oleDbService.DropTable(_testConnectionKey, tableName);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public void CreateIndex_WithMultipleColumns_CreatesSuccessfully()
    {
        // Arrange
        var tableName = $"TestIndex_{Guid.NewGuid():N}";
        var indexName = $"idx_{Guid.NewGuid():N}";

        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {tableName} (ID INTEGER PRIMARY KEY, FirstName TEXT(50), LastName TEXT(50))"
        );

        try
        {
            var columnsJson = JsonSerializer.Serialize(new[] { "LastName", "FirstName" });

            // Act
            var result = IndexTools.CreateIndex(
                _oleDbService,
                _testConnectionKey,
                tableName,
                indexName,
                columnsJson,
                unique: false,
                primary: false
            );

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual(true, result.IsError);
            Assert.NotNull(result.Content);
            Assert.Single(result.Content);

            var text = GetTextFromResult(result);
            Assert.Contains("Successfully created index", text);

            // Verify index exists
            var indexes = _oleDbService.GetIndexes(_testConnectionKey, tableName);
            Assert.Contains(indexes, i => i.IndexName == indexName);
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.DropIndex(_testConnectionKey, tableName, indexName);
                _oleDbService.DropTable(_testConnectionKey, tableName);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public void DropIndex_ForExistingIndex_DropsSuccessfully()
    {
        // Arrange
        var tableName = $"TestIndex_{Guid.NewGuid():N}";
        var indexName = $"idx_{Guid.NewGuid():N}";

        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {tableName} (ID INTEGER PRIMARY KEY, Email TEXT(100))"
        );

        _oleDbService.CreateIndex(
            _testConnectionKey,
            tableName,
            new IndexDefinition
            {
                IndexName = indexName,
                Columns = new List<string> { "Email" },
                IsUnique = false,
                IsPrimaryKey = false
            }
        );

        try
        {
            // Act
            var result = IndexTools.DropIndex(
                _oleDbService,
                _testConnectionKey,
                tableName,
                indexName
            );

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual(true, result.IsError);
            Assert.NotNull(result.Content);
            Assert.Single(result.Content);

            var text = GetTextFromResult(result);
            Assert.Contains("Successfully dropped index", text);

            // Small delay to ensure connection refresh is complete
            System.Threading.Thread.Sleep(200);

            // Verify index no longer exists
            var indexes = _oleDbService.GetIndexes(_testConnectionKey, tableName);

            // Debug output
            if (indexes.Any(i => i.IndexName == indexName))
            {
                var foundIndexes = string.Join(", ", indexes.Select(i => i.IndexName));
                throw new Exception($"Index '{indexName}' still exists after drop. All indexes: {foundIndexes}");
            }

            Assert.DoesNotContain(indexes, i => i.IndexName == indexName);
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.DropTable(_testConnectionKey, tableName);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public void AnalyzeIndexUsage_ForTableWithIndexes_ReturnsAnalysis()
    {
        // Arrange
        var tableName = $"TestIndex_{Guid.NewGuid():N}";
        var indexName = $"idx_{Guid.NewGuid():N}";

        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {tableName} (ID INTEGER PRIMARY KEY, Email TEXT(100))"
        );

        _oleDbService.CreateIndex(
            _testConnectionKey,
            tableName,
            new IndexDefinition
            {
                IndexName = indexName,
                Columns = new List<string> { "Email" },
                IsUnique = false,
                IsPrimaryKey = false
            }
        );

        try
        {
            // Act
            var result = IndexTools.AnalyzeIndexUsage(
                _oleDbService,
                _testConnectionKey,
                tableName
            );

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual(true, result.IsError);
            Assert.NotNull(result.Content);
            Assert.Single(result.Content);

            var text = GetTextFromResult(result);
            Assert.Contains("Index Analysis for table", text);
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.DropIndex(_testConnectionKey, tableName, indexName);
                _oleDbService.DropTable(_testConnectionKey, tableName);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    #endregion
}
