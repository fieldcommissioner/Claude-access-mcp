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

            // List forms
            var forms = comInteropService.ListForms(databasePath);
            var formList = forms.ToList();

            logger.LogInformation("Found {Count} forms in {Path}", formList.Count, databasePath);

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
            logger.LogError(ex, "Failed to list forms in {Path}", databasePath);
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

            // List reports
            var reports = comInteropService.ListReports(databasePath);
            var reportList = reports.ToList();

            logger.LogInformation("Found {Count} reports in {Path}", reportList.Count, databasePath);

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
            logger.LogError(ex, "Failed to list reports in {Path}", databasePath);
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
        ILogger logger,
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

            logger.LogInformation("Found {Count} controls on form {FormName} in {Path}",
                controlList.Count, formName, databasePath);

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
            logger.LogWarning(ex, "Form {FormName} not found in {Path}", formName, databasePath);
            return CallToolResultFactory.Error(
                "FormNotFound",
                $"Form '{formName}' not found in database",
                helpText: "Use list_forms to see available forms");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get controls for form {FormName}", formName);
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
        ILogger logger,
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

            logger.LogInformation("Retrieved {Count} properties for control {ControlName} on form {FormName}",
                properties.Count, controlName, formName);

            return CallToolResultFactory.Success(
                $"Control '{controlName}' on form '{formName}' has {properties.Count} property(ies)",
                properties);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            logger.LogWarning(ex, "Form or control not found: {FormName}.{ControlName}", formName, controlName);
            return CallToolResultFactory.Error(
                "NotFound",
                $"Form '{formName}' or control '{controlName}' not found",
                helpText: "Use get_form_controls to see available controls");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get properties for control {ControlName}", controlName);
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
        ILogger logger,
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
            logger.LogInformation("Exported form {FormName} to {OutputPath} ({Size} bytes)",
                formName, outputPath, fileInfo.Length);

            return CallToolResultFactory.Success(
                $"Form '{formName}' exported successfully to '{outputPath}' ({fileInfo.Length:N0} bytes)");
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            logger.LogWarning(ex, "Form {FormName} not found in {Path}", formName, databasePath);
            return CallToolResultFactory.Error(
                "FormNotFound",
                $"Form '{formName}' not found in database",
                helpText: "Use list_forms to see available forms");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to export form {FormName} to {OutputPath}", formName, outputPath);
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
        ILogger logger,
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

            logger.LogInformation("Imported form {FormName} from {InputPath} into {Path}",
                formName, inputPath, databasePath);

            return CallToolResultFactory.Success(
                $"Form '{formName}' imported successfully from '{inputPath}'");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to import form {FormName} from {InputPath}", formName, inputPath);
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
        ILogger logger,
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
            logger.LogInformation("Exported report {ReportName} to {OutputPath} ({Size} bytes)",
                reportName, outputPath, fileInfo.Length);

            return CallToolResultFactory.Success(
                $"Report '{reportName}' exported successfully to '{outputPath}' ({fileInfo.Length:N0} bytes)");
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            logger.LogWarning(ex, "Report {ReportName} not found in {Path}", reportName, databasePath);
            return CallToolResultFactory.Error(
                "ReportNotFound",
                $"Report '{reportName}' not found in database",
                helpText: "Use list_reports to see available reports");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to export report {ReportName} to {OutputPath}", reportName, outputPath);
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
        ILogger logger,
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

            logger.LogInformation("Imported report {ReportName} from {InputPath} into {Path}",
                reportName, inputPath, databasePath);

            return CallToolResultFactory.Success(
                $"Report '{reportName}' imported successfully from '{inputPath}'");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to import report {ReportName} from {InputPath}", reportName, inputPath);
            return CallToolResultFactory.Error(
                "OperationFailed",
                $"Failed to import report '{reportName}'",
                ex);
        }
    }
}
