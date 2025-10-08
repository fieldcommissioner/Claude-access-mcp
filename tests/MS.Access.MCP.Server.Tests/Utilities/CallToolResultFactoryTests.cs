using ModelContextProtocol.Protocol;
using MS.Access.MCP.Server.Utilities;
using Xunit;

namespace MS.Access.MCP.Server.Tests.Utilities;

public class CallToolResultFactoryTests
{
    [Fact]
    public void Success_WithMessageOnly_ReturnsSuccessResult()
    {
        // Arrange
        var message = "Operation completed successfully";

        // Act
        var result = CallToolResultFactory.Success(message);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotNull(result.Content);
        Assert.Single(result.Content);

        var textBlock = result.Content[0] as TextContentBlock;
        Assert.NotNull(textBlock);
        Assert.Equal("text", textBlock.Type);
        Assert.Equal(message, textBlock.Text);
    }

    [Fact]
    public void Success_WithMessageAndData_ReturnsSuccessResultWithJson()
    {
        // Arrange
        var message = "Operation completed";
        var data = new { Id = 1, Name = "Test" };

        // Act
        var result = CallToolResultFactory.Success(message, data);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotNull(result.Content);
        Assert.Single(result.Content);

        var textBlock = result.Content[0] as TextContentBlock;
        Assert.NotNull(textBlock);
        Assert.Contains(message, textBlock.Text);
        Assert.Contains("\"Id\": 1", textBlock.Text);
        Assert.Contains("\"Name\": \"Test\"", textBlock.Text);
    }

    [Fact]
    public void Error_WithCategoryAndMessage_ReturnsErrorResult()
    {
        // Arrange
        var category = "Validation";
        var message = "Invalid parameter";

        // Act
        var result = CallToolResultFactory.Error(category, message);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.IsError);
        Assert.NotNull(result.Content);
        Assert.Single(result.Content);

        var textBlock = result.Content[0] as TextContentBlock;
        Assert.NotNull(textBlock);
        Assert.Contains($"Error ({category})", textBlock.Text);
        Assert.Contains(message, textBlock.Text);
    }

    [Fact]
    public void Error_WithException_IncludesExceptionDetails()
    {
        // Arrange
        var category = "Database";
        var message = "Query failed";
        var exception = new InvalidOperationException("Connection closed");

        // Act
        var result = CallToolResultFactory.Error(category, message, exception);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.IsError);

        var textBlock = result.Content[0] as TextContentBlock;
        Assert.NotNull(textBlock);
        Assert.Contains(message, textBlock.Text);
        Assert.Contains("Connection closed", textBlock.Text);
        Assert.Contains("Details:", textBlock.Text);
    }

    [Fact]
    public void Error_WithInnerException_IncludesInnerExceptionDetails()
    {
        // Arrange
        var category = "Database";
        var message = "Query failed";
        var innerException = new ArgumentException("Invalid argument");
        var exception = new InvalidOperationException("Connection error", innerException);

        // Act
        var result = CallToolResultFactory.Error(category, message, exception);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.IsError);

        var textBlock = result.Content[0] as TextContentBlock;
        Assert.NotNull(textBlock);
        Assert.Contains("Connection error", textBlock.Text);
        Assert.Contains("Invalid argument", textBlock.Text);
        Assert.Contains("Inner Exception:", textBlock.Text);
    }

    [Fact]
    public void Error_WithHelpText_IncludesHelpMessage()
    {
        // Arrange
        var category = "Validation";
        var message = "Invalid table name";
        var helpText = "Table names must be alphanumeric and less than 64 characters";

        // Act
        var result = CallToolResultFactory.Error(category, message, null, helpText);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.IsError);

        var textBlock = result.Content[0] as TextContentBlock;
        Assert.NotNull(textBlock);
        Assert.Contains(message, textBlock.Text);
        Assert.Contains(helpText, textBlock.Text);
        Assert.Contains("Help:", textBlock.Text);
    }

    [Fact]
    public void Warning_ReturnsNonErrorResultWithWarningPrefix()
    {
        // Arrange
        var message = "Table already exists";

        // Act
        var result = CallToolResultFactory.Warning(message);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotNull(result.Content);
        Assert.Single(result.Content);

        var textBlock = result.Content[0] as TextContentBlock;
        Assert.NotNull(textBlock);
        Assert.StartsWith("Warning:", textBlock.Text);
        Assert.Contains(message, textBlock.Text);
    }
}
