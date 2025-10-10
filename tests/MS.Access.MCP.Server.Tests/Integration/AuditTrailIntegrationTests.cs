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
/// Integration tests for Audit Trail tools using a real Access database.
/// These tests verify end-to-end functionality with actual database operations.
/// </summary>
public class AuditTrailIntegrationTests : IDisposable
{
    private readonly string _testDatabasePath;
    private readonly IOleDbService _oleDbService;
    private readonly IAdoxService _adoxService;
    private readonly IAuditSecurityService _auditSecurityService;
    private readonly IConnectionRegistry _connectionRegistry;
    private readonly string _testConnectionKey;

    public AuditTrailIntegrationTests()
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
        var oleDbLogger = NullLogger<OleDbService>.Instance;
        _oleDbService = new OleDbService(_connectionRegistry, _adoxService, options, oleDbLogger);

        var auditLogger = NullLogger<AuditSecurityService>.Instance;
        _auditSecurityService = new AuditSecurityService(
            _connectionRegistry, _oleDbService, _adoxService, options, auditLogger);

        _testConnectionKey = $"test_{Guid.NewGuid():N}";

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

    #region CreateAuditTable Tests

    [Fact]
    public void CreateAuditTable_ForExistingTable_CreatesAuditTable()
    {
        // Arrange
        var sourceTableName = $"TestSource_{Guid.NewGuid():N}";
        var auditTableName = $"{sourceTableName}_Audit";

        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {sourceTableName} (ID INTEGER PRIMARY KEY, Name TEXT(50), Email TEXT(100))"
        );

        try
        {
            // Act
            var result = _auditSecurityService.CreateAuditTableAsync(
                _testConnectionKey,
                sourceTableName
            ).Result;

            // Assert
            Assert.NotNull(result);
            Assert.Equal(auditTableName, result.AuditTableName);
            Assert.Equal(sourceTableName, result.SourceTableName);
            Assert.Equal("comprehensive", result.AuditMethod);
            Assert.True(result.HasAutoNumber);
            Assert.Equal(3, result.AuditFields.Count);
            Assert.Contains("ID", result.AuditFields);
            Assert.Contains("Name", result.AuditFields);
            Assert.Contains("Email", result.AuditFields);

            // Verify audit table exists
            var tables = _oleDbService.GetTables(_testConnectionKey, excludeSystem: false);
            Assert.Contains(auditTableName, tables);

            // Verify audit table structure
            var schema = _oleDbService.GetTableSchema(_testConnectionKey, auditTableName);
            Assert.Contains(schema.Columns, c => c.Name == "audID");
            Assert.Contains(schema.Columns, c => c.Name == "audType");
            Assert.Contains(schema.Columns, c => c.Name == "audDate");
            Assert.Contains(schema.Columns, c => c.Name == "audUser");
            Assert.Contains(schema.Columns, c => c.Name == "ID");
            Assert.Contains(schema.Columns, c => c.Name == "Name");
            Assert.Contains(schema.Columns, c => c.Name == "Email");
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.DropTable(_testConnectionKey, auditTableName);
            }
            catch { }
            try
            {
                _oleDbService.DropTable(_testConnectionKey, sourceTableName);
            }
            catch { }
        }
    }

    [Fact]
    public void CreateAuditTable_WithCustomName_UsesCustomName()
    {
        // Arrange
        var sourceTableName = $"TestSource_{Guid.NewGuid():N}";
        var customAuditTableName = $"Custom_Audit_{Guid.NewGuid():N}";

        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {sourceTableName} (ID INTEGER PRIMARY KEY, Data TEXT(50))"
        );

        try
        {
            // Act
            var result = _auditSecurityService.CreateAuditTableAsync(
                _testConnectionKey,
                sourceTableName,
                customAuditTableName
            ).Result;

            // Assert
            Assert.Equal(customAuditTableName, result.AuditTableName);

            // Verify table exists
            var tables = _oleDbService.GetTables(_testConnectionKey, excludeSystem: false);
            Assert.Contains(customAuditTableName, tables);
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.DropTable(_testConnectionKey, customAuditTableName);
            }
            catch { }
            try
            {
                _oleDbService.DropTable(_testConnectionKey, sourceTableName);
            }
            catch { }
        }
    }

    #endregion

    #region AddAuditFields Tests

    [Fact]
    public void AddAuditFields_ToExistingTable_AddsAllFourFields()
    {
        // Arrange
        var tableName = $"TestTable_{Guid.NewGuid():N}";

        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {tableName} (ID INTEGER PRIMARY KEY, Data TEXT(50))"
        );

        try
        {
            // Act
            var result = _auditSecurityService.AddAuditFieldsAsync(
                _testConnectionKey,
                tableName,
                includeCreate: true,
                includeModify: true
            ).Result;

            // Assert
            Assert.NotNull(result);
            Assert.Equal(4, result.Count);
            Assert.Contains("CreateBy", result);
            Assert.Contains("CreateDate", result);
            Assert.Contains("ModBy", result);
            Assert.Contains("ModDate", result);

            // Verify fields exist in table
            var schema = _oleDbService.GetTableSchema(_testConnectionKey, tableName);
            Assert.Contains(schema.Columns, c => c.Name == "CreateBy");
            Assert.Contains(schema.Columns, c => c.Name == "CreateDate");
            Assert.Contains(schema.Columns, c => c.Name == "ModBy");
            Assert.Contains(schema.Columns, c => c.Name == "ModDate");
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.DropTable(_testConnectionKey, tableName);
            }
            catch { }
        }
    }

    [Fact]
    public void AddAuditFields_WithCreateOnly_AddsTwoFields()
    {
        // Arrange
        var tableName = $"TestTable_{Guid.NewGuid():N}";

        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {tableName} (ID INTEGER PRIMARY KEY, Data TEXT(50))"
        );

        try
        {
            // Act
            var result = _auditSecurityService.AddAuditFieldsAsync(
                _testConnectionKey,
                tableName,
                includeCreate: true,
                includeModify: false
            ).Result;

            // Assert
            Assert.Equal(2, result.Count);
            Assert.Contains("CreateBy", result);
            Assert.Contains("CreateDate", result);

            // Verify only create fields exist
            var schema = _oleDbService.GetTableSchema(_testConnectionKey, tableName);
            Assert.Contains(schema.Columns, c => c.Name == "CreateBy");
            Assert.Contains(schema.Columns, c => c.Name == "CreateDate");
            Assert.DoesNotContain(schema.Columns, c => c.Name == "ModBy");
            Assert.DoesNotContain(schema.Columns, c => c.Name == "ModDate");
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.DropTable(_testConnectionKey, tableName);
            }
            catch { }
        }
    }

    #endregion

    #region CreateErrorLogTable Tests

    [Fact]
    public void CreateErrorLogTable_WithDefaultName_CreatesTable()
    {
        // Arrange
        var tableName = $"TestErrorLog_{Guid.NewGuid():N}";

        try
        {
            // Act
            var result = _auditSecurityService.CreateErrorLogTableAsync(
                _testConnectionKey,
                tableName
            ).Result;

            // Assert
            Assert.NotNull(result);
            Assert.Equal(tableName, result.TableName);
            Assert.Equal(8, result.Fields.Count);
            Assert.Contains("ErrorID", result.Fields);
            Assert.Contains("ErrorDate", result.Fields);
            Assert.Contains("ErrorNumber", result.Fields);
            Assert.Contains("ErrorDescription", result.Fields);
            Assert.Contains("ErrorSource", result.Fields);
            Assert.Contains("ProcedureName", result.Fields);
            Assert.Contains("UserName", result.Fields);
            Assert.Contains("AdditionalInfo", result.Fields);

            // Verify table exists
            var tables = _oleDbService.GetTables(_testConnectionKey, excludeSystem: false);
            Assert.Contains(tableName, tables);

            // Verify table structure
            var schema = _oleDbService.GetTableSchema(_testConnectionKey, tableName);
            Assert.Equal(8, schema.Columns.Count);
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.DropTable(_testConnectionKey, tableName);
            }
            catch { }
        }
    }

    #endregion

    #region LogAuditEvent and QueryAuditTrail Tests

    [Fact]
    public void LogAndQueryAuditEvents_EndToEnd_WorksCorrectly()
    {
        // Arrange
        var sourceTableName = $"TestSource_{Guid.NewGuid():N}";
        var auditTableName = $"{sourceTableName}_Audit";

        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {sourceTableName} (CustomerID INTEGER PRIMARY KEY, Name TEXT(50), Email TEXT(100))"
        );

        try
        {
            // Create audit table
            _auditSecurityService.CreateAuditTableAsync(
                _testConnectionKey,
                sourceTableName
            ).Wait();

            // Log Insert event
            var insertData = new Dictionary<string, object?>
            {
                ["CustomerID"] = 1,
                ["Name"] = "John Doe",
                ["Email"] = "john@example.com"
            };

            var auditId1 = _auditSecurityService.LogAuditEventAsync(
                _testConnectionKey,
                auditTableName,
                "Insert",
                "testuser",
                insertData
            ).Result;

            Assert.True(auditId1 > 0);

            // Log Update events (EditFrom and EditTo)
            var editFromData = new Dictionary<string, object?>
            {
                ["CustomerID"] = 1,
                ["Email"] = "john@example.com"
            };

            var auditId2 = _auditSecurityService.LogAuditEventAsync(
                _testConnectionKey,
                auditTableName,
                "EditFrom",
                "testuser",
                editFromData
            ).Result;

            var editToData = new Dictionary<string, object?>
            {
                ["CustomerID"] = 1,
                ["Email"] = "john.doe@example.com"
            };

            var auditId3 = _auditSecurityService.LogAuditEventAsync(
                _testConnectionKey,
                auditTableName,
                "EditTo",
                "testuser",
                editToData
            ).Result;

            // Query all audit records
            var allRecords = _auditSecurityService.QueryAuditTrailAsync(
                _testConnectionKey,
                auditTableName
            ).Result;

            // Assert
            Assert.NotNull(allRecords);
            Assert.Equal(3, allRecords.Count);

            // Verify Insert record
            var insertRecord = allRecords.FirstOrDefault(r => r.AuditType == "Insert");
            Assert.NotNull(insertRecord);
            Assert.Equal("testuser", insertRecord.AuditUser);
            Assert.Equal(1, insertRecord.RecordData["CustomerID"]);
            Assert.Equal("John Doe", insertRecord.RecordData["Name"]);

            // Verify EditFrom record
            var editFromRecord = allRecords.FirstOrDefault(r => r.AuditType == "EditFrom");
            Assert.NotNull(editFromRecord);
            Assert.Equal("john@example.com", editFromRecord.RecordData["Email"]);

            // Verify EditTo record
            var editToRecord = allRecords.FirstOrDefault(r => r.AuditType == "EditTo");
            Assert.NotNull(editToRecord);
            Assert.Equal("john.doe@example.com", editToRecord.RecordData["Email"]);

            // Query with filters
            var insertOnly = _auditSecurityService.QueryAuditTrailAsync(
                _testConnectionKey,
                auditTableName,
                auditType: "Insert"
            ).Result;

            Assert.Single(insertOnly);
            Assert.Equal("Insert", insertOnly[0].AuditType);
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.DropTable(_testConnectionKey, auditTableName);
            }
            catch { }
            try
            {
                _oleDbService.DropTable(_testConnectionKey, sourceTableName);
            }
            catch { }
        }
    }

    [Fact]
    public void QueryAuditTrail_WithCustomFilters_ReturnsFilteredRecords()
    {
        // Arrange
        var sourceTableName = $"TestSource_{Guid.NewGuid():N}";
        var auditTableName = $"{sourceTableName}_Audit";

        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {sourceTableName} (OrderID INTEGER PRIMARY KEY, CustomerID INTEGER, Amount DOUBLE)"
        );

        try
        {
            // Create audit table
            _auditSecurityService.CreateAuditTableAsync(
                _testConnectionKey,
                sourceTableName
            ).Wait();

            // Log events for different customers
            _auditSecurityService.LogAuditEventAsync(
                _testConnectionKey,
                auditTableName,
                "Insert",
                "user1",
                new Dictionary<string, object?> { ["OrderID"] = 1, ["CustomerID"] = 100, ["Amount"] = 50.0 }
            ).Wait();

            _auditSecurityService.LogAuditEventAsync(
                _testConnectionKey,
                auditTableName,
                "Insert",
                "user2",
                new Dictionary<string, object?> { ["OrderID"] = 2, ["CustomerID"] = 200, ["Amount"] = 75.0 }
            ).Wait();

            _auditSecurityService.LogAuditEventAsync(
                _testConnectionKey,
                auditTableName,
                "Insert",
                "user1",
                new Dictionary<string, object?> { ["OrderID"] = 3, ["CustomerID"] = 100, ["Amount"] = 100.0 }
            ).Wait();

            // Query with custom filter
            var customer100Records = _auditSecurityService.QueryAuditTrailAsync(
                _testConnectionKey,
                auditTableName,
                filters: new Dictionary<string, object?> { ["CustomerID"] = 100 }
            ).Result;

            // Assert
            Assert.Equal(2, customer100Records.Count);
            Assert.All(customer100Records, r => Assert.Equal(100, r.RecordData["CustomerID"]));
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.DropTable(_testConnectionKey, auditTableName);
            }
            catch { }
            try
            {
                _oleDbService.DropTable(_testConnectionKey, sourceTableName);
            }
            catch { }
        }
    }

    #endregion

    #region ValidateAuditTrail Tests

    [Fact]
    public void ValidateAuditTrail_WithValidTrail_ReturnsValid()
    {
        // Arrange
        var sourceTableName = $"TestSource_{Guid.NewGuid():N}";
        var auditTableName = $"{sourceTableName}_Audit";

        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {sourceTableName} (ID INTEGER PRIMARY KEY, Data TEXT(50))"
        );

        try
        {
            // Create audit table
            _auditSecurityService.CreateAuditTableAsync(
                _testConnectionKey,
                sourceTableName
            ).Wait();

            // Log several events
            for (int i = 1; i <= 5; i++)
            {
                _auditSecurityService.LogAuditEventAsync(
                    _testConnectionKey,
                    auditTableName,
                    "Insert",
                    "testuser",
                    new Dictionary<string, object?> { ["ID"] = i, ["Data"] = $"Record {i}" }
                ).Wait();
            }

            // Validate
            var result = _auditSecurityService.ValidateAuditTrailAsync(
                _testConnectionKey,
                auditTableName
            ).Result;

            // Assert
            Assert.NotNull(result);
            Assert.True(result.IsValid);
            Assert.Equal(5, result.TotalRecords);
            Assert.Empty(result.MissingIds);
            Assert.Empty(result.Issues);
            Assert.NotNull(result.EarliestDate);
            Assert.NotNull(result.LatestDate);
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.DropTable(_testConnectionKey, auditTableName);
            }
            catch { }
            try
            {
                _oleDbService.DropTable(_testConnectionKey, sourceTableName);
            }
            catch { }
        }
    }

    [Fact]
    public void ValidateAuditTrail_WithGaps_ReturnsInvalid()
    {
        // Arrange
        var sourceTableName = $"TestSource_{Guid.NewGuid():N}";
        var auditTableName = $"{sourceTableName}_Audit";

        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"CREATE TABLE {sourceTableName} (ID INTEGER PRIMARY KEY, Data TEXT(50))"
        );

        try
        {
            // Create audit table
            _auditSecurityService.CreateAuditTableAsync(
                _testConnectionKey,
                sourceTableName
            ).Wait();

            // Log events
            for (int i = 1; i <= 5; i++)
            {
                _auditSecurityService.LogAuditEventAsync(
                    _testConnectionKey,
                    auditTableName,
                    "Insert",
                    "testuser",
                    new Dictionary<string, object?> { ["ID"] = i, ["Data"] = $"Record {i}" }
                ).Wait();
            }

            // Delete a record to create a gap
            _oleDbService.ExecuteNonQuery(
                _testConnectionKey,
                $"DELETE FROM {auditTableName} WHERE audID = 3"
            );

            // Validate
            var result = _auditSecurityService.ValidateAuditTrailAsync(
                _testConnectionKey,
                auditTableName
            ).Result;

            // Assert
            Assert.NotNull(result);
            Assert.False(result.IsValid);
            Assert.Equal(4, result.TotalRecords); // 5 - 1 deleted
            Assert.Single(result.MissingIds);
            Assert.Contains(3, result.MissingIds);
            Assert.NotEmpty(result.Issues);
            Assert.Contains("gap", result.Issues[0], StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.DropTable(_testConnectionKey, auditTableName);
            }
            catch { }
            try
            {
                _oleDbService.DropTable(_testConnectionKey, sourceTableName);
            }
            catch { }
        }
    }

    #endregion

    #region End-to-End Workflow Tests

    [Fact]
    public void CompleteAuditWorkflow_CreateLogQueryValidate_WorksCorrectly()
    {
        // This test demonstrates a complete audit trail workflow
        var sourceTableName = $"Customers_{Guid.NewGuid():N}";
        var auditTableName = $"{sourceTableName}_Audit";

        try
        {
            // Step 1: Create source table
            _oleDbService.ExecuteNonQuery(
                _testConnectionKey,
                $"CREATE TABLE {sourceTableName} (CustomerID INTEGER PRIMARY KEY, Name TEXT(100), Email TEXT(100))"
            );

            // Step 2: Create audit table
            var auditTableInfo = _auditSecurityService.CreateAuditTableAsync(
                _testConnectionKey,
                sourceTableName
            ).Result;

            Assert.NotNull(auditTableInfo);
            Assert.Equal(auditTableName, auditTableInfo.AuditTableName);

            // Step 3: Log customer creation
            var auditId1 = _auditSecurityService.LogAuditEventAsync(
                _testConnectionKey,
                auditTableName,
                "Insert",
                "admin",
                new Dictionary<string, object?>
                {
                    ["CustomerID"] = 1,
                    ["Name"] = "Acme Corporation",
                    ["Email"] = "contact@acme.com"
                }
            ).Result;

            Assert.True(auditId1 > 0);

            // Step 4: Log customer update (before)
            _auditSecurityService.LogAuditEventAsync(
                _testConnectionKey,
                auditTableName,
                "EditFrom",
                "sales_rep",
                new Dictionary<string, object?>
                {
                    ["CustomerID"] = 1,
                    ["Email"] = "contact@acme.com"
                }
            ).Wait();

            // Step 5: Log customer update (after)
            _auditSecurityService.LogAuditEventAsync(
                _testConnectionKey,
                auditTableName,
                "EditTo",
                "sales_rep",
                new Dictionary<string, object?>
                {
                    ["CustomerID"] = 1,
                    ["Email"] = "sales@acme.com"
                }
            ).Wait();

            // Step 6: Query audit history for customer
            var history = _auditSecurityService.QueryAuditTrailAsync(
                _testConnectionKey,
                auditTableName,
                filters: new Dictionary<string, object?> { ["CustomerID"] = 1 }
            ).Result;

            Assert.Equal(3, history.Count);

            // Step 7: Validate audit trail integrity
            var validation = _auditSecurityService.ValidateAuditTrailAsync(
                _testConnectionKey,
                auditTableName
            ).Result;

            Assert.True(validation.IsValid);
            Assert.Equal(3, validation.TotalRecords);
            Assert.Empty(validation.MissingIds);

            // Step 8: Verify we can reconstruct customer history
            var insert = history.First(r => r.AuditType == "Insert");
            var editFrom = history.First(r => r.AuditType == "EditFrom");
            var editTo = history.First(r => r.AuditType == "EditTo");

            Assert.Equal("contact@acme.com", insert.RecordData["Email"]);
            Assert.Equal("contact@acme.com", editFrom.RecordData["Email"]);
            Assert.Equal("sales@acme.com", editTo.RecordData["Email"]);

            // Verify chronological order
            Assert.True(insert.AuditDate < editFrom.AuditDate);
            Assert.True(editFrom.AuditDate < editTo.AuditDate);
        }
        finally
        {
            // Cleanup
            try
            {
                _oleDbService.DropTable(_testConnectionKey, auditTableName);
            }
            catch { }
            try
            {
                _oleDbService.DropTable(_testConnectionKey, sourceTableName);
            }
            catch { }
        }
    }

    #endregion
}
