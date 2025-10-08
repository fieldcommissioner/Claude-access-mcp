using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using Moq;
using MS.Access.MCP.Server.Models;
using MS.Access.MCP.Server.Services;
using MS.Access.MCP.Server.Tools;
using Xunit;

namespace MS.Access.MCP.Server.Tests.Tools;

public class FormReportToolsTests : IDisposable
{
    private readonly Mock<IComInteropService> _mockComInteropService;
    private readonly Mock<ILogger> _mockLogger;
    private readonly string _validDatabasePath;
    private readonly string _validFilePath;

    public FormReportToolsTests()
    {
        _mockComInteropService = new Mock<IComInteropService>();
        _mockLogger = new Mock<ILogger>();

        // Create a temporary file to simulate a valid database path
        _validDatabasePath = Path.GetTempFileName();
        File.WriteAllText(_validDatabasePath, "test");

        // Create a temporary file to simulate a valid import/export file
        _validFilePath = Path.GetTempFileName();
        File.WriteAllText(_validFilePath, "test");
    }

    public void Dispose()
    {
        // Clean up temporary files
        if (File.Exists(_validDatabasePath))
        {
            File.Delete(_validDatabasePath);
        }

        if (File.Exists(_validFilePath))
        {
            File.Delete(_validFilePath);
        }
    }

    private static string GetTextFromResult(CallToolResult result)
    {
        return ((TextContentBlock)result.Content[0]).Text;
    }

    #region ListForms Tests

    [Fact]
    public void ListForms_WithValidPath_ReturnsSuccess()
    {
        // Arrange
        var forms = new List<FormInfo>
        {
            new() { Name = "frmCustomers", IsLoaded = false, DateCreated = DateTime.Now, DateModified = DateTime.Now, Type = "Form" },
            new() { Name = "frmOrders", IsLoaded = true, DateCreated = DateTime.Now, DateModified = DateTime.Now, Type = "Form" },
            new() { Name = "dlgSettings", IsLoaded = false, DateCreated = DateTime.Now, DateModified = DateTime.Now, Type = "Dialog" }
        };

        _mockComInteropService
            .Setup(x => x.ListForms(_validDatabasePath))
            .Returns(forms);

        // Act
        var result = FormReportTools.ListForms(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Found 3 form(s)", GetTextFromResult(result));

        _mockComInteropService.Verify(x => x.ListForms(_validDatabasePath), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ListForms_WithEmptyPath_ReturnsError(string? path)
    {
        // Act
        var result = FormReportTools.ListForms(
            _mockComInteropService.Object,
            _mockLogger.Object,
            path!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Database path", GetTextFromResult(result));
    }

    [Fact]
    public void ListForms_WithNonExistentFile_ReturnsError()
    {
        // Arrange
        var path = "C:\\NonExistent\\database.accdb";

        // Act
        var result = FormReportTools.ListForms(
            _mockComInteropService.Object,
            _mockLogger.Object,
            path);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Database file not found", GetTextFromResult(result));
    }

    [Fact]
    public void ListForms_WithEmptyList_ReturnsSuccessWithZero()
    {
        // Arrange
        _mockComInteropService
            .Setup(x => x.ListForms(_validDatabasePath))
            .Returns(new List<FormInfo>());

        // Act
        var result = FormReportTools.ListForms(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Found 0 form(s)", GetTextFromResult(result));
    }

    [Fact]
    public void ListForms_WithServiceException_ReturnsError()
    {
        // Arrange
        _mockComInteropService
            .Setup(x => x.ListForms(_validDatabasePath))
            .Throws(new InvalidOperationException("Test exception"));

        // Act
        var result = FormReportTools.ListForms(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Failed to list forms", GetTextFromResult(result));
    }

    #endregion

    #region ListReports Tests

    [Fact]
    public void ListReports_WithValidPath_ReturnsSuccess()
    {
        // Arrange
        var reports = new List<ReportInfo>
        {
            new() { Name = "rptSales", IsLoaded = false, DateCreated = DateTime.Now, DateModified = DateTime.Now, Type = "Report" },
            new() { Name = "rptInventory", IsLoaded = false, DateCreated = DateTime.Now, DateModified = DateTime.Now, Type = "Report" }
        };

        _mockComInteropService
            .Setup(x => x.ListReports(_validDatabasePath))
            .Returns(reports);

        // Act
        var result = FormReportTools.ListReports(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Found 2 report(s)", GetTextFromResult(result));

        _mockComInteropService.Verify(x => x.ListReports(_validDatabasePath), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ListReports_WithEmptyPath_ReturnsError(string? path)
    {
        // Act
        var result = FormReportTools.ListReports(
            _mockComInteropService.Object,
            _mockLogger.Object,
            path!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Database path", GetTextFromResult(result));
    }

    [Fact]
    public void ListReports_WithNonExistentFile_ReturnsError()
    {
        // Arrange
        var path = "C:\\NonExistent\\database.accdb";

        // Act
        var result = FormReportTools.ListReports(
            _mockComInteropService.Object,
            _mockLogger.Object,
            path);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Database file not found", GetTextFromResult(result));
    }

    [Fact]
    public void ListReports_WithEmptyList_ReturnsSuccessWithZero()
    {
        // Arrange
        _mockComInteropService
            .Setup(x => x.ListReports(_validDatabasePath))
            .Returns(new List<ReportInfo>());

        // Act
        var result = FormReportTools.ListReports(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Found 0 report(s)", GetTextFromResult(result));
    }

    #endregion

    #region GetFormControls Tests

    [Fact]
    public void GetFormControls_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var formName = "frmCustomers";
        var controls = new List<ControlInfo>
        {
            new() { Name = "txtCustomerName", ControlType = "TextBox", Left = 100, Top = 100, Width = 200, Height = 20, Caption = "", Visible = true, Enabled = true },
            new() { Name = "cboCountry", ControlType = "ComboBox", Left = 100, Top = 150, Width = 200, Height = 20, Caption = "", Visible = true, Enabled = true },
            new() { Name = "btnSave", ControlType = "CommandButton", Left = 100, Top = 200, Width = 100, Height = 30, Caption = "Save", Visible = true, Enabled = true }
        };

        _mockComInteropService
            .Setup(x => x.GetFormControls(_validDatabasePath, formName))
            .Returns(controls);

        // Act
        var result = FormReportTools.GetFormControls(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            formName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains($"Form '{formName}' has 3 control(s)", GetTextFromResult(result));

        _mockComInteropService.Verify(x => x.GetFormControls(_validDatabasePath, formName), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetFormControls_WithEmptyPath_ReturnsError(string? path)
    {
        // Act
        var result = FormReportTools.GetFormControls(
            _mockComInteropService.Object,
            _mockLogger.Object,
            path!,
            "frmTest");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Database path", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetFormControls_WithEmptyFormName_ReturnsError(string? formName)
    {
        // Act
        var result = FormReportTools.GetFormControls(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            formName!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Form name", GetTextFromResult(result));
    }

    [Fact]
    public void GetFormControls_WithFormNotFound_ReturnsFormNotFoundError()
    {
        // Arrange
        var formName = "NonExistentForm";
        _mockComInteropService
            .Setup(x => x.GetFormControls(_validDatabasePath, formName))
            .Throws(new InvalidOperationException("Form not found"));

        // Act
        var result = FormReportTools.GetFormControls(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            formName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void GetFormControls_WithEmptyControlsList_ReturnsSuccessWithZero()
    {
        // Arrange
        var formName = "frmEmpty";
        _mockComInteropService
            .Setup(x => x.GetFormControls(_validDatabasePath, formName))
            .Returns(new List<ControlInfo>());

        // Act
        var result = FormReportTools.GetFormControls(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            formName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("has 0 control(s)", GetTextFromResult(result));
    }

    #endregion

    #region GetControlProperties Tests

    [Fact]
    public void GetControlProperties_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var formName = "frmCustomers";
        var controlName = "txtCustomerName";
        var properties = new Dictionary<string, object>
        {
            { "Name", "txtCustomerName" },
            { "ControlType", "TextBox" },
            { "Visible", true },
            { "Enabled", true },
            { "Left", 100 },
            { "Top", 100 },
            { "Width", 200 },
            { "Height", 20 }
        };

        _mockComInteropService
            .Setup(x => x.GetControlProperties(_validDatabasePath, formName, controlName))
            .Returns(properties);

        // Act
        var result = FormReportTools.GetControlProperties(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            formName,
            controlName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains($"Control '{controlName}' on form '{formName}' has 8 property(ies)", GetTextFromResult(result));

        _mockComInteropService.Verify(x => x.GetControlProperties(_validDatabasePath, formName, controlName), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetControlProperties_WithEmptyPath_ReturnsError(string? path)
    {
        // Act
        var result = FormReportTools.GetControlProperties(
            _mockComInteropService.Object,
            _mockLogger.Object,
            path!,
            "frmTest",
            "txtTest");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Database path", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetControlProperties_WithEmptyFormName_ReturnsError(string? formName)
    {
        // Act
        var result = FormReportTools.GetControlProperties(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            formName!,
            "txtTest");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Form name", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetControlProperties_WithEmptyControlName_ReturnsError(string? controlName)
    {
        // Act
        var result = FormReportTools.GetControlProperties(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            "frmTest",
            controlName!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Control name", GetTextFromResult(result));
    }

    [Fact]
    public void GetControlProperties_WithControlNotFound_ReturnsNotFoundError()
    {
        // Arrange
        var formName = "frmTest";
        var controlName = "NonExistentControl";
        _mockComInteropService
            .Setup(x => x.GetControlProperties(_validDatabasePath, formName, controlName))
            .Throws(new InvalidOperationException("Control not found"));

        // Act
        var result = FormReportTools.GetControlProperties(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            formName,
            controlName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    #endregion

    #region ExportFormToText Tests

    [Fact]
    public void ExportFormToText_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var formName = "frmCustomers";
        var outputPath = Path.GetTempFileName();

        try
        {
            _mockComInteropService
                .Setup(x => x.ExportFormToText(_validDatabasePath, formName, outputPath))
                .Callback(() => File.WriteAllText(outputPath, "Form export data"));

            // Act
            var result = FormReportTools.ExportFormToText(
                _mockComInteropService.Object,
                _mockLogger.Object,
                _validDatabasePath,
                formName,
                outputPath);

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual(true, result.IsError);
            Assert.Contains($"Form '{formName}' exported successfully", GetTextFromResult(result));

            _mockComInteropService.Verify(x => x.ExportFormToText(_validDatabasePath, formName, outputPath), Times.Once);
        }
        finally
        {
            if (File.Exists(outputPath))
            {
                File.Delete(outputPath);
            }
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ExportFormToText_WithEmptyPath_ReturnsError(string? path)
    {
        // Act
        var result = FormReportTools.ExportFormToText(
            _mockComInteropService.Object,
            _mockLogger.Object,
            path!,
            "frmTest",
            "output.txt");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Database path", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ExportFormToText_WithEmptyFormName_ReturnsError(string? formName)
    {
        // Act
        var result = FormReportTools.ExportFormToText(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            formName!,
            "output.txt");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Form name", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ExportFormToText_WithEmptyOutputPath_ReturnsError(string? outputPath)
    {
        // Act
        var result = FormReportTools.ExportFormToText(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            "frmTest",
            outputPath!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Output path", GetTextFromResult(result));
    }

    [Fact]
    public void ExportFormToText_WithFormNotFound_ReturnsFormNotFoundError()
    {
        // Arrange
        var formName = "NonExistentForm";
        var outputPath = Path.GetTempFileName();

        try
        {
            _mockComInteropService
                .Setup(x => x.ExportFormToText(_validDatabasePath, formName, outputPath))
                .Throws(new InvalidOperationException("Form not found"));

            // Act
            var result = FormReportTools.ExportFormToText(
                _mockComInteropService.Object,
                _mockLogger.Object,
                _validDatabasePath,
                formName,
                outputPath);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(true, result.IsError);
            Assert.Contains("not found", GetTextFromResult(result));
        }
        finally
        {
            if (File.Exists(outputPath))
            {
                File.Delete(outputPath);
            }
        }
    }

    #endregion

    #region ImportFormFromText Tests

    [Fact]
    public void ImportFormFromText_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var formName = "frmCustomers";

        _mockComInteropService
            .Setup(x => x.ImportFormFromText(_validDatabasePath, formName, _validFilePath));

        // Act
        var result = FormReportTools.ImportFormFromText(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            formName,
            _validFilePath);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains($"Form '{formName}' imported successfully", GetTextFromResult(result));

        _mockComInteropService.Verify(x => x.ImportFormFromText(_validDatabasePath, formName, _validFilePath), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ImportFormFromText_WithEmptyPath_ReturnsError(string? path)
    {
        // Act
        var result = FormReportTools.ImportFormFromText(
            _mockComInteropService.Object,
            _mockLogger.Object,
            path!,
            "frmTest",
            _validFilePath);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Database path", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ImportFormFromText_WithEmptyFormName_ReturnsError(string? formName)
    {
        // Act
        var result = FormReportTools.ImportFormFromText(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            formName!,
            _validFilePath);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Form name", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ImportFormFromText_WithEmptyInputPath_ReturnsError(string? inputPath)
    {
        // Act
        var result = FormReportTools.ImportFormFromText(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            "frmTest",
            inputPath!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Input path", GetTextFromResult(result));
    }

    [Fact]
    public void ImportFormFromText_WithInputFileNotFound_ReturnsError()
    {
        // Arrange
        var inputPath = "C:\\NonExistent\\form.txt";

        // Act
        var result = FormReportTools.ImportFormFromText(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            "frmTest",
            inputPath);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Input file not found", GetTextFromResult(result));
    }

    #endregion

    #region ExportReportToText Tests

    [Fact]
    public void ExportReportToText_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var reportName = "rptSales";
        var outputPath = Path.GetTempFileName();

        try
        {
            _mockComInteropService
                .Setup(x => x.ExportReportToText(_validDatabasePath, reportName, outputPath))
                .Callback(() => File.WriteAllText(outputPath, "Report export data"));

            // Act
            var result = FormReportTools.ExportReportToText(
                _mockComInteropService.Object,
                _mockLogger.Object,
                _validDatabasePath,
                reportName,
                outputPath);

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual(true, result.IsError);
            Assert.Contains($"Report '{reportName}' exported successfully", GetTextFromResult(result));

            _mockComInteropService.Verify(x => x.ExportReportToText(_validDatabasePath, reportName, outputPath), Times.Once);
        }
        finally
        {
            if (File.Exists(outputPath))
            {
                File.Delete(outputPath);
            }
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ExportReportToText_WithEmptyPath_ReturnsError(string? path)
    {
        // Act
        var result = FormReportTools.ExportReportToText(
            _mockComInteropService.Object,
            _mockLogger.Object,
            path!,
            "rptTest",
            "output.txt");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Database path", GetTextFromResult(result));
    }

    [Fact]
    public void ExportReportToText_WithReportNotFound_ReturnsReportNotFoundError()
    {
        // Arrange
        var reportName = "NonExistentReport";
        var outputPath = Path.GetTempFileName();

        try
        {
            _mockComInteropService
                .Setup(x => x.ExportReportToText(_validDatabasePath, reportName, outputPath))
                .Throws(new InvalidOperationException("Report not found"));

            // Act
            var result = FormReportTools.ExportReportToText(
                _mockComInteropService.Object,
                _mockLogger.Object,
                _validDatabasePath,
                reportName,
                outputPath);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(true, result.IsError);
            Assert.Contains("not found", GetTextFromResult(result));
        }
        finally
        {
            if (File.Exists(outputPath))
            {
                File.Delete(outputPath);
            }
        }
    }

    #endregion

    #region ImportReportFromText Tests

    [Fact]
    public void ImportReportFromText_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var reportName = "rptSales";

        _mockComInteropService
            .Setup(x => x.ImportReportFromText(_validDatabasePath, reportName, _validFilePath));

        // Act
        var result = FormReportTools.ImportReportFromText(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            reportName,
            _validFilePath);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains($"Report '{reportName}' imported successfully", GetTextFromResult(result));

        _mockComInteropService.Verify(x => x.ImportReportFromText(_validDatabasePath, reportName, _validFilePath), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ImportReportFromText_WithEmptyPath_ReturnsError(string? path)
    {
        // Act
        var result = FormReportTools.ImportReportFromText(
            _mockComInteropService.Object,
            _mockLogger.Object,
            path!,
            "rptTest",
            _validFilePath);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Database path", GetTextFromResult(result));
    }

    [Fact]
    public void ImportReportFromText_WithInputFileNotFound_ReturnsError()
    {
        // Arrange
        var inputPath = "C:\\NonExistent\\report.txt";

        // Act
        var result = FormReportTools.ImportReportFromText(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            "rptTest",
            inputPath);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Input file not found", GetTextFromResult(result));
    }

    #endregion
}
