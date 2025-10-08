using System.ComponentModel;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Models;
using MS.Access.MCP.Server.Services;
using MS.Access.MCP.Server.Utilities;

namespace MS.Access.MCP.Server.Tools;

/// <summary>
/// MCP tools for advanced database administration operations on Access databases.
/// Includes compacting, analysis, backup, splitting, system table queries, and dependency analysis.
/// </summary>
[McpServerToolType]
public static class DatabaseAdminTools
{
    /// <summary>
    /// Create a backup copy of an Access database.
    /// </summary>
    [McpServerTool]
    [Description("Create a backup copy of an Access database file with verification")]
    public static CallToolResult BackupDatabase(
        IComInteropService comInteropService,
        ILogger logger,
        string databasePath,
        string backupPath)
    {
        try
        {
            // Validate parameters
            if (!ValidationHelper.ValidateRequired(databasePath, "Database path", out var pathError))
            {
                return CallToolResultFactory.Error("InvalidParameters", pathError!);
            }

            if (!ValidationHelper.ValidateRequired(backupPath, "Backup path", out var backupError))
            {
                return CallToolResultFactory.Error("InvalidParameters", backupError!);
            }

            if (!File.Exists(databasePath))
            {
                return CallToolResultFactory.Error(
                    "DatabaseNotFound",
                    $"Database file not found: {databasePath}",
                    helpText: "Ensure the database path is correct and accessible");
            }

            // Perform backup
            comInteropService.BackupDatabase(databasePath, backupPath);

            var backupInfo = new FileInfo(backupPath);
            logger.LogInformation("Database backed up successfully: {Source} -> {Backup} ({Size} bytes)",
                databasePath, backupPath, backupInfo.Length);

            return CallToolResultFactory.Success(
                $"Database backed up successfully",
                new
                {
                    SourcePath = databasePath,
                    BackupPath = backupPath,
                    BackupSize = backupInfo.Length,
                    BackupSizeMB = Math.Round(backupInfo.Length / 1024.0 / 1024.0, 2),
                    BackupDate = backupInfo.CreationTime
                });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to backup database from {Source} to {Backup}",
                databasePath, backupPath);
            return CallToolResultFactory.Error(
                "BackupFailed",
                "Failed to backup database",
                ex,
                "Ensure you have write permissions to the backup location");
        }
    }

    /// <summary>
    /// Compact and repair an Access database to reclaim disk space.
    /// </summary>
    [McpServerTool]
    [Description("Compact and repair an Access database to reclaim disk space and fix corruption. Database must not be open by other users.")]
    public static CallToolResult CompactDatabase(
        IComInteropService comInteropService,
        ILogger logger,
        string databasePath,
        string? backupPath = null)
    {
        try
        {
            // Validate parameters
            if (!ValidationHelper.ValidateRequired(databasePath, "Database path", out var pathError))
            {
                return CallToolResultFactory.Error("InvalidParameters", pathError!);
            }

            if (!File.Exists(databasePath))
            {
                return CallToolResultFactory.Error(
                    "DatabaseNotFound",
                    $"Database file not found: {databasePath}");
            }

            // Get original size
            long originalSize = new FileInfo(databasePath).Length;

            // Perform compact
            comInteropService.CompactDatabase(databasePath, backupPath);

            // Get new size
            long newSize = new FileInfo(databasePath).Length;
            long reclaimed = originalSize - newSize;
            double percentReclaimed = (reclaimed / (double)originalSize) * 100;

            logger.LogInformation("Database compacted: {Path}, reclaimed {Reclaimed} bytes ({Percent:F1}%)",
                databasePath, reclaimed, percentReclaimed);

            return CallToolResultFactory.Success(
                $"Database compacted successfully! Reclaimed {reclaimed / 1024 / 1024}MB ({percentReclaimed:F1}%)",
                new
                {
                    DatabasePath = databasePath,
                    OriginalSize = originalSize,
                    NewSize = newSize,
                    ReclaimedBytes = reclaimed,
                    ReclaimedMB = Math.Round(reclaimed / 1024.0 / 1024.0, 2),
                    PercentReclaimed = Math.Round(percentReclaimed, 1),
                    BackupCreated = !string.IsNullOrEmpty(backupPath),
                    BackupPath = backupPath
                });
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("locked"))
        {
            logger.LogWarning(ex, "Database is locked: {Path}", databasePath);
            return CallToolResultFactory.Error(
                "DatabaseLocked",
                "Database is locked by another process",
                ex,
                "Close Microsoft Access and any other applications using this database, then try again");
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("DAO"))
        {
            logger.LogWarning(ex, "DAO not available");
            return CallToolResultFactory.Error(
                "DaoNotAvailable",
                "DAO (Data Access Objects) is not installed",
                ex,
                "Install Microsoft Access Database Engine to use compact functionality");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to compact database: {Path}", databasePath);
            return CallToolResultFactory.Error(
                "CompactFailed",
                "Failed to compact database",
                ex);
        }
    }

    /// <summary>
    /// Get comprehensive database properties from DAO, ADOX, and file system.
    /// </summary>
    [McpServerTool]
    [Description("Get comprehensive database metadata and properties including file info, object counts, and DAO properties")]
    public static CallToolResult GetDatabaseProperties(
        IComInteropService comInteropService,
        ILogger logger,
        string databasePath)
    {
        try
        {
            // Validate parameters
            if (!ValidationHelper.ValidateRequired(databasePath, "Database path", out var pathError))
            {
                return CallToolResultFactory.Error("InvalidParameters", pathError!);
            }

            if (!File.Exists(databasePath))
            {
                return CallToolResultFactory.Error(
                    "DatabaseNotFound",
                    $"Database file not found: {databasePath}");
            }

            // Get properties
            var properties = comInteropService.GetDatabaseProperties(databasePath);

            logger.LogInformation("Retrieved {Count} database properties from {Path}",
                properties.Count, databasePath);

            return CallToolResultFactory.Success(
                $"Retrieved {properties.Count} database properties",
                properties);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get database properties: {Path}", databasePath);
            return CallToolResultFactory.Error(
                "OperationFailed",
                "Failed to get database properties",
                ex);
        }
    }

    /// <summary>
    /// Query Access system tables for low-level metadata.
    /// </summary>
    [McpServerTool]
    [Description("Query Access system tables (MSysObjects, MSysRelationships, MSysQueries, etc.) for low-level metadata. Limited to 1000 rows.")]
    public static CallToolResult QuerySystemTables(
        IComInteropService comInteropService,
        ILogger logger,
        string databasePath,
        string tableName)
    {
        try
        {
            // Validate parameters
            if (!ValidationHelper.ValidateRequired(databasePath, "Database path", out var pathError))
            {
                return CallToolResultFactory.Error("InvalidParameters", pathError!);
            }

            if (!ValidationHelper.ValidateRequired(tableName, "Table name", out var nameError))
            {
                return CallToolResultFactory.Error("InvalidParameters", nameError!);
            }

            if (!File.Exists(databasePath))
            {
                return CallToolResultFactory.Error(
                    "DatabaseNotFound",
                    $"Database file not found: {databasePath}");
            }

            // Query system table
            var results = comInteropService.QuerySystemTables(databasePath, tableName);
            var resultList = results.ToList();

            logger.LogInformation("Retrieved {Count} rows from system table {TableName}",
                resultList.Count, tableName);

            return CallToolResultFactory.Success(
                $"Retrieved {resultList.Count} row(s) from system table '{tableName}'",
                new
                {
                    TableName = tableName,
                    RowCount = resultList.Count,
                    Rows = resultList
                });
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("table"))
        {
            logger.LogWarning(ex, "System table {TableName} not found or not accessible", tableName);
            return CallToolResultFactory.Error(
                "SystemTableNotFound",
                $"System table '{tableName}' not found or not accessible",
                helpText: "Common system tables: MSysObjects, MSysRelationships, MSysQueries, MSysAccessObjects");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to query system table {TableName}", tableName);
            return CallToolResultFactory.Error(
                "QueryFailed",
                $"Failed to query system table '{tableName}'",
                ex);
        }
    }

    /// <summary>
    /// Analyze database health and provide optimization recommendations.
    /// </summary>
    [McpServerTool]
    [Description("Analyze database health, performance metrics, and provide optimization recommendations")]
    public static CallToolResult AnalyzeDatabase(
        IComInteropService comInteropService,
        ILogger logger,
        string databasePath)
    {
        try
        {
            // Validate parameters
            if (!ValidationHelper.ValidateRequired(databasePath, "Database path", out var pathError))
            {
                return CallToolResultFactory.Error("InvalidParameters", pathError!);
            }

            if (!File.Exists(databasePath))
            {
                return CallToolResultFactory.Error(
                    "DatabaseNotFound",
                    $"Database file not found: {databasePath}");
            }

            // Analyze database
            var analysis = comInteropService.AnalyzeDatabase(databasePath);

            logger.LogInformation("Database analysis complete: {Path}, {Tables} tables, {Forms} forms, {Size}MB",
                databasePath, analysis.TableCount, analysis.FormCount, analysis.FileSize / 1024 / 1024);

            // Format analysis result
            var result = new
            {
                FileSizeBytes = analysis.FileSize,
                FileSizeMB = Math.Round(analysis.FileSize / 1024.0 / 1024.0, 2),
                DataSizeBytes = analysis.DataSize,
                DataSizeMB = Math.Round(analysis.DataSize / 1024.0 / 1024.0, 2),
                FreeSpaceBytes = analysis.FreeSpace,
                FreeSpaceMB = Math.Round(analysis.FreeSpace / 1024.0 / 1024.0, 2),
                FreeSpacePercent = Math.Round((analysis.FreeSpace / (double)analysis.FileSize) * 100, 1),
                ObjectCounts = new
                {
                    Tables = analysis.TableCount,
                    Queries = analysis.QueryCount,
                    Forms = analysis.FormCount,
                    Reports = analysis.ReportCount,
                    Modules = analysis.ModuleCount
                },
                Recommendations = analysis.Recommendations,
                Warnings = analysis.Warnings
            };

            // Build summary message
            var message = $"Database Analysis Complete:\n" +
                         $"- File Size: {result.FileSizeMB}MB\n" +
                         $"- Free Space: {result.FreeSpaceMB}MB ({result.FreeSpacePercent}%)\n" +
                         $"- Objects: {analysis.TableCount} tables, {analysis.FormCount} forms, {analysis.ReportCount} reports, {analysis.ModuleCount} modules";

            if (analysis.Recommendations.Any())
            {
                message += $"\n\nRecommendations:\n- " + string.Join("\n- ", analysis.Recommendations);
            }

            if (analysis.Warnings.Any())
            {
                message += $"\n\nWarnings:\n- " + string.Join("\n- ", analysis.Warnings);
            }

            return CallToolResultFactory.Success(message, result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to analyze database: {Path}", databasePath);
            return CallToolResultFactory.Error(
                "AnalysisFailed",
                "Failed to analyze database",
                ex);
        }
    }

    /// <summary>
    /// Split database into front-end (UI) and back-end (data) for multi-user deployment.
    /// </summary>
    [McpServerTool]
    [Description("Split database into front-end (forms, reports, VBA) and back-end (tables, data) for multi-user deployment")]
    public static CallToolResult SplitDatabase(
        IComInteropService comInteropService,
        ILogger logger,
        string databasePath,
        string backendPath)
    {
        try
        {
            // Validate parameters
            if (!ValidationHelper.ValidateRequired(databasePath, "Database path", out var pathError))
            {
                return CallToolResultFactory.Error("InvalidParameters", pathError!);
            }

            if (!ValidationHelper.ValidateRequired(backendPath, "Backend path", out var backendError))
            {
                return CallToolResultFactory.Error("InvalidParameters", backendError!);
            }

            if (!File.Exists(databasePath))
            {
                return CallToolResultFactory.Error(
                    "DatabaseNotFound",
                    $"Database file not found: {databasePath}");
            }

            // Split database
            var result = comInteropService.SplitDatabase(databasePath, backendPath);

            logger.LogInformation("Database split: {Source} -> {Backend}, {Count} tables linked",
                databasePath, backendPath, result.TablesLinked);

            if (result.Success)
            {
                var frontendSize = new FileInfo(result.FrontendPath).Length;
                var backendSize = new FileInfo(result.BackendPath).Length;

                var summary = $"Database split successfully!\n\n" +
                             $"Frontend: {result.FrontendPath} ({Math.Round(frontendSize / 1024.0 / 1024.0, 2)}MB)\n" +
                             $"Backend: {result.BackendPath} ({Math.Round(backendSize / 1024.0 / 1024.0, 2)}MB)\n" +
                             $"Tables linked: {result.TablesLinked}\n\n" +
                             $"Messages:\n- " + string.Join("\n- ", result.Messages);

                return CallToolResultFactory.Success(
                    summary,
                    new
                    {
                        result.Success,
                        result.FrontendPath,
                        result.BackendPath,
                        result.TablesLinked,
                        FrontendSizeMB = Math.Round(frontendSize / 1024.0 / 1024.0, 2),
                        BackendSizeMB = Math.Round(backendSize / 1024.0 / 1024.0, 2),
                        result.Messages
                    });
            }
            else
            {
                return CallToolResultFactory.Error(
                    "SplitFailed",
                    "Database split failed",
                    helpText: string.Join("\n", result.Messages));
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to split database: {Source} -> {Backend}",
                databasePath, backendPath);
            return CallToolResultFactory.Error(
                "SplitFailed",
                "Failed to split database",
                ex);
        }
    }

    /// <summary>
    /// Get dependency graph for a database object showing what it uses and what uses it.
    /// </summary>
    [McpServerTool]
    [Description("Get comprehensive dependency graph showing what an object uses (dependencies) and what uses it (dependents)")]
    public static CallToolResult GetObjectDependencies(
        IComInteropService comInteropService,
        ILogger logger,
        string databasePath,
        string objectName)
    {
        try
        {
            // Validate parameters
            if (!ValidationHelper.ValidateRequired(databasePath, "Database path", out var pathError))
            {
                return CallToolResultFactory.Error("InvalidParameters", pathError!);
            }

            if (!ValidationHelper.ValidateRequired(objectName, "Object name", out var nameError))
            {
                return CallToolResultFactory.Error("InvalidParameters", nameError!);
            }

            if (!File.Exists(databasePath))
            {
                return CallToolResultFactory.Error(
                    "DatabaseNotFound",
                    $"Database file not found: {databasePath}");
            }

            // Get dependencies
            var dependencies = comInteropService.GetObjectDependencies(databasePath, objectName);

            logger.LogInformation("Found {DependenciesCount} dependencies and {DependentsCount} dependents for {Object}",
                dependencies.Dependencies.Count, dependencies.Dependents.Count, objectName);

            var summary = $"Dependency graph for '{objectName}' ({dependencies.ObjectType}):\n\n" +
                         $"Dependencies ({dependencies.Dependencies.Count} objects this uses):\n";

            if (dependencies.Dependencies.Any())
            {
                foreach (var dep in dependencies.Dependencies)
                {
                    summary += $"  - {dep.Name} ({dep.Type}) [{dep.RelationshipType}]\n";
                }
            }
            else
            {
                summary += "  (none)\n";
            }

            summary += $"\nDependents ({dependencies.Dependents.Count} objects that use this):\n";

            if (dependencies.Dependents.Any())
            {
                foreach (var dep in dependencies.Dependents)
                {
                    summary += $"  - {dep.Name} ({dep.Type}) [{dep.RelationshipType}]\n";
                }
            }
            else
            {
                summary += "  (none)\n";
            }

            return CallToolResultFactory.Success(
                summary,
                new
                {
                    dependencies.ObjectName,
                    dependencies.ObjectType,
                    DependencyCount = dependencies.Dependencies.Count,
                    DependentCount = dependencies.Dependents.Count,
                    dependencies.Dependencies,
                    dependencies.Dependents
                });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get dependencies for object {Object}", objectName);
            return CallToolResultFactory.Error(
                "DependencyAnalysisFailed",
                $"Failed to analyze dependencies for '{objectName}'",
                ex);
        }
    }
}
