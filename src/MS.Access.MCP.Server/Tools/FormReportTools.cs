using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using MS.Access.MCP.Server.Models;
using MS.Access.MCP.Server.Services;
using MS.Access.MCP.Server.Utilities;

namespace MS.Access.MCP.Server.Tools;

/// <summary>
/// MCP tools for form and report management in Access databases.
/// </summary>
[McpServerToolType]
public static class FormReportTools
{
    /// <summary>
    /// List all forms in an Access database.
    /// </summary>
    [McpServerTool]
    [Description("List all forms in an Access database with metadata (name, loaded status, modification dates)")]
    public static CallToolResult ListForms(
        IComInteropService comInteropService,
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

            // List forms
            var forms = comInteropService.ListForms(databasePath);
            var formList = forms.ToList();
            // Format response
            var formsData = formList.Select(f => new
            {
                f.Name,
                f.IsLoaded,
                f.DateCreated,
                f.DateModified,
                f.Type
            });

            return CallToolResultFactory.Success(
                $"Found {formList.Count} form(s)",
                formsData);
        }
        catch (Exception ex)
        {
            return CallToolResultFactory.Error(
                "OperationFailed",
                "Failed to list forms",
                ex);
        }
    }

    /// <summary>
    /// List all reports in an Access database.
    /// </summary>
    [McpServerTool]
    [Description("List all reports in an Access database with metadata (name, loaded status, modification dates)")]
    public static CallToolResult ListReports(
        IComInteropService comInteropService,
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

            // List reports
            var reports = comInteropService.ListReports(databasePath);
            var reportList = reports.ToList();
            // Format response
            var reportsData = reportList.Select(r => new
            {
                r.Name,
                r.IsLoaded,
                r.DateCreated,
                r.DateModified,
                r.Type
            });

            return CallToolResultFactory.Success(
                $"Found {reportList.Count} report(s)",
                reportsData);
        }
        catch (Exception ex)
        {
            return CallToolResultFactory.Error(
                "OperationFailed",
                "Failed to list reports",
                ex);
        }
    }

    /// <summary>
    /// Get all controls on a form.
    /// </summary>
    [McpServerTool]
    [Description("Get all controls on an Access form with their properties (name, type, position, size)")]
    public static CallToolResult GetFormControls(
        IComInteropService comInteropService,
        string databasePath,
        string formName)
    {
        try
        {
            // Validate parameters
            if (!ValidationHelper.ValidateRequired(databasePath, "Database path", out var pathError))
            {
                return CallToolResultFactory.Error("InvalidParameters", pathError!);
            }

            if (!ValidationHelper.ValidateRequired(formName, "Form name", out var nameError))
            {
                return CallToolResultFactory.Error("InvalidParameters", nameError!);
            }

            if (!File.Exists(databasePath))
            {
                return CallToolResultFactory.Error(
                    "DatabaseNotFound",
                    $"Database file not found: {databasePath}");
            }

            // Get form controls
            var controls = comInteropService.GetFormControls(databasePath, formName);
            var controlList = controls.ToList();
            // Format response
            var controlsData = controlList.Select(c => new
            {
                c.Name,
                c.ControlType,
                c.Left,
                c.Top,
                c.Width,
                c.Height,
                c.Caption,
                c.Visible,
                c.Enabled
            });

            return CallToolResultFactory.Success(
                $"Form '{formName}' has {controlList.Count} control(s)",
                controlsData);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            return CallToolResultFactory.Error(
                "FormNotFound",
                $"Form '{formName}' not found in database",
                helpText: "Use list_forms to see available forms");
        }
        catch (Exception ex)
        {
            return CallToolResultFactory.Error(
                "OperationFailed",
                $"Failed to get controls for form '{formName}'",
                ex);
        }
    }

    /// <summary>
    /// Get properties of a specific control on a form.
    /// </summary>
    [McpServerTool]
    [Description("Get all properties of a specific control on an Access form (returns property name-value pairs)")]
    public static CallToolResult GetControlProperties(
        IComInteropService comInteropService,
        string databasePath,
        string formName,
        string controlName)
    {
        try
        {
            // Validate parameters
            if (!ValidationHelper.ValidateRequired(databasePath, "Database path", out var pathError))
            {
                return CallToolResultFactory.Error("InvalidParameters", pathError!);
            }

            if (!ValidationHelper.ValidateRequired(formName, "Form name", out var formError))
            {
                return CallToolResultFactory.Error("InvalidParameters", formError!);
            }

            if (!ValidationHelper.ValidateRequired(controlName, "Control name", out var controlError))
            {
                return CallToolResultFactory.Error("InvalidParameters", controlError!);
            }

            if (!File.Exists(databasePath))
            {
                return CallToolResultFactory.Error(
                    "DatabaseNotFound",
                    $"Database file not found: {databasePath}");
            }

            // Get control properties
            var properties = comInteropService.GetControlProperties(databasePath, formName, controlName);
            return CallToolResultFactory.Success(
                $"Control '{controlName}' on form '{formName}' has {properties.Count} property(ies)",
                properties);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            return CallToolResultFactory.Error(
                "NotFound",
                $"Form '{formName}' or control '{controlName}' not found",
                helpText: "Use get_form_controls to see available controls");
        }
        catch (Exception ex)
        {
            return CallToolResultFactory.Error(
                "OperationFailed",
                $"Failed to get properties for control '{controlName}'",
                ex);
        }
    }

    /// <summary>
    /// Export a form to text file for version control.
    /// </summary>
    [McpServerTool]
    [Description("Export an Access form to text file format for version control (uses SaveAsText format)")]
    public static CallToolResult ExportFormToText(
        IComInteropService comInteropService,
        string databasePath,
        string formName,
        string outputPath)
    {
        try
        {
            // Validate parameters
            if (!ValidationHelper.ValidateRequired(databasePath, "Database path", out var pathError))
            {
                return CallToolResultFactory.Error("InvalidParameters", pathError!);
            }

            if (!ValidationHelper.ValidateRequired(formName, "Form name", out var formError))
            {
                return CallToolResultFactory.Error("InvalidParameters", formError!);
            }

            if (!ValidationHelper.ValidateRequired(outputPath, "Output path", out var outputError))
            {
                return CallToolResultFactory.Error("InvalidParameters", outputError!);
            }

            if (!File.Exists(databasePath))
            {
                return CallToolResultFactory.Error(
                    "DatabaseNotFound",
                    $"Database file not found: {databasePath}");
            }

            // Export form
            comInteropService.ExportFormToText(databasePath, formName, outputPath);

            var fileInfo = new FileInfo(outputPath);
            return CallToolResultFactory.Success(
                $"Form '{formName}' exported successfully to '{outputPath}' ({fileInfo.Length:N0} bytes)");
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            return CallToolResultFactory.Error(
                "FormNotFound",
                $"Form '{formName}' not found in database",
                helpText: "Use list_forms to see available forms");
        }
        catch (Exception ex)
        {
            return CallToolResultFactory.Error(
                "OperationFailed",
                $"Failed to export form '{formName}'",
                ex);
        }
    }

    /// <summary>
    /// Import a form from text file.
    /// </summary>
    [McpServerTool]
    [Description("Import an Access form from text file (uses LoadFromText format, will replace existing form)")]
    public static CallToolResult ImportFormFromText(
        IComInteropService comInteropService,
        string databasePath,
        string formName,
        string inputPath)
    {
        try
        {
            // Validate parameters
            if (!ValidationHelper.ValidateRequired(databasePath, "Database path", out var pathError))
            {
                return CallToolResultFactory.Error("InvalidParameters", pathError!);
            }

            if (!ValidationHelper.ValidateRequired(formName, "Form name", out var formError))
            {
                return CallToolResultFactory.Error("InvalidParameters", formError!);
            }

            if (!ValidationHelper.ValidateRequired(inputPath, "Input path", out var inputError))
            {
                return CallToolResultFactory.Error("InvalidParameters", inputError!);
            }

            if (!File.Exists(databasePath))
            {
                return CallToolResultFactory.Error(
                    "DatabaseNotFound",
                    $"Database file not found: {databasePath}");
            }

            if (!File.Exists(inputPath))
            {
                return CallToolResultFactory.Error(
                    "InputFileNotFound",
                    $"Input file not found: {inputPath}");
            }

            // Import form
            comInteropService.ImportFormFromText(databasePath, formName, inputPath);
            return CallToolResultFactory.Success(
                $"Form '{formName}' imported successfully from '{inputPath}'");
        }
        catch (Exception ex)
        {
            return CallToolResultFactory.Error(
                "OperationFailed",
                $"Failed to import form '{formName}'",
                ex);
        }
    }

    /// <summary>
    /// Export a report to text file for version control.
    /// </summary>
    [McpServerTool]
    [Description("Export an Access report to text file format for version control (uses SaveAsText format)")]
    public static CallToolResult ExportReportToText(
        IComInteropService comInteropService,
        string databasePath,
        string reportName,
        string outputPath)
    {
        try
        {
            // Validate parameters
            if (!ValidationHelper.ValidateRequired(databasePath, "Database path", out var pathError))
            {
                return CallToolResultFactory.Error("InvalidParameters", pathError!);
            }

            if (!ValidationHelper.ValidateRequired(reportName, "Report name", out var reportError))
            {
                return CallToolResultFactory.Error("InvalidParameters", reportError!);
            }

            if (!ValidationHelper.ValidateRequired(outputPath, "Output path", out var outputError))
            {
                return CallToolResultFactory.Error("InvalidParameters", outputError!);
            }

            if (!File.Exists(databasePath))
            {
                return CallToolResultFactory.Error(
                    "DatabaseNotFound",
                    $"Database file not found: {databasePath}");
            }

            // Export report
            comInteropService.ExportReportToText(databasePath, reportName, outputPath);

            var fileInfo = new FileInfo(outputPath);
            return CallToolResultFactory.Success(
                $"Report '{reportName}' exported successfully to '{outputPath}' ({fileInfo.Length:N0} bytes)");
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            return CallToolResultFactory.Error(
                "ReportNotFound",
                $"Report '{reportName}' not found in database",
                helpText: "Use list_reports to see available reports");
        }
        catch (Exception ex)
        {
            return CallToolResultFactory.Error(
                "OperationFailed",
                $"Failed to export report '{reportName}'",
                ex);
        }
    }

    /// <summary>
    /// Import a report from text file.
    /// </summary>
    [McpServerTool]
    [Description("Import an Access report from text file (uses LoadFromText format, will replace existing report)")]
    public static CallToolResult ImportReportFromText(
        IComInteropService comInteropService,
        string databasePath,
        string reportName,
        string inputPath)
    {
        try
        {
            // Validate parameters
            if (!ValidationHelper.ValidateRequired(databasePath, "Database path", out var pathError))
            {
                return CallToolResultFactory.Error("InvalidParameters", pathError!);
            }

            if (!ValidationHelper.ValidateRequired(reportName, "Report name", out var reportError))
            {
                return CallToolResultFactory.Error("InvalidParameters", reportError!);
            }

            if (!ValidationHelper.ValidateRequired(inputPath, "Input path", out var inputError))
            {
                return CallToolResultFactory.Error("InvalidParameters", inputError!);
            }

            if (!File.Exists(databasePath))
            {
                return CallToolResultFactory.Error(
                    "DatabaseNotFound",
                    $"Database file not found: {databasePath}");
            }

            if (!File.Exists(inputPath))
            {
                return CallToolResultFactory.Error(
                    "InputFileNotFound",
                    $"Input file not found: {inputPath}");
            }

            // Import report
            comInteropService.ImportReportFromText(databasePath, reportName, inputPath);
            return CallToolResultFactory.Success(
                $"Report '{reportName}' imported successfully from '{inputPath}'");
        }
        catch (Exception ex)
        {
            return CallToolResultFactory.Error(
                "OperationFailed",
                $"Failed to import report '{reportName}'",
                ex);
        }
    }
}
