// Copyright (c) 2025 Access MCP Server Contributors
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Services;

namespace MS.Access.MCP.Server.Tools;

/// <summary>
/// MCP tools for server diagnostics and debugging.
/// Provides version information, process details, and binary status checks.
/// </summary>
[McpServerToolType]
public static class DiagnosticTools
{
    /// <summary>
    /// Track when the server started (set once at first call).
    /// </summary>
    private static readonly DateTime ServerStartTime = DateTime.UtcNow;

    /// <summary>
    /// Get detailed server diagnostic information including version, process ID, and binary status.
    /// Useful for verifying which version is running and detecting if server needs restart after build.
    /// </summary>
    [McpServerTool]
    [Description("Get server diagnostic information including version, process ID, binary path, and build timestamp. Use this to verify which version is running and detect if restart is needed after rebuild.")]
    public static CallToolResult GetServerInfo()
    {
        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            var currentProcess = Process.GetCurrentProcess();
            var assemblyVersion = assembly.GetName().Version?.ToString() ?? "Unknown";

            // Get binary file information
            var binaryPath = currentProcess.MainModule?.FileName ?? "Unknown";
            var binaryModifiedDate = File.Exists(binaryPath)
                ? new FileInfo(binaryPath).LastWriteTimeUtc
                : DateTime.MinValue;

            // Get build date from assembly
            var buildDate = GetBuildDate(assembly);

            // Calculate uptime
            var uptime = DateTime.UtcNow - ServerStartTime;

            // Detect if binary has been updated since server started
            var needsRestart = DetectBinaryMismatch(buildDate, binaryModifiedDate);

            // Get .NET runtime version
            var runtimeVersion = Environment.Version.ToString();
            var frameworkDescription = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription;

            var result = new
            {
                ServerVersion = assemblyVersion,
                BuildTimestamp = buildDate.ToString("yyyy-MM-dd HH:mm:ss UTC"),
                BinaryPath = binaryPath,
                BinaryLastModified = binaryModifiedDate.ToString("yyyy-MM-dd HH:mm:ss UTC"),
                ProcessId = currentProcess.Id,
                ProcessName = currentProcess.ProcessName,
                ServerStartTime = ServerStartTime.ToString("yyyy-MM-dd HH:mm:ss UTC"),
                Uptime = $"{uptime.Days}d {uptime.Hours}h {uptime.Minutes}m {uptime.Seconds}s",
                RuntimeVersion = runtimeVersion,
                FrameworkDescription = frameworkDescription,
                NeedsRestart = needsRestart.NeedsRestart,
                RestartReason = needsRestart.Reason
            };

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = System.Text.Json.JsonSerializer.Serialize(result, new System.Text.Json.JsonSerializerOptions
                        {
                            WriteIndented = true
                        }),
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error retrieving server information: {ex.Message}\n\nStack Trace:\n{ex.StackTrace}",
                        Type = "text"
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Extract build date from assembly attributes.
    /// </summary>
    private static DateTime GetBuildDate(Assembly assembly)
    {
        try
        {
            // Try to get build date from informational version attribute
            var infoVersionAttr = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
            if (infoVersionAttr != null && DateTime.TryParse(infoVersionAttr.InformationalVersion, out var infoDate))
            {
                return infoDate;
            }

            // Fallback: Use linked timestamp from PE header (if available)
            // For .NET assemblies, we'll use the file modified date as a proxy
            var location = assembly.Location;
            if (File.Exists(location))
            {
                return new FileInfo(location).LastWriteTimeUtc;
            }

            return DateTime.MinValue;
        }
        catch
        {
            return DateTime.MinValue;
        }
    }

    /// <summary>
    /// Detect if the binary on disk is newer than the running assembly.
    /// </summary>
    private static (bool NeedsRestart, string Reason) DetectBinaryMismatch(DateTime runningBuildDate, DateTime diskModifiedDate)
    {
        try
        {
            // If we can't determine dates, assume no restart needed
            if (runningBuildDate == DateTime.MinValue || diskModifiedDate == DateTime.MinValue)
            {
                return (false, "Unable to determine build timestamps");
            }

            // Compare timestamps (allow 2 second tolerance for filesystem timestamp precision)
            var timeDifference = (diskModifiedDate - runningBuildDate).TotalSeconds;

            if (timeDifference > 2)
            {
                return (true, $"Binary on disk is newer than running version by {Math.Abs(timeDifference):F0} seconds. Server restart recommended.");
            }

            return (false, "Running version matches disk binary");
        }
        catch (Exception ex)
        {
            return (false, $"Error checking binary mismatch: {ex.Message}");
        }
    }

    /// <summary>
    /// Kill all orphaned MSACCESS.EXE processes. Useful for cleaning up file locks after abnormal termination.
    /// This tool kills all MSACCESS.EXE processes that are not actively managed by the MCP server.
    /// </summary>
    [McpServerTool]
    [Description("Kill all orphaned MSACCESS.EXE processes to release file locks. Use this when database files are locked after abnormal termination.")]
    public static CallToolResult KillOrphanedAccessProcesses(IComInteropService comInteropService)
    {
        try
        {
            int killedCount = comInteropService.KillOrphanedProcesses();

            var result = new
            {
                ProcessesKilled = killedCount,
                Message = killedCount > 0
                    ? $"Successfully killed {killedCount} orphaned MSACCESS.EXE process(es). Database file locks should now be released."
                    : "No orphaned MSACCESS.EXE processes found. All processes are either managed by the MCP server or not related to this session.",
                Timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss UTC")
            };

            return new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = System.Text.Json.JsonSerializer.Serialize(result, new System.Text.Json.JsonSerializerOptions
                        {
                            WriteIndented = true
                        }),
                        Type = "text"
                    }
                ]
            };
        }
        catch (Exception ex)
        {
            return new CallToolResult
            {
                IsError = true,
                Content =
                [
                    new TextContentBlock
                    {
                        Text = $"Error killing orphaned processes: {ex.Message}\n\nStack Trace:\n{ex.StackTrace}",
                        Type = "text"
                    }
                ]
            };
        }
    }
}
