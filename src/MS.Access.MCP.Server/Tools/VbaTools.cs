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
/// MCP tools for VBA code manipulation in Access databases.
/// </summary>
[McpServerToolType]
public static class VbaTools
{
    /// <summary>
    /// List all VBA modules in an Access database.
    /// </summary>
    [McpServerTool]
    [Description("List all VBA modules (standard, class, form) in an Access database with metadata")]
    public static CallToolResult ListVbaModules(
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
                    $"Database file not found: {databasePath}",
                    helpText: "Ensure the database path is correct and accessible");
            }

            // List modules
            var modules = comInteropService.ListVbaModules(databasePath);
            var moduleList = modules.ToList();

            logger.LogInformation("Found {Count} VBA modules in {Path}", moduleList.Count, databasePath);

            // Format response
            var modulesData = moduleList.Select(m => new
            {
                m.Name,
                Type = m.Type.ToString(),
                m.LineCount,
                m.HasCode
            });

            return CallToolResultFactory.Success(
                $"Found {moduleList.Count} VBA module(s)",
                modulesData);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Trust access"))
        {
            logger.LogWarning(ex, "VBA project access denied for {Path}", databasePath);
            return CallToolResultFactory.Error(
                "VbaAccessDenied",
                "Access to VBA project is not trusted",
                ex,
                "Enable 'Trust access to VBA project object model' in Access Options > Trust Center > Trust Center Settings > Macro Settings");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to list VBA modules in {Path}", databasePath);
            return CallToolResultFactory.Error(
                "OperationFailed",
                "Failed to list VBA modules",
                ex);
        }
    }

    /// <summary>
    /// Get VBA code from a specific module.
    /// </summary>
    [McpServerTool]
    [Description("Retrieve VBA source code from a specific module in an Access database")]
    public static CallToolResult GetVbaCode(
        IComInteropService comInteropService,
        ILogger logger,
        string databasePath,
        string moduleName)
    {
        try
        {
            // Validate parameters
            if (!ValidationHelper.ValidateRequired(databasePath, "Database path", out var pathError))
            {
                return CallToolResultFactory.Error("InvalidParameters", pathError!);
            }

            if (!ValidationHelper.ValidateRequired(moduleName, "Module name", out var nameError))
            {
                return CallToolResultFactory.Error("InvalidParameters", nameError!);
            }

            if (!File.Exists(databasePath))
            {
                return CallToolResultFactory.Error(
                    "DatabaseNotFound",
                    $"Database file not found: {databasePath}");
            }

            // Get VBA code
            var code = comInteropService.GetVbaCode(databasePath, moduleName);

            logger.LogInformation("Retrieved VBA code from module {Module} in {Path}",
                moduleName, databasePath);

            return CallToolResultFactory.Success(
                $"Retrieved VBA code from module '{moduleName}'",
                new { ModuleName = moduleName, Code = code, LineCount = code.Split('\n').Length });
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Trust access"))
        {
            logger.LogWarning(ex, "VBA project access denied for {Path}", databasePath);
            return CallToolResultFactory.Error(
                "VbaAccessDenied",
                "Access to VBA project is not trusted",
                ex,
                "Enable 'Trust access to VBA project object model' in Access Options");
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("module"))
        {
            logger.LogWarning(ex, "Module {Module} not found in {Path}", moduleName, databasePath);
            return CallToolResultFactory.Error(
                "ModuleNotFound",
                $"Module '{moduleName}' not found in database",
                helpText: "Use list_vba_modules to see available modules");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get VBA code from module {Module}", moduleName);
            return CallToolResultFactory.Error(
                "OperationFailed",
                $"Failed to get VBA code from module '{moduleName}'",
                ex);
        }
    }

    /// <summary>
    /// Set or replace VBA code in a module.
    /// </summary>
    [McpServerTool]
    [Description("Set or replace VBA source code in a specific module")]
    public static CallToolResult SetVbaCode(
        IComInteropService comInteropService,
        ILogger logger,
        string databasePath,
        string moduleName,
        string code)
    {
        try
        {
            // Validate parameters
            if (!ValidationHelper.ValidateRequired(databasePath, "Database path", out var pathError))
            {
                return CallToolResultFactory.Error("InvalidParameters", pathError!);
            }

            if (!ValidationHelper.ValidateRequired(moduleName, "Module name", out var nameError))
            {
                return CallToolResultFactory.Error("InvalidParameters", nameError!);
            }

            if (!File.Exists(databasePath))
            {
                return CallToolResultFactory.Error(
                    "DatabaseNotFound",
                    $"Database file not found: {databasePath}");
            }

            // Set VBA code
            comInteropService.SetVbaCode(databasePath, moduleName, code ?? string.Empty);

            int lineCount = (code ?? string.Empty).Split('\n').Length;
            logger.LogInformation("Set VBA code in module {Module} ({Lines} lines) in {Path}",
                moduleName, lineCount, databasePath);

            return CallToolResultFactory.Success(
                $"Successfully set VBA code in module '{moduleName}'",
                new { ModuleName = moduleName, LineCount = lineCount });
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Trust access"))
        {
            logger.LogWarning(ex, "VBA project access denied for {Path}", databasePath);
            return CallToolResultFactory.Error(
                "VbaAccessDenied",
                "Access to VBA project is not trusted",
                ex,
                "Enable 'Trust access to VBA project object model' in Access Options");
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("protected"))
        {
            logger.LogWarning(ex, "Module {Module} is protected", moduleName);
            return CallToolResultFactory.Error(
                "ModuleProtected",
                $"Module '{moduleName}' is protected and cannot be modified",
                helpText: "Remove VBA project protection to modify this module");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to set VBA code in module {Module}", moduleName);
            return CallToolResultFactory.Error(
                "OperationFailed",
                $"Failed to set VBA code in module '{moduleName}'",
                ex);
        }
    }

    /// <summary>
    /// Add a new VBA procedure to a module.
    /// </summary>
    [McpServerTool]
    [Description("Add a new Sub, Function, or Property procedure to a VBA module")]
    public static CallToolResult AddVbaProcedure(
        IComInteropService comInteropService,
        ILogger logger,
        string databasePath,
        string moduleName,
        string procedureName,
        string procedureType,
        string code)
    {
        try
        {
            // Validate parameters
            if (!ValidationHelper.ValidateRequired(databasePath, "Database path", out var pathError))
            {
                return CallToolResultFactory.Error("InvalidParameters", pathError!);
            }

            if (!ValidationHelper.ValidateRequired(moduleName, "Module name", out var nameError))
            {
                return CallToolResultFactory.Error("InvalidParameters", nameError!);
            }

            if (!ValidationHelper.ValidateRequired(procedureName, "Procedure name", out var procError))
            {
                return CallToolResultFactory.Error("InvalidParameters", procError!);
            }

            if (!ValidationHelper.ValidateRequired(procedureType, "Procedure type", out var typeError))
            {
                return CallToolResultFactory.Error("InvalidParameters", typeError!);
            }

            if (!File.Exists(databasePath))
            {
                return CallToolResultFactory.Error(
                    "DatabaseNotFound",
                    $"Database file not found: {databasePath}");
            }

            // Validate procedure type
            var validTypes = new[] { "sub", "function", "property" };
            if (!validTypes.Contains(procedureType.ToLowerInvariant()))
            {
                return CallToolResultFactory.Error(
                    "InvalidParameters",
                    $"Invalid procedure type: {procedureType}",
                    helpText: "Procedure type must be 'Sub', 'Function', or 'Property'");
            }

            // Add procedure
            comInteropService.AddVbaProcedure(databasePath, moduleName, procedureName,
                procedureType, code ?? string.Empty);

            logger.LogInformation("Added {Type} procedure {Procedure} to module {Module}",
                procedureType, procedureName, moduleName);

            return CallToolResultFactory.Success(
                $"Successfully added {procedureType} '{procedureName}' to module '{moduleName}'",
                new
                {
                    ModuleName = moduleName,
                    ProcedureName = procedureName,
                    ProcedureType = procedureType
                });
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Trust access"))
        {
            logger.LogWarning(ex, "VBA project access denied for {Path}", databasePath);
            return CallToolResultFactory.Error(
                "VbaAccessDenied",
                "Access to VBA project is not trusted",
                ex,
                "Enable 'Trust access to VBA project object model' in Access Options");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to add procedure {Procedure} to module {Module}",
                procedureName, moduleName);
            return CallToolResultFactory.Error(
                "OperationFailed",
                $"Failed to add procedure '{procedureName}'",
                ex);
        }
    }

    /// <summary>
    /// Export all VBA modules to text files.
    /// </summary>
    [McpServerTool]
    [Description("Export all VBA modules to text files (.bas, .cls, .frm) for version control")]
    public static CallToolResult ExportVbaToFiles(
        IComInteropService comInteropService,
        ILogger logger,
        string databasePath,
        string exportPath)
    {
        try
        {
            // Validate parameters
            if (!ValidationHelper.ValidateRequired(databasePath, "Database path", out var pathError))
            {
                return CallToolResultFactory.Error("InvalidParameters", pathError!);
            }

            if (!ValidationHelper.ValidateRequired(exportPath, "Export path", out var exportError))
            {
                return CallToolResultFactory.Error("InvalidParameters", exportError!);
            }

            if (!File.Exists(databasePath))
            {
                return CallToolResultFactory.Error(
                    "DatabaseNotFound",
                    $"Database file not found: {databasePath}");
            }

            // Export modules
            var exportedFiles = comInteropService.ExportVbaToFiles(databasePath, exportPath);

            logger.LogInformation("Exported {Count} VBA modules to {Path}",
                exportedFiles.Count, exportPath);

            return CallToolResultFactory.Success(
                $"Successfully exported {exportedFiles.Count} VBA module(s) to '{exportPath}'",
                exportedFiles.Select(kvp => new
                {
                    ModuleName = kvp.Key,
                    FilePath = kvp.Value
                }));
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Trust access"))
        {
            logger.LogWarning(ex, "VBA project access denied for {Path}", databasePath);
            return CallToolResultFactory.Error(
                "VbaAccessDenied",
                "Access to VBA project is not trusted",
                ex,
                "Enable 'Trust access to VBA project object model' in Access Options");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to export VBA modules from {Path}", databasePath);
            return CallToolResultFactory.Error(
                "OperationFailed",
                "Failed to export VBA modules",
                ex);
        }
    }

    /// <summary>
    /// Import VBA modules from text files.
    /// </summary>
    [McpServerTool]
    [Description("Import VBA modules from text files (.bas, .cls, .frm) into an Access database")]
    public static CallToolResult ImportVbaFromFiles(
        IComInteropService comInteropService,
        ILogger logger,
        string databasePath,
        string importPath)
    {
        try
        {
            // Validate parameters
            if (!ValidationHelper.ValidateRequired(databasePath, "Database path", out var pathError))
            {
                return CallToolResultFactory.Error("InvalidParameters", pathError!);
            }

            if (!ValidationHelper.ValidateRequired(importPath, "Import path", out var importError))
            {
                return CallToolResultFactory.Error("InvalidParameters", importError!);
            }

            if (!File.Exists(databasePath))
            {
                return CallToolResultFactory.Error(
                    "DatabaseNotFound",
                    $"Database file not found: {databasePath}");
            }

            if (!Directory.Exists(importPath))
            {
                return CallToolResultFactory.Error(
                    "DirectoryNotFound",
                    $"Import directory not found: {importPath}");
            }

            // Import modules
            var importedModules = comInteropService.ImportVbaFromFiles(databasePath, importPath);
            var moduleList = importedModules.ToList();

            logger.LogInformation("Imported {Count} VBA modules from {Path}",
                moduleList.Count, importPath);

            return CallToolResultFactory.Success(
                $"Successfully imported {moduleList.Count} VBA module(s) from '{importPath}'",
                moduleList.Select(name => new { ModuleName = name }));
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Trust access"))
        {
            logger.LogWarning(ex, "VBA project access denied for {Path}", databasePath);
            return CallToolResultFactory.Error(
                "VbaAccessDenied",
                "Access to VBA project is not trusted",
                ex,
                "Enable 'Trust access to VBA project object model' in Access Options");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to import VBA modules to {Path}", databasePath);
            return CallToolResultFactory.Error(
                "OperationFailed",
                "Failed to import VBA modules",
                ex);
        }
    }

    /// <summary>
    /// Get list of VBA references in the project.
    /// </summary>
    [McpServerTool]
    [Description("List all VBA references (libraries) in an Access database VBA project")]
    public static CallToolResult GetVbaReferences(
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

            // Get references
            var references = comInteropService.GetVbaReferences(databasePath);
            var refList = references.ToList();

            logger.LogInformation("Found {Count} VBA references in {Path}", refList.Count, databasePath);

            // Format response
            var referencesData = refList.Select(r => new
            {
                r.Name,
                r.Description,
                Version = $"{r.Major}.{r.Minor}",
                r.FullPath,
                r.Guid,
                r.IsBroken,
                r.IsBuiltIn
            });

            return CallToolResultFactory.Success(
                $"Found {refList.Count} VBA reference(s)",
                referencesData);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Trust access"))
        {
            logger.LogWarning(ex, "VBA project access denied for {Path}", databasePath);
            return CallToolResultFactory.Error(
                "VbaAccessDenied",
                "Access to VBA project is not trusted",
                ex,
                "Enable 'Trust access to VBA project object model' in Access Options");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get VBA references from {Path}", databasePath);
            return CallToolResultFactory.Error(
                "OperationFailed",
                "Failed to get VBA references",
                ex);
        }
    }

    /// <summary>
    /// Check for broken VBA references.
    /// </summary>
    [McpServerTool]
    [Description("Check for broken or missing VBA references in an Access database")]
    public static CallToolResult CheckBrokenReferences(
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

            // Check broken references
            var brokenReferences = comInteropService.CheckBrokenReferences(databasePath);
            var brokenList = brokenReferences.ToList();

            logger.LogInformation("Found {Count} broken VBA references in {Path}",
                brokenList.Count, databasePath);

            // Format response
            if (brokenList.Count == 0)
            {
                return CallToolResultFactory.Success(
                    "No broken references found",
                    new { BrokenReferenceCount = 0 });
            }

            var brokenData = brokenList.Select(r => new
            {
                r.Name,
                r.Description,
                r.FullPath
            });

            return CallToolResultFactory.Success(
                $"Found {brokenList.Count} broken reference(s)",
                brokenData);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Trust access"))
        {
            logger.LogWarning(ex, "VBA project access denied for {Path}", databasePath);
            return CallToolResultFactory.Error(
                "VbaAccessDenied",
                "Access to VBA project is not trusted",
                ex,
                "Enable 'Trust access to VBA project object model' in Access Options");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to check broken references in {Path}", databasePath);
            return CallToolResultFactory.Error(
                "OperationFailed",
                "Failed to check broken references",
                ex);
        }
    }

    /// <summary>
    /// Compile all VBA code in the project.
    /// </summary>
    [McpServerTool]
    [Description("Compile all VBA code in an Access database and report compilation errors")]
    public static CallToolResult CompileVba(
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

            // Compile VBA
            var result = comInteropService.CompileVba(databasePath);

            logger.LogInformation("VBA compilation {Status} for {Path}",
                result.Success ? "succeeded" : "failed", databasePath);

            if (result.Success)
            {
                return CallToolResultFactory.Success(
                    result.Message,
                    new { Success = true, ErrorCount = 0 });
            }
            else
            {
                var errorsData = result.Errors.Select(e => new
                {
                    e.ModuleName,
                    e.LineNumber,
                    e.Description,
                    e.Code
                });

                return CallToolResultFactory.Success(
                    $"Compilation failed with {result.Errors.Count} error(s)",
                    new
                    {
                        Success = false,
                        ErrorCount = result.Errors.Count,
                        Errors = errorsData
                    });
            }
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Trust access"))
        {
            logger.LogWarning(ex, "VBA project access denied for {Path}", databasePath);
            return CallToolResultFactory.Error(
                "VbaAccessDenied",
                "Access to VBA project is not trusted",
                ex,
                "Enable 'Trust access to VBA project object model' in Access Options");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to compile VBA in {Path}", databasePath);
            return CallToolResultFactory.Error(
                "OperationFailed",
                "Failed to compile VBA project",
                ex);
        }
    }

    /// <summary>
    /// Get VBA project properties.
    /// </summary>
    [McpServerTool]
    [Description("Get VBA project properties including name, description, protection status, and counts")]
    public static CallToolResult GetVbaProjectProperties(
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

            // Get project properties
            var projectInfo = comInteropService.GetVbaProjectProperties(databasePath);

            logger.LogInformation("Retrieved VBA project properties for {Name} in {Path}",
                projectInfo.Name, databasePath);

            return CallToolResultFactory.Success(
                $"Retrieved VBA project properties for '{projectInfo.Name}'",
                new
                {
                    projectInfo.Name,
                    projectInfo.Description,
                    projectInfo.HelpFile,
                    projectInfo.HelpContextId,
                    projectInfo.IsProtected,
                    projectInfo.ModuleCount,
                    projectInfo.ReferenceCount
                });
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Trust access"))
        {
            logger.LogWarning(ex, "VBA project access denied for {Path}", databasePath);
            return CallToolResultFactory.Error(
                "VbaAccessDenied",
                "Access to VBA project is not trusted",
                ex,
                "Enable 'Trust access to VBA project object model' in Access Options");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get VBA project properties from {Path}", databasePath);
            return CallToolResultFactory.Error(
                "OperationFailed",
                "Failed to get VBA project properties",
                ex);
        }
    }
}
