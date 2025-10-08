# MCP SDK v0.3.0-preview.3 Tool Response Format Guide

**Tools must return CallToolResult with a content array** - never plain objects or strings. The C# SDK provides two approaches: automatic wrapping for simple returns, or explicit CallToolResult construction for full control. Content blocks require explicit type discriminators and proper structure to display in Claude Desktop.

## Protocol requirements mandate structured responses

The Model Context Protocol specification defines **CallToolResult** as the only valid response format. Tools cannot return plain objects, strings, or primitives directly at the protocol level - all responses must be wrapped in this structure with a `content` array containing properly typed ContentBlock objects.

**Critical structure requirements:**
- The `Content` property is mandatory and must be a non-empty array
- Each content block requires a `type` discriminator field ("text", "image", "audio", "resource", "resource_link")
- Error responses use `IsError = true` rather than protocol-level exceptions, allowing LLMs to see errors and self-correct
- The `StructuredContent` property (added in 2025-06-18 spec) supports JSON objects with schema validation alongside the content array

The protocol's pragmatic philosophy balances strict typing with flexibility for AI-generated outputs. Clients validate structured content when possible but handle imperfect results gracefully.

## SDK provides CallToolResult and five content block types

**Namespace**: `ModelContextProtocol.Protocol`  
**Assembly**: ModelContextProtocol.Core.dll

The primary response class **CallToolResult** contains these properties:

```csharp
[JsonPropertyName("content")]
public IList<ContentBlock> Content { get; set; }  // REQUIRED

[JsonPropertyName("isError")]
public bool? IsError { get; set; }  // Optional, defaults to false

[JsonPropertyName("structuredContent")]
public JsonNode? StructuredContent { get; set; }  // Optional JSON object

public Dictionary<string, object>? Meta { get; set; }  // Optional metadata
```

**Five content block types available:**

**1. TextContentBlock** - Most common for text responses
```csharp
new TextContentBlock 
{ 
    Type = "text",  // Required discriminator
    Text = "Your response text",
    Annotations = new Annotations { Audience = ["user"], Priority = 0.9 }
}
```

**2. ImageContentBlock** - Base64-encoded image data
```csharp
new ImageContentBlock
{
    Type = "image",
    Data = "base64EncodedImageData...",
    MimeType = "image/png",
    Annotations = new Annotations { Audience = ["user"] }
}
```

**3. AudioContentBlock** - Base64-encoded audio data
```csharp
new AudioContentBlock
{
    Type = "audio",
    Data = "base64EncodedAudioData...",
    MimeType = "audio/wav"
}
```

**4. EmbeddedResource** - Inline resource content
```csharp
new EmbeddedResource
{
    Type = "resource",
    Resource = new TextResourceContents
    {
        Uri = "file:///project/src/main.rs",
        Text = "file contents here",
        MimeType = "text/x-rust"
    }
}
```

**5. ResourceLink** - Reference to external resources
```csharp
new ResourceLink
{
    Type = "resource_link",
    Uri = "file:///project/readme.md",
    Name = "readme.md",
    Description = "Project documentation",
    MimeType = "text/markdown"
}
```

## Two implementation approaches: automatic or explicit

### Approach 1: Attribute-based with automatic wrapping (recommended)

The SDK automatically converts simple return types into properly formatted CallToolResult objects. This high-level approach minimizes boilerplate for most scenarios.

**Simple string return:**
```csharp
[McpServerToolType]
public static class EchoTool
{
    [McpServerTool, Description("Echoes the message back to the client.")]
    public static string Echo(string message) => $"hello {message}";
}
```

The SDK wraps this string in `CallToolResult { Content = [new TextContentBlock { Text = "hello {message}", Type = "text" }] }` automatically.

**Async operations with JSON serialization:**
```csharp
[McpServerTool, Description("Get a list of monkeys.")]
public static async Task<string> GetMonkeys(MonkeyService monkeyService)
{
    var monkeys = await monkeyService.GetMonkeys();
    return JsonSerializer.Serialize(monkeys);
}
```

**Supported automatic conversions:**
- `string` → TextContentBlock
- `Task<T>` and `ValueTask<T>` → Awaited and wrapped
- `IEnumerable<T>` → Serialized collection
- Primitive types (int, bool, etc.) → String representation in TextContentBlock

### Approach 2: Explicit CallToolResult construction (full control)

For multi-modal responses, error handling, or structured content, construct CallToolResult explicitly:

**Multiple content blocks:**
```csharp
[McpServerTool]
public static CallToolResult GetWeatherReport(string location)
{
    return new CallToolResult
    {
        Content = [
            new TextContentBlock 
            { 
                Text = "Current weather in New York:\nTemperature: 72°F\nConditions: Partly cloudy",
                Type = "text"
            },
            new ImageContentBlock
            {
                Data = GenerateWeatherMapBase64(),
                MimeType = "image/png",
                Type = "image"
            }
        ]
    };
}
```

**Error handling pattern:**
```csharp
[McpServerTool]
public static CallToolResult DivideNumbers(double a, double b)
{
    if (b == 0)
    {
        return new CallToolResult
        {
            IsError = true,
            Content = [new TextContentBlock 
            { 
                Text = "Error: Division by zero is not allowed",
                Type = "text" 
            }]
        };
    }
    
    return new CallToolResult
    {
        Content = [new TextContentBlock 
        { 
            Text = (a / b).ToString(),
            Type = "text" 
        }]
    };
}
```

**Structured content with output schema:**
```csharp
[McpServerTool]
public static CallToolResult GetStructuredWeatherData(string location)
{
    var weatherData = new
    {
        temperature = 22.5,
        conditions = "Partly cloudy",
        humidity = 65
    };
    
    return new CallToolResult
    {
        Content = [new TextContentBlock 
        { 
            Text = JsonSerializer.Serialize(weatherData),
            Type = "text" 
        }],
        StructuredContent = JsonNode.Parse(JsonSerializer.Serialize(weatherData))
    };
}
```

## Critical fixes for Claude Desktop display issues

**Problem**: Tools execute successfully but responses don't display in Claude Desktop.

**Root cause analysis from real-world issues:**

1. **Missing Type discriminator** - Most common cause
```csharp
// WRONG - Missing Type property
new TextContentBlock { Text = "Response" }

// CORRECT
new TextContentBlock { Text = "Response", Type = "text" }
```

2. **Empty content arrays**
```csharp
// WRONG - Empty array
return new CallToolResult { Content = [] };

// CORRECT - At least one content block
return new CallToolResult { 
    Content = [new TextContentBlock { Text = "Result", Type = "text" }] 
};
```

3. **Null or empty string returns**
```csharp
// WRONG - Null return
return null;

// CORRECT - Meaningful content
return "No results found.";
```

4. **Stdout contamination** - Application logs interfere with JSON-RPC protocol
```csharp
// Configure all logs to stderr, not stdout
builder.Logging.AddConsole(consoleLogOptions =>
{
    consoleLogOptions.LogToStandardErrorThreshold = LogLevel.Trace;
});
```

5. **Tool naming pattern violations** - Names must match `^[a-zA-Z0-9_-]{1,64}$`
```csharp
// WRONG
[McpServerTool(Name = "Get Weather Data")]  // Spaces not allowed

// CORRECT
[McpServerTool(Name = "get_weather_data")]  // Underscores OK
```

## Key SDK classes and integration methods

**McpServerTool.Create()** - Factory for creating tool instances:
```csharp
public static McpServerTool Create(
    Delegate method, 
    McpServerToolCreateOptions? options = null)

public static McpServerTool Create(
    AIFunction function, 
    McpServerToolCreateOptions? options = null)
```

**McpServerTool.InvokeAsync()** - Tool invocation:
```csharp
public abstract ValueTask<CallToolResult> InvokeAsync(
    RequestContext<CallToolRequestParams> request, 
    CancellationToken cancellationToken = default)
```

**Dependency injection support** - Automatic parameter binding:
```csharp
[McpServerTool]
public static async Task<string> FetchAndProcess(
    IMcpServer server,           // Server reference
    HttpClient httpClient,       // DI service
    string url,                  // Tool argument
    CancellationToken cancellationToken)  // Cancellation token
{
    var content = await httpClient.GetStringAsync(url, cancellationToken);
    return ProcessContent(content);
}
```

**Server configuration with tool discovery:**
```csharp
var builder = Host.CreateApplicationBuilder(args);

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();  // Automatic tool discovery

await builder.Build().RunAsync();
```

**Manual tool registration:**
```csharp
var options = new McpServerOptions();

options.Capabilities.Tools = new()
{
    ToolCollection = 
    [
        McpServerTool.Create(
            (string message) => $"hello {message}", 
            new() 
            { 
                Name = "echo", 
                Description = "Echoes the message back" 
            })
    ]
};
```

## Version-specific information for 0.3.0-preview.3

**Breaking changes from 0.2.x:**
- Interfaces replaced with abstract classes (`IMcpClient` → `McpClient`, `IMcpServer` → `McpServer`)
- Factory classes deprecated for static factory methods (`McpClientFactory.CreateAsync()` → `McpClient.CreateAsync()`)
- SSE APIs renamed to HTTP (`SseClientTransport` → `HttpClientTransport`)
- Records converted to classes throughout the SDK

**New features in 0.3.0-preview.3:**
- Authorization support with ASP.NET Core integration
- `CallToolResult.IsError` made optional (defaults to false)
- `ReturnJsonSchema` property added to `McpClientTool`
- Improved URI template derivation and lookup
- Fixed StreamableHttpClientSessionTransport for .NET Standard
- Session ID passing to HTTP endpoints
- Callback support for stderr output capture

**Target frameworks supported:**
- .NET 8.0
- .NET 9.0
- .NET Standard 2.0

**NuGet packages:**
- `ModelContextProtocol` - Main package with hosting and DI extensions
- `ModelContextProtocol.Core` - Low-level client/server APIs
- `ModelContextProtocol.AspNetCore` - HTTP-based MCP servers

## Installation and quick start

**Install packages:**
```bash
dotnet add package ModelContextProtocol --version 0.3.0-preview.3
dotnet add package Microsoft.Extensions.Hosting
```

**Minimal server implementation:**
```csharp
using Microsoft.Extensions.Hosting;
using ModelContextProtocol.Server;
using System.ComponentModel;

var builder = Host.CreateApplicationBuilder(args);

builder.Logging.AddConsole(options =>
{
    options.LogToStandardErrorThreshold = LogLevel.Trace;
});

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

await builder.Build().RunAsync();

[McpServerToolType]
public static class Tools
{
    [McpServerTool, Description("Echoes the message back")]
    public static string Echo(string message) => $"Echo: {message}";
}
```

**Claude Desktop configuration** (`~/Library/Application Support/Claude/claude_desktop_config.json` on macOS):
```json
{
  "mcpServers": {
    "my-server": {
      "type": "stdio",
      "command": "dotnet",
      "args": ["run", "--project", "/path/to/MyServer.csproj"]
    }
  }
}
```

**Testing with MCP Inspector:**
```bash
npx @modelcontextprotocol/inspector dotnet run
```
Navigate to `http://localhost:6274` to test tools without Claude Desktop.

## Summary: Best practices for reliable tool responses

**Seven critical requirements:**

1. **Always return CallToolResult or auto-convertible types** - Never return null
2. **Include at least one content block** - Empty arrays won't display
3. **Set Type property explicitly** - `Type = "text"` is required on all content blocks
4. **Use IsError flag for tool failures** - Don't throw exceptions for expected errors
5. **Log to stderr exclusively** - Stdout is reserved for JSON-RPC protocol messages
6. **Follow tool naming conventions** - Only alphanumeric characters, underscores, and hyphens
7. **Test with MCP Inspector first** - Validate responses before Claude Desktop integration

The ModelContextProtocol SDK v0.3.0-preview.3 provides both high-level automatic wrapping and low-level explicit control. For most scenarios, the attribute-based approach with simple return types offers the best balance of simplicity and functionality. Use explicit CallToolResult construction when you need error handling, multi-modal content, structured outputs, or full control over response metadata.