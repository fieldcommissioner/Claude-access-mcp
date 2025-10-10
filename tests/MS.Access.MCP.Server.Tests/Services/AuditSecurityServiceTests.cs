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

    #endregion
}
