using System.Reflection;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Tools;
using Xunit;

namespace MS.Access.MCP.Server.Tests;

/// <summary>
/// Critical schema validation tests to prevent infrastructure types from being exposed in MCP tool schemas.
/// This test class prevents issues like ILogger parameters appearing in tool schemas.
/// </summary>
public class McpSchemaValidationTests
{
    private static readonly Type[] InfrastructureTypes =
    [
        typeof(Microsoft.Extensions.Logging.ILogger),
        typeof(Microsoft.Extensions.Logging.ILogger<>),
        typeof(Microsoft.Extensions.Configuration.IConfiguration),
        typeof(IServiceProvider)
    ];

    private static readonly string[] InfrastructureTypeNames =
    [
        "ILogger",
        "IConfiguration",
        "IServiceProvider",
        "IOptions"
    ];

    [Fact]
    public void AllToolMethods_ShouldNotHaveInfrastructureParameters()
    {
        // Arrange - Get all tool classes
        var toolTypes = Assembly.GetAssembly(typeof(ConnectionTools))!
            .GetTypes()
            .Where(t => t.GetCustomAttribute<McpServerToolTypeAttribute>() != null);

        var violations = new List<string>();

        // Act - Check each tool method
        foreach (var toolType in toolTypes)
        {
            var toolMethods = toolType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(m => m.GetCustomAttribute<McpServerToolAttribute>() != null);

            foreach (var method in toolMethods)
            {
                var parameters = method.GetParameters();
                foreach (var param in parameters)
                {
                    var paramType = param.ParameterType;
                    var paramTypeName = paramType.Name;

                    // Check if parameter is an infrastructure type
                    if (InfrastructureTypes.Any(t => t.IsAssignableFrom(paramType)) ||
                        InfrastructureTypeNames.Any(name => paramTypeName.Contains(name)))
                    {
                        violations.Add(
                            $"Tool '{method.Name}' in '{toolType.Name}' has infrastructure parameter: " +
                            $"'{param.Name}' of type '{paramTypeName}'. " +
                            $"Infrastructure types should be injected via constructor, not exposed as tool parameters.");
                    }
                }
            }
        }

        // Assert
        Assert.Empty(violations);
    }

    [Fact]
    public void AllToolMethods_ShouldHaveDescriptionAttribute()
    {
        // Arrange
        var toolTypes = Assembly.GetAssembly(typeof(ConnectionTools))!
            .GetTypes()
            .Where(t => t.GetCustomAttribute<McpServerToolTypeAttribute>() != null);

        var missingDescriptions = new List<string>();

        // Act
        foreach (var toolType in toolTypes)
        {
            var toolMethods = toolType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(m => m.GetCustomAttribute<McpServerToolAttribute>() != null);

            foreach (var method in toolMethods)
            {
                var descriptionAttr = method.GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();
                if (descriptionAttr == null || string.IsNullOrWhiteSpace(descriptionAttr.Description))
                {
                    missingDescriptions.Add($"{toolType.Name}.{method.Name}");
                }
            }
        }

        // Assert
        Assert.Empty(missingDescriptions);
    }

    [Fact]
    public void AllToolClasses_ShouldBeStatic()
    {
        // Arrange
        var toolTypes = Assembly.GetAssembly(typeof(ConnectionTools))!
            .GetTypes()
            .Where(t => t.GetCustomAttribute<McpServerToolTypeAttribute>() != null);

        var nonStaticClasses = new List<string>();

        // Act
        foreach (var toolType in toolTypes)
        {
            if (!toolType.IsAbstract || !toolType.IsSealed) // Static classes are abstract and sealed in IL
            {
                nonStaticClasses.Add(toolType.Name);
            }
        }

        // Assert
        Assert.Empty(nonStaticClasses);
    }

    [Fact]
    public void AllToolMethods_ShouldReturnCallToolResult()
    {
        // Arrange
        var toolTypes = Assembly.GetAssembly(typeof(ConnectionTools))!
            .GetTypes()
            .Where(t => t.GetCustomAttribute<McpServerToolTypeAttribute>() != null);

        var invalidReturnTypes = new List<string>();

        // Act
        foreach (var toolType in toolTypes)
        {
            var toolMethods = toolType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(m => m.GetCustomAttribute<McpServerToolAttribute>() != null);

            foreach (var method in toolMethods)
            {
                var returnType = method.ReturnType;
                var isValidReturnType =
                    returnType == typeof(ModelContextProtocol.Protocol.CallToolResult) ||
                    (returnType.IsGenericType &&
                     returnType.GetGenericTypeDefinition() == typeof(Task<>) &&
                     returnType.GetGenericArguments()[0] == typeof(ModelContextProtocol.Protocol.CallToolResult));

                if (!isValidReturnType)
                {
                    invalidReturnTypes.Add(
                        $"{toolType.Name}.{method.Name} returns {method.ReturnType.Name} instead of CallToolResult or Task<CallToolResult>");
                }
            }
        }

        // Assert
        Assert.Empty(invalidReturnTypes);
    }

    [Fact]
    public void ToolCount_ShouldBe52()
    {
        // Arrange
        var toolTypes = Assembly.GetAssembly(typeof(ConnectionTools))!
            .GetTypes()
            .Where(t => t.GetCustomAttribute<McpServerToolTypeAttribute>() != null);

        var totalToolCount = 0;

        // Act
        foreach (var toolType in toolTypes)
        {
            var toolMethods = toolType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(m => m.GetCustomAttribute<McpServerToolAttribute>() != null);

            totalToolCount += toolMethods.Count();
        }

        // Assert - 68 tools total
        // - 52 tools from Phases 1-5 + diagnostic tools (Sprint 1)
        // - 16 tools from Phase 6.3 (audit/security features)
        Assert.Equal(68, totalToolCount);
    }

    [Fact]
    public void AllToolParameters_ShouldBeSerializable()
    {
        // Arrange
        var toolTypes = Assembly.GetAssembly(typeof(ConnectionTools))!
            .GetTypes()
            .Where(t => t.GetCustomAttribute<McpServerToolTypeAttribute>() != null);

        var nonSerializableParams = new List<string>();

        // Act
        foreach (var toolType in toolTypes)
        {
            var toolMethods = toolType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(m => m.GetCustomAttribute<McpServerToolAttribute>() != null);

            foreach (var method in toolMethods)
            {
                var parameters = method.GetParameters();
                foreach (var param in parameters)
                {
                    var paramType = param.ParameterType;

                    // Check if type is an interface (which can't be deserialized from JSON)
                    if (paramType.IsInterface && !IsServiceInterface(paramType))
                    {
                        nonSerializableParams.Add(
                            $"{toolType.Name}.{method.Name} has interface parameter '{param.Name}' " +
                            $"of type '{paramType.Name}' which cannot be deserialized from JSON");
                    }
                }
            }
        }

        // Assert
        Assert.Empty(nonSerializableParams);
    }

    private static bool IsServiceInterface(Type type)
    {
        // Service interfaces (injected by DI) are OK as parameters
        return type.Namespace?.StartsWith("MS.Access.MCP.Server.Services") == true;
    }
}
