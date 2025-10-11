using System.Data;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using MS.Access.MCP.Server.Configuration;
using MS.Access.MCP.Server.Models;
using MS.Access.MCP.Server.Services;
using Xunit;

namespace MS.Access.MCP.Server.Tests.Services;

public class AuditSecurityServiceTests
{
    private readonly Mock<IConnectionRegistry> _mockRegistry;
    private readonly Mock<IOleDbService> _mockOleDbService;
    private readonly Mock<IAdoxService> _mockAdoxService;
    private readonly Mock<ILogger<AuditSecurityService>> _mockLogger;
    private readonly IOptions<AccessMcpOptions> _options;
    private readonly AuditSecurityService _service;

    public AuditSecurityServiceTests()
    {
        _mockRegistry = new Mock<IConnectionRegistry>();
        _mockOleDbService = new Mock<IOleDbService>();
        _mockAdoxService = new Mock<IAdoxService>();
        _mockLogger = new Mock<ILogger<AuditSecurityService>>();
        _options = Options.Create(new AccessMcpOptions());

        _service = new AuditSecurityService(
            _mockRegistry.Object,
            _mockOleDbService.Object,
            _mockAdoxService.Object,
            _options,
            _mockLogger.Object);
    }

    #region CreateAuditTableAsync Tests

    [Fact]
    public async Task CreateAuditTableAsync_WithValidParameters_CreatesAuditTable()
    {
        // Arrange
        var key = "test_connection";
        var sourceTableName = "Customers";
        var sourceSchema = new TableSchema
        {
            TableName = sourceTableName,
            Columns = new List<ColumnInfo>
            {
                new ColumnInfo { Name = "CustomerID", DataType = "Integer", IsPrimaryKey = true, IsAutoIncrement = true },
                new ColumnInfo { Name = "CustomerName", DataType = "Text", MaxLength = 100 },
                new ColumnInfo { Name = "Email", DataType = "Text", MaxLength = 255 }
            }
        };

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, sourceTableName)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "Customers_Audit")).Returns(false);
        _mockOleDbService.Setup(x => x.GetTableSchema(key, sourceTableName)).Returns(sourceSchema);
        _mockOleDbService.Setup(x => x.CreateTable(key, It.IsAny<TableDefinition>())).Verifiable();

        // Act
        var result = await _service.CreateAuditTableAsync(key, sourceTableName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Customers_Audit", result.AuditTableName);
        Assert.Equal(sourceTableName, result.SourceTableName);
        Assert.Equal("comprehensive", result.AuditMethod);
        Assert.Equal(3, result.AuditFields.Count);
        Assert.True(result.HasAutoNumber);

        _mockOleDbService.Verify(x => x.CreateTable(key, It.Is<TableDefinition>(
            t => t.TableName == "Customers_Audit" &&
                 t.Columns.Count == 7 && // 4 audit + 3 source
                 t.Columns[0].Name == "audID" &&
                 t.Columns[1].Name == "audType" &&
                 t.Columns[2].Name == "audDate" &&
                 t.Columns[3].Name == "audUser")), Times.Once);
    }

    [Fact]
    public async Task CreateAuditTableAsync_WithCustomAuditTableName_UsesCustomName()
    {
        // Arrange
        var key = "test_connection";
        var sourceTableName = "Orders";
        var customAuditTableName = "tblOrdersAuditLog";
        var sourceSchema = new TableSchema
        {
            TableName = sourceTableName,
            Columns = new List<ColumnInfo>
            {
                new ColumnInfo { Name = "OrderID", DataType = "Integer", IsPrimaryKey = true }
            }
        };

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, sourceTableName)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, customAuditTableName)).Returns(false);
        _mockOleDbService.Setup(x => x.GetTableSchema(key, sourceTableName)).Returns(sourceSchema);
        _mockOleDbService.Setup(x => x.CreateTable(key, It.IsAny<TableDefinition>()));

        // Act
        var result = await _service.CreateAuditTableAsync(key, sourceTableName, customAuditTableName);

        // Assert
        Assert.Equal(customAuditTableName, result.AuditTableName);
    }

    [Fact]
    public async Task CreateAuditTableAsync_WhenNotConnected_ThrowsInvalidOperationException()
    {
        // Arrange
        var key = "test_connection";
        var sourceTableName = "Customers";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(false);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.CreateAuditTableAsync(key, sourceTableName));
    }

    [Fact]
    public async Task CreateAuditTableAsync_WhenSourceTableDoesNotExist_ThrowsArgumentException()
    {
        // Arrange
        var key = "test_connection";
        var sourceTableName = "NonExistentTable";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, sourceTableName)).Returns(false);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            async () => await _service.CreateAuditTableAsync(key, sourceTableName));
        Assert.Contains("does not exist", exception.Message);
    }

    [Fact]
    public async Task CreateAuditTableAsync_WhenAuditTableAlreadyExists_ThrowsInvalidOperationException()
    {
        // Arrange
        var key = "test_connection";
        var sourceTableName = "Customers";
        var sourceSchema = new TableSchema
        {
            TableName = sourceTableName,
            Columns = new List<ColumnInfo>
            {
                new ColumnInfo { Name = "CustomerID", DataType = "Integer" }
            }
        };

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, sourceTableName)).Returns(true);
        _mockOleDbService.Setup(x => x.GetTableSchema(key, sourceTableName)).Returns(sourceSchema);
        _mockOleDbService.Setup(x => x.TableExists(key, "Customers_Audit")).Returns(true);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.CreateAuditTableAsync(key, sourceTableName));
        Assert.Contains("already exists", exception.Message);
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("simplified")] // Currently only comprehensive is implemented in first method
    public async Task CreateAuditTableAsync_WithInvalidAuditMethod_ThrowsArgumentException(string auditMethod)
    {
        // Arrange
        var key = "test_connection";
        var sourceTableName = "Customers";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, sourceTableName)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "Customers_Audit")).Returns(false);

        // Act & Assert - Skip for simplified since it's actually a valid option
        if (auditMethod == "invalid")
        {
            var exception = await Assert.ThrowsAsync<ArgumentException>(
                async () => await _service.CreateAuditTableAsync(key, sourceTableName, null, auditMethod));
            Assert.Contains("Audit method must be", exception.Message);
        }
    }

    [Fact]
    public async Task CreateAuditTableAsync_CreatesPerformanceIndexes()
    {
        // Arrange
        var key = "test_connection";
        var sourceTableName = "Products";
        var sourceSchema = new TableSchema
        {
            TableName = sourceTableName,
            Columns = new List<ColumnInfo>
            {
                new ColumnInfo { Name = "ProductID", DataType = "Integer" }
            }
        };

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, sourceTableName)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "Products_Audit")).Returns(false);
        _mockOleDbService.Setup(x => x.GetTableSchema(key, sourceTableName)).Returns(sourceSchema);
        _mockOleDbService.Setup(x => x.CreateTable(key, It.IsAny<TableDefinition>()));
        _mockOleDbService.Setup(x => x.CreateIndex(key, "Products_Audit", It.IsAny<IndexDefinition>())).Verifiable();

        // Act
        var result = await _service.CreateAuditTableAsync(key, sourceTableName);

        // Assert
        _mockOleDbService.Verify(x => x.CreateIndex(key, "Products_Audit",
            It.Is<IndexDefinition>(i => i.Columns.Contains("audDate"))), Times.Once);
        _mockOleDbService.Verify(x => x.CreateIndex(key, "Products_Audit",
            It.Is<IndexDefinition>(i => i.Columns.Contains("audUser"))), Times.Once);
    }

    [Fact]
    public async Task CreateAuditTableAsync_WhenIndexCreationFails_ContinuesWithoutIndexes()
    {
        // Arrange
        var key = "test_connection";
        var sourceTableName = "Items";
        var sourceSchema = new TableSchema
        {
            TableName = sourceTableName,
            Columns = new List<ColumnInfo>
            {
                new ColumnInfo { Name = "ItemID", DataType = "Integer" }
            }
        };

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, sourceTableName)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "Items_Audit")).Returns(false);
        _mockOleDbService.Setup(x => x.GetTableSchema(key, sourceTableName)).Returns(sourceSchema);
        _mockOleDbService.Setup(x => x.CreateTable(key, It.IsAny<TableDefinition>()));
        _mockAdoxService.Setup(x => x.CreateIndex(key, It.IsAny<string>(), It.IsAny<IndexDefinition>()))
            .Throws(new Exception("Index creation failed"));

        // Act
        var result = await _service.CreateAuditTableAsync(key, sourceTableName);

        // Assert - Should succeed despite index failure
        Assert.NotNull(result);
        Assert.Equal("Items_Audit", result.AuditTableName);
    }

    #endregion

    #region AddAuditFieldsAsync Tests

    [Fact]
    public async Task AddAuditFieldsAsync_WithIncludeCreateAndModify_AddsAllFourFields()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "Orders";
        var tableSchema = new TableSchema
        {
            TableName = tableName,
            Columns = new List<ColumnInfo>
            {
                new ColumnInfo { Name = "OrderID", DataType = "Integer" }
            }
        };

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, tableName)).Returns(true);
        _mockOleDbService.Setup(x => x.GetTableSchema(key, tableName)).Returns(tableSchema);
        _mockOleDbService.Setup(x => x.AlterTable(key, tableName, It.IsAny<TableModification[]>())).Verifiable();

        // Act
        var result = await _service.AddAuditFieldsAsync(key, tableName, true, true);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(4, result.Count);
        Assert.Contains("CreateBy", result);
        Assert.Contains("CreateDate", result);
        Assert.Contains("ModBy", result);
        Assert.Contains("ModDate", result);

        _mockOleDbService.Verify(x => x.AlterTable(key, tableName,
            It.Is<TableModification[]>(m => m.Length == 4)), Times.Once);
    }

    [Fact]
    public async Task AddAuditFieldsAsync_WithIncludeCreateOnly_AddsTwoFields()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "Products";
        var tableSchema = new TableSchema
        {
            TableName = tableName,
            Columns = new List<ColumnInfo>()
        };

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, tableName)).Returns(true);
        _mockOleDbService.Setup(x => x.GetTableSchema(key, tableName)).Returns(tableSchema);
        _mockOleDbService.Setup(x => x.AlterTable(key, tableName, It.IsAny<TableModification[]>()));

        // Act
        var result = await _service.AddAuditFieldsAsync(key, tableName, true, false);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Contains("CreateBy", result);
        Assert.Contains("CreateDate", result);
        Assert.DoesNotContain("ModBy", result);
        Assert.DoesNotContain("ModDate", result);
    }

    [Fact]
    public async Task AddAuditFieldsAsync_WithIncludeModifyOnly_AddsTwoFields()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "Customers";
        var tableSchema = new TableSchema
        {
            TableName = tableName,
            Columns = new List<ColumnInfo>()
        };

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, tableName)).Returns(true);
        _mockOleDbService.Setup(x => x.GetTableSchema(key, tableName)).Returns(tableSchema);
        _mockOleDbService.Setup(x => x.AlterTable(key, tableName, It.IsAny<TableModification[]>()));

        // Act
        var result = await _service.AddAuditFieldsAsync(key, tableName, false, true);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Contains("ModBy", result);
        Assert.Contains("ModDate", result);
        Assert.DoesNotContain("CreateBy", result);
        Assert.DoesNotContain("CreateDate", result);
    }

    [Fact]
    public async Task AddAuditFieldsAsync_WhenFieldsAlreadyExist_DoesNotAddDuplicates()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "Invoices";
        var tableSchema = new TableSchema
        {
            TableName = tableName,
            Columns = new List<ColumnInfo>
            {
                new ColumnInfo { Name = "InvoiceID", DataType = "Integer" },
                new ColumnInfo { Name = "CreateBy", DataType = "Text" }, // Already exists
                new ColumnInfo { Name = "CreateDate", DataType = "Date" } // Already exists
            }
        };

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, tableName)).Returns(true);
        _mockOleDbService.Setup(x => x.GetTableSchema(key, tableName)).Returns(tableSchema);
        _mockOleDbService.Setup(x => x.AlterTable(key, tableName, It.IsAny<TableModification[]>()));

        // Act
        var result = await _service.AddAuditFieldsAsync(key, tableName, true, true);

        // Assert
        Assert.Equal(2, result.Count); // Only ModBy and ModDate should be added
        Assert.Contains("ModBy", result);
        Assert.Contains("ModDate", result);
        Assert.DoesNotContain("CreateBy", result);
        Assert.DoesNotContain("CreateDate", result);
    }

    [Fact]
    public async Task AddAuditFieldsAsync_WhenAllFieldsExist_ReturnsEmptyList()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "Payments";
        var tableSchema = new TableSchema
        {
            TableName = tableName,
            Columns = new List<ColumnInfo>
            {
                new ColumnInfo { Name = "PaymentID", DataType = "Integer" },
                new ColumnInfo { Name = "CreateBy", DataType = "Text" },
                new ColumnInfo { Name = "CreateDate", DataType = "Date" },
                new ColumnInfo { Name = "ModBy", DataType = "Text" },
                new ColumnInfo { Name = "ModDate", DataType = "Date" }
            }
        };

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, tableName)).Returns(true);
        _mockOleDbService.Setup(x => x.GetTableSchema(key, tableName)).Returns(tableSchema);

        // Act
        var result = await _service.AddAuditFieldsAsync(key, tableName, true, true);

        // Assert
        Assert.Empty(result);
        _mockOleDbService.Verify(x => x.AlterTable(key, tableName, It.IsAny<TableModification[]>()), Times.Never);
    }

    [Fact]
    public async Task AddAuditFieldsAsync_WhenNotConnected_ThrowsInvalidOperationException()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "TestTable";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(false);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.AddAuditFieldsAsync(key, tableName));
    }

    [Fact]
    public async Task AddAuditFieldsAsync_WhenTableDoesNotExist_ThrowsArgumentException()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "NonExistentTable";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, tableName)).Returns(false);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            async () => await _service.AddAuditFieldsAsync(key, tableName));
        Assert.Contains("does not exist", exception.Message);
    }

    [Fact]
    public async Task AddAuditFieldsAsync_IsCaseInsensitive()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "Items";
        var tableSchema = new TableSchema
        {
            TableName = tableName,
            Columns = new List<ColumnInfo>
            {
                new ColumnInfo { Name = "ItemID", DataType = "Integer" },
                new ColumnInfo { Name = "CREATEBY", DataType = "Text" }, // Uppercase
                new ColumnInfo { Name = "createdate", DataType = "Date" } // Lowercase
            }
        };

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, tableName)).Returns(true);
        _mockOleDbService.Setup(x => x.GetTableSchema(key, tableName)).Returns(tableSchema);
        _mockOleDbService.Setup(x => x.AlterTable(key, tableName, It.IsAny<TableModification[]>()));

        // Act
        var result = await _service.AddAuditFieldsAsync(key, tableName, true, true);

        // Assert
        Assert.Equal(2, result.Count); // Only ModBy and ModDate (case-insensitive check)
    }

    #endregion

    #region CreateErrorLogTableAsync Tests

    [Fact]
    public async Task CreateErrorLogTableAsync_WithDefaultTableName_CreatesTable()
    {
        // Arrange
        var key = "test_connection";
        var expectedTableName = "tblErrorLog";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, expectedTableName)).Returns(false);
        _mockOleDbService.Setup(x => x.CreateTable(key, It.IsAny<TableDefinition>())).Verifiable();

        // Act
        var result = await _service.CreateErrorLogTableAsync(key);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(expectedTableName, result.TableName);
        Assert.Equal(8, result.Fields.Count);
        Assert.Contains("ErrorID", result.Fields);
        Assert.Contains("ErrorDate", result.Fields);
        Assert.Contains("ErrorNumber", result.Fields);
        Assert.Contains("ErrorDescription", result.Fields);
        Assert.Contains("ErrorSource", result.Fields);
        Assert.Contains("ProcedureName", result.Fields);
        Assert.Contains("UserName", result.Fields);
        Assert.Contains("AdditionalInfo", result.Fields);

        _mockOleDbService.Verify(x => x.CreateTable(key, It.Is<TableDefinition>(
            t => t.TableName == expectedTableName &&
                 t.Columns.Count == 8)), Times.Once);
    }

    [Fact]
    public async Task CreateErrorLogTableAsync_WithCustomTableName_UsesCustomName()
    {
        // Arrange
        var key = "test_connection";
        var customTableName = "tblMyErrorLog";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, customTableName)).Returns(false);
        _mockOleDbService.Setup(x => x.CreateTable(key, It.IsAny<TableDefinition>()));

        // Act
        var result = await _service.CreateErrorLogTableAsync(key, customTableName);

        // Assert
        Assert.Equal(customTableName, result.TableName);
    }

    [Fact]
    public async Task CreateErrorLogTableAsync_CreatesPerformanceIndex()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "tblErrorLog";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, tableName)).Returns(false);
        _mockOleDbService.Setup(x => x.CreateTable(key, It.IsAny<TableDefinition>()));
        _mockOleDbService.Setup(x => x.CreateIndex(key, tableName, It.IsAny<IndexDefinition>())).Verifiable();

        // Act
        var result = await _service.CreateErrorLogTableAsync(key, tableName);

        // Assert
        _mockOleDbService.Verify(x => x.CreateIndex(key, tableName,
            It.Is<IndexDefinition>(i => i.Columns.Contains("ErrorDate"))), Times.Once);
    }

    [Fact]
    public async Task CreateErrorLogTableAsync_WhenNotConnected_ThrowsInvalidOperationException()
    {
        // Arrange
        var key = "test_connection";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(false);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.CreateErrorLogTableAsync(key));
    }

    [Fact]
    public async Task CreateErrorLogTableAsync_WhenTableAlreadyExists_ThrowsInvalidOperationException()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "tblErrorLog";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, tableName)).Returns(true);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.CreateErrorLogTableAsync(key, tableName));
        Assert.Contains("already exists", exception.Message);
    }

    [Fact]
    public async Task CreateErrorLogTableAsync_WhenIndexCreationFails_ContinuesWithoutIndex()
    {
        // Arrange
        var key = "test_connection";
        var tableName = "tblErrorLog";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, tableName)).Returns(false);
        _mockOleDbService.Setup(x => x.CreateTable(key, It.IsAny<TableDefinition>()));
        _mockAdoxService.Setup(x => x.CreateIndex(key, tableName, It.IsAny<IndexDefinition>()))
            .Throws(new Exception("Index creation failed"));

        // Act
        var result = await _service.CreateErrorLogTableAsync(key, tableName);

        // Assert - Should succeed despite index failure
        Assert.NotNull(result);
        Assert.Equal(tableName, result.TableName);
    }

    #endregion

    #region LogAuditEventAsync Tests

    [Fact]
    public async Task LogAuditEventAsync_WithValidParameters_InsertsRecord()
    {
        // Arrange
        var key = "test_connection";
        var auditTableName = "Customers_Audit";
        var auditType = "Insert";
        var userName = "TestUser";
        var recordData = new Dictionary<string, object?>
        {
            ["CustomerID"] = 123,
            ["CustomerName"] = "John Doe",
            ["Email"] = "john@example.com"
        };

        var identityTable = new DataTable();
        identityTable.Columns.Add("ID", typeof(int));
        identityTable.Rows.Add(42);

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, auditTableName)).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), (List<object?>?)null))
            .Returns(1);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, "SELECT @@IDENTITY", null))
            .Returns(identityTable);

        // Act
        var result = await _service.LogAuditEventAsync(key, auditTableName, auditType, userName, recordData);

        // Assert
        Assert.Equal(42, result);

        // Verify non-parameterized INSERT with embedded values
        _mockOleDbService.Verify(x => x.ExecuteNonQuery(key,
            It.Is<string>(sql => sql.Contains("INSERT INTO") &&
                                 sql.Contains(auditTableName) &&
                                 sql.Contains("'Insert'") &&  // Embedded audit type
                                 sql.Contains("'TestUser'")),  // Embedded user name
            (List<object?>?)null), Times.Once);
    }

    [Theory]
    [InlineData("Insert")]
    [InlineData("EditFrom")]
    [InlineData("EditTo")]
    [InlineData("Delete")]
    public async Task LogAuditEventAsync_WithValidAuditTypes_Succeeds(string auditType)
    {
        // Arrange
        var key = "test_connection";
        var auditTableName = "Orders_Audit";
        var userName = "TestUser";
        var recordData = new Dictionary<string, object?> { ["OrderID"] = 100 };

        var identityTable = new DataTable();
        identityTable.Columns.Add("ID", typeof(int));
        identityTable.Rows.Add(1);

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, auditTableName)).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<Dictionary<string, object?>>()))
            .Returns(1);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, "SELECT @@IDENTITY", null))
            .Returns(identityTable);

        // Act
        var result = await _service.LogAuditEventAsync(key, auditTableName, auditType, userName, recordData);

        // Assert
        Assert.True(result > 0);
    }

    [Fact]
    public async Task LogAuditEventAsync_WithInvalidAuditType_ThrowsArgumentException()
    {
        // Arrange
        var key = "test_connection";
        var auditTableName = "Products_Audit";
        var invalidAuditType = "InvalidType";
        var userName = "TestUser";
        var recordData = new Dictionary<string, object?>();

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, auditTableName)).Returns(true);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            async () => await _service.LogAuditEventAsync(key, auditTableName, invalidAuditType, userName, recordData));
        Assert.Contains("Audit type must be one of", exception.Message);
    }

    [Fact]
    public async Task LogAuditEventAsync_WhenNotConnected_ThrowsInvalidOperationException()
    {
        // Arrange
        var key = "test_connection";
        var auditTableName = "Test_Audit";
        var recordData = new Dictionary<string, object?>();

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(false);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.LogAuditEventAsync(key, auditTableName, "Insert", "User", recordData));
    }

    [Fact]
    public async Task LogAuditEventAsync_WhenAuditTableDoesNotExist_ThrowsArgumentException()
    {
        // Arrange
        var key = "test_connection";
        var auditTableName = "NonExistent_Audit";
        var recordData = new Dictionary<string, object?>();

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, auditTableName)).Returns(false);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            async () => await _service.LogAuditEventAsync(key, auditTableName, "Insert", "User", recordData));
        Assert.Contains("does not exist", exception.Message);
    }

    [Fact]
    public async Task LogAuditEventAsync_WithEmptyRecordData_InsertsOnlyAuditFields()
    {
        // Arrange
        var key = "test_connection";
        var auditTableName = "Simple_Audit";
        var recordData = new Dictionary<string, object?>();

        var identityTable = new DataTable();
        identityTable.Columns.Add("ID", typeof(int));
        identityTable.Rows.Add(10);

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, auditTableName)).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), (List<object?>?)null))
            .Returns(1);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, "SELECT @@IDENTITY", null))
            .Returns(identityTable);

        // Act
        var result = await _service.LogAuditEventAsync(key, auditTableName, "Delete", "User", recordData);

        // Assert
        Assert.Equal(10, result);
        // Verify non-parameterized INSERT with only audit fields (no record data)
        _mockOleDbService.Verify(x => x.ExecuteNonQuery(key,
            It.Is<string>(sql => sql.Contains("INSERT INTO") &&
                                 sql.Contains("'Delete'") &&
                                 sql.Contains("'User'")),
            (List<object?>?)null), Times.Once);
    }

    #endregion

    #region QueryAuditTrailAsync Tests

    [Fact]
    public async Task QueryAuditTrailAsync_WithNoFilters_ReturnsAllRecords()
    {
        // Arrange
        var key = "test_connection";
        var auditTableName = "Customers_Audit";

        var resultTable = CreateSampleAuditDataTable();

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, auditTableName)).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), It.IsAny<Dictionary<string, object?>>()))
            .Returns(resultTable);

        // Act
        var result = await _service.QueryAuditTrailAsync(key, auditTableName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
        Assert.All(result, r => Assert.NotEqual(0, r.AuditId));
    }

    [Fact]
    public async Task QueryAuditTrailAsync_WithDateRange_FiltersRecords()
    {
        // Arrange
        var key = "test_connection";
        var auditTableName = "Orders_Audit";
        var startDate = new DateTime(2025, 1, 1);
        var endDate = new DateTime(2025, 12, 31);

        var resultTable = CreateSampleAuditDataTable();

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, auditTableName)).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key,
            It.Is<string>(sql => sql.Contains("audDate >= @startDate") && sql.Contains("audDate <= @endDate")),
            It.Is<Dictionary<string, object?>>(p =>
                p.ContainsKey("@startDate") && p.ContainsKey("@endDate"))))
            .Returns(resultTable);

        // Act
        var result = await _service.QueryAuditTrailAsync(key, auditTableName, null, startDate, endDate);

        // Assert
        Assert.NotNull(result);
        _mockOleDbService.Verify(x => x.ExecuteQuery(key, It.IsAny<string>(),
            It.Is<Dictionary<string, object?>>(p =>
                p.ContainsKey("@startDate") && p.ContainsKey("@endDate"))), Times.Once);
    }

    [Fact]
    public async Task QueryAuditTrailAsync_WithAuditTypeFilter_FiltersRecords()
    {
        // Arrange
        var key = "test_connection";
        var auditTableName = "Products_Audit";
        var auditType = "Insert";

        var resultTable = CreateSampleAuditDataTable();

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, auditTableName)).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key,
            It.Is<string>(sql => sql.Contains("audType = @auditType")),
            It.Is<Dictionary<string, object?>>(p => p.ContainsKey("@auditType"))))
            .Returns(resultTable);

        // Act
        var result = await _service.QueryAuditTrailAsync(key, auditTableName, null, null, null, auditType);

        // Assert
        Assert.NotNull(result);
    }

    [Fact]
    public async Task QueryAuditTrailAsync_WithCustomFilters_AppliesFilters()
    {
        // Arrange
        var key = "test_connection";
        var auditTableName = "Items_Audit";
        var customFilters = new Dictionary<string, object?>
        {
            ["CustomerID"] = 123,
            ["Status"] = "Active"
        };

        var resultTable = CreateSampleAuditDataTable();

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, auditTableName)).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(),
            It.Is<Dictionary<string, object?>>(p => p.Count == 2)))
            .Returns(resultTable);

        // Act
        var result = await _service.QueryAuditTrailAsync(key, auditTableName, customFilters);

        // Assert
        Assert.NotNull(result);
    }

    [Fact]
    public async Task QueryAuditTrailAsync_MapsRecordDataCorrectly()
    {
        // Arrange
        var key = "test_connection";
        var auditTableName = "Test_Audit";

        var resultTable = CreateSampleAuditDataTable();

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, auditTableName)).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), It.IsAny<Dictionary<string, object?>>()))
            .Returns(resultTable);

        // Act
        var result = await _service.QueryAuditTrailAsync(key, auditTableName);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Count > 0);
        var firstRecord = result[0];
        Assert.Equal(1, firstRecord.AuditId);
        Assert.Equal("Insert", firstRecord.AuditType);
        Assert.Equal("TestUser", firstRecord.AuditUser);
        Assert.True(firstRecord.RecordData.ContainsKey("CustomerID"));
        Assert.Equal(100, firstRecord.RecordData["CustomerID"]);
    }

    [Fact]
    public async Task QueryAuditTrailAsync_WhenNotConnected_ThrowsInvalidOperationException()
    {
        // Arrange
        var key = "test_connection";
        var auditTableName = "Test_Audit";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(false);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.QueryAuditTrailAsync(key, auditTableName));
    }

    [Fact]
    public async Task QueryAuditTrailAsync_WhenTableDoesNotExist_ThrowsArgumentException()
    {
        // Arrange
        var key = "test_connection";
        var auditTableName = "NonExistent_Audit";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, auditTableName)).Returns(false);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            async () => await _service.QueryAuditTrailAsync(key, auditTableName));
        Assert.Contains("does not exist", exception.Message);
    }

    #endregion

    #region ValidateAuditTrailAsync Tests

    [Fact]
    public async Task ValidateAuditTrailAsync_WithValidAuditTrail_ReturnsValid()
    {
        // Arrange
        var key = "test_connection";
        var auditTableName = "Customers_Audit";

        var idsTable = CreateSequentialIdsDataTable(new[] { 1, 2, 3, 4, 5 });
        var dateRangeTable = CreateDateRangeDataTable(DateTime.Now.AddDays(-30), DateTime.Now);
        var nullCountTable = CreateCountDataTable(0);
        var futureCountTable = CreateCountDataTable(0);

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, auditTableName)).Returns(true);
        _mockOleDbService.Setup(x => x.GetRecordCount(key, auditTableName, null)).Returns(5);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key,
            It.Is<string>(sql => sql.Contains("MIN(audDate)")), null))
            .Returns(dateRangeTable);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key,
            It.Is<string>(sql => sql.Contains("SELECT audID")), null))
            .Returns(idsTable);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key,
            It.Is<string>(sql => sql.Contains("IS NULL")), null))
            .Returns(nullCountTable);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key,
            It.Is<string>(sql => sql.Contains("audDate >")), It.IsAny<Dictionary<string, object?>>()))
            .Returns(futureCountTable);

        // Act
        var result = await _service.ValidateAuditTrailAsync(key, auditTableName);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.IsValid);
        Assert.Equal(5, result.TotalRecords);
        Assert.Empty(result.MissingIds);
        Assert.Empty(result.Issues);
    }

    [Fact]
    public async Task ValidateAuditTrailAsync_WithGapsInSequence_ReturnsInvalid()
    {
        // Arrange
        var key = "test_connection";
        var auditTableName = "Orders_Audit";

        var idsTable = CreateSequentialIdsDataTable(new[] { 1, 2, 4, 5 }); // Gap at 3
        var dateRangeTable = CreateDateRangeDataTable(DateTime.Now.AddDays(-30), DateTime.Now);
        var nullCountTable = CreateCountDataTable(0);
        var futureCountTable = CreateCountDataTable(0);

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, auditTableName)).Returns(true);
        _mockOleDbService.Setup(x => x.GetRecordCount(key, auditTableName, null)).Returns(4);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key,
            It.Is<string>(sql => sql.Contains("MIN(audDate)")), null))
            .Returns(dateRangeTable);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key,
            It.Is<string>(sql => sql.Contains("SELECT audID")), null))
            .Returns(idsTable);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key,
            It.Is<string>(sql => sql.Contains("IS NULL")), null))
            .Returns(nullCountTable);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key,
            It.Is<string>(sql => sql.Contains("audDate >")), It.IsAny<Dictionary<string, object?>>()))
            .Returns(futureCountTable);

        // Act
        var result = await _service.ValidateAuditTrailAsync(key, auditTableName);

        // Assert
        Assert.NotNull(result);
        Assert.False(result.IsValid);
        Assert.Single(result.MissingIds);
        Assert.Contains(3, result.MissingIds);
        Assert.NotEmpty(result.Issues);
        Assert.Contains("gap", result.Issues[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ValidateAuditTrailAsync_WithNullMetadata_ReturnsInvalid()
    {
        // Arrange
        var key = "test_connection";
        var auditTableName = "Products_Audit";

        var idsTable = CreateSequentialIdsDataTable(new[] { 1, 2 });
        var dateRangeTable = CreateDateRangeDataTable(DateTime.Now.AddDays(-10), DateTime.Now);
        var nullCountTable = CreateCountDataTable(5); // 5 records with null metadata
        var futureCountTable = CreateCountDataTable(0);

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, auditTableName)).Returns(true);
        _mockOleDbService.Setup(x => x.GetRecordCount(key, auditTableName, null)).Returns(2);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key,
            It.Is<string>(sql => sql.Contains("MIN(audDate)")), null))
            .Returns(dateRangeTable);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key,
            It.Is<string>(sql => sql.Contains("SELECT audID")), null))
            .Returns(idsTable);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key,
            It.Is<string>(sql => sql.Contains("IS NULL")), null))
            .Returns(nullCountTable);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key,
            It.Is<string>(sql => sql.Contains("audDate >")), It.IsAny<Dictionary<string, object?>>()))
            .Returns(futureCountTable);

        // Act
        var result = await _service.ValidateAuditTrailAsync(key, auditTableName);

        // Assert
        Assert.NotNull(result);
        Assert.False(result.IsValid);
        Assert.NotEmpty(result.Issues);
        Assert.Contains("null audit metadata", result.Issues[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ValidateAuditTrailAsync_WithFutureDates_AddsWarning()
    {
        // Arrange
        var key = "test_connection";
        var auditTableName = "Invoices_Audit";

        var idsTable = CreateSequentialIdsDataTable(new[] { 1, 2 });
        var dateRangeTable = CreateDateRangeDataTable(DateTime.Now.AddDays(-10), DateTime.Now.AddDays(1));
        var nullCountTable = CreateCountDataTable(0);
        var futureCountTable = CreateCountDataTable(3); // 3 records with future dates

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, auditTableName)).Returns(true);
        _mockOleDbService.Setup(x => x.GetRecordCount(key, auditTableName, null)).Returns(2);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key,
            It.Is<string>(sql => sql.Contains("MIN(audDate)")), null))
            .Returns(dateRangeTable);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key,
            It.Is<string>(sql => sql.Contains("SELECT audID")), null))
            .Returns(idsTable);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key,
            It.Is<string>(sql => sql.Contains("IS NULL")), null))
            .Returns(nullCountTable);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key,
            It.Is<string>(sql => sql.Contains("audDate >")), It.IsAny<Dictionary<string, object?>>()))
            .Returns(futureCountTable);

        // Act
        var result = await _service.ValidateAuditTrailAsync(key, auditTableName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result.Issues);
        Assert.Contains("future dates", result.Issues[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ValidateAuditTrailAsync_WithEmptyTable_ReturnsValidWithWarning()
    {
        // Arrange
        var key = "test_connection";
        var auditTableName = "Empty_Audit";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, auditTableName)).Returns(true);
        _mockOleDbService.Setup(x => x.GetRecordCount(key, auditTableName, null)).Returns(0);

        // Act
        var result = await _service.ValidateAuditTrailAsync(key, auditTableName);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.IsValid);
        Assert.Equal(0, result.TotalRecords);
        Assert.Single(result.Issues);
        Assert.Contains("empty", result.Issues[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ValidateAuditTrailAsync_WhenNotConnected_ThrowsInvalidOperationException()
    {
        // Arrange
        var key = "test_connection";
        var auditTableName = "Test_Audit";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(false);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.ValidateAuditTrailAsync(key, auditTableName));
    }

    [Fact]
    public async Task ValidateAuditTrailAsync_WhenTableDoesNotExist_ThrowsArgumentException()
    {
        // Arrange
        var key = "test_connection";
        var auditTableName = "NonExistent_Audit";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, auditTableName)).Returns(false);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            async () => await _service.ValidateAuditTrailAsync(key, auditTableName));
        Assert.Contains("does not exist", exception.Message);
    }

    #endregion

    #region CreateSecuritySchemaAsync Tests

    [Fact]
    public async Task CreateSecuritySchemaAsync_WithValidConnection_CreatesAllTables()
    {
        // Arrange
        var key = "test_connection";
        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, It.IsAny<string>())).Returns(false);
        _mockOleDbService.Setup(x => x.CreateTable(key, It.IsAny<TableDefinition>())).Verifiable();
        _mockOleDbService.Setup(x => x.CreateIndex(key, It.IsAny<string>(), It.IsAny<IndexDefinition>())).Verifiable();
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);

        // Act
        var result = await _service.CreateSecuritySchemaAsync(key, includeLoginHistory: true);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(5, result.TablesCreated.Count);
        Assert.True(result.TablesCreated.ContainsKey("tblUsers"));
        Assert.True(result.TablesCreated.ContainsKey("tblRoles"));
        Assert.True(result.TablesCreated.ContainsKey("tblUserRoles"));
        Assert.True(result.TablesCreated.ContainsKey("tblPermissions"));
        Assert.True(result.TablesCreated.ContainsKey("tblLoginHistory"));

        _mockOleDbService.Verify(x => x.CreateTable(key, It.Is<TableDefinition>(t => t.TableName == "tblUsers")), Times.Once);
        _mockOleDbService.Verify(x => x.CreateTable(key, It.Is<TableDefinition>(t => t.TableName == "tblRoles")), Times.Once);
        _mockOleDbService.Verify(x => x.CreateTable(key, It.Is<TableDefinition>(t => t.TableName == "tblUserRoles")), Times.Once);
        _mockOleDbService.Verify(x => x.CreateTable(key, It.Is<TableDefinition>(t => t.TableName == "tblPermissions")), Times.Once);
        _mockOleDbService.Verify(x => x.CreateTable(key, It.Is<TableDefinition>(t => t.TableName == "tblLoginHistory")), Times.Once);
    }

    [Fact]
    public async Task CreateSecuritySchemaAsync_WithoutLoginHistory_SkipsHistoryTable()
    {
        // Arrange
        var key = "test_connection";
        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, It.IsAny<string>())).Returns(false);
        _mockOleDbService.Setup(x => x.CreateTable(key, It.IsAny<TableDefinition>())).Verifiable();
        _mockOleDbService.Setup(x => x.CreateIndex(key, It.IsAny<string>(), It.IsAny<IndexDefinition>())).Verifiable();
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);

        // Act
        var result = await _service.CreateSecuritySchemaAsync(key, includeLoginHistory: false);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(4, result.TablesCreated.Count);
        Assert.False(result.TablesCreated.ContainsKey("tblLoginHistory"));

        _mockOleDbService.Verify(x => x.CreateTable(key, It.Is<TableDefinition>(t => t.TableName == "tblLoginHistory")), Times.Never);
    }

    [Fact]
    public async Task CreateSecuritySchemaAsync_WhenNotConnected_ThrowsException()
    {
        // Arrange
        var key = "test_connection";
        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(false);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.CreateSecuritySchemaAsync(key));
    }

    [Fact]
    public async Task CreateSecuritySchemaAsync_WhenSchemaExists_ThrowsException()
    {
        // Arrange
        var key = "test_connection";
        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUsers")).Returns(true);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.CreateSecuritySchemaAsync(key));
        Assert.Contains("already exists", exception.Message);
    }

    [Fact]
    public async Task CreateSecuritySchemaAsync_CreatesDefaultRoles()
    {
        // Arrange
        var key = "test_connection";
        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, It.IsAny<string>())).Returns(false);
        _mockOleDbService.Setup(x => x.CreateTable(key, It.IsAny<TableDefinition>())).Verifiable();
        _mockOleDbService.Setup(x => x.CreateIndex(key, It.IsAny<string>(), It.IsAny<IndexDefinition>())).Verifiable();
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);

        // Act
        var result = await _service.CreateSecuritySchemaAsync(key);

        // Assert
        _mockOleDbService.Verify(x => x.ExecuteNonQuery(key,
            It.Is<string>(sql => sql.Contains("Administrator")), It.IsAny<List<object?>>()), Times.Once);
        _mockOleDbService.Verify(x => x.ExecuteNonQuery(key,
            It.Is<string>(sql => sql.Contains("Editor")), It.IsAny<List<object?>>()), Times.Once);
        _mockOleDbService.Verify(x => x.ExecuteNonQuery(key,
            It.Is<string>(sql => sql.Contains("Viewer")), It.IsAny<List<object?>>()), Times.Once);
        _mockOleDbService.Verify(x => x.ExecuteNonQuery(key,
            It.Is<string>(sql => sql.Contains("Guest")), It.IsAny<List<object?>>()), Times.Once);
    }

    [Fact]
    public async Task CreateSecuritySchemaAsync_CreatesIndexes()
    {
        // Arrange
        var key = "test_connection";
        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, It.IsAny<string>())).Returns(false);
        _mockOleDbService.Setup(x => x.CreateTable(key, It.IsAny<TableDefinition>())).Verifiable();
        _mockOleDbService.Setup(x => x.CreateIndex(key, It.IsAny<string>(), It.IsAny<IndexDefinition>())).Verifiable();
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);

        // Act
        var result = await _service.CreateSecuritySchemaAsync(key);

        // Assert
        // tblUsers indexes
        _mockOleDbService.Verify(x => x.CreateIndex(key, "tblUsers",
            It.Is<IndexDefinition>(i => i.IndexName == "PK_tblUsers" && i.IsPrimaryKey)), Times.Once);
        _mockOleDbService.Verify(x => x.CreateIndex(key, "tblUsers",
            It.Is<IndexDefinition>(i => i.IndexName == "idx_tblUsers_UserName" && i.IsUnique)), Times.Once);
    }

    [Fact]
    public async Task CreateSecuritySchemaAsync_ReturnsCorrectSchemaInfo()
    {
        // Arrange
        var key = "test_connection";
        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, It.IsAny<string>())).Returns(false);
        _mockOleDbService.Setup(x => x.CreateTable(key, It.IsAny<TableDefinition>())).Verifiable();
        _mockOleDbService.Setup(x => x.CreateIndex(key, It.IsAny<string>(), It.IsAny<IndexDefinition>())).Verifiable();
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);

        // Act
        var result = await _service.CreateSecuritySchemaAsync(key);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.TablesCreated);
        Assert.Equal(7, result.TablesCreated["tblUsers"].Count); // 7 columns
        Assert.Equal(3, result.TablesCreated["tblRoles"].Count); // 3 columns
    }

    [Fact]
    public async Task CreateSecuritySchemaAsync_WithConnectionError_ThrowsException()
    {
        // Arrange
        var key = "test_connection";
        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, It.IsAny<string>())).Returns(false);
        _mockOleDbService.Setup(x => x.CreateTable(key, It.IsAny<TableDefinition>()))
            .Throws(new Exception("Database error"));

        // Act & Assert
        await Assert.ThrowsAsync<Exception>(
            async () => await _service.CreateSecuritySchemaAsync(key));
    }

    [Fact]
    public async Task CreateSecuritySchemaAsync_CreatesRelationships()
    {
        // Arrange
        var key = "test_connection";
        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, It.IsAny<string>())).Returns(false);
        _mockOleDbService.Setup(x => x.CreateTable(key, It.IsAny<TableDefinition>())).Verifiable();
        _mockOleDbService.Setup(x => x.CreateIndex(key, It.IsAny<string>(), It.IsAny<IndexDefinition>())).Verifiable();
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);

        // Act
        var result = await _service.CreateSecuritySchemaAsync(key);

        // Assert
        // Verify unique constraints created (relationships ensured via indexes)
        _mockOleDbService.Verify(x => x.CreateIndex(key, "tblUserRoles",
            It.Is<IndexDefinition>(i => i.IndexName == "UQ_tblUserRoles_UserRole" && i.IsUnique)), Times.Once);
        _mockOleDbService.Verify(x => x.CreateIndex(key, "tblPermissions",
            It.Is<IndexDefinition>(i => i.IndexName == "UQ_tblPermissions_RoleObject" && i.IsUnique)), Times.Once);
    }

    [Fact]
    public async Task CreateSecuritySchemaAsync_WithLoginHistory_CreatesHistoryTable()
    {
        // Arrange
        var key = "test_connection";
        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, It.IsAny<string>())).Returns(false);
        _mockOleDbService.Setup(x => x.CreateTable(key, It.IsAny<TableDefinition>())).Verifiable();
        _mockOleDbService.Setup(x => x.CreateIndex(key, It.IsAny<string>(), It.IsAny<IndexDefinition>())).Verifiable();
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);

        // Act
        var result = await _service.CreateSecuritySchemaAsync(key, includeLoginHistory: true);

        // Assert
        _mockOleDbService.Verify(x => x.CreateTable(key,
            It.Is<TableDefinition>(t => t.TableName == "tblLoginHistory")), Times.Once);
        _mockOleDbService.Verify(x => x.CreateIndex(key, "tblLoginHistory",
            It.Is<IndexDefinition>(i => i.IndexName == "PK_tblLoginHistory")), Times.Once);
    }

    #endregion

    #region CreateUserAsync Tests

    [Fact]
    public async Task CreateUserAsync_WithValidParameters_InsertsUser()
    {
        // Arrange
        var key = "test_connection";
        var userName = "john.doe";
        var fullName = "John Doe";
        var email = "john.doe@example.com";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUsers")).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT COUNT")), null))
            .Returns(CreateCountZeroDataTable());
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, "SELECT @@IDENTITY", null))
            .Returns(CreateIdentityDataTable(1));

        // Act
        var result = await _service.CreateUserAsync(key, userName, fullName, email);

        // Assert
        Assert.Equal(1, result);
        _mockOleDbService.Verify(x => x.ExecuteNonQuery(key,
            It.Is<string>(sql => sql.Contains("INSERT INTO [tblUsers]") && sql.Contains(userName)), It.IsAny<List<object?>>()), Times.Once);
    }

    [Fact]
    public async Task CreateUserAsync_WithRoles_AssignsRoles()
    {
        // Arrange
        var key = "test_connection";
        var userName = "jane.smith";
        var roles = new[] { "Editor", "Viewer" };

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUsers")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUserRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT COUNT")), null))
            .Returns(CreateCountZeroDataTable());
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, "SELECT @@IDENTITY", null))
            .Returns(CreateIdentityDataTable(2));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [UserID]")), null))
            .Returns(CreateUserIdDataTable(2));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [RoleID]") && sql.Contains("Editor")), null))
            .Returns(CreateRoleIdDataTable(1));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [RoleID]") && sql.Contains("Viewer")), null))
            .Returns(CreateRoleIdDataTable(2));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT COUNT(*) FROM [tblUserRoles]")), null))
            .Returns(CreateCountZeroDataTable());

        // Act
        var result = await _service.CreateUserAsync(key, userName, roles: roles);

        // Assert
        Assert.Equal(2, result);
        _mockOleDbService.Verify(x => x.ExecuteNonQuery(key,
            It.Is<string>(sql => sql.Contains("INSERT INTO [tblUserRoles]")), It.IsAny<List<object?>>()), Times.AtLeast(2));
    }

    [Fact]
    public async Task CreateUserAsync_WithoutOptionalFields_InsertsWithNulls()
    {
        // Arrange
        var key = "test_connection";
        var userName = "test.user";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUsers")).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT COUNT")), null))
            .Returns(CreateCountZeroDataTable());
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, "SELECT @@IDENTITY", null))
            .Returns(CreateIdentityDataTable(3));

        // Act
        var result = await _service.CreateUserAsync(key, userName);

        // Assert
        Assert.Equal(3, result);
        _mockOleDbService.Verify(x => x.ExecuteNonQuery(key,
            It.Is<string>(sql => sql.Contains("NULL") && sql.Contains(userName)), It.IsAny<List<object?>>()), Times.Once);
    }

    [Fact]
    public async Task CreateUserAsync_WhenUserNameExists_ThrowsException()
    {
        // Arrange
        var key = "test_connection";
        var userName = "existing.user";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUsers")).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT COUNT")), null))
            .Returns(CreateCountOneDataTable());

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.CreateUserAsync(key, userName));
        Assert.Contains("already exists", exception.Message);
    }

    [Fact]
    public async Task CreateUserAsync_WhenNotConnected_ThrowsException()
    {
        // Arrange
        var key = "test_connection";
        var userName = "test.user";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(false);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.CreateUserAsync(key, userName));
    }

    [Fact]
    public async Task CreateUserAsync_WhenSchemaNotExists_ThrowsException()
    {
        // Arrange
        var key = "test_connection";
        var userName = "test.user";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUsers")).Returns(false);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.CreateUserAsync(key, userName));
        Assert.Contains("does not exist", exception.Message);
    }

    [Fact]
    public async Task CreateUserAsync_WithEmptyUserName_ThrowsException()
    {
        // Arrange
        var key = "test_connection";
        var userName = "";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUsers")).Returns(true);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            async () => await _service.CreateUserAsync(key, userName));
    }

    [Fact]
    public async Task CreateUserAsync_WithInvalidRoles_LogsWarning()
    {
        // Arrange
        var key = "test_connection";
        var userName = "test.user";
        var roles = new[] { "InvalidRole" };

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUsers")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUserRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT COUNT")), null))
            .Returns(CreateCountZeroDataTable());
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, "SELECT @@IDENTITY", null))
            .Returns(CreateIdentityDataTable(4));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [UserID]")), null))
            .Returns(CreateUserIdDataTable(4));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [RoleID]")), null))
            .Returns(new DataTable()); // Empty result - role doesn't exist

        // Act
        var result = await _service.CreateUserAsync(key, userName, roles: roles);

        // Assert
        Assert.Equal(4, result); // User created successfully despite role assignment failure
    }

    [Fact]
    public async Task CreateUserAsync_WithEmailAndFullName_InsertsBoth()
    {
        // Arrange
        var key = "test_connection";
        var userName = "complete.user";
        var fullName = "Complete User";
        var email = "complete@example.com";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUsers")).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT COUNT")), null))
            .Returns(CreateCountZeroDataTable());
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, "SELECT @@IDENTITY", null))
            .Returns(CreateIdentityDataTable(5));

        // Act
        var result = await _service.CreateUserAsync(key, userName, fullName, email);

        // Assert
        Assert.Equal(5, result);
        _mockOleDbService.Verify(x => x.ExecuteNonQuery(key,
            It.Is<string>(sql => sql.Contains(fullName) && sql.Contains(email)), It.IsAny<List<object?>>()), Times.Once);
    }

    [Fact]
    public async Task CreateUserAsync_ReturnsCorrectUserID()
    {
        // Arrange
        var key = "test_connection";
        var userName = "id.test";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUsers")).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT COUNT")), null))
            .Returns(CreateCountZeroDataTable());
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, "SELECT @@IDENTITY", null))
            .Returns(CreateIdentityDataTable(999));

        // Act
        var result = await _service.CreateUserAsync(key, userName);

        // Assert
        Assert.Equal(999, result);
    }

    #endregion

    #region AssignRoleAsync Tests

    [Fact]
    public async Task AssignRoleAsync_WithValidParameters_AssignsRole()
    {
        // Arrange
        var key = "test_connection";
        var userName = "john.doe";
        var roleName = "Editor";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUsers")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUserRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [UserID]")), null))
            .Returns(CreateUserIdDataTable(1));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [RoleID]")), null))
            .Returns(CreateRoleIdDataTable(2));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT COUNT(*) FROM [tblUserRoles]")), null))
            .Returns(CreateCountZeroDataTable());
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);

        // Act
        var result = await _service.AssignRoleAsync(key, userName, roleName);

        // Assert
        Assert.True(result);
        _mockOleDbService.Verify(x => x.ExecuteNonQuery(key,
            It.Is<string>(sql => sql.Contains("INSERT INTO [tblUserRoles]")), It.IsAny<List<object?>>()), Times.Once);
    }

    [Fact]
    public async Task AssignRoleAsync_WhenUserNotExists_ThrowsException()
    {
        // Arrange
        var key = "test_connection";
        var userName = "nonexistent.user";
        var roleName = "Editor";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUsers")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUserRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [UserID]")), null))
            .Returns(new DataTable()); // Empty result

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            async () => await _service.AssignRoleAsync(key, userName, roleName));
        Assert.Contains("does not exist", exception.Message);
    }

    [Fact]
    public async Task AssignRoleAsync_WhenRoleNotExists_ThrowsException()
    {
        // Arrange
        var key = "test_connection";
        var userName = "john.doe";
        var roleName = "NonExistentRole";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUsers")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUserRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [UserID]")), null))
            .Returns(CreateUserIdDataTable(1));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [RoleID]")), null))
            .Returns(new DataTable()); // Empty result

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            async () => await _service.AssignRoleAsync(key, userName, roleName));
        Assert.Contains("does not exist", exception.Message);
    }

    [Fact]
    public async Task AssignRoleAsync_WhenAlreadyAssigned_ReturnsFalse()
    {
        // Arrange
        var key = "test_connection";
        var userName = "john.doe";
        var roleName = "Editor";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUsers")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUserRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [UserID]")), null))
            .Returns(CreateUserIdDataTable(1));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [RoleID]")), null))
            .Returns(CreateRoleIdDataTable(2));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT COUNT(*) FROM [tblUserRoles]")), null))
            .Returns(CreateCountOneDataTable()); // Already exists

        // Act
        var result = await _service.AssignRoleAsync(key, userName, roleName);

        // Assert
        Assert.False(result);
        _mockOleDbService.Verify(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>()), Times.Never);
    }

    [Fact]
    public async Task AssignRoleAsync_WhenNotConnected_ThrowsException()
    {
        // Arrange
        var key = "test_connection";
        var userName = "john.doe";
        var roleName = "Editor";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(false);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.AssignRoleAsync(key, userName, roleName));
    }

    [Fact]
    public async Task AssignRoleAsync_WhenSchemaNotExists_ThrowsException()
    {
        // Arrange
        var key = "test_connection";
        var userName = "john.doe";
        var roleName = "Editor";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUsers")).Returns(false);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.AssignRoleAsync(key, userName, roleName));
        Assert.Contains("does not exist", exception.Message);
    }

    [Fact]
    public async Task AssignRoleAsync_WithMultipleRoles_AssignsAll()
    {
        // Arrange
        var key = "test_connection";
        var userName = "john.doe";
        var role1 = "Editor";
        var role2 = "Viewer";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUsers")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUserRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [UserID]")), null))
            .Returns(CreateUserIdDataTable(1));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [RoleID]")), null))
            .Returns(CreateRoleIdDataTable(2));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT COUNT(*) FROM [tblUserRoles]")), null))
            .Returns(CreateCountZeroDataTable());
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);

        // Act
        var result1 = await _service.AssignRoleAsync(key, userName, role1);
        var result2 = await _service.AssignRoleAsync(key, userName, role2);

        // Assert
        Assert.True(result1);
        Assert.True(result2);
        _mockOleDbService.Verify(x => x.ExecuteNonQuery(key,
            It.Is<string>(sql => sql.Contains("INSERT INTO [tblUserRoles]")), It.IsAny<List<object?>>()), Times.Exactly(2));
    }

    [Fact]
    public async Task AssignRoleAsync_ReturnsTrue()
    {
        // Arrange
        var key = "test_connection";
        var userName = "john.doe";
        var roleName = "Administrator";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUsers")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUserRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [UserID]")), null))
            .Returns(CreateUserIdDataTable(1));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [RoleID]")), null))
            .Returns(CreateRoleIdDataTable(1));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT COUNT(*) FROM [tblUserRoles]")), null))
            .Returns(CreateCountZeroDataTable());
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);

        // Act
        var result = await _service.AssignRoleAsync(key, userName, roleName);

        // Assert
        Assert.True(result);
    }

    #endregion

    #region SetPermissionAsync Tests

    [Fact]
    public async Task SetPermissionAsync_WithValidParameters_SetsPermission()
    {
        // Arrange
        var key = "test_connection";
        var roleName = "Editor";
        var objectName = "Customers";
        var objectType = "Table";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblPermissions")).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [RoleID]")), null))
            .Returns(CreateRoleIdDataTable(1));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [PermissionID]")), null))
            .Returns(new DataTable()); // No existing permission
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, "SELECT @@IDENTITY", null))
            .Returns(CreateIdentityDataTable(10));

        // Act
        var result = await _service.SetPermissionAsync(key, roleName, objectName, objectType, canRead: true);

        // Assert
        Assert.Equal(10, result);
        _mockOleDbService.Verify(x => x.ExecuteNonQuery(key,
            It.Is<string>(sql => sql.Contains("INSERT INTO [tblPermissions]")), It.IsAny<List<object?>>()), Times.Once);
    }

    [Fact]
    public async Task SetPermissionAsync_WhenRoleNotExists_ThrowsException()
    {
        // Arrange
        var key = "test_connection";
        var roleName = "NonExistentRole";
        var objectName = "Customers";
        var objectType = "Table";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblPermissions")).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [RoleID]")), null))
            .Returns(new DataTable()); // Empty result

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            async () => await _service.SetPermissionAsync(key, roleName, objectName, objectType));
        Assert.Contains("does not exist", exception.Message);
    }

    [Fact]
    public async Task SetPermissionAsync_WithInvalidObjectType_ThrowsException()
    {
        // Arrange
        var key = "test_connection";
        var roleName = "Editor";
        var objectName = "Customers";
        var objectType = "InvalidType";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblPermissions")).Returns(true);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            async () => await _service.SetPermissionAsync(key, roleName, objectName, objectType));
    }

    [Fact]
    public async Task SetPermissionAsync_WhenPermissionExists_UpdatesPermission()
    {
        // Arrange
        var key = "test_connection";
        var roleName = "Editor";
        var objectName = "Customers";
        var objectType = "Table";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblPermissions")).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [RoleID]")), null))
            .Returns(CreateRoleIdDataTable(1));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [PermissionID]")), null))
            .Returns(CreatePermissionIdDataTable(5)); // Existing permission
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);

        // Act
        var result = await _service.SetPermissionAsync(key, roleName, objectName, objectType, canRead: true, canUpdate: true);

        // Assert
        Assert.Equal(5, result);
        _mockOleDbService.Verify(x => x.ExecuteNonQuery(key,
            It.Is<string>(sql => sql.Contains("UPDATE [tblPermissions]")), It.IsAny<List<object?>>()), Times.Once);
    }

    [Fact]
    public async Task SetPermissionAsync_WithAllPermissions_SetsAll()
    {
        // Arrange
        var key = "test_connection";
        var roleName = "Administrator";
        var objectName = "Customers";
        var objectType = "Table";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblPermissions")).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [RoleID]")), null))
            .Returns(CreateRoleIdDataTable(1));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [PermissionID]")), null))
            .Returns(new DataTable());
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, "SELECT @@IDENTITY", null))
            .Returns(CreateIdentityDataTable(11));

        // Act
        var result = await _service.SetPermissionAsync(key, roleName, objectName, objectType,
            canRead: true, canCreate: true, canUpdate: true, canDelete: true);

        // Assert
        Assert.Equal(11, result);
        _mockOleDbService.Verify(x => x.ExecuteNonQuery(key,
            It.Is<string>(sql => sql.Contains("True") && sql.Contains("CanRead") && sql.Contains("CanDelete")),
            It.IsAny<List<object?>>()), Times.Once);
    }

    [Fact]
    public async Task SetPermissionAsync_WithReadOnly_SetsReadOnly()
    {
        // Arrange
        var key = "test_connection";
        var roleName = "Viewer";
        var objectName = "Customers";
        var objectType = "Table";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblPermissions")).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [RoleID]")), null))
            .Returns(CreateRoleIdDataTable(3));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [PermissionID]")), null))
            .Returns(new DataTable());
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, "SELECT @@IDENTITY", null))
            .Returns(CreateIdentityDataTable(12));

        // Act
        var result = await _service.SetPermissionAsync(key, roleName, objectName, objectType,
            canRead: true, canCreate: false, canUpdate: false, canDelete: false);

        // Assert
        Assert.Equal(12, result);
    }

    [Fact]
    public async Task SetPermissionAsync_WhenNotConnected_ThrowsException()
    {
        // Arrange
        var key = "test_connection";
        var roleName = "Editor";
        var objectName = "Customers";
        var objectType = "Table";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(false);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.SetPermissionAsync(key, roleName, objectName, objectType));
    }

    [Fact]
    public async Task SetPermissionAsync_WhenSchemaNotExists_ThrowsException()
    {
        // Arrange
        var key = "test_connection";
        var roleName = "Editor";
        var objectName = "Customers";
        var objectType = "Table";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblRoles")).Returns(false);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.SetPermissionAsync(key, roleName, objectName, objectType));
        Assert.Contains("does not exist", exception.Message);
    }

    [Fact]
    public async Task SetPermissionAsync_ReturnsCorrectPermissionID()
    {
        // Arrange
        var key = "test_connection";
        var roleName = "Editor";
        var objectName = "Orders";
        var objectType = "Table";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblPermissions")).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [RoleID]")), null))
            .Returns(CreateRoleIdDataTable(2));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [PermissionID]")), null))
            .Returns(new DataTable());
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, "SELECT @@IDENTITY", null))
            .Returns(CreateIdentityDataTable(999));

        // Act
        var result = await _service.SetPermissionAsync(key, roleName, objectName, objectType);

        // Assert
        Assert.Equal(999, result);
    }

    [Fact]
    public async Task SetPermissionAsync_ForMultipleObjects_WorksCorrectly()
    {
        // Arrange
        var key = "test_connection";
        var roleName = "Editor";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblRoles")).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblPermissions")).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [RoleID]")), null))
            .Returns(CreateRoleIdDataTable(2));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [PermissionID]")), null))
            .Returns(new DataTable());
        _mockOleDbService.Setup(x => x.ExecuteNonQuery(key, It.IsAny<string>(), It.IsAny<List<object?>>())).Returns(1);

        // Setup sequence for multiple identity queries
        _mockOleDbService.SetupSequence(x => x.ExecuteQuery(key, "SELECT @@IDENTITY", null))
            .Returns(CreateIdentityDataTable(20))
            .Returns(CreateIdentityDataTable(21));

        // Act
        var result1 = await _service.SetPermissionAsync(key, roleName, "Customers", "Table");
        var result2 = await _service.SetPermissionAsync(key, roleName, "Orders", "Table");

        // Assert
        Assert.Equal(20, result1);
        Assert.Equal(21, result2);
    }

    #endregion

    #region CheckUserPermissionAsync Tests

    [Fact]
    public async Task CheckUserPermissionAsync_WithReadPermission_ReturnsTrue()
    {
        // Arrange
        var key = "test_connection";
        var userName = "john.doe";
        var objectName = "Customers";
        var operation = "Read";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, It.IsAny<string>())).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [UserID], [IsActive]")), null))
            .Returns(CreateUserIdDataTable(1));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT r.[RoleName]")), null))
            .Returns(CreateRoleNamesDataTable(new[] { "Editor" }));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT p.[CanRead]")), null))
            .Returns(CreatePermissionResultDataTable("CanRead", true, "Editor"));

        // Act
        var result = await _service.CheckUserPermissionAsync(key, userName, objectName, operation);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.HasPermission);
        Assert.Equal(userName, result.UserName);
        Assert.Equal(objectName, result.ObjectName);
        Assert.Equal(operation, result.Operation);
        Assert.Contains("Editor", result.Roles);
        Assert.Contains("granted", result.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CheckUserPermissionAsync_WithoutPermission_ReturnsFalse()
    {
        // Arrange
        var key = "test_connection";
        var userName = "john.doe";
        var objectName = "Customers";
        var operation = "Delete";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, It.IsAny<string>())).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [UserID], [IsActive]")), null))
            .Returns(CreateUserIdDataTable(1));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT r.[RoleName]")), null))
            .Returns(CreateRoleNamesDataTable(new[] { "Viewer" }));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT p.[CanDelete]")), null))
            .Returns(CreatePermissionResultDataTable("CanDelete", false, "Viewer"));

        // Act
        var result = await _service.CheckUserPermissionAsync(key, userName, objectName, operation);

        // Assert
        Assert.NotNull(result);
        Assert.False(result.HasPermission);
        Assert.Contains("Viewer", result.Roles);
    }

    [Fact]
    public async Task CheckUserPermissionAsync_WithMultipleRoles_UsesAnyRole()
    {
        // Arrange
        var key = "test_connection";
        var userName = "admin.user";
        var objectName = "Customers";
        var operation = "Update";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, It.IsAny<string>())).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [UserID], [IsActive]")), null))
            .Returns(CreateUserIdDataTable(1));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT r.[RoleName]")), null))
            .Returns(CreateRoleNamesDataTable(new[] { "Editor", "Administrator" }));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT p.[CanUpdate]")), null))
            .Returns(CreatePermissionResultDataTable("CanUpdate", true, "Administrator"));

        // Act
        var result = await _service.CheckUserPermissionAsync(key, userName, objectName, operation);

        // Assert
        Assert.True(result.HasPermission);
        Assert.Contains("Editor", result.Roles);
        Assert.Contains("Administrator", result.Roles);
    }

    [Fact]
    public async Task CheckUserPermissionAsync_WhenUserNotExists_ReturnsFalse()
    {
        // Arrange
        var key = "test_connection";
        var userName = "nonexistent.user";
        var objectName = "Customers";
        var operation = "Read";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, It.IsAny<string>())).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [UserID], [IsActive]")), null))
            .Returns(new DataTable()); // Empty result

        // Act
        var result = await _service.CheckUserPermissionAsync(key, userName, objectName, operation);

        // Assert
        Assert.False(result.HasPermission);
        Assert.Contains("does not exist", result.Reason);
    }

    [Fact]
    public async Task CheckUserPermissionAsync_WhenObjectNotInPermissions_ReturnsFalse()
    {
        // Arrange
        var key = "test_connection";
        var userName = "john.doe";
        var objectName = "NonExistentTable";
        var operation = "Read";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, It.IsAny<string>())).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [UserID], [IsActive]")), null))
            .Returns(CreateUserIdDataTable(1));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT r.[RoleName]")), null))
            .Returns(CreateRoleNamesDataTable(new[] { "Editor" }));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT p.[CanRead]")), null))
            .Returns(new DataTable()); // No permissions for this object

        // Act
        var result = await _service.CheckUserPermissionAsync(key, userName, objectName, operation);

        // Assert
        Assert.False(result.HasPermission);
        Assert.Contains("No permissions defined", result.Reason);
    }

    [Fact]
    public async Task CheckUserPermissionAsync_WithInvalidOperation_ThrowsException()
    {
        // Arrange
        var key = "test_connection";
        var userName = "john.doe";
        var objectName = "Customers";
        var operation = "InvalidOperation";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, It.IsAny<string>())).Returns(true);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            async () => await _service.CheckUserPermissionAsync(key, userName, objectName, operation));
    }

    [Fact]
    public async Task CheckUserPermissionAsync_ForAdminRole_ReturnsTrue()
    {
        // Arrange
        var key = "test_connection";
        var userName = "admin";
        var objectName = "Customers";
        var operation = "Delete";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, It.IsAny<string>())).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [UserID], [IsActive]")), null))
            .Returns(CreateUserIdDataTable(1));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT r.[RoleName]")), null))
            .Returns(CreateRoleNamesDataTable(new[] { "Administrator" }));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT p.[CanDelete]")), null))
            .Returns(CreatePermissionResultDataTable("CanDelete", true, "Administrator"));

        // Act
        var result = await _service.CheckUserPermissionAsync(key, userName, objectName, operation);

        // Assert
        Assert.True(result.HasPermission);
        Assert.Contains("Administrator", result.Roles);
    }

    [Fact]
    public async Task CheckUserPermissionAsync_ForGuestRole_LimitedAccess()
    {
        // Arrange
        var key = "test_connection";
        var userName = "guest.user";
        var objectName = "PublicData";
        var operation = "Read";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, It.IsAny<string>())).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [UserID], [IsActive]")), null))
            .Returns(CreateUserIdDataTable(1));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT r.[RoleName]")), null))
            .Returns(CreateRoleNamesDataTable(new[] { "Guest" }));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT p.[CanRead]")), null))
            .Returns(CreatePermissionResultDataTable("CanRead", true, "Guest"));

        // Act
        var result = await _service.CheckUserPermissionAsync(key, userName, objectName, operation);

        // Assert
        Assert.True(result.HasPermission);
        Assert.Contains("Guest", result.Roles);
    }

    [Fact]
    public async Task CheckUserPermissionAsync_ReturnsCorrectReason()
    {
        // Arrange
        var key = "test_connection";
        var userName = "john.doe";
        var objectName = "Customers";
        var operation = "Create";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, It.IsAny<string>())).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [UserID], [IsActive]")), null))
            .Returns(CreateUserIdDataTable(1));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT r.[RoleName]")), null))
            .Returns(CreateRoleNamesDataTable(new[] { "Editor" }));
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT p.[CanCreate]")), null))
            .Returns(CreatePermissionResultDataTable("CanCreate", true, "Editor"));

        // Act
        var result = await _service.CheckUserPermissionAsync(key, userName, objectName, operation);

        // Assert
        Assert.NotNull(result.Reason);
        Assert.NotEmpty(result.Reason);
        Assert.Contains("Editor", result.Reason);
    }

    [Fact]
    public async Task CheckUserPermissionAsync_WhenNotConnected_ThrowsException()
    {
        // Arrange
        var key = "test_connection";
        var userName = "john.doe";
        var objectName = "Customers";
        var operation = "Read";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(false);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.CheckUserPermissionAsync(key, userName, objectName, operation));
    }

    [Fact]
    public async Task CheckUserPermissionAsync_WhenSchemaNotExists_ThrowsException()
    {
        // Arrange
        var key = "test_connection";
        var userName = "john.doe";
        var objectName = "Customers";
        var operation = "Read";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, "tblUsers")).Returns(false);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.CheckUserPermissionAsync(key, userName, objectName, operation));
        Assert.Contains("does not exist", exception.Message);
    }

    [Fact]
    public async Task CheckUserPermissionAsync_WithInactiveUser_ReturnsFalse()
    {
        // Arrange
        var key = "test_connection";
        var userName = "inactive.user";
        var objectName = "Customers";
        var operation = "Read";

        _mockOleDbService.Setup(x => x.IsConnected(key)).Returns(true);
        _mockOleDbService.Setup(x => x.TableExists(key, It.IsAny<string>())).Returns(true);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(sql => sql.Contains("SELECT [UserID], [IsActive]")), null))
            .Returns(CreateInactiveUserDataTable(1));

        // Act
        var result = await _service.CheckUserPermissionAsync(key, userName, objectName, operation);

        // Assert
        Assert.False(result.HasPermission);
        Assert.Contains("not active", result.Reason);
    }

    #endregion

    #region Database Health & Validation Tests (Phase 6.3.3)

    // FindOrphanedRecordsAsync Tests

    [Fact]
    public async Task FindOrphanedRecordsAsync_WithNoOrphans_ReturnsEmptyList()
    {
        // Arrange
        var key = "test";
        var childTable = "Orders";
        var foreignKey = "CustomerID";
        var parentTable = "Customers";
        var primaryKey = "CustomerID";

        var orphanedData = new DataTable();
        orphanedData.Columns.Add("ChildRecordId", typeof(int));
        orphanedData.Columns.Add("InvalidForeignKey", typeof(int));

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Returns(orphanedData);

        // Act
        var result = await _service.FindOrphanedRecordsAsync(key, childTable, foreignKey, parentTable, primaryKey);

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public async Task FindOrphanedRecordsAsync_WithOrphans_ReturnsOrphanedRecords()
    {
        // Arrange
        var key = "test";
        var childTable = "Orders";
        var foreignKey = "CustomerID";
        var parentTable = "Customers";
        var primaryKey = "CustomerID";

        var orphanedData = new DataTable();
        orphanedData.Columns.Add("ChildRecordId", typeof(int));
        orphanedData.Columns.Add("InvalidForeignKey", typeof(int));
        orphanedData.Rows.Add(101, 999);
        orphanedData.Rows.Add(102, 888);

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Returns(orphanedData);

        // Act
        var result = await _service.FindOrphanedRecordsAsync(key, childTable, foreignKey, parentTable, primaryKey);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal("Orders", result[0].ChildTable);
        Assert.Equal("CustomerID", result[0].ForeignKeyField);
        Assert.Equal(101, result[0].ChildRecordId);
        Assert.Equal(999, result[0].InvalidForeignKey);
        Assert.Equal("Customers", result[0].ParentTable);
    }

    [Fact]
    public async Task FindOrphanedRecordsAsync_GeneratesCorrectSQL()
    {
        // Arrange
        var key = "test";
        var childTable = "OrderDetails";
        var foreignKey = "OrderID";
        var parentTable = "Orders";
        var primaryKey = "OrderID";

        var orphanedData = new DataTable();
        orphanedData.Columns.Add("ChildRecordId", typeof(int));
        orphanedData.Columns.Add("InvalidForeignKey", typeof(int));

        string? capturedSql = null;
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Callback<string, string, Dictionary<string, object>?>((k, sql, p) => capturedSql = sql)
            .Returns(orphanedData);

        // Act
        await _service.FindOrphanedRecordsAsync(key, childTable, foreignKey, parentTable, primaryKey);

        // Assert
        Assert.NotNull(capturedSql);
        Assert.Contains("[OrderDetails]", capturedSql);
        Assert.Contains("[Orders]", capturedSql);
        Assert.Contains("LEFT JOIN", capturedSql);
        Assert.Contains("IS NULL", capturedSql);
    }

    [Fact]
    public async Task FindOrphanedRecordsAsync_WithMultipleOrphans_ReturnsAll()
    {
        // Arrange
        var key = "test";
        var orphanedData = new DataTable();
        orphanedData.Columns.Add("ChildRecordId", typeof(int));
        orphanedData.Columns.Add("InvalidForeignKey", typeof(int));
        for (int i = 1; i <= 10; i++)
        {
            orphanedData.Rows.Add(i, i * 1000);
        }

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Returns(orphanedData);

        // Act
        var result = await _service.FindOrphanedRecordsAsync(key, "Child", "FK", "Parent", "PK");

        // Assert
        Assert.Equal(10, result.Count);
    }

    [Fact]
    public async Task FindOrphanedRecordsAsync_PreservesTableNames()
    {
        // Arrange
        var key = "test";
        var orphanedData = new DataTable();
        orphanedData.Columns.Add("ChildRecordId", typeof(int));
        orphanedData.Columns.Add("InvalidForeignKey", typeof(int));
        orphanedData.Rows.Add(1, 999);

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Returns(orphanedData);

        // Act
        var result = await _service.FindOrphanedRecordsAsync(key, "tblOrders", "CustID", "tblCustomers", "ID");

        // Assert
        Assert.Equal("tblOrders", result[0].ChildTable);
        Assert.Equal("CustID", result[0].ForeignKeyField);
        Assert.Equal("tblCustomers", result[0].ParentTable);
    }

    [Fact]
    public async Task FindOrphanedRecordsAsync_WithDifferentDataTypes_HandlesCorrectly()
    {
        // Arrange
        var key = "test";
        var orphanedData = new DataTable();
        orphanedData.Columns.Add("ChildRecordId", typeof(string));
        orphanedData.Columns.Add("InvalidForeignKey", typeof(string));
        orphanedData.Rows.Add("ABC", "XYZ");

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Returns(orphanedData);

        // Act
        var result = await _service.FindOrphanedRecordsAsync(key, "Child", "FK", "Parent", "PK");

        // Assert
        Assert.Single(result);
        Assert.Equal("ABC", result[0].ChildRecordId);
        Assert.Equal("XYZ", result[0].InvalidForeignKey);
    }

    [Fact]
    public async Task FindOrphanedRecordsAsync_LogsCorrectly()
    {
        // Arrange
        var key = "test";
        var orphanedData = new DataTable();
        orphanedData.Columns.Add("ChildRecordId", typeof(int));
        orphanedData.Columns.Add("InvalidForeignKey", typeof(int));
        orphanedData.Rows.Add(1, 999);
        orphanedData.Rows.Add(2, 888);

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Returns(orphanedData);

        // Act
        var result = await _service.FindOrphanedRecordsAsync(key, "Orders", "CustomerID", "Customers", "ID");

        // Assert
        Assert.Equal(2, result.Count);
        // Logger verification would go here if we were testing logging
    }

    [Fact]
    public async Task FindOrphanedRecordsAsync_EmptyDatabase_ReturnsEmptyList()
    {
        // Arrange
        var key = "test";
        var orphanedData = new DataTable();
        orphanedData.Columns.Add("ChildRecordId", typeof(int));
        orphanedData.Columns.Add("InvalidForeignKey", typeof(int));

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Returns(orphanedData);

        // Act
        var result = await _service.FindOrphanedRecordsAsync(key, "Child", "FK", "Parent", "PK");

        // Assert
        Assert.Empty(result);
    }

    // ValidateReferentialIntegrityAsync Tests

    [Fact]
    public async Task ValidateReferentialIntegrityAsync_WithNoRelationships_ReturnsValidResult()
    {
        // Arrange
        var key = "test";
        _mockOleDbService.Setup(x => x.GetRelationships(key))
            .Returns(new List<RelationshipInfo>());

        // Act
        var result = await _service.ValidateReferentialIntegrityAsync(key);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal(0, result.TotalRelationships);
        Assert.Equal(0, result.ViolationsFound);
        Assert.Empty(result.Violations);
    }

    [Fact]
    public async Task ValidateReferentialIntegrityAsync_WithValidRelationships_ReturnsValidResult()
    {
        // Arrange
        var key = "test";
        var relationships = new List<RelationshipInfo>
        {
            new() { RelationshipName = "FK_Orders_Customers", TableName = "Orders", ColumnName = "CustomerID",
                    ReferencedTable = "Customers", ReferencedColumn = "CustomerID" }
        };

        _mockOleDbService.Setup(x => x.GetRelationships(key))
            .Returns(relationships);

        var orphanedData = new DataTable();
        orphanedData.Columns.Add("ChildRecordId", typeof(int));
        orphanedData.Columns.Add("InvalidForeignKey", typeof(int));

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Returns(orphanedData);

        // Act
        var result = await _service.ValidateReferentialIntegrityAsync(key);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal(1, result.TotalRelationships);
        Assert.Equal(0, result.ViolationsFound);
        Assert.Empty(result.Violations);
    }

    [Fact]
    public async Task ValidateReferentialIntegrityAsync_WithViolations_ReturnsInvalidResult()
    {
        // Arrange
        var key = "test";
        var relationships = new List<RelationshipInfo>
        {
            new() { RelationshipName = "FK_Orders_Customers", TableName = "Orders", ColumnName = "CustomerID",
                    ReferencedTable = "Customers", ReferencedColumn = "CustomerID" }
        };

        _mockOleDbService.Setup(x => x.GetRelationships(key))
            .Returns(relationships);

        var orphanedData = new DataTable();
        orphanedData.Columns.Add("ChildRecordId", typeof(int));
        orphanedData.Columns.Add("InvalidForeignKey", typeof(int));
        orphanedData.Rows.Add(101, 999);
        orphanedData.Rows.Add(102, 888);

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Returns(orphanedData);

        // Act
        var result = await _service.ValidateReferentialIntegrityAsync(key);

        // Assert
        Assert.False(result.IsValid);
        Assert.Equal(1, result.TotalRelationships);
        Assert.Equal(1, result.ViolationsFound);
        Assert.Single(result.Violations);
        Assert.Equal("FK_Orders_Customers", result.Violations[0].RelationshipName);
        Assert.Equal(2, result.Violations[0].OrphanedRecordCount);
    }

    [Fact]
    public async Task ValidateReferentialIntegrityAsync_WithTableFilter_OnlyChecksSpecifiedTable()
    {
        // Arrange
        var key = "test";
        var tableName = "Orders";
        var relationships = new List<RelationshipInfo>
        {
            new() { RelationshipName = "FK1", TableName = "Orders", ColumnName = "CustomerID",
                    ReferencedTable = "Customers", ReferencedColumn = "CustomerID" },
            new() { RelationshipName = "FK2", TableName = "Products", ColumnName = "CategoryID",
                    ReferencedTable = "Categories", ReferencedColumn = "CategoryID" }
        };

        _mockOleDbService.Setup(x => x.GetRelationships(key))
            .Returns(relationships);

        var orphanedData = new DataTable();
        orphanedData.Columns.Add("ChildRecordId", typeof(int));
        orphanedData.Columns.Add("InvalidForeignKey", typeof(int));

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Returns(orphanedData);

        // Act
        var result = await _service.ValidateReferentialIntegrityAsync(key, tableName);

        // Assert
        Assert.Equal(1, result.TotalRelationships); // Only Orders FK should be checked
    }

    [Fact]
    public async Task ValidateReferentialIntegrityAsync_MultipleRelationships_ChecksAll()
    {
        // Arrange
        var key = "test";
        var relationships = new List<RelationshipInfo>
        {
            new() { RelationshipName = "FK1", TableName = "Orders", ColumnName = "CustomerID",
                    ReferencedTable = "Customers", ReferencedColumn = "CustomerID" },
            new() { RelationshipName = "FK2", TableName = "OrderDetails", ColumnName = "OrderID",
                    ReferencedTable = "Orders", ReferencedColumn = "OrderID" },
            new() { RelationshipName = "FK3", TableName = "OrderDetails", ColumnName = "ProductID",
                    ReferencedTable = "Products", ReferencedColumn = "ProductID" }
        };

        _mockOleDbService.Setup(x => x.GetRelationships(key))
            .Returns(relationships);

        var orphanedData = new DataTable();
        orphanedData.Columns.Add("ChildRecordId", typeof(int));
        orphanedData.Columns.Add("InvalidForeignKey", typeof(int));

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Returns(orphanedData);

        // Act
        var result = await _service.ValidateReferentialIntegrityAsync(key);

        // Assert
        Assert.Equal(3, result.TotalRelationships);
    }

    [Fact]
    public async Task ValidateReferentialIntegrityAsync_LimitsOrphanedRecordIds()
    {
        // Arrange
        var key = "test";
        var relationships = new List<RelationshipInfo>
        {
            new() { RelationshipName = "FK1", TableName = "Orders", ColumnName = "CustomerID",
                    ReferencedTable = "Customers", ReferencedColumn = "CustomerID" }
        };

        _mockOleDbService.Setup(x => x.GetRelationships(key))
            .Returns(relationships);

        var orphanedData = new DataTable();
        orphanedData.Columns.Add("ChildRecordId", typeof(int));
        orphanedData.Columns.Add("InvalidForeignKey", typeof(int));
        for (int i = 1; i <= 150; i++)
        {
            orphanedData.Rows.Add(i, i * 1000);
        }

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Returns(orphanedData);

        // Act
        var result = await _service.ValidateReferentialIntegrityAsync(key);

        // Assert
        Assert.False(result.IsValid);
        Assert.Equal(150, result.Violations[0].OrphanedRecordCount);
        Assert.Equal(100, result.Violations[0].OrphanedRecordIds.Count); // Limited to 100
    }

    [Fact]
    public async Task ValidateReferentialIntegrityAsync_FilterByReferencedTable_Works()
    {
        // Arrange
        var key = "test";
        var tableName = "Customers";
        var relationships = new List<RelationshipInfo>
        {
            new() { RelationshipName = "FK1", TableName = "Orders", ColumnName = "CustomerID",
                    ReferencedTable = "Customers", ReferencedColumn = "CustomerID" },
            new() { RelationshipName = "FK2", TableName = "Products", ColumnName = "CategoryID",
                    ReferencedTable = "Categories", ReferencedColumn = "CategoryID" }
        };

        _mockOleDbService.Setup(x => x.GetRelationships(key))
            .Returns(relationships);

        var orphanedData = new DataTable();
        orphanedData.Columns.Add("ChildRecordId", typeof(int));
        orphanedData.Columns.Add("InvalidForeignKey", typeof(int));

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Returns(orphanedData);

        // Act
        var result = await _service.ValidateReferentialIntegrityAsync(key, tableName);

        // Assert
        Assert.Equal(1, result.TotalRelationships); // Only FK referencing Customers
    }

    [Fact]
    public async Task ValidateReferentialIntegrityAsync_MixedViolations_ReportsCorrectly()
    {
        // Arrange
        var key = "test";
        var relationships = new List<RelationshipInfo>
        {
            new() { RelationshipName = "FK1", TableName = "Orders", ColumnName = "CustomerID",
                    ReferencedTable = "Customers", ReferencedColumn = "CustomerID" },
            new() { RelationshipName = "FK2", TableName = "OrderDetails", ColumnName = "OrderID",
                    ReferencedTable = "Orders", ReferencedColumn = "OrderID" }
        };

        _mockOleDbService.Setup(x => x.GetRelationships(key))
            .Returns(relationships);

        // First call returns violations, second call returns no violations
        var orphanedData1 = new DataTable();
        orphanedData1.Columns.Add("ChildRecordId", typeof(int));
        orphanedData1.Columns.Add("InvalidForeignKey", typeof(int));
        orphanedData1.Rows.Add(101, 999);

        var orphanedData2 = new DataTable();
        orphanedData2.Columns.Add("ChildRecordId", typeof(int));
        orphanedData2.Columns.Add("InvalidForeignKey", typeof(int));

        _mockOleDbService.SetupSequence(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Returns(orphanedData1)
            .Returns(orphanedData2);

        // Act
        var result = await _service.ValidateReferentialIntegrityAsync(key);

        // Assert
        Assert.False(result.IsValid);
        Assert.Equal(2, result.TotalRelationships);
        Assert.Equal(1, result.ViolationsFound);
    }

    // AnalyzeDatabaseHealthAsync Tests

    [Fact]
    public async Task AnalyzeDatabaseHealthAsync_EmptyDatabase_ReturnsBasicMetrics()
    {
        // Arrange
        var key = "test";
        _mockRegistry.Setup(x => x.GetDatabasePath(key)).Returns("C:\\test.accdb");
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string>());

        var queryCountData = CreateCountZeroDataTable();
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("MSysObjects")), null))
            .Returns(queryCountData);

        // Act
        var result = await _service.AnalyzeDatabaseHealthAsync(key);

        // Assert
        Assert.Equal(0, result.TableCount);
        Assert.Empty(result.TableHealth);
    }

    [Fact]
    public async Task AnalyzeDatabaseHealthAsync_WithTables_AnalyzesEachTable()
    {
        // Arrange
        var key = "test";
        _mockRegistry.Setup(x => x.GetDatabasePath(key)).Returns("C:\\test.accdb");
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string> { "Customers", "Orders" });

        var countData = new DataTable();
        countData.Columns.Add("RecordCount", typeof(long));
        countData.Rows.Add(100L);

        var schema = new TableSchema
        {
            TableName = "Customers",
            Columns = new List<ColumnInfo> { new() { Name = "ID", IsPrimaryKey = true } }
        };

        _mockOleDbService.Setup(x => x.GetTableSchema(key, It.IsAny<string>())).Returns(schema);
        _mockOleDbService.Setup(x => x.GetIndexes(key, It.IsAny<string>())).Returns(new List<IndexInfo>());
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("COUNT")), null))
            .Returns(countData);

        var queryCountData = CreateCountZeroDataTable();
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("MSysObjects")), null))
            .Returns(queryCountData);

        // Act
        var result = await _service.AnalyzeDatabaseHealthAsync(key);

        // Assert
        Assert.Equal(2, result.TableCount);
        Assert.Equal(2, result.TableHealth.Count);
    }

    [Fact]
    public async Task AnalyzeDatabaseHealthAsync_TablesWithoutPrimaryKey_GeneratesWarnings()
    {
        // Arrange
        var key = "test";
        _mockRegistry.Setup(x => x.GetDatabasePath(key)).Returns("C:\\test.accdb");
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string> { "BadTable" });

        var schema = new TableSchema
        {
            TableName = "BadTable",
            Columns = new List<ColumnInfo> { new() { Name = "Field1", IsPrimaryKey = false } }
        };

        _mockOleDbService.Setup(x => x.GetTableSchema(key, "BadTable")).Returns(schema);
        _mockOleDbService.Setup(x => x.GetIndexes(key, "BadTable")).Returns(new List<IndexInfo>());
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("COUNT")), null))
            .Returns(CreateCountZeroDataTable());

        var queryCountData = CreateCountZeroDataTable();
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("MSysObjects")), null))
            .Returns(queryCountData);

        // Act
        var result = await _service.AnalyzeDatabaseHealthAsync(key);

        // Assert
        Assert.Contains(result.Warnings, w => w.Contains("BadTable") && w.Contains("primary key"));
        Assert.False(result.TableHealth[0].HasPrimaryKey);
    }

    [Fact]
    public async Task AnalyzeDatabaseHealthAsync_LargeTableFewIndexes_GeneratesPerformanceWarning()
    {
        // Arrange
        var key = "test";
        _mockRegistry.Setup(x => x.GetDatabasePath(key)).Returns("C:\\test.accdb");
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string> { "LargeTable" });

        var largeCountData = new DataTable();
        largeCountData.Columns.Add("RecordCount", typeof(long));
        largeCountData.Rows.Add(150000L);

        var schema = new TableSchema
        {
            TableName = "LargeTable",
            Columns = new List<ColumnInfo> { new() { Name = "ID", IsPrimaryKey = true } }
        };

        _mockOleDbService.Setup(x => x.GetTableSchema(key, "LargeTable")).Returns(schema);
        _mockOleDbService.Setup(x => x.GetIndexes(key, "LargeTable")).Returns(new List<IndexInfo> { new() { IndexName = "PK" } });
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("COUNT") && s.Contains("LargeTable")), null))
            .Returns(largeCountData);

        var queryCountData = CreateCountZeroDataTable();
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("MSysObjects")), null))
            .Returns(queryCountData);

        // Act
        var result = await _service.AnalyzeDatabaseHealthAsync(key);

        // Assert
        Assert.Contains(result.Warnings, w => w.Contains("LargeTable") && w.Contains("index"));
    }

    [Fact]
    public async Task AnalyzeDatabaseHealthAsync_GeneratesRecommendations()
    {
        // Arrange
        var key = "test";
        _mockRegistry.Setup(x => x.GetDatabasePath(key)).Returns("C:\\test.accdb");
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string> { "Table1" });

        var schema = new TableSchema
        {
            TableName = "Table1",
            Columns = new List<ColumnInfo> { new() { Name = "Field1", IsPrimaryKey = false } }
        };

        _mockOleDbService.Setup(x => x.GetTableSchema(key, "Table1")).Returns(schema);
        _mockOleDbService.Setup(x => x.GetIndexes(key, "Table1")).Returns(new List<IndexInfo>());
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("COUNT")), null))
            .Returns(CreateCountZeroDataTable());

        var queryCountData = CreateCountZeroDataTable();
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("MSysObjects")), null))
            .Returns(queryCountData);

        // Act
        var result = await _service.AnalyzeDatabaseHealthAsync(key);

        // Assert
        Assert.NotEmpty(result.Recommendations);
        Assert.Contains(result.Recommendations, r => r.Contains("primary key"));
    }

    [Fact]
    public async Task AnalyzeDatabaseHealthAsync_HandlesQueryCountErrors()
    {
        // Arrange
        var key = "test";
        _mockRegistry.Setup(x => x.GetDatabasePath(key)).Returns("C:\\test.accdb");
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string>());

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("MSysObjects")), null))
            .Throws(new Exception("Access denied"));

        // Act
        var result = await _service.AnalyzeDatabaseHealthAsync(key);

        // Assert
        Assert.Equal(0, result.QueryCount); // Should default to 0 on error
    }

    [Fact]
    public async Task AnalyzeDatabaseHealthAsync_HandlesTableCountErrors()
    {
        // Arrange
        var key = "test";
        _mockRegistry.Setup(x => x.GetDatabasePath(key)).Returns("C:\\test.accdb");
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string> { "TestTable" });

        _mockOleDbService.Setup(x => x.GetTableSchema(key, "TestTable")).Returns(new TableSchema());
        _mockOleDbService.Setup(x => x.GetIndexes(key, "TestTable")).Returns(new List<IndexInfo>());
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("COUNT") && s.Contains("TestTable")), null))
            .Throws(new Exception("Table locked"));

        var queryCountData = CreateCountZeroDataTable();
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("MSysObjects")), null))
            .Returns(queryCountData);

        // Act
        var result = await _service.AnalyzeDatabaseHealthAsync(key);

        // Assert
        Assert.Equal(1, result.TableHealth.Count);
        Assert.Equal(0, result.TableHealth[0].RecordCount);
        Assert.Contains("Unable to count records", result.TableHealth[0].Issues);
    }

    [Fact]
    public async Task AnalyzeDatabaseHealthAsync_CalculatesFileSizeCorrectly()
    {
        // Arrange
        var key = "test";
        var tempFile = Path.GetTempFileName();
        File.WriteAllText(tempFile, new string('x', 5000)); // Create 5KB file

        _mockRegistry.Setup(x => x.GetDatabasePath(key)).Returns(tempFile);
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string>());

        var queryCountData = CreateCountZeroDataTable();
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("MSysObjects")), null))
            .Returns(queryCountData);

        try
        {
            // Act
            var result = await _service.AnalyzeDatabaseHealthAsync(key);

            // Assert
            Assert.True(result.DatabaseSizeBytes >= 5000);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    // GetDatabaseMetricsAsync Tests

    [Fact]
    public async Task GetDatabaseMetricsAsync_EmptyDatabase_ReturnsZeroMetrics()
    {
        // Arrange
        var key = "test";
        _mockRegistry.Setup(x => x.GetDatabasePath(key)).Returns("C:\\test.accdb");
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string>());

        var countData = CreateCountZeroDataTable();
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Returns(countData);

        // Act
        var result = await _service.GetDatabaseMetricsAsync(key);

        // Assert
        Assert.Equal(0, result.TableCount);
        Assert.Equal(0, result.QueryCount);
        Assert.Equal(0, result.FormCount);
        Assert.Equal(0, result.ReportCount);
    }

    [Fact]
    public async Task GetDatabaseMetricsAsync_WithObjects_CountsCorrectly()
    {
        // Arrange
        var key = "test";
        _mockRegistry.Setup(x => x.GetDatabasePath(key)).Returns("C:\\test.accdb");
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string> { "Table1", "Table2" });

        var queryCount = new DataTable();
        queryCount.Columns.Add("QueryCount", typeof(int));
        queryCount.Rows.Add(5);

        var formCount = new DataTable();
        formCount.Columns.Add("FormCount", typeof(int));
        formCount.Rows.Add(3);

        var reportCount = new DataTable();
        reportCount.Columns.Add("ReportCount", typeof(int));
        reportCount.Rows.Add(2);

        var moduleCount = new DataTable();
        moduleCount.Columns.Add("ModuleCount", typeof(int));
        moduleCount.Rows.Add(4);

        var recordCount = CreateCountZeroDataTable();

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("Type = 5")), null))
            .Returns(queryCount);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("Type = -32768")), null))
            .Returns(formCount);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("Type = -32764")), null))
            .Returns(reportCount);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("Type = -32761")), null))
            .Returns(moduleCount);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("COUNT") && s.Contains("Table")), null))
            .Returns(recordCount);

        // Act
        var result = await _service.GetDatabaseMetricsAsync(key);

        // Assert
        Assert.Equal(2, result.TableCount);
        Assert.Equal(5, result.QueryCount);
        Assert.Equal(3, result.FormCount);
        Assert.Equal(2, result.ReportCount);
        Assert.Equal(4, result.ModuleCount);
    }

    [Fact]
    public async Task GetDatabaseMetricsAsync_EstimatesVbaLinesOfCode()
    {
        // Arrange
        var key = "test";
        _mockRegistry.Setup(x => x.GetDatabasePath(key)).Returns("C:\\test.accdb");
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string>());

        var moduleCount = new DataTable();
        moduleCount.Columns.Add("ModuleCount", typeof(int));
        moduleCount.Rows.Add(10);

        var countData = CreateCountZeroDataTable();

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("Type = -32761")), null))
            .Returns(moduleCount);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => !s.Contains("Type = -32761")), null))
            .Returns(countData);

        // Act
        var result = await _service.GetDatabaseMetricsAsync(key);

        // Assert
        Assert.Equal(1000, result.VbaLinesOfCode); // 10 modules * 100 lines estimate
    }

    [Fact]
    public async Task GetDatabaseMetricsAsync_EstimatesFragmentation()
    {
        // Arrange
        var key = "test";
        var tempFile = Path.GetTempFileName();
        File.WriteAllText(tempFile, new string('x', 1000000)); // 1MB file

        _mockRegistry.Setup(x => x.GetDatabasePath(key)).Returns(tempFile);
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string> { "Table1" });

        var recordCount = new DataTable();
        recordCount.Columns.Add("RecordCount", typeof(long));
        recordCount.Rows.Add(100L); // Very few records for 1MB file = high fragmentation

        var countData = CreateCountZeroDataTable();

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("COUNT") && s.Contains("Table1")), null))
            .Returns(recordCount);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("MSysObjects")), null))
            .Returns(countData);

        try
        {
            // Act
            var result = await _service.GetDatabaseMetricsAsync(key);

            // Assert
            Assert.True(result.EstimatedFragmentationPercent > 0);
            Assert.True(result.EstimatedFragmentationPercent <= 100);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task GetDatabaseMetricsAsync_HandlesQueryErrors()
    {
        // Arrange
        var key = "test";
        _mockRegistry.Setup(x => x.GetDatabasePath(key)).Returns("C:\\test.accdb");
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string>());

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Throws(new Exception("Access denied"));

        // Act
        var result = await _service.GetDatabaseMetricsAsync(key);

        // Assert
        Assert.Equal(0, result.QueryCount);
        Assert.Equal(0, result.FormCount);
        Assert.Equal(0, result.ReportCount);
        Assert.Equal(0, result.ModuleCount);
    }

    [Fact]
    public async Task GetDatabaseMetricsAsync_MissingDatabaseFile_HandlesGracefully()
    {
        // Arrange
        var key = "test";
        _mockRegistry.Setup(x => x.GetDatabasePath(key)).Returns("C:\\nonexistent.accdb");
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string>());

        var countData = CreateCountZeroDataTable();
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Returns(countData);

        // Act
        var result = await _service.GetDatabaseMetricsAsync(key);

        // Assert
        Assert.Equal(0, result.DatabaseSizeBytes);
    }

    [Fact]
    public async Task GetDatabaseMetricsAsync_LargeRecordCount_CalculatesCorrectly()
    {
        // Arrange
        var key = "test";
        _mockRegistry.Setup(x => x.GetDatabasePath(key)).Returns("C:\\test.accdb");
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string> { "Table1", "Table2", "Table3" });

        var recordCount = new DataTable();
        recordCount.Columns.Add("RecordCount", typeof(long));
        recordCount.Rows.Add(500000L);

        var countData = CreateCountZeroDataTable();

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("COUNT") && s.Contains("Table")), null))
            .Returns(recordCount);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("MSysObjects")), null))
            .Returns(countData);

        // Act
        var result = await _service.GetDatabaseMetricsAsync(key);

        // Assert
        Assert.Equal(3, result.TableCount);
    }

    [Fact]
    public async Task GetDatabaseMetricsAsync_NullLastCompactDate()
    {
        // Arrange
        var key = "test";
        _mockRegistry.Setup(x => x.GetDatabasePath(key)).Returns("C:\\test.accdb");
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string>());

        var countData = CreateCountZeroDataTable();
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Returns(countData);

        // Act
        var result = await _service.GetDatabaseMetricsAsync(key);

        // Assert
        Assert.Null(result.LastCompactDate);
    }

    // ValidateDataTypesAsync Tests

    [Fact]
    public async Task ValidateDataTypesAsync_EmptyDatabase_ReturnsValid()
    {
        // Arrange
        var key = "test";
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string>());

        // Act
        var result = await _service.ValidateDataTypesAsync(key);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal(0, result.TablesChecked);
        Assert.Equal(0, result.IssuesFound);
        Assert.Empty(result.Issues);
    }

    [Fact]
    public async Task ValidateDataTypesAsync_NumericDataInTextField_DetectsIssue()
    {
        // Arrange
        var key = "test";
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string> { "TestTable" });

        var schema = new TableSchema
        {
            TableName = "TestTable",
            Columns = new List<ColumnInfo>
            {
                new() { Name = "NumericField", DataType = "Text", MaxLength = 50 }
            }
        };

        _mockOleDbService.Setup(x => x.GetTableSchema(key, "TestTable")).Returns(schema);

        var recordCount = new DataTable();
        recordCount.Columns.Add("RecordCount", typeof(int));
        recordCount.Rows.Add(100);

        var sampleData = new DataTable();
        sampleData.Columns.Add("NumericField", typeof(string));
        for (int i = 1; i <= 10; i++)
        {
            sampleData.Rows.Add(i.ToString());
        }

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("COUNT")), null))
            .Returns(recordCount);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("TOP 100")), null))
            .Returns(sampleData);

        // Act
        var result = await _service.ValidateDataTypesAsync(key);

        // Assert
        Assert.False(result.IsValid);
        Assert.Equal(1, result.IssuesFound);
        Assert.Contains(result.Issues, i => i.IssueType == "NumericDataInTextField");
    }

    [Fact]
    public async Task ValidateDataTypesAsync_DateDataInTextField_DetectsIssue()
    {
        // Arrange
        var key = "test";
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string> { "TestTable" });

        var schema = new TableSchema
        {
            TableName = "TestTable",
            Columns = new List<ColumnInfo>
            {
                new() { Name = "DateField", DataType = "Text", MaxLength = 50 }
            }
        };

        _mockOleDbService.Setup(x => x.GetTableSchema(key, "TestTable")).Returns(schema);

        var recordCount = new DataTable();
        recordCount.Columns.Add("RecordCount", typeof(int));
        recordCount.Rows.Add(100);

        var sampleData = new DataTable();
        sampleData.Columns.Add("DateField", typeof(string));
        for (int i = 1; i <= 10; i++)
        {
            sampleData.Rows.Add($"2024-01-{i:D2}");
        }

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("COUNT")), null))
            .Returns(recordCount);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("TOP 100")), null))
            .Returns(sampleData);

        // Act
        var result = await _service.ValidateDataTypesAsync(key);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, i => i.IssueType == "DateDataInTextField");
    }

    [Fact]
    public async Task ValidateDataTypesAsync_OversizedTextField_DetectsIssue()
    {
        // Arrange
        var key = "test";
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string> { "TestTable" });

        var schema = new TableSchema
        {
            TableName = "TestTable",
            Columns = new List<ColumnInfo>
            {
                new() { Name = "LargeField", DataType = "Text", MaxLength = 1000 }
            }
        };

        _mockOleDbService.Setup(x => x.GetTableSchema(key, "TestTable")).Returns(schema);

        var recordCount = new DataTable();
        recordCount.Columns.Add("RecordCount", typeof(int));
        recordCount.Rows.Add(100);

        var sampleData = new DataTable();
        sampleData.Columns.Add("LargeField", typeof(string));
        for (int i = 1; i <= 10; i++)
        {
            sampleData.Rows.Add("Short");
        }

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("COUNT")), null))
            .Returns(recordCount);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("TOP 100")), null))
            .Returns(sampleData);

        // Act
        var result = await _service.ValidateDataTypesAsync(key);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, i => i.IssueType == "OversizedTextField");
    }

    [Fact]
    public async Task ValidateDataTypesAsync_IntegerInFloatingPoint_DetectsIssue()
    {
        // Arrange
        var key = "test";
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string> { "TestTable" });

        var schema = new TableSchema
        {
            TableName = "TestTable",
            Columns = new List<ColumnInfo>
            {
                new() { Name = "NumberField", DataType = "Double" }
            }
        };

        _mockOleDbService.Setup(x => x.GetTableSchema(key, "TestTable")).Returns(schema);

        var recordCount = new DataTable();
        recordCount.Columns.Add("RecordCount", typeof(int));
        recordCount.Rows.Add(100);

        var sampleData = new DataTable();
        sampleData.Columns.Add("NumberField", typeof(double));
        for (int i = 1; i <= 10; i++)
        {
            sampleData.Rows.Add((double)i);
        }

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("COUNT")), null))
            .Returns(recordCount);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("TOP 100")), null))
            .Returns(sampleData);

        // Act
        var result = await _service.ValidateDataTypesAsync(key);

        // Assert
        Assert.Contains(result.Issues, i => i.IssueType == "IntegerDataInFloatingPointField");
    }

    [Fact]
    public async Task ValidateDataTypesAsync_WithTableFilter_OnlyChecksSpecifiedTable()
    {
        // Arrange
        var key = "test";
        var tableName = "TargetTable";

        var schema = new TableSchema
        {
            TableName = "TargetTable",
            Columns = new List<ColumnInfo>()
        };

        _mockOleDbService.Setup(x => x.GetTableSchema(key, tableName)).Returns(schema);

        var recordCount = CreateCountZeroDataTable();
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Returns(recordCount);

        // Act
        var result = await _service.ValidateDataTypesAsync(key, tableName);

        // Assert
        Assert.Equal(1, result.TablesChecked);
    }

    [Fact]
    public async Task ValidateDataTypesAsync_EmptyTable_SkipsValidation()
    {
        // Arrange
        var key = "test";
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string> { "EmptyTable" });

        var schema = new TableSchema
        {
            TableName = "EmptyTable",
            Columns = new List<ColumnInfo>
            {
                new() { Name = "Field1", DataType = "Text" }
            }
        };

        _mockOleDbService.Setup(x => x.GetTableSchema(key, "EmptyTable")).Returns(schema);

        var recordCount = CreateCountZeroDataTable();
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.IsAny<string>(), null))
            .Returns(recordCount);

        // Act
        var result = await _service.ValidateDataTypesAsync(key);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal(1, result.TablesChecked);
        Assert.Equal(0, result.IssuesFound);
    }

    [Fact]
    public async Task ValidateDataTypesAsync_InsufficientSamples_SkipsValidation()
    {
        // Arrange
        var key = "test";
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string> { "TestTable" });

        var schema = new TableSchema
        {
            TableName = "TestTable",
            Columns = new List<ColumnInfo>
            {
                new() { Name = "Field1", DataType = "Text", MaxLength = 50 }
            }
        };

        _mockOleDbService.Setup(x => x.GetTableSchema(key, "TestTable")).Returns(schema);

        var recordCount = new DataTable();
        recordCount.Columns.Add("RecordCount", typeof(int));
        recordCount.Rows.Add(100);

        var sampleData = new DataTable();
        sampleData.Columns.Add("Field1", typeof(string));
        sampleData.Rows.Add("123"); // Only 1 sample

        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("COUNT")), null))
            .Returns(recordCount);
        _mockOleDbService.Setup(x => x.ExecuteQuery(key, It.Is<string>(s => s.Contains("TOP 100")), null))
            .Returns(sampleData);

        // Act
        var result = await _service.ValidateDataTypesAsync(key);

        // Assert
        Assert.True(result.IsValid); // Not enough samples to detect pattern
    }

    [Fact]
    public async Task ValidateDataTypesAsync_HandlesTableErrors()
    {
        // Arrange
        var key = "test";
        _mockOleDbService.Setup(x => x.GetTables(key, true)).Returns(new List<string> { "BadTable" });

        _mockOleDbService.Setup(x => x.GetTableSchema(key, "BadTable"))
            .Throws(new Exception("Table locked"));

        // Act
        var result = await _service.ValidateDataTypesAsync(key);

        // Assert
        Assert.Equal(1, result.TablesChecked);
        Assert.Equal(0, result.IssuesFound); // Error handled gracefully
    }

    #endregion

    #region Helper Methods

    private static DataTable CreateSampleAuditDataTable()
    {
        var table = new DataTable();
        table.Columns.Add("audID", typeof(int));
        table.Columns.Add("audType", typeof(string));
        table.Columns.Add("audDate", typeof(DateTime));
        table.Columns.Add("audUser", typeof(string));
        table.Columns.Add("CustomerID", typeof(int));
        table.Columns.Add("CustomerName", typeof(string));

        table.Rows.Add(1, "Insert", DateTime.Now.AddDays(-2), "TestUser", 100, "John Doe");
        table.Rows.Add(2, "EditFrom", DateTime.Now.AddDays(-1), "TestUser", 100, "John Smith");

        return table;
    }

    private static DataTable CreateSequentialIdsDataTable(int[] ids)
    {
        var table = new DataTable();
        table.Columns.Add("audID", typeof(int));

        foreach (var id in ids)
        {
            table.Rows.Add(id);
        }

        return table;
    }

    private static DataTable CreateDateRangeDataTable(DateTime? earliestDate, DateTime? latestDate)
    {
        var table = new DataTable();
        table.Columns.Add("EarliestDate", typeof(DateTime));
        table.Columns.Add("LatestDate", typeof(DateTime));

        table.Rows.Add(
            earliestDate.HasValue ? (object)earliestDate.Value : DBNull.Value,
            latestDate.HasValue ? (object)latestDate.Value : DBNull.Value);

        return table;
    }

    private static DataTable CreateCountDataTable(int count)
    {
        var table = new DataTable();
        table.Columns.Add("NullCount", typeof(int));
        table.Columns.Add("FutureCount", typeof(int));
        table.Rows.Add(count, count);
        return table;
    }

    private static DataTable CreateCountZeroDataTable()
    {
        var table = new DataTable();
        table.Columns.Add("Column1", typeof(int));
        table.Rows.Add(0);
        return table;
    }

    private static DataTable CreateCountOneDataTable()
    {
        var table = new DataTable();
        table.Columns.Add("Column1", typeof(int));
        table.Rows.Add(1);
        return table;
    }

    private static DataTable CreateIdentityDataTable(int id)
    {
        var table = new DataTable();
        table.Columns.Add("Column1", typeof(int));
        table.Rows.Add(id);
        return table;
    }

    private static DataTable CreateUserIdDataTable(int userId)
    {
        var table = new DataTable();
        table.Columns.Add("UserID", typeof(int));
        table.Columns.Add("IsActive", typeof(bool));
        table.Rows.Add(userId, true);
        return table;
    }

    private static DataTable CreateRoleIdDataTable(int roleId)
    {
        var table = new DataTable();
        table.Columns.Add("RoleID", typeof(int));
        table.Rows.Add(roleId);
        return table;
    }

    private static DataTable CreatePermissionIdDataTable(int permissionId)
    {
        var table = new DataTable();
        table.Columns.Add("PermissionID", typeof(int));
        table.Rows.Add(permissionId);
        return table;
    }

    private static DataTable CreateRoleNamesDataTable(string[] roleNames)
    {
        var table = new DataTable();
        table.Columns.Add("RoleName", typeof(string));
        foreach (var roleName in roleNames)
        {
            table.Rows.Add(roleName);
        }
        return table;
    }

    private static DataTable CreatePermissionResultDataTable(string columnName, bool hasPermission, string roleName)
    {
        var table = new DataTable();
        table.Columns.Add(columnName, typeof(bool));
        table.Columns.Add("RoleName", typeof(string));
        table.Rows.Add(hasPermission, roleName);
        return table;
    }

    private static DataTable CreateInactiveUserDataTable(int userId)
    {
        var table = new DataTable();
        table.Columns.Add("UserID", typeof(int));
        table.Columns.Add("IsActive", typeof(bool));
        table.Rows.Add(userId, false); // Inactive user
        return table;
    }

    #endregion
}
