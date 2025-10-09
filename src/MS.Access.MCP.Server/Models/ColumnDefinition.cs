using System.Text.Json.Serialization;

namespace MS.Access.MCP.Server.Models;

/// <summary>
/// Detailed column definition with Access-specific properties
/// </summary>
public class ColumnDefinition
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("dataType")]
    public string DataType { get; set; } = string.Empty; // "Text", "Number", "Memo", etc.

    [JsonPropertyName("size")]
    public int? Size { get; set; } // For Text(255), Number size (also accepts "maxLength" alias)

    [JsonPropertyName("isNullable")]
    public bool IsNullable { get; set; } = true;

    [JsonPropertyName("allowZeroLength")]
    public bool AllowZeroLength { get; set; } = false; // Access-specific

    [JsonPropertyName("defaultValue")]
    public string? DefaultValue { get; set; }

    [JsonPropertyName("validationRule")]
    public string? ValidationRule { get; set; } // e.g., ">0"

    [JsonPropertyName("validationText")]
    public string? ValidationText { get; set; } // Error message for validation

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("isAutoIncrement")]
    public bool IsAutoIncrement { get; set; } = false;

    [JsonPropertyName("isPrimaryKey")]
    public bool IsPrimaryKey { get; set; } = false;

    [JsonPropertyName("decimalPlaces")]
    public int? DecimalPlaces { get; set; } // For Number type
}
