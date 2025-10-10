// Copyright (c) 2025 Access MCP Server Contributors
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Reflection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Services;
using MS.Access.MCP.Server.Configuration;
using MS.Access.MCP.Server.Utilities;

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
        builder.Services.AddSingleton<IAuditSecurityService, AuditSecurityService>();

        // Configure MCP server
        builder.Services
            .AddMcpServer()
            .WithStdioServerTransport()
            .WithToolsFromAssembly(); // Automatic tool discovery

        // Build and run
        var host = builder.Build();

        var logger = host.Services.GetRequiredService<ILogger<Program>>();
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "Unknown";
        logger.LogInformation("Access MCP Server v{Version} starting...", version);

        // Perform startup diagnostics
        PerformStartupDiagnostics(logger);

        await host.RunAsync();
    }

    /// <summary>
    /// Performs startup diagnostics to check system compatibility.
    /// </summary>
    private static void PerformStartupDiagnostics(ILogger<Program> logger)
    {
        logger.LogInformation("Performing startup diagnostics...");

        // Check Access Database Engine installation
        var aceInfo = AceVersionDetector.GetInstalledVersion();

        if (!aceInfo.IsInstalled)
        {
            logger.LogWarning("Access Database Engine (ACE) not detected on this system");
            logger.LogWarning("Database operations will fail until ACE is installed");
            logger.LogWarning("Download ACE from: https://www.microsoft.com/download/details.aspx?id=54920");
        }
        else
        {
            logger.LogInformation("Access Database Engine detected: {Version}", aceInfo.Version);

            if (!aceInfo.IsCompatibleVersion)
            {
                logger.LogWarning("Detected ACE version ({Version}) is older than recommended", aceInfo.Version);
                logger.LogWarning("Some databases may be incompatible. Recommended: ACE 2016 or later");
                logger.LogWarning("Consider upgrading from: https://www.microsoft.com/download/details.aspx?id=54920");
            }
            else if (aceInfo.MajorVersion < 16)
            {
                logger.LogInformation("ACE version is compatible but not latest. Consider upgrading to ACE 2016+ for best compatibility");
            }
            else
            {
                logger.LogInformation("ACE version is up to date and fully compatible");
            }
        }

        logger.LogInformation("Startup diagnostics complete");
    }
}
