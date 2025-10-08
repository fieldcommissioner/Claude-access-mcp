using System.Text.Json;
using ModelContextProtocol.Protocol;

namespace MS.Access.MCP.Server.Utilities;

/// <summary>
/// Factory for creating standardized CallToolResult responses.
/// </summary>
public static class CallToolResultFactory
{
    /// <summary>
    /// Create a success response with optional data payload.
    /// </summary>
    public static CallToolResult Success(string message, object? data = null)
    {
        var text = message;
        if (data != null)
        {
            var json = JsonSerializer.Serialize(data, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            text += $"\n\n{json}";
        }

        return new CallToolResult
        {
            Content =
            [
                new TextContentBlock
                {
                    Text = text,
                    Type = "text"
                }
            ]
        };
    }

    /// <summary>
    /// Create an error response with detailed information.
    /// </summary>
    public static CallToolResult Error(
        string category,
        string message,
        Exception? exception = null,
        string? helpText = null)
    {
        var errorText = $"Error ({category}): {message}";

        if (exception != null)
        {
            errorText += $"\n\nDetails: {exception.Message}";

            // Include inner exception if present
            if (exception.InnerException != null)
            {
                errorText += $"\n\nInner Exception: {exception.InnerException.Message}";
            }
        }

        if (!string.IsNullOrEmpty(helpText))
        {
            errorText += $"\n\nHelp: {helpText}";
        }

        return new CallToolResult
        {
            IsError = true,
            Content =
            [
                new TextContentBlock
                {
                    Text = errorText,
                    Type = "text"
                }
            ]
        };
    }

    /// <summary>
    /// Create a warning response.
    /// </summary>
    public static CallToolResult Warning(string message, string? details = null)
    {
        var text = $"Warning: {message}";
        if (!string.IsNullOrEmpty(details))
        {
            text += $"\n\n{details}";
        }

        return new CallToolResult
        {
            Content =
            [
                new TextContentBlock
                {
                    Text = text,
                    Type = "text"
                }
            ]
        };
    }
}
