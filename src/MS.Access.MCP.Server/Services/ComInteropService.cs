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
