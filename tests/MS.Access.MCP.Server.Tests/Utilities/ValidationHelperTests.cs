using MS.Access.MCP.Server.Utilities;
using Xunit;

namespace MS.Access.MCP.Server.Tests.Utilities;

public class ValidationHelperTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidateRequired_WithEmptyValue_ReturnsFalse(string? value)
    {
        // Act
        var result = ValidationHelper.ValidateRequired(value, "TestParam", out var errorMessage);

        // Assert
        Assert.False(result);
        Assert.NotNull(errorMessage);
        Assert.Contains("TestParam", errorMessage);
        Assert.Contains("cannot be empty", errorMessage);
    }

    [Fact]
    public void ValidateRequired_WithValidValue_ReturnsTrue()
    {
        // Arrange
        var value = "valid_value";

        // Act
        var result = ValidationHelper.ValidateRequired(value, "TestParam", out var errorMessage);

        // Assert
        Assert.True(result);
        Assert.Null(errorMessage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidateTableName_WithEmptyName_ReturnsFalse(string? tableName)
    {
        // Act
        var result = ValidationHelper.ValidateTableName(tableName!, out var errorMessage);

        // Assert
        Assert.False(result);
        Assert.NotNull(errorMessage);
        Assert.Contains("cannot be empty", errorMessage);
    }

    [Theory]
    [InlineData("Table[1]")]
    [InlineData("Table]Name")]
    [InlineData("Table;Name")]
    [InlineData("Table'Name")]
    public void ValidateTableName_WithInvalidCharacters_ReturnsFalse(string tableName)
    {
        // Act
        var result = ValidationHelper.ValidateTableName(tableName, out var errorMessage);

        // Assert
        Assert.False(result);
        Assert.NotNull(errorMessage);
        Assert.Contains("invalid characters", errorMessage);
    }

    [Fact]
    public void ValidateTableName_WithTooLongName_ReturnsFalse()
    {
        // Arrange
        var tableName = new string('A', 65); // 65 characters

        // Act
        var result = ValidationHelper.ValidateTableName(tableName, out var errorMessage);

        // Assert
        Assert.False(result);
        Assert.NotNull(errorMessage);
        Assert.Contains("maximum length", errorMessage);
        Assert.Contains("64", errorMessage);
    }

    [Theory]
    [InlineData("ValidTableName")]
    [InlineData("Table_Name")]
    [InlineData("Table123")]
    [InlineData("_Table")]
    public void ValidateTableName_WithValidName_ReturnsTrue(string tableName)
    {
        // Act
        var result = ValidationHelper.ValidateTableName(tableName, out var errorMessage);

        // Assert
        Assert.True(result);
        Assert.Null(errorMessage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidateColumnName_WithEmptyName_ReturnsFalse(string? columnName)
    {
        // Act
        var result = ValidationHelper.ValidateColumnName(columnName!, out var errorMessage);

        // Assert
        Assert.False(result);
        Assert.NotNull(errorMessage);
        Assert.Contains("cannot be empty", errorMessage);
    }

    [Theory]
    [InlineData("Column[1]")]
    [InlineData("Column]Name")]
    [InlineData("Column;Name")]
    [InlineData("Column'Name")]
    public void ValidateColumnName_WithInvalidCharacters_ReturnsFalse(string columnName)
    {
        // Act
        var result = ValidationHelper.ValidateColumnName(columnName, out var errorMessage);

        // Assert
        Assert.False(result);
        Assert.NotNull(errorMessage);
        Assert.Contains("invalid characters", errorMessage);
    }

    [Fact]
    public void ValidateColumnName_WithTooLongName_ReturnsFalse()
    {
        // Arrange
        var columnName = new string('A', 65); // 65 characters

        // Act
        var result = ValidationHelper.ValidateColumnName(columnName, out var errorMessage);

        // Assert
        Assert.False(result);
        Assert.NotNull(errorMessage);
        Assert.Contains("maximum length", errorMessage);
    }

    [Theory]
    [InlineData("ValidColumnName")]
    [InlineData("Column_Name")]
    [InlineData("Column123")]
    [InlineData("_Column")]
    public void ValidateColumnName_WithValidName_ReturnsTrue(string columnName)
    {
        // Act
        var result = ValidationHelper.ValidateColumnName(columnName, out var errorMessage);

        // Assert
        Assert.True(result);
        Assert.Null(errorMessage);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void ValidatePositiveInteger_WithInvalidValue_ReturnsFalse(int value)
    {
        // Act
        var result = ValidationHelper.ValidatePositiveInteger(value, "TestParam", out var errorMessage);

        // Assert
        Assert.False(result);
        Assert.NotNull(errorMessage);
        Assert.Contains("TestParam", errorMessage);
        Assert.Contains("must be greater than zero", errorMessage);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    [InlineData(int.MaxValue)]
    public void ValidatePositiveInteger_WithValidValue_ReturnsTrue(int value)
    {
        // Act
        var result = ValidationHelper.ValidatePositiveInteger(value, "TestParam", out var errorMessage);

        // Assert
        Assert.True(result);
        Assert.Null(errorMessage);
    }
}
