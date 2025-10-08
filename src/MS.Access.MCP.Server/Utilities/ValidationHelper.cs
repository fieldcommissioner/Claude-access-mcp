namespace MS.Access.MCP.Server.Utilities;

/// <summary>
/// Helper class for common validation operations.
/// </summary>
public static class ValidationHelper
{
    /// <summary>
    /// Validate that a string parameter is not null or whitespace.
    /// </summary>
    public static bool ValidateRequired(string? value, string parameterName, out string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errorMessage = $"{parameterName} cannot be empty";
            return false;
        }

        errorMessage = null;
        return true;
    }

    /// <summary>
    /// Validate table name format.
    /// </summary>
    public static bool ValidateTableName(string tableName, out string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(tableName))
        {
            errorMessage = "Table name cannot be empty";
            return false;
        }

        // Check for invalid characters
        if (tableName.Contains('[') || tableName.Contains(']') ||
            tableName.Contains(';') || tableName.Contains('\''))
        {
            errorMessage = "Table name contains invalid characters";
            return false;
        }

        // Check length
        if (tableName.Length > 64)
        {
            errorMessage = "Table name exceeds maximum length of 64 characters";
            return false;
        }

        errorMessage = null;
        return true;
    }

    /// <summary>
    /// Validate column name format.
    /// </summary>
    public static bool ValidateColumnName(string columnName, out string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(columnName))
        {
            errorMessage = "Column name cannot be empty";
            return false;
        }

        // Check for invalid characters
        if (columnName.Contains('[') || columnName.Contains(']') ||
            columnName.Contains(';') || columnName.Contains('\''))
        {
            errorMessage = "Column name contains invalid characters";
            return false;
        }

        // Check length
        if (columnName.Length > 64)
        {
            errorMessage = "Column name exceeds maximum length of 64 characters";
            return false;
        }

        errorMessage = null;
        return true;
    }

    /// <summary>
    /// Validate that an integer is greater than zero.
    /// </summary>
    public static bool ValidatePositiveInteger(int value, string parameterName, out string? errorMessage)
    {
        if (value <= 0)
        {
            errorMessage = $"{parameterName} must be greater than zero";
            return false;
        }

        errorMessage = null;
        return true;
    }
}
