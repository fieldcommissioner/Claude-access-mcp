// Copyright (c) 2025 Access MCP Server Contributors
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Services;
using MS.Access.MCP.Server.Configuration;

namespace MS.Access.MCP.Server;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);

        // CRITICAL: All logging must go to stderr, not stdout
        // stdout is reserved for JSON-RPC protocol
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole(options =>
        {
            options.LogToStandardErrorThreshold = LogLevel.Trace;
        });

        // Note: Configuration is automatically set up by CreateApplicationBuilder
        // It includes: appsettings.json, appsettings.{Environment}.json,
        // environment variables, and command line arguments

        // Register configuration
        builder.Services.Configure<AccessMcpOptions>(
            builder.Configuration.GetSection("AccessMcp"));

        // Register services
        builder.Services.AddSingleton<IConnectionRegistry, ConnectionRegistry>();
        builder.Services.AddSingleton<IAdoxService, AdoxService>();
        builder.Services.AddSingleton<IOleDbService, OleDbService>();
        builder.Services.AddSingleton<IComInteropService, ComInteropService>();

        // Configure MCP server
        builder.Services
            .AddMcpServer()
            .WithStdioServerTransport()
            .WithToolsFromAssembly(); // Automatic tool discovery

        // Build and run
        var host = builder.Build();
        
        var logger = host.Services.GetRequiredService<ILogger<Program>>();
        logger.LogInformation("Access MCP Server v2.0 starting...");
        
        await host.RunAsync();
    }
}
