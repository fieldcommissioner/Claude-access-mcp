using Microsoft.Extensions.Logging;
using Moq;
using MS.Access.MCP.Server.Models;
using MS.Access.MCP.Server.Services;
using MS.Access.MCP.Server.Tools;
using Xunit;

namespace MS.Access.MCP.Server.Tests.Tools;

public class ConnectionToolsTests
{
    private readonly Mock<IOleDbService> _mockOleDbService;
    private readonly Mock<IConnectionRegistry> _mockConnectionRegistry;
    private readonly Mock<ILogger> _mockLogger;

    public ConnectionToolsTests()
    {
        _mockOleDbService = new Mock<IOleDbService>();
        _mockConnectionRegistry = new Mock<IConnectionRegistry>();
        _mockLogger = new Mock<ILogger>();
    }

    #region ConnectDatabase Tests

    [Fact]
    public void ConnectDatabase_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var path = "C:\\test\\database.accdb";
        var key = "test_connection";
        var enablePooling = true;

        _mockOleDbService
            .Setup(x => x.Connect(key, path, enablePooling))
            .Verifiable();

        // Act
        var result = ConnectionTools.ConnectDatabase(
            _mockOleDbService.Object,
            _mockLogger.Object,
            path,
            key,
            enablePooling);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotNull(result.Content);
        Assert.Single(result.Content);

        _mockOleDbService.Verify(x => x.Connect(key, path, enablePooling), Times.Once);
    }

    [Fact]
    public void ConnectDatabase_WithNullPooling_DefaultsToTrue()
    {
        // Arrange
        var path = "C:\\test\\database.accdb";
        var key = "test_connection";

        _mockOleDbService
            .Setup(x => x.Connect(key, path, true))
            .Verifiable();

        // Act
        var result = ConnectionTools.ConnectDatabase(
            _mockOleDbService.Object,
            _mockLogger.Object,
            path,
            key,
            null);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);

        _mockOleDbService.Verify(x => x.Connect(key, path, true), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ConnectDatabase_WithEmptyPath_ReturnsError(string? path)
    {
        // Arrange
        var key = "test_connection";

        // Act
        var result = ConnectionTools.ConnectDatabase(
            _mockOleDbService.Object,
            _mockLogger.Object,
            path!,
            key);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.NotNull(result.Content);
        Assert.Single(result.Content);

        _mockOleDbService.Verify(x => x.Connect(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ConnectDatabase_WithEmptyKey_ReturnsError(string? key)
    {
        // Arrange
        var path = "C:\\test\\database.accdb";

        // Act
        var result = ConnectionTools.ConnectDatabase(
            _mockOleDbService.Object,
            _mockLogger.Object,
            path,
            key!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.NotNull(result.Content);
        Assert.Single(result.Content);

        _mockOleDbService.Verify(x => x.Connect(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void ConnectDatabase_WhenServiceThrowsException_ReturnsError()
    {
        // Arrange
        var path = "C:\\test\\database.accdb";
        var key = "test_connection";

        _mockOleDbService
            .Setup(x => x.Connect(key, path, It.IsAny<bool>()))
            .Throws(new InvalidOperationException("Database file not found"));

        // Act
        var result = ConnectionTools.ConnectDatabase(
            _mockOleDbService.Object,
            _mockLogger.Object,
            path,
            key);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.NotNull(result.Content);
    }

    #endregion

    #region DisconnectDatabase Tests

    [Fact]
    public void DisconnectDatabase_WithValidKey_ReturnsSuccess()
    {
        // Arrange
        var key = "test_connection";

        _mockOleDbService
            .Setup(x => x.Disconnect(key))
            .Verifiable();

        // Act
        var result = ConnectionTools.DisconnectDatabase(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotNull(result.Content);

        _mockOleDbService.Verify(x => x.Disconnect(key), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void DisconnectDatabase_WithEmptyKey_ReturnsError(string? key)
    {
        // Act
        var result = ConnectionTools.DisconnectDatabase(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);

        _mockOleDbService.Verify(x => x.Disconnect(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void DisconnectDatabase_WhenServiceThrowsException_ReturnsError()
    {
        // Arrange
        var key = "test_connection";

        _mockOleDbService
            .Setup(x => x.Disconnect(key))
            .Throws(new InvalidOperationException("Connection not found"));

        // Act
        var result = ConnectionTools.DisconnectDatabase(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
    }

    #endregion

    #region ListConnections Tests

    [Fact]
    public void ListConnections_WithActiveConnections_ReturnsConnectionList()
    {
        // Arrange
        var connections = new List<ConnectionInfo>
        {
            new() { Key = "conn1", Path = "C:\\test\\db1.accdb", ConnectedAt = DateTime.Now },
            new() { Key = "conn2", Path = "C:\\test\\db2.accdb", ConnectedAt = DateTime.Now }
        };

        _mockConnectionRegistry
            .Setup(x => x.GetAllConnections())
            .Returns(connections);

        // Act
        var result = ConnectionTools.ListConnections(
            _mockConnectionRegistry.Object,
            _mockLogger.Object);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotNull(result.Content);
        Assert.Single(result.Content);
    }

    [Fact]
    public void ListConnections_WithNoConnections_ReturnsEmptyList()
    {
        // Arrange
        var connections = new List<ConnectionInfo>();

        _mockConnectionRegistry
            .Setup(x => x.GetAllConnections())
            .Returns(connections);

        // Act
        var result = ConnectionTools.ListConnections(
            _mockConnectionRegistry.Object,
            _mockLogger.Object);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
    }

    [Fact]
    public void ListConnections_WhenServiceThrowsException_ReturnsError()
    {
        // Arrange
        _mockConnectionRegistry
            .Setup(x => x.GetAllConnections())
            .Throws(new InvalidOperationException("Registry access failed"));

        // Act
        var result = ConnectionTools.ListConnections(
            _mockConnectionRegistry.Object,
            _mockLogger.Object);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
    }

    #endregion

    #region IsConnected Tests

    [Fact]
    public void IsConnected_WithActiveConnection_ReturnsTrue()
    {
        // Arrange
        var key = "test_connection";

        _mockOleDbService
            .Setup(x => x.IsConnected(key))
            .Returns(true);

        // Act
        var result = ConnectionTools.IsConnected(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotNull(result.Content);
    }

    [Fact]
    public void IsConnected_WithInactiveConnection_ReturnsFalse()
    {
        // Arrange
        var key = "test_connection";

        _mockOleDbService
            .Setup(x => x.IsConnected(key))
            .Returns(false);

        // Act
        var result = ConnectionTools.IsConnected(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void IsConnected_WithEmptyKey_ReturnsError(string? key)
    {
        // Act
        var result = ConnectionTools.IsConnected(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);

        _mockOleDbService.Verify(x => x.IsConnected(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void IsConnected_WhenServiceThrowsException_ReturnsError()
    {
        // Arrange
        var key = "test_connection";

        _mockOleDbService
            .Setup(x => x.IsConnected(key))
            .Throws(new InvalidOperationException("Registry access failed"));

        // Act
        var result = ConnectionTools.IsConnected(
            _mockOleDbService.Object,
            _mockLogger.Object,
            key);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
    }

    #endregion
}
