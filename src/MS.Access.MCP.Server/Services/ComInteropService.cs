using System.Runtime.InteropServices;
using System.Diagnostics;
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
    private readonly Dictionary<string, int> _processIds = new();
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

    // Access object type constants
    private const int acForm = 2;
    private const int acReport = 3;
    private const int acDesign = 1;
    private const int acFormEdit = 0;
    private const int acHidden = 1;
    private const int acSaveNo = 2;

    /// <summary>
    /// Get list of all forms in the database.
    /// </summary>
    public IEnumerable<FormInfo> ListForms(string databasePath)
    {
        _logger.LogInformation("Listing forms in database: {Path}", databasePath);

        var forms = new List<FormInfo>();
        dynamic? app = null;

        try
        {
            app = GetOrCreateApplication(databasePath);
            dynamic currentProject = app.CurrentProject;
            dynamic allForms = currentProject.AllForms;

            foreach (dynamic formObj in allForms)
            {
                try
                {
                    var formInfo = new FormInfo
                    {
                        Name = formObj.Name,
                        IsLoaded = formObj.IsLoaded,
                        DateCreated = formObj.DateCreated,
                        DateModified = formObj.DateModified,
                        Type = "Form"
                    };

                    forms.Add(formInfo);
                    _logger.LogDebug("Found form: {Name} (Loaded: {IsLoaded}, Modified: {Modified})",
                        formInfo.Name, formInfo.IsLoaded, formInfo.DateModified);
                }
                finally
                {
                    if (formObj != null)
                        Marshal.ReleaseComObject(formObj);
                }
            }

            if (allForms != null)
                Marshal.ReleaseComObject(allForms);
            if (currentProject != null)
                Marshal.ReleaseComObject(currentProject);

            _logger.LogInformation("Found {Count} forms", forms.Count);
            return forms;
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error listing forms");
            throw new InvalidOperationException($"Failed to list forms: {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error listing forms");
            throw new InvalidOperationException($"Failed to list forms: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get list of all reports in the database.
    /// </summary>
    public IEnumerable<ReportInfo> ListReports(string databasePath)
    {
        _logger.LogInformation("Listing reports in database: {Path}", databasePath);

        var reports = new List<ReportInfo>();
        dynamic? app = null;

        try
        {
            app = GetOrCreateApplication(databasePath);
            dynamic currentProject = app.CurrentProject;
            dynamic allReports = currentProject.AllReports;

            foreach (dynamic reportObj in allReports)
            {
                try
                {
                    var reportInfo = new ReportInfo
                    {
                        Name = reportObj.Name,
                        IsLoaded = reportObj.IsLoaded,
                        DateCreated = reportObj.DateCreated,
                        DateModified = reportObj.DateModified,
                        Type = "Report"
                    };

                    reports.Add(reportInfo);
                    _logger.LogDebug("Found report: {Name} (Loaded: {IsLoaded}, Modified: {Modified})",
                        reportInfo.Name, reportInfo.IsLoaded, reportInfo.DateModified);
                }
                finally
                {
                    if (reportObj != null)
                        Marshal.ReleaseComObject(reportObj);
                }
            }

            if (allReports != null)
                Marshal.ReleaseComObject(allReports);
            if (currentProject != null)
                Marshal.ReleaseComObject(currentProject);

            _logger.LogInformation("Found {Count} reports", reports.Count);
            return reports;
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error listing reports");
            throw new InvalidOperationException($"Failed to list reports: {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error listing reports");
            throw new InvalidOperationException($"Failed to list reports: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get all controls on a form.
    /// </summary>
    public IEnumerable<ControlInfo> GetFormControls(string databasePath, string formName)
    {
        _logger.LogInformation("Getting controls for form: {FormName} in database: {Path}",
            formName, databasePath);

        var controls = new List<ControlInfo>();
        dynamic? app = null;
        dynamic? doCmd = null;
        bool formOpened = false;

        try
        {
            app = GetOrCreateApplication(databasePath);
            doCmd = app.DoCmd;

            // Open form in design view (hidden)
            doCmd.OpenForm(formName, acDesign, Type.Missing, Type.Missing, acFormEdit, acHidden);
            formOpened = true;

            dynamic forms = app.Forms;
            dynamic form = forms[formName];
            dynamic formControls = form.Controls;

            foreach (dynamic control in formControls)
            {
                try
                {
                    var controlInfo = new ControlInfo
                    {
                        Name = control.Name,
                        ControlType = GetControlTypeName(control.ControlType),
                        Left = control.Left,
                        Top = control.Top,
                        Width = control.Width,
                        Height = control.Height,
                        Visible = true,
                        Enabled = true
                    };

                    // Try to get caption (not all controls have this property)
                    try
                    {
                        controlInfo.Caption = control.Properties["Caption"].Value?.ToString() ?? string.Empty;
                    }
                    catch
                    {
                        controlInfo.Caption = string.Empty;
                    }

                    // Try to get visible property
                    try
                    {
                        controlInfo.Visible = control.Properties["Visible"].Value;
                    }
                    catch
                    {
                        // Use default
                    }

                    // Try to get enabled property
                    try
                    {
                        controlInfo.Enabled = control.Properties["Enabled"].Value;
                    }
                    catch
                    {
                        // Use default
                    }

                    controls.Add(controlInfo);
                    _logger.LogDebug("Found control: {Name} (Type: {Type})",
                        controlInfo.Name, controlInfo.ControlType);
                }
                finally
                {
                    if (control != null)
                        Marshal.ReleaseComObject(control);
                }
            }

            if (formControls != null)
                Marshal.ReleaseComObject(formControls);
            if (form != null)
                Marshal.ReleaseComObject(form);
            if (forms != null)
                Marshal.ReleaseComObject(forms);

            _logger.LogInformation("Found {Count} controls on form {FormName}", controls.Count, formName);
            return controls;
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error getting form controls");
            throw new InvalidOperationException($"Failed to get form controls: {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting form controls");
            throw new InvalidOperationException($"Failed to get form controls: {ex.Message}", ex);
        }
        finally
        {
            // Close form without saving
            if (formOpened && doCmd != null)
            {
                try
                {
                    doCmd.Close(acForm, formName, acSaveNo);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to close form {FormName}", formName);
                }
            }

            if (doCmd != null)
                Marshal.ReleaseComObject(doCmd);
        }
    }

    /// <summary>
    /// Helper method to get control type name from Access control type constant.
    /// </summary>
    private string GetControlTypeName(int controlType)
    {
        return controlType switch
        {
            100 => "Label",
            104 => "Rectangle",
            106 => "Line",
            107 => "Image",
            108 => "CommandButton",
            109 => "TextBox",
            110 => "OptionGroup",
            111 => "ComboBox",
            112 => "ListBox",
            113 => "SubForm",
            114 => "BoundObjectFrame",
            122 => "PageBreak",
            123 => "TabControl",
            124 => "Page",
            125 => "ToggleButton",
            126 => "CheckBox",
            127 => "OptionButton",
            128 => "CustomControl",
            129 => "WebBrowser",
            130 => "NavigationControl",
            131 => "NavigationButton",
            _ => $"Unknown ({controlType})"
        };
    }

    /// <summary>
    /// Get properties of a specific control on a form.
    /// </summary>
    public Dictionary<string, object> GetControlProperties(string databasePath, string formName, string controlName)
    {
        _logger.LogInformation("Getting properties for control: {ControlName} on form: {FormName} in database: {Path}",
            controlName, formName, databasePath);

        var properties = new Dictionary<string, object>();
        dynamic? app = null;
        dynamic? doCmd = null;
        bool formOpened = false;

        try
        {
            app = GetOrCreateApplication(databasePath);
            doCmd = app.DoCmd;

            // Open form in design view (hidden)
            doCmd.OpenForm(formName, acDesign, Type.Missing, Type.Missing, acFormEdit, acHidden);
            formOpened = true;

            dynamic forms = app.Forms;
            dynamic form = forms[formName];
            dynamic formControls = form.Controls;
            dynamic control = formControls[controlName];
            dynamic controlProperties = control.Properties;

            foreach (dynamic prop in controlProperties)
            {
                try
                {
                    string propName = prop.Name;
                    object? propValue = prop.Value;

                    // Skip complex object types that can't be serialized
                    if (propValue != null && !IsSerializableType(propValue))
                    {
                        properties[propName] = propValue.ToString() ?? string.Empty;
                    }
                    else
                    {
                        properties[propName] = propValue ?? string.Empty;
                    }

                    _logger.LogDebug("Property: {Name} = {Value}", propName, propValue);
                }
                catch (Exception ex)
                {
                    // Some properties may not be readable - skip them
                    _logger.LogDebug("Skipped property (not readable): {Error}", ex.Message);
                }
                finally
                {
                    if (prop != null)
                        Marshal.ReleaseComObject(prop);
                }
            }

            if (controlProperties != null)
                Marshal.ReleaseComObject(controlProperties);
            if (control != null)
                Marshal.ReleaseComObject(control);
            if (formControls != null)
                Marshal.ReleaseComObject(formControls);
            if (form != null)
                Marshal.ReleaseComObject(form);
            if (forms != null)
                Marshal.ReleaseComObject(forms);

            _logger.LogInformation("Retrieved {Count} properties for control {ControlName}", properties.Count, controlName);
            return properties;
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error getting control properties");
            throw new InvalidOperationException($"Failed to get control properties: {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting control properties");
            throw new InvalidOperationException($"Failed to get control properties: {ex.Message}", ex);
        }
        finally
        {
            // Close form without saving
            if (formOpened && doCmd != null)
            {
                try
                {
                    doCmd.Close(acForm, formName, acSaveNo);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to close form {FormName}", formName);
                }
            }

            if (doCmd != null)
                Marshal.ReleaseComObject(doCmd);
        }
    }

    /// <summary>
    /// Helper method to check if a type is serializable for JSON output.
    /// </summary>
    private bool IsSerializableType(object value)
    {
        var type = value.GetType();
        return type.IsPrimitive || type == typeof(string) || type == typeof(DateTime) ||
               type == typeof(decimal) || type == typeof(Guid);
    }

    /// <summary>
    /// Export a form to text file for version control.
    /// </summary>
    public void ExportFormToText(string databasePath, string formName, string exportPath)
    {
        _logger.LogInformation("Exporting form: {FormName} to {ExportPath}", formName, exportPath);

        dynamic? app = null;

        try
        {
            app = GetOrCreateApplication(databasePath);

            // Ensure export directory exists
            var directory = Path.GetDirectoryName(exportPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // Export form using SaveAsText
            app.SaveAsText(acForm, formName, exportPath);

            var fileInfo = new FileInfo(exportPath);
            _logger.LogInformation("Form {FormName} exported successfully ({Size} bytes)", formName, fileInfo.Length);
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error exporting form");
            throw new InvalidOperationException($"Failed to export form: {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting form");
            throw new InvalidOperationException($"Failed to export form: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Import a form from text file.
    /// </summary>
    public void ImportFormFromText(string databasePath, string formName, string importPath)
    {
        _logger.LogInformation("Importing form: {FormName} from {ImportPath}", formName, importPath);

        dynamic? app = null;

        try
        {
            if (!File.Exists(importPath))
            {
                throw new FileNotFoundException($"Import file not found: {importPath}");
            }

            app = GetOrCreateApplication(databasePath);

            // Import form using LoadFromText
            app.LoadFromText(acForm, formName, importPath);

            _logger.LogInformation("Form {FormName} imported successfully", formName);
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error importing form");
            throw new InvalidOperationException($"Failed to import form: {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing form");
            throw new InvalidOperationException($"Failed to import form: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Export a report to text file for version control.
    /// </summary>
    public void ExportReportToText(string databasePath, string reportName, string exportPath)
    {
        _logger.LogInformation("Exporting report: {ReportName} to {ExportPath}", reportName, exportPath);

        dynamic? app = null;

        try
        {
            app = GetOrCreateApplication(databasePath);

            // Ensure export directory exists
            var directory = Path.GetDirectoryName(exportPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // Export report using SaveAsText
            app.SaveAsText(acReport, reportName, exportPath);

            var fileInfo = new FileInfo(exportPath);
            _logger.LogInformation("Report {ReportName} exported successfully ({Size} bytes)", reportName, fileInfo.Length);
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error exporting report");
            throw new InvalidOperationException($"Failed to export report: {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting report");
            throw new InvalidOperationException($"Failed to export report: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Import a report from text file.
    /// </summary>
    public void ImportReportFromText(string databasePath, string reportName, string importPath)
    {
        _logger.LogInformation("Importing report: {ReportName} from {ImportPath}", reportName, importPath);

        dynamic? app = null;

        try
        {
            if (!File.Exists(importPath))
            {
                throw new FileNotFoundException($"Import file not found: {importPath}");
            }

            app = GetOrCreateApplication(databasePath);

            // Import report using LoadFromText
            app.LoadFromText(acReport, reportName, importPath);

            _logger.LogInformation("Report {ReportName} imported successfully", reportName);
        }
        catch (COMException ex)
        {
            _logger.LogError(ex, "COM error importing report");
            throw new InvalidOperationException($"Failed to import report: {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing report");
            throw new InvalidOperationException($"Failed to import report: {ex.Message}", ex);
        }
    }

    // ========== ADVANCED OPERATIONS (Phase 5) ==========

    /// <summary>
    /// Create backup of database using file copy.
    /// </summary>
    public void BackupDatabase(string databasePath, string backupPath)
    {
        _logger.LogInformation("Backing up database from {Source} to {Destination}", databasePath, backupPath);

        try
        {
            // Validate source database exists
            if (!File.Exists(databasePath))
            {
                throw new FileNotFoundException($"Source database not found: {databasePath}");
            }

            // Ensure backup directory exists
            var backupDir = Path.GetDirectoryName(backupPath);
            if (!string.IsNullOrEmpty(backupDir) && !Directory.Exists(backupDir))
            {
                Directory.CreateDirectory(backupDir);
                _logger.LogDebug("Created backup directory: {Directory}", backupDir);
            }

            // Perform file copy
            File.Copy(databasePath, backupPath, true);

            // Verify backup
            var sourceSize = new FileInfo(databasePath).Length;
            var backupSize = new FileInfo(backupPath).Length;

            if (sourceSize != backupSize)
            {
                throw new InvalidOperationException(
                    $"Backup verification failed: Source size ({sourceSize}) != Backup size ({backupSize})");
            }

            _logger.LogInformation("Database backed up successfully. Size: {Size} bytes", backupSize);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error backing up database");
            throw new InvalidOperationException($"Failed to backup database: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Compact and repair database using DAO DBEngine.
    /// </summary>
    public void CompactDatabase(string databasePath, string? backupPath = null)
    {
        _logger.LogInformation("Compacting database: {Path}", databasePath);

        try
        {
            // Validate database exists
            if (!File.Exists(databasePath))
            {
                throw new FileNotFoundException($"Database not found: {databasePath}");
            }

            // Create backup if requested
            if (!string.IsNullOrEmpty(backupPath))
            {
                BackupDatabase(databasePath, backupPath);
                _logger.LogInformation("Backup created before compacting");
            }

            // Close any open connections to this database
            CloseApplication(databasePath);

            // Get original file size
            long originalSize = new FileInfo(databasePath).Length;

            // Create temporary path for compacted database
            string tempPath = Path.Combine(Path.GetTempPath(), $"compact_{Guid.NewGuid()}.accdb");

            try
            {
                // Create DAO DBEngine instance
                Type? daoEngineType = Type.GetTypeFromProgID("DAO.DBEngine.120");
                if (daoEngineType == null)
                {
                    // Try older version
                    daoEngineType = Type.GetTypeFromProgID("DAO.DBEngine.36");
                }

                if (daoEngineType == null)
                {
                    throw new InvalidOperationException(
                        "DAO is not installed. Install Microsoft Access Database Engine to use compact functionality.");
                }

                dynamic daoEngine = Activator.CreateInstance(daoEngineType)!;

                try
                {
                    // Compact database
                    // Parameters: source, destination, locale (optional), options (optional)
                    daoEngine.CompactDatabase(databasePath, tempPath);

                    _logger.LogDebug("Database compacted to temporary file: {TempPath}", tempPath);

                    // Replace original with compacted version
                    File.Delete(databasePath);
                    File.Move(tempPath, databasePath);

                    // Get new file size
                    long newSize = new FileInfo(databasePath).Length;
                    long reclaimed = originalSize - newSize;

                    _logger.LogInformation(
                        "Database compacted successfully. Original: {Original} bytes, New: {New} bytes, Reclaimed: {Reclaimed} bytes ({Percent:F1}%)",
                        originalSize, newSize, reclaimed, (reclaimed / (double)originalSize) * 100);
                }
                finally
                {
                    Marshal.ReleaseComObject(daoEngine);
                }
            }
            finally
            {
                // Clean up temp file if it still exists
                if (File.Exists(tempPath))
                {
                    try
                    {
                        File.Delete(tempPath);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to delete temporary file: {TempPath}", tempPath);
                    }
                }
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogError(ex, "Database is locked or access denied");
            throw new InvalidOperationException(
                "Failed to compact database: File is locked by another process. Close all connections and try again.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error compacting database");
            throw new InvalidOperationException($"Failed to compact database: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get comprehensive database properties from DAO, ADOX, and file system.
    /// </summary>
    public Dictionary<string, object> GetDatabaseProperties(string databasePath)
    {
        _logger.LogInformation("Getting database properties: {Path}", databasePath);

        var properties = new Dictionary<string, object>();
        dynamic? app = null;

        try
        {
            // Validate database exists
            if (!File.Exists(databasePath))
            {
                throw new FileNotFoundException($"Database not found: {databasePath}");
            }

            // File-level properties
            var fileInfo = new FileInfo(databasePath);
            properties["File.Name"] = fileInfo.Name;
            properties["File.Size"] = fileInfo.Length;
            properties["File.SizeMB"] = Math.Round(fileInfo.Length / 1024.0 / 1024.0, 2);
            properties["File.Created"] = fileInfo.CreationTime;
            properties["File.Modified"] = fileInfo.LastWriteTime;
            properties["File.Extension"] = fileInfo.Extension;
            properties["File.FullPath"] = fileInfo.FullName;

            // Get Access Application properties
            app = GetOrCreateApplication(databasePath);
            dynamic currentDb = app.CurrentDb();

            try
            {
                // Database properties via CurrentDb
                properties["Database.Name"] = currentDb.Name ?? string.Empty;
                properties["Database.Version"] = app.Version ?? string.Empty;

                // Try to get DAO properties
                try
                {
                    dynamic dbProperties = currentDb.Properties;
                    foreach (dynamic prop in dbProperties)
                    {
                        try
                        {
                            string propName = prop.Name;
                            object propValue = prop.Value;

                            if (propValue != null && IsSerializableType(propValue))
                            {
                                properties[$"DAO.{propName}"] = propValue;
                            }
                            else
                            {
                                properties[$"DAO.{propName}"] = propValue?.ToString() ?? string.Empty;
                            }
                        }
                        catch
                        {
                            // Skip properties that can't be read
                        }
                        finally
                        {
                            if (prop != null)
                                Marshal.ReleaseComObject(prop);
                        }
                    }

                    if (dbProperties != null)
                        Marshal.ReleaseComObject(dbProperties);
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Could not read DAO properties");
                }

                // Get object counts using CurrentProject (with individual error handling)
                dynamic currentProject = app.CurrentProject;

                try
                {
                    properties["Objects.TableCount"] = currentProject.AllTables.Count;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not read AllTables.Count property");
                    properties["Objects.TableCount"] = "N/A";
                }

                try
                {
                    properties["Objects.QueryCount"] = currentDb.QueryDefs.Count;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not read QueryDefs.Count property");
                    properties["Objects.QueryCount"] = "N/A";
                }

                try
                {
                    properties["Objects.FormCount"] = currentProject.AllForms.Count;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not read AllForms.Count property");
                    properties["Objects.FormCount"] = "N/A";
                }

                try
                {
                    properties["Objects.ReportCount"] = currentProject.AllReports.Count;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not read AllReports.Count property");
                    properties["Objects.ReportCount"] = "N/A";
                }

                try
                {
                    properties["Objects.ModuleCount"] = currentProject.AllModules.Count;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not read AllModules.Count property");
                    properties["Objects.ModuleCount"] = "N/A";
                }

                if (currentProject != null)
                    Marshal.ReleaseComObject(currentProject);
            }
            finally
            {
                if (currentDb != null)
                    Marshal.ReleaseComObject(currentDb);
            }

            _logger.LogInformation("Retrieved {Count} database properties", properties.Count);
            return properties;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting database properties");
            throw new InvalidOperationException($"Failed to get database properties: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Query Access system tables for metadata.
    /// </summary>
    public IEnumerable<Dictionary<string, object>> QuerySystemTables(string databasePath, string tableName)
    {
        _logger.LogInformation("Querying system table: {TableName} in database: {Path}", tableName, databasePath);

        var results = new List<Dictionary<string, object>>();

        try
        {
            // Use OleDb to query system tables
            string connString = ResolveOleDbConnectionString(databasePath);

            using var conn = new System.Data.OleDb.OleDbConnection(connString);
            conn.Open();

            // Query the system table (limit to 1000 rows for safety)
            string sql = $"SELECT TOP 1000 * FROM {tableName}";
            using var cmd = new System.Data.OleDb.OleDbCommand(sql, conn);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                var row = new Dictionary<string, object>();

                for (int i = 0; i < reader.FieldCount; i++)
                {
                    string fieldName = reader.GetName(i);
                    object fieldValue = reader.IsDBNull(i) ? string.Empty : reader.GetValue(i);

                    // Convert non-serializable types to strings
                    if (fieldValue != null && !IsSerializableType(fieldValue))
                    {
                        row[fieldName] = fieldValue.ToString() ?? string.Empty;
                    }
                    else
                    {
                        row[fieldName] = fieldValue;
                    }
                }

                results.Add(row);
            }

            _logger.LogInformation("Retrieved {Count} rows from system table {TableName}", results.Count, tableName);
            return results;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error querying system table {TableName}", tableName);
            throw new InvalidOperationException(
                $"Failed to query system table '{tableName}'. Ensure the table exists and is accessible: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Analyze database health and provide recommendations.
    /// </summary>
    public DatabaseAnalysisResult AnalyzeDatabase(string databasePath)
    {
        _logger.LogInformation("Analyzing database: {Path}", databasePath);

        var result = new DatabaseAnalysisResult();
        dynamic? app = null;

        try
        {
            // Validate database exists
            if (!File.Exists(databasePath))
            {
                throw new FileNotFoundException($"Database not found: {databasePath}");
            }

            // Get file size
            var fileInfo = new FileInfo(databasePath);
            result.FileSize = fileInfo.Length;

            // Get Access Application
            app = GetOrCreateApplication(databasePath);
            dynamic currentDb = app.CurrentDb();
            dynamic? currentProject = null;

            try
            {
                currentProject = app.CurrentProject;
                // Count objects (with individual error handling for each property)
                try
                {
                    result.TableCount = currentProject.AllTables.Count;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not read AllTables.Count property");
                    result.TableCount = 0;
                }

                try
                {
                    result.FormCount = currentProject.AllForms.Count;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not read AllForms.Count property");
                    result.FormCount = 0;
                }

                try
                {
                    result.ReportCount = currentProject.AllReports.Count;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not read AllReports.Count property");
                    result.ReportCount = 0;
                }

                try
                {
                    result.ModuleCount = currentProject.AllModules.Count;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not read AllModules.Count property");
                    result.ModuleCount = 0;
                }

                try
                {
                    result.QueryCount = currentDb.QueryDefs.Count;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not read QueryDefs.Count property");
                    result.QueryCount = 0;
                }

                // Estimate data size vs free space
                // This is approximate - actual calculation would require querying system tables
                result.DataSize = (long)(result.FileSize * 0.7); // Rough estimate
                result.FreeSpace = result.FileSize - result.DataSize;

                // Generate recommendations
                double freeSpacePercent = (result.FreeSpace / (double)result.FileSize) * 100;

                if (freeSpacePercent > 25)
                {
                    result.Recommendations.Add(
                        $"Compact database to reclaim {result.FreeSpace / 1024 / 1024}MB ({freeSpacePercent:F1}% of total size)");
                }

                if (result.TableCount == 0)
                {
                    result.Warnings.Add("Database contains no tables");
                }

                if (result.FileSize > 1_900_000_000) // Close to 2GB limit
                {
                    result.Warnings.Add("Database is approaching the 2GB file size limit for Access");
                    result.Recommendations.Add("Consider splitting database or migrating to SQL Server");
                }

                // Check for broken references
                try
                {
                    var brokenRefs = CheckBrokenReferences(databasePath);
                    if (brokenRefs.Any())
                    {
                        result.Warnings.Add($"Found {brokenRefs.Count()} broken VBA references");
                        result.Recommendations.Add("Fix broken VBA references to prevent runtime errors");
                    }
                }
                catch
                {
                    // VBA access might not be enabled - skip this check
                }

                _logger.LogInformation("Database analysis complete. File size: {Size}MB, Tables: {Tables}, Forms: {Forms}",
                    result.FileSize / 1024 / 1024, result.TableCount, result.FormCount);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not access CurrentProject properties");
                // Set defaults if CurrentProject access failed
                result.TableCount = 0;
                result.FormCount = 0;
                result.ReportCount = 0;
                result.ModuleCount = 0;
                result.QueryCount = 0;
            }
            finally
            {
                if (currentProject != null)
                    Marshal.ReleaseComObject(currentProject);
                if (currentDb != null)
                    Marshal.ReleaseComObject(currentDb);
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing database");
            throw new InvalidOperationException($"Failed to analyze database: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Split database into front-end and back-end.
    /// </summary>
    public DatabaseSplitResult SplitDatabase(string databasePath, string backendPath)
    {
        _logger.LogInformation("Splitting database: {Source} -> Backend: {Backend}", databasePath, backendPath);

        var result = new DatabaseSplitResult
        {
            FrontendPath = databasePath,
            BackendPath = backendPath
        };

        dynamic? app = null;

        try
        {
            // Validate source database exists
            if (!File.Exists(databasePath))
            {
                throw new FileNotFoundException($"Source database not found: {databasePath}");
            }

            // Ensure backend directory exists
            var backendDir = Path.GetDirectoryName(backendPath);
            if (!string.IsNullOrEmpty(backendDir) && !Directory.Exists(backendDir))
            {
                Directory.CreateDirectory(backendDir);
                result.Messages.Add($"Created backend directory: {backendDir}");
            }

            // Create backend database (empty copy)
            File.Copy(databasePath, backendPath, true);
            result.Messages.Add("Created backend database");

            app = GetOrCreateApplication(databasePath);
            dynamic doCmd = app.DoCmd;

            // Get backend application to delete non-table objects
            CloseApplication(backendPath);
            dynamic backendApp = GetOrCreateApplication(backendPath);
            dynamic backendDoCmd = backendApp.DoCmd;

            try
            {
                // Delete all forms from backend
                dynamic backendProject = backendApp.CurrentProject;
                dynamic backendForms = backendProject.AllForms;

                for (int i = backendForms.Count - 1; i >= 0; i--)
                {
                    try
                    {
                        string formName = backendForms[i].Name;
                        backendDoCmd.DeleteObject(acForm, formName);
                        _logger.LogDebug("Deleted form from backend: {FormName}", formName);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Could not delete form from backend");
                    }
                }

                // Delete all reports from backend
                dynamic backendReports = backendProject.AllReports;
                for (int i = backendReports.Count - 1; i >= 0; i--)
                {
                    try
                    {
                        string reportName = backendReports[i].Name;
                        backendDoCmd.DeleteObject(acReport, reportName);
                        _logger.LogDebug("Deleted report from backend: {ReportName}", reportName);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Could not delete report from backend");
                    }
                }

                // Delete all modules from backend
                dynamic backendModules = backendProject.AllModules;
                for (int i = backendModules.Count - 1; i >= 0; i--)
                {
                    try
                    {
                        string moduleName = backendModules[i].Name;
                        backendDoCmd.DeleteObject(5, moduleName); // acModule = 5
                        _logger.LogDebug("Deleted module from backend: {ModuleName}", moduleName);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Could not delete module from backend");
                    }
                }

                if (backendModules != null) Marshal.ReleaseComObject(backendModules);
                if (backendReports != null) Marshal.ReleaseComObject(backendReports);
                if (backendForms != null) Marshal.ReleaseComObject(backendForms);
                if (backendProject != null) Marshal.ReleaseComObject(backendProject);

                result.Messages.Add("Removed forms, reports, and modules from backend");

                // Now link tables in frontend
                dynamic currentProject = app.CurrentProject;
                dynamic allTables = currentProject.AllTables;

                int linkedCount = 0;
                for (int i = 0; i < allTables.Count; i++)
                {
                    try
                    {
                        dynamic tableObj = allTables[i];
                        string tableName = tableObj.Name;

                        // Skip system tables and already-linked tables
                        if (tableName.StartsWith("MSys") || tableName.StartsWith("~"))
                        {
                            Marshal.ReleaseComObject(tableObj);
                            continue;
                        }

                        // Delete local table and link to backend
                        try
                        {
                            doCmd.DeleteObject(1, tableName); // acTable = 1
                            doCmd.TransferDatabase(
                                1, // acLink
                                "Microsoft Access",
                                backendPath,
                                1, // acTable
                                tableName,
                                tableName,
                                false
                            );

                            linkedCount++;
                            _logger.LogDebug("Linked table: {TableName}", tableName);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Could not link table: {TableName}", tableName);
                        }

                        Marshal.ReleaseComObject(tableObj);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Error processing table during split");
                    }
                }

                result.TablesLinked = linkedCount;
                result.Messages.Add($"Linked {linkedCount} tables to backend");

                if (allTables != null) Marshal.ReleaseComObject(allTables);
                if (currentProject != null) Marshal.ReleaseComObject(currentProject);

                result.Success = true;
                result.Messages.Add("Database split completed successfully");

                _logger.LogInformation("Database split successfully. {Count} tables linked", linkedCount);
            }
            finally
            {
                if (backendDoCmd != null) Marshal.ReleaseComObject(backendDoCmd);
                CloseApplication(backendPath);
            }

            if (doCmd != null) Marshal.ReleaseComObject(doCmd);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error splitting database");
            result.Success = false;
            result.Messages.Add($"Error: {ex.Message}");
            throw new InvalidOperationException($"Failed to split database: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get dependency graph for a database object.
    /// </summary>
    public ObjectDependencyInfo GetObjectDependencies(string databasePath, string objectName)
    {
        _logger.LogInformation("Analyzing dependencies for object: {ObjectName} in database: {Path}",
            objectName, databasePath);

        var result = new ObjectDependencyInfo
        {
            ObjectName = objectName
        };

        dynamic? app = null;

        try
        {
            // Validate database exists
            if (!File.Exists(databasePath))
            {
                throw new FileNotFoundException($"Database not found: {databasePath}");
            }

            app = GetOrCreateApplication(databasePath);
            dynamic currentProject = app.CurrentProject;
            dynamic currentDb = app.CurrentDb();

            try
            {
                // Determine object type
                bool isTable = false;
                bool isQuery = false;
                bool isForm = false;
                bool isReport = false;

                // Check if it's a table (with error handling for AllTables property)
                try
                {
                    dynamic allTables = currentProject.AllTables;
                    for (int i = 0; i < allTables.Count; i++)
                    {
                        dynamic tableObj = allTables[i];
                        if (tableObj.Name == objectName)
                        {
                            isTable = true;
                            result.ObjectType = "Table";
                            Marshal.ReleaseComObject(tableObj);
                            break;
                        }
                        Marshal.ReleaseComObject(tableObj);
                    }
                    if (allTables != null) Marshal.ReleaseComObject(allTables);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not access AllTables collection");
                    // Continue checking other object types
                }

                // Check if it's a query
                if (!isTable)
                {
                    dynamic queryDefs = currentDb.QueryDefs;
                    for (int i = 0; i < queryDefs.Count; i++)
                    {
                        dynamic query = queryDefs[i];
                        if (query.Name == objectName)
                        {
                            isQuery = true;
                            result.ObjectType = "Query";

                            // Parse SQL for table dependencies
                            string sql = query.SQL;
                            ParseSqlForDependencies(sql, result);

                            Marshal.ReleaseComObject(query);
                            break;
                        }
                        Marshal.ReleaseComObject(query);
                    }
                    if (queryDefs != null) Marshal.ReleaseComObject(queryDefs);
                }

                // Check if it's a form (with error handling for AllForms property)
                if (!isTable && !isQuery)
                {
                    try
                    {
                        dynamic allForms = currentProject.AllForms;
                        for (int i = 0; i < allForms.Count; i++)
                        {
                            dynamic formObj = allForms[i];
                            if (formObj.Name == objectName)
                            {
                                isForm = true;
                                result.ObjectType = "Form";
                                Marshal.ReleaseComObject(formObj);
                                break;
                            }
                            Marshal.ReleaseComObject(formObj);
                        }
                        if (allForms != null) Marshal.ReleaseComObject(allForms);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Could not access AllForms collection");
                        // Continue checking other object types
                    }
                }

                // Check if it's a report (with error handling for AllReports property)
                if (!isTable && !isQuery && !isForm)
                {
                    try
                    {
                        dynamic allReports = currentProject.AllReports;
                        for (int i = 0; i < allReports.Count; i++)
                        {
                            dynamic reportObj = allReports[i];
                            if (reportObj.Name == objectName)
                            {
                                isReport = true;
                                result.ObjectType = "Report";
                                Marshal.ReleaseComObject(reportObj);
                                break;
                            }
                            Marshal.ReleaseComObject(reportObj);
                        }
                        if (allReports != null) Marshal.ReleaseComObject(allReports);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Could not access AllReports collection");
                        // Continue to failure handling
                    }
                }

                // If it's a table, find what depends on it
                if (isTable)
                {
                    // Check queries that use this table
                    dynamic queryDefs = currentDb.QueryDefs;
                    for (int i = 0; i < queryDefs.Count; i++)
                    {
                        dynamic query = queryDefs[i];
                        try
                        {
                            string sql = query.SQL?.ToUpperInvariant() ?? string.Empty;
                            if (sql.Contains(objectName.ToUpperInvariant()))
                            {
                                result.Dependents.Add(new DependencyItem
                                {
                                    Name = query.Name,
                                    Type = "Query",
                                    RelationshipType = "RecordSource"
                                });
                            }
                        }
                        catch { }
                        finally
                        {
                            Marshal.ReleaseComObject(query);
                        }
                    }
                    if (queryDefs != null) Marshal.ReleaseComObject(queryDefs);
                }

                _logger.LogInformation("Found {DependenciesCount} dependencies and {DependentsCount} dependents for {ObjectName}",
                    result.Dependencies.Count, result.Dependents.Count, objectName);
            }
            finally
            {
                if (currentDb != null) Marshal.ReleaseComObject(currentDb);
                if (currentProject != null) Marshal.ReleaseComObject(currentProject);
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing dependencies for object {ObjectName}", objectName);
            throw new InvalidOperationException($"Failed to analyze dependencies for '{objectName}': {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Helper method to parse SQL and find table dependencies.
    /// </summary>
    private void ParseSqlForDependencies(string sql, ObjectDependencyInfo result)
    {
        try
        {
            // Simple SQL parsing to find FROM and JOIN clauses
            var sqlUpper = sql.ToUpperInvariant();
            var words = sqlUpper.Split(new[] { ' ', '\r', '\n', '\t', ',', '(', ')' },
                StringSplitOptions.RemoveEmptyEntries);

            for (int i = 0; i < words.Length - 1; i++)
            {
                if (words[i] == "FROM" || words[i] == "JOIN")
                {
                    var tableName = words[i + 1];

                    // Skip SQL keywords
                    if (tableName != "SELECT" && tableName != "WHERE" && tableName != "INNER" &&
                        tableName != "LEFT" && tableName != "RIGHT" && tableName != "OUTER" &&
                        !tableName.StartsWith("["))
                    {
                        // Remove brackets if present
                        tableName = tableName.Trim('[', ']');

                        if (!result.Dependencies.Any(d => d.Name == tableName))
                        {
                            result.Dependencies.Add(new DependencyItem
                            {
                                Name = tableName,
                                Type = "Table",
                                RelationshipType = "RecordSource"
                            });
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse SQL for dependencies");
        }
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

        // Get existing MSACCESS.EXE process IDs before creating new instance
        var existingProcessIds = Process.GetProcessesByName("MSACCESS")
            .Select(p => p.Id)
            .ToHashSet();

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

        // Find the new MSACCESS.EXE process that was just created
        // Wait briefly for the process to appear
        Thread.Sleep(500);

        var newProcesses = Process.GetProcessesByName("MSACCESS")
            .Where(p => !existingProcessIds.Contains(p.Id))
            .ToList();

        if (newProcesses.Count > 0)
        {
            int processId = newProcesses[0].Id;
            _processIds[key] = processId;
            _logger.LogDebug("Tracked MSACCESS.EXE process ID {ProcessId} for database {Path}",
                processId, databasePath);

            // Dispose the Process objects
            foreach (var proc in newProcesses)
            {
                proc.Dispose();
            }
        }
        else
        {
            _logger.LogWarning("Could not identify MSACCESS.EXE process for database {Path}", databasePath);
        }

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
            int? processId = null;
            if (_processIds.TryGetValue(key, out int pid))
            {
                processId = pid;
            }

            try
            {
                _logger.LogDebug("Closing database: {Path}", databasePath);
                app.CloseCurrentDatabase();
                app.Quit();
                Marshal.ReleaseComObject(app);

                // If we have a process ID, verify the process terminates
                if (processId.HasValue)
                {
                    _logger.LogDebug("Waiting for MSACCESS.EXE process {ProcessId} to exit", processId.Value);

                    try
                    {
                        var process = Process.GetProcessById(processId.Value);

                        // Wait up to 5 seconds for graceful exit
                        if (!process.WaitForExit(5000))
                        {
                            _logger.LogWarning("MSACCESS.EXE process {ProcessId} did not exit gracefully. Force killing...",
                                processId.Value);

                            // Force kill the process
                            process.Kill();
                            process.WaitForExit(2000); // Wait for kill to complete

                            _logger.LogInformation("Force killed MSACCESS.EXE process {ProcessId}", processId.Value);
                        }
                        else
                        {
                            _logger.LogDebug("MSACCESS.EXE process {ProcessId} exited gracefully", processId.Value);
                        }

                        process.Dispose();
                    }
                    catch (ArgumentException)
                    {
                        // Process already exited - this is good
                        _logger.LogDebug("MSACCESS.EXE process {ProcessId} already exited", processId.Value);
                    }
                    catch (InvalidOperationException)
                    {
                        // Process already exited - this is good
                        _logger.LogDebug("MSACCESS.EXE process {ProcessId} already exited", processId.Value);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Error verifying process {ProcessId} termination", processId.Value);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error closing Access application for {Path}", databasePath);

                // If we have a process ID and closing failed, try to kill the process anyway
                if (processId.HasValue)
                {
                    try
                    {
                        var process = Process.GetProcessById(processId.Value);
                        _logger.LogWarning("Force killing MSACCESS.EXE process {ProcessId} due to close error",
                            processId.Value);
                        process.Kill();
                        process.WaitForExit(2000);
                        process.Dispose();
                    }
                    catch
                    {
                        // Process might already be gone
                    }
                }
            }
            finally
            {
                _openApplications.Remove(key);
                _processIds.Remove(key);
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
                // Use CloseApplication to get the enhanced termination logic
                // Extract database path from the key
                string databasePath = kvp.Key;
                CloseApplication(databasePath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error closing Access application for {Path}", kvp.Key);
            }
        }

        _openApplications.Clear();
        _processIds.Clear();
    }

    /// <summary>
    /// Close COM Interop connection to a specific database, terminating any MSACCESS.EXE processes.
    /// This is the public API for releasing database COM resources.
    /// </summary>
    public void CloseDatabase(string databasePath)
    {
        _logger.LogInformation("Closing COM Interop connection for database: {Path}", databasePath);
        CloseApplication(databasePath);
    }

    /// <summary>
    /// Kill all orphaned MSACCESS.EXE processes that are not tracked by this service.
    /// This is a cleanup method for cases where processes were left behind.
    /// </summary>
    public int KillOrphanedProcesses()
    {
        _logger.LogInformation("Scanning for orphaned MSACCESS.EXE processes");

        var trackedProcessIds = new HashSet<int>(_processIds.Values);
        var allAccessProcesses = Process.GetProcessesByName("MSACCESS");
        int killedCount = 0;

        foreach (var process in allAccessProcesses)
        {
            try
            {
                // If this process is not tracked by us, it's an orphan
                if (!trackedProcessIds.Contains(process.Id))
                {
                    _logger.LogWarning("Killing orphaned MSACCESS.EXE process {ProcessId}", process.Id);
                    process.Kill();
                    process.WaitForExit(2000);
                    killedCount++;
                }

                process.Dispose();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error killing orphaned process {ProcessId}", process.Id);
            }
        }

        if (killedCount > 0)
        {
            _logger.LogInformation("Killed {Count} orphaned MSACCESS.EXE processes", killedCount);
        }
        else
        {
            _logger.LogInformation("No orphaned MSACCESS.EXE processes found");
        }

        return killedCount;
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

    /// <summary>
    /// Builds an OleDB connection string using the best available ACE provider.
    /// Tries ACE 16.0 first, falls back to ACE 12.0 for 32-bit Office environments.
    /// </summary>
    private static string ResolveOleDbConnectionString(string databasePath)
    {
        var candidates = new[] { "Microsoft.ACE.OLEDB.16.0", "Microsoft.ACE.OLEDB.12.0" };
        foreach (var provider in candidates)
        {
            try
            {
                var b = new System.Data.OleDb.OleDbConnectionStringBuilder
                {
                    Provider = provider,
                    DataSource = databasePath
                };
                using var probe = new System.Data.OleDb.OleDbConnection(b.ConnectionString);
                return b.ConnectionString;
            }
            catch
            {
                // Provider not installed; try next
            }
        }
        return $"Provider=Microsoft.ACE.OLEDB.16.0;Data Source={databasePath}";
    }

}
