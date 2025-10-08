using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using MS.Access.MCP.Server.Models;

namespace MS.Access.MCP.Server.Services;

/// <summary>
/// Service for COM Interop operations on Access databases.
/// Uses dynamic COM Interop to access Microsoft Office Access Application object model
/// for VBA code manipulation, form/report management, and advanced database operations.
/// </summary>
public class ComInteropService : IComInteropService, IDisposable
{
    private readonly ILogger<ComInteropService> _logger;
    private readonly Dictionary<string, dynamic> _openApplications = new();
    private bool _disposed;

    public ComInteropService(ILogger<ComInteropService> logger)
    {
        _logger = logger;
    }

    // ========== VBA CODE MANIPULATION ==========

    /// <summary>
    /// Get list of all VBA modules in the database.
    /// </summary>
    public IEnumerable<VbaModuleInfo> ListVbaModules(string databasePath)
    {
        _logger.LogInformation("Listing VBA modules in database: {Path}", databasePath);

        var modules = new List<VbaModuleInfo>();
        dynamic? app = null;

        try
        {
            app = GetOrCreateApplication(databasePath);
            dynamic vbProject = app.VBE.ActiveVBProject;
            dynamic vbComponents = vbProject.VBComponents;

            foreach (dynamic component in vbComponents)
            {
                try
                {
                    var moduleInfo = new VbaModuleInfo
                    {
                        Name = component.Name,
                        Type = (VbaModuleType)component.Type,
                        LineCount = component.CodeModule.CountOfLines,
                        HasCode = component.CodeModule.CountOfLines > 0
                    };

                    modules.Add(moduleInfo);
                    _logger.LogDebug("Found module: {Name} (Type: {Type}, Lines: {Lines})",
                        moduleInfo.Name, moduleInfo.Type, moduleInfo.LineCount);
                }
                finally
                {
                    if (component != null)
                        Marshal.ReleaseComObject(component);
                }
            }

            if (vbComponents != null)
                Marshal.ReleaseComObject(vbComponents);
            if (vbProject != null)
                Marshal.ReleaseComObject(vbProject);

            _logger.LogInformation("Found {Count} VBA modules", modules.Count);
            return modules;
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error listing VBA modules");
            throw new InvalidOperationException(
                "Failed to access VBA project. Ensure 'Trust access to VBA project object model' is enabled in Access Trust Center settings.",
                ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error listing VBA modules");
            throw new InvalidOperationException($"Failed to list VBA modules: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get VBA code from a specific module.
    /// </summary>
    public string GetVbaCode(string databasePath, string moduleName)
    {
        _logger.LogInformation("Getting VBA code for module: {Module} in database: {Path}",
            moduleName, databasePath);

        dynamic? app = null;

        try
        {
            app = GetOrCreateApplication(databasePath);
            dynamic vbProject = app.VBE.ActiveVBProject;
            dynamic vbComponents = vbProject.VBComponents;
            dynamic component = vbComponents[moduleName];
            dynamic codeModule = component.CodeModule;

            int lineCount = codeModule.CountOfLines;
            string code = lineCount > 0 ? codeModule.Lines[1, lineCount] : string.Empty;

            // Release COM objects
            if (codeModule != null)
                Marshal.ReleaseComObject(codeModule);
            if (component != null)
                Marshal.ReleaseComObject(component);
            if (vbComponents != null)
                Marshal.ReleaseComObject(vbComponents);
            if (vbProject != null)
                Marshal.ReleaseComObject(vbProject);

            _logger.LogInformation("Retrieved {Lines} lines of code from module {Module}",
                lineCount, moduleName);
            return code;
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error getting VBA code for module {Module}", moduleName);
            throw new InvalidOperationException(
                $"Failed to access VBA module '{moduleName}'. Ensure the module exists and VBA project access is enabled.",
                ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting VBA code for module {Module}", moduleName);
            throw new InvalidOperationException($"Failed to get VBA code for module '{moduleName}': {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Set/replace VBA code in a module.
    /// </summary>
    public void SetVbaCode(string databasePath, string moduleName, string code)
    {
        _logger.LogInformation("Setting VBA code for module: {Module} in database: {Path}",
            moduleName, databasePath);

        dynamic? app = null;

        try
        {
            app = GetOrCreateApplication(databasePath);
            dynamic vbProject = app.VBE.ActiveVBProject;
            dynamic vbComponents = vbProject.VBComponents;
            dynamic component = vbComponents[moduleName];
            dynamic codeModule = component.CodeModule;

            // Delete all existing code
            int lineCount = codeModule.CountOfLines;
            if (lineCount > 0)
            {
                codeModule.DeleteLines(1, lineCount);
                _logger.LogDebug("Deleted {Lines} lines of existing code", lineCount);
            }

            // Insert new code
            if (!string.IsNullOrEmpty(code))
            {
                codeModule.InsertLines(1, code);
                int newLineCount = codeModule.CountOfLines;
                _logger.LogDebug("Inserted {Lines} lines of new code", newLineCount);
            }

            // Release COM objects
            if (codeModule != null)
                Marshal.ReleaseComObject(codeModule);
            if (component != null)
                Marshal.ReleaseComObject(component);
            if (vbComponents != null)
                Marshal.ReleaseComObject(vbComponents);
            if (vbProject != null)
                Marshal.ReleaseComObject(vbProject);

            _logger.LogInformation("VBA code set successfully for module {Module}", moduleName);
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error setting VBA code for module {Module}", moduleName);
            throw new InvalidOperationException(
                $"Failed to set VBA code for module '{moduleName}'. Ensure the module exists and is not protected.",
                ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting VBA code for module {Module}", moduleName);
            throw new InvalidOperationException($"Failed to set VBA code for module '{moduleName}': {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Add a new VBA procedure to a module.
    /// </summary>
    public void AddVbaProcedure(string databasePath, string moduleName, string procedureName,
        string procedureType, string code)
    {
        _logger.LogInformation("Adding VBA procedure {Procedure} to module: {Module}",
            procedureName, moduleName);

        dynamic? app = null;

        try
        {
            app = GetOrCreateApplication(databasePath);
            dynamic vbProject = app.VBE.ActiveVBProject;
            dynamic vbComponents = vbProject.VBComponents;
            dynamic component = vbComponents[moduleName];
            dynamic codeModule = component.CodeModule;

            // Build procedure header based on type
            string procedureHeader = procedureType.ToLowerInvariant() switch
            {
                "sub" => $"Public Sub {procedureName}()",
                "function" => $"Public Function {procedureName}() As Variant",
                "property" => $"Public Property Get {procedureName}() As Variant",
                _ => throw new ArgumentException($"Invalid procedure type: {procedureType}. Use 'Sub', 'Function', or 'Property'.")
            };

            string procedureFooter = procedureType.ToLowerInvariant() switch
            {
                "sub" => "End Sub",
                "function" => "End Function",
                "property" => "End Property",
                _ => "End Sub"
            };

            // Insert procedure at the end of the module
            int lineCount = codeModule.CountOfLines;
            int insertLine = lineCount > 0 ? lineCount + 1 : 1;

            codeModule.InsertLines(insertLine, procedureHeader);
            if (!string.IsNullOrEmpty(code))
            {
                codeModule.InsertLines(insertLine + 1, code);
            }
            codeModule.InsertLines(insertLine + 2, procedureFooter);

            // Release COM objects
            if (codeModule != null)
                Marshal.ReleaseComObject(codeModule);
            if (component != null)
                Marshal.ReleaseComObject(component);
            if (vbComponents != null)
                Marshal.ReleaseComObject(vbComponents);
            if (vbProject != null)
                Marshal.ReleaseComObject(vbProject);

            _logger.LogInformation("Added procedure {Procedure} to module {Module}",
                procedureName, moduleName);
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error adding procedure to module {Module}", moduleName);
            throw new InvalidOperationException(
                $"Failed to add procedure '{procedureName}' to module '{moduleName}'.",
                ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding procedure to module {Module}", moduleName);
            throw new InvalidOperationException(
                $"Failed to add procedure '{procedureName}': {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Export all VBA modules to text files.
    /// </summary>
    public Dictionary<string, string> ExportVbaToFiles(string databasePath, string exportPath)
    {
        _logger.LogInformation("Exporting VBA modules to: {ExportPath}", exportPath);

        var exportedFiles = new Dictionary<string, string>();
        dynamic? app = null;

        try
        {
            // Ensure export directory exists
            if (!Directory.Exists(exportPath))
            {
                Directory.CreateDirectory(exportPath);
                _logger.LogDebug("Created export directory: {Path}", exportPath);
            }

            app = GetOrCreateApplication(databasePath);
            dynamic vbProject = app.VBE.ActiveVBProject;
            dynamic vbComponents = vbProject.VBComponents;

            foreach (dynamic component in vbComponents)
            {
                try
                {
                    string moduleName = component.Name;
                    int moduleType = component.Type;

                    // Determine file extension based on module type
                    string extension = moduleType switch
                    {
                        1 => ".bas",     // Standard module
                        2 => ".cls",     // Class module
                        3 => ".frm",     // Form module
                        100 => ".bas",   // Document module
                        _ => ".txt"
                    };

                    string filePath = Path.Combine(exportPath, moduleName + extension);

                    // Export module
                    component.Export(filePath);
                    exportedFiles[moduleName] = filePath;

                    _logger.LogDebug("Exported module {Module} to {File}", moduleName, filePath);
                }
                finally
                {
                    if (component != null)
                        Marshal.ReleaseComObject(component);
                }
            }

            if (vbComponents != null)
                Marshal.ReleaseComObject(vbComponents);
            if (vbProject != null)
                Marshal.ReleaseComObject(vbProject);

            _logger.LogInformation("Exported {Count} VBA modules", exportedFiles.Count);
            return exportedFiles;
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error exporting VBA modules");
            throw new InvalidOperationException("Failed to export VBA modules. Ensure VBA project access is enabled.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting VBA modules");
            throw new InvalidOperationException($"Failed to export VBA modules: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Import VBA modules from text files.
    /// </summary>
    public IEnumerable<string> ImportVbaFromFiles(string databasePath, string importPath)
    {
        _logger.LogInformation("Importing VBA modules from: {ImportPath}", importPath);

        var importedModules = new List<string>();
        dynamic? app = null;

        try
        {
            if (!Directory.Exists(importPath))
            {
                throw new DirectoryNotFoundException($"Import directory not found: {importPath}");
            }

            app = GetOrCreateApplication(databasePath);
            dynamic vbProject = app.VBE.ActiveVBProject;
            dynamic vbComponents = vbProject.VBComponents;

            // Find all module files
            var moduleFiles = Directory.GetFiles(importPath, "*.bas")
                .Concat(Directory.GetFiles(importPath, "*.cls"))
                .Concat(Directory.GetFiles(importPath, "*.frm"));

            foreach (var filePath in moduleFiles)
            {
                try
                {
                    string fileName = Path.GetFileNameWithoutExtension(filePath);

                    // Check if module already exists and remove it
                    try
                    {
                        dynamic existingComponent = vbComponents[fileName];
                        vbComponents.Remove(existingComponent);
                        Marshal.ReleaseComObject(existingComponent);
                        _logger.LogDebug("Removed existing module {Module}", fileName);
                    }
                    catch
                    {
                        // Module doesn't exist, which is fine
                    }

                    // Import the module
                    vbComponents.Import(filePath);
                    importedModules.Add(fileName);
                    _logger.LogDebug("Imported module {Module} from {File}", fileName, filePath);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to import module from {File}", filePath);
                }
            }

            if (vbComponents != null)
                Marshal.ReleaseComObject(vbComponents);
            if (vbProject != null)
                Marshal.ReleaseComObject(vbProject);

            _logger.LogInformation("Imported {Count} VBA modules", importedModules.Count);
            return importedModules;
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error importing VBA modules");
            throw new InvalidOperationException("Failed to import VBA modules. Ensure VBA project access is enabled.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing VBA modules");
            throw new InvalidOperationException($"Failed to import VBA modules: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get list of VBA references in the project.
    /// </summary>
    public IEnumerable<VbaReferenceInfo> GetVbaReferences(string databasePath)
    {
        _logger.LogInformation("Getting VBA references for database: {Path}", databasePath);

        var references = new List<VbaReferenceInfo>();
        dynamic? app = null;

        try
        {
            app = GetOrCreateApplication(databasePath);
            dynamic vbProject = app.VBE.ActiveVBProject;
            dynamic vbReferences = vbProject.References;

            foreach (dynamic reference in vbReferences)
            {
                try
                {
                    var refInfo = new VbaReferenceInfo
                    {
                        Name = reference.Name,
                        Description = reference.Description ?? string.Empty,
                        FullPath = reference.FullPath ?? string.Empty,
                        Guid = reference.Guid ?? string.Empty,
                        Major = reference.Major,
                        Minor = reference.Minor,
                        IsBroken = reference.IsBroken,
                        IsBuiltIn = reference.BuiltIn
                    };

                    references.Add(refInfo);
                    _logger.LogDebug("Found reference: {Name} v{Major}.{Minor} (Broken: {Broken})",
                        refInfo.Name, refInfo.Major, refInfo.Minor, refInfo.IsBroken);
                }
                finally
                {
                    if (reference != null)
                        Marshal.ReleaseComObject(reference);
                }
            }

            if (vbReferences != null)
                Marshal.ReleaseComObject(vbReferences);
            if (vbProject != null)
                Marshal.ReleaseComObject(vbProject);

            _logger.LogInformation("Found {Count} VBA references", references.Count);
            return references;
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error getting VBA references");
            throw new InvalidOperationException("Failed to access VBA references. Ensure VBA project access is enabled.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting VBA references");
            throw new InvalidOperationException($"Failed to get VBA references: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Check for broken VBA references.
    /// </summary>
    public IEnumerable<VbaReferenceInfo> CheckBrokenReferences(string databasePath)
    {
        _logger.LogInformation("Checking for broken VBA references in database: {Path}", databasePath);

        var allReferences = GetVbaReferences(databasePath);
        var brokenReferences = allReferences.Where(r => r.IsBroken).ToList();

        _logger.LogInformation("Found {Count} broken references", brokenReferences.Count);
        return brokenReferences;
    }

    /// <summary>
    /// Compile all VBA code in the project.
    /// </summary>
    public VbaCompilationResult CompileVba(string databasePath)
    {
        _logger.LogInformation("Compiling VBA project in database: {Path}", databasePath);

        dynamic? app = null;
        var result = new VbaCompilationResult();

        try
        {
            app = GetOrCreateApplication(databasePath);
            dynamic vbProject = app.VBE.ActiveVBProject;

            try
            {
                // Attempt to compile
                app.RunCommand(501); // acCmdCompileAllModules

                result.Success = true;
                result.Message = "VBA project compiled successfully";
                _logger.LogInformation("VBA compilation succeeded");
            }
            catch (COMException ex)
            {
                result.Success = false;
                result.Message = "VBA compilation failed";

                // Try to get compilation errors
                result.Errors.Add(new VbaCompilationError
                {
                    ModuleName = "Unknown",
                    LineNumber = 0,
                    Description = ex.Message,
                    Code = ex.ErrorCode.ToString("X")
                });

                _logger.LogWarning(ex, "VBA compilation failed");
            }

            if (vbProject != null)
                Marshal.ReleaseComObject(vbProject);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error compiling VBA project");

            result.Success = false;
            result.Message = $"Failed to compile VBA project: {ex.Message}";
            return result;
        }
    }

    /// <summary>
    /// Get VBA project properties.
    /// </summary>
    public VbaProjectInfo GetVbaProjectProperties(string databasePath)
    {
        _logger.LogInformation("Getting VBA project properties for database: {Path}", databasePath);

        dynamic? app = null;

        try
        {
            app = GetOrCreateApplication(databasePath);
            dynamic vbProject = app.VBE.ActiveVBProject;

            var projectInfo = new VbaProjectInfo
            {
                Name = vbProject.Name,
                Description = vbProject.Description ?? string.Empty,
                HelpFile = vbProject.HelpFile ?? string.Empty,
                HelpContextId = vbProject.HelpContextId,
                IsProtected = vbProject.Protection == 1,
                ModuleCount = vbProject.VBComponents.Count,
                ReferenceCount = vbProject.References.Count
            };

            if (vbProject != null)
                Marshal.ReleaseComObject(vbProject);

            _logger.LogInformation("Retrieved VBA project properties: {Name} ({Modules} modules, {Refs} references)",
                projectInfo.Name, projectInfo.ModuleCount, projectInfo.ReferenceCount);

            return projectInfo;
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error getting VBA project properties");
            throw new InvalidOperationException("Failed to access VBA project properties. Ensure VBA project access is enabled.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting VBA project properties");
            throw new InvalidOperationException($"Failed to get VBA project properties: {ex.Message}", ex);
        }
    }

    // ========== FORMS AND REPORTS (Phase 4) ==========

    public IEnumerable<string> ListForms(string databasePath)
    {
        throw new NotImplementedException("Forms functionality will be implemented in Phase 4");
    }

    public IEnumerable<string> ListReports(string databasePath)
    {
        throw new NotImplementedException("Reports functionality will be implemented in Phase 4");
    }

    public IEnumerable<ControlInfo> GetFormControls(string databasePath, string formName)
    {
        throw new NotImplementedException("Forms functionality will be implemented in Phase 4");
    }

    public Dictionary<string, object> GetControlProperties(string databasePath, string formName, string controlName)
    {
        throw new NotImplementedException("Forms functionality will be implemented in Phase 4");
    }

    public void ExportFormToText(string databasePath, string formName, string exportPath)
    {
        throw new NotImplementedException("Forms functionality will be implemented in Phase 4");
    }

    public void ImportFormFromText(string databasePath, string formName, string importPath)
    {
        throw new NotImplementedException("Forms functionality will be implemented in Phase 4");
    }

    public void ExportReportToText(string databasePath, string reportName, string exportPath)
    {
        throw new NotImplementedException("Reports functionality will be implemented in Phase 4");
    }

    public void ImportReportFromText(string databasePath, string reportName, string importPath)
    {
        throw new NotImplementedException("Reports functionality will be implemented in Phase 4");
    }

    // ========== ADVANCED OPERATIONS (Phase 5) ==========

    public void CompactDatabase(string databasePath, string? backupPath = null)
    {
        throw new NotImplementedException("Database compacting will be implemented in Phase 5");
    }

    public DatabaseAnalysisResult AnalyzeDatabase(string databasePath)
    {
        throw new NotImplementedException("Database analysis will be implemented in Phase 5");
    }

    public Dictionary<string, object> GetDatabaseProperties(string databasePath)
    {
        throw new NotImplementedException("Database properties will be implemented in Phase 5");
    }

    public void BackupDatabase(string databasePath, string backupPath)
    {
        throw new NotImplementedException("Database backup will be implemented in Phase 5");
    }

    public DatabaseSplitResult SplitDatabase(string databasePath, string backendPath)
    {
        throw new NotImplementedException("Database splitting will be implemented in Phase 5");
    }

    public IEnumerable<Dictionary<string, object>> QuerySystemTables(string databasePath, string tableName)
    {
        throw new NotImplementedException("System table querying will be implemented in Phase 5");
    }

    public ObjectDependencyInfo GetObjectDependencies(string databasePath, string objectName)
    {
        throw new NotImplementedException("Dependency analysis will be implemented in Phase 5");
    }

    // ========== HELPER METHODS ==========

    /// <summary>
    /// Get or create an Access Application instance for the specified database.
    /// </summary>
    private dynamic GetOrCreateApplication(string databasePath)
    {
        if (!File.Exists(databasePath))
        {
            throw new FileNotFoundException($"Database file not found: {databasePath}");
        }

        // Check if we already have an app instance for this database
        string key = databasePath.ToLowerInvariant();
        if (_openApplications.TryGetValue(key, out dynamic? existingApp))
        {
            return existingApp;
        }

        // Create new Access Application instance
        _logger.LogDebug("Creating new Access.Application instance");

        var accessType = Type.GetTypeFromProgID("Access.Application");
        if (accessType == null)
        {
            throw new InvalidOperationException(
                "Microsoft Access is not installed or not properly registered. " +
                "Install Microsoft Access or Access Runtime to use VBA functionality.");
        }

        dynamic app = Activator.CreateInstance(accessType)!;

        // Open the database
        _logger.LogDebug("Opening database: {Path}", databasePath);
        app.OpenCurrentDatabase(databasePath, false); // false = shared mode
        app.Visible = false; // Keep Access hidden

        _openApplications[key] = app;
        return app;
    }

    /// <summary>
    /// Close a specific database application.
    /// </summary>
    private void CloseApplication(string databasePath)
    {
        string key = databasePath.ToLowerInvariant();
        if (_openApplications.TryGetValue(key, out dynamic? app))
        {
            try
            {
                _logger.LogDebug("Closing database: {Path}", databasePath);
                app.CloseCurrentDatabase();
                app.Quit();
                Marshal.ReleaseComObject(app);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error closing Access application for {Path}", databasePath);
            }
            finally
            {
                _openApplications.Remove(key);
            }
        }
    }

    /// <summary>
    /// Close all open database applications.
    /// </summary>
    private void CloseAllApplications()
    {
        foreach (var kvp in _openApplications.ToList())
        {
            try
            {
                dynamic app = kvp.Value;
                app.CloseCurrentDatabase();
                app.Quit();
                Marshal.ReleaseComObject(app);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error closing Access application for {Path}", kvp.Key);
            }
        }

        _openApplications.Clear();
    }

    // ========== DISPOSE PATTERN ==========

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                // Close all open Access applications
                CloseAllApplications();
            }

            _disposed = true;
        }
    }

    ~ComInteropService()
    {
        Dispose(false);
    }
}
