using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using Moq;
using MS.Access.MCP.Server.Models;
using MS.Access.MCP.Server.Services;
using MS.Access.MCP.Server.Tools;
using Xunit;

namespace MS.Access.MCP.Server.Tests.Tools;

public class VbaToolsTests : IDisposable
{
    private readonly Mock<IComInteropService> _mockComInteropService;
    private readonly Mock<ILogger> _mockLogger;
    private readonly string _validDatabasePath;

    public VbaToolsTests()
    {
        _mockComInteropService = new Mock<IComInteropService>();
        _mockLogger = new Mock<ILogger>();

        // Create a temporary file to simulate a valid database path
        _validDatabasePath = Path.GetTempFileName();
        File.WriteAllText(_validDatabasePath, "test");
    }

    public void Dispose()
    {
        // Clean up temporary file
        if (File.Exists(_validDatabasePath))
        {
            File.Delete(_validDatabasePath);
        }
    }

    private static string GetTextFromResult(CallToolResult result)
    {
        return ((TextContentBlock)result.Content[0]).Text;
    }

    #region ListVbaModules Tests

    [Fact]
    public void ListVbaModules_WithValidPath_ReturnsSuccess()
    {
        // Arrange
        var modules = new List<VbaModuleInfo>
        {
            new() { Name = "Module1", Type = VbaModuleType.StandardModule, LineCount = 50, HasCode = true },
            new() { Name = "Class1", Type = VbaModuleType.ClassModule, LineCount = 30, HasCode = true },
            new() { Name = "Form_Main", Type = VbaModuleType.MSFormModule, LineCount = 100, HasCode = true }
        };

        _mockComInteropService
            .Setup(x => x.ListVbaModules(_validDatabasePath))
            .Returns(modules);

        // Act
        var result = VbaTools.ListVbaModules(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Found 3 VBA module(s)", GetTextFromResult(result));

        _mockComInteropService.Verify(x => x.ListVbaModules(_validDatabasePath), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ListVbaModules_WithEmptyPath_ReturnsError(string? path)
    {
        // Act
        var result = VbaTools.ListVbaModules(
            _mockComInteropService.Object,
            _mockLogger.Object,
            path!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Database path", GetTextFromResult(result));
    }

    [Fact]
    public void ListVbaModules_WithNonExistentFile_ReturnsError()
    {
        // Arrange
        var path = "C:\\NonExistent\\database.accdb";

        // Act
        var result = VbaTools.ListVbaModules(
            _mockComInteropService.Object,
            _mockLogger.Object,
            path);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Database file not found", GetTextFromResult(result));
    }

    [Fact]
    public void ListVbaModules_WithVbaAccessDenied_ReturnsVbaAccessDeniedError()
    {
        // Arrange
        _mockComInteropService
            .Setup(x => x.ListVbaModules(_validDatabasePath))
            .Throws(new InvalidOperationException("Trust access to VBA project object model"));

        // Act
        var result = VbaTools.ListVbaModules(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("VBA project is not trusted", GetTextFromResult(result));
    }

    [Fact]
    public void ListVbaModules_WithEmptyModuleList_ReturnsSuccessWithZero()
    {
        // Arrange
        _mockComInteropService
            .Setup(x => x.ListVbaModules(_validDatabasePath))
            .Returns(new List<VbaModuleInfo>());

        // Act
        var result = VbaTools.ListVbaModules(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Found 0 VBA module(s)", GetTextFromResult(result));
    }

    #endregion

    #region GetVbaCode Tests

    [Fact]
    public void GetVbaCode_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var moduleName = "Module1";
        var code = "Public Sub Test()\n    MsgBox \"Hello\"\nEnd Sub";

        _mockComInteropService
            .Setup(x => x.GetVbaCode(_validDatabasePath, moduleName))
            .Returns(code);

        // Act
        var result = VbaTools.GetVbaCode(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            moduleName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains($"Retrieved VBA code from module '{moduleName}'", GetTextFromResult(result));

        _mockComInteropService.Verify(x => x.GetVbaCode(_validDatabasePath, moduleName), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetVbaCode_WithEmptyPath_ReturnsError(string? path)
    {
        // Act
        var result = VbaTools.GetVbaCode(
            _mockComInteropService.Object,
            _mockLogger.Object,
            path!,
            "Module1");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Database path", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetVbaCode_WithEmptyModuleName_ReturnsError(string? moduleName)
    {
        // Act
        var result = VbaTools.GetVbaCode(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            moduleName!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Module name", GetTextFromResult(result));
    }

    [Fact]
    public void GetVbaCode_WithModuleNotFound_ReturnsModuleNotFoundError()
    {
        // Arrange
        var moduleName = "NonExistentModule";

        _mockComInteropService
            .Setup(x => x.GetVbaCode(_validDatabasePath, moduleName))
            .Throws(new InvalidOperationException($"Module '{moduleName}' not found"));

        // Act
        var result = VbaTools.GetVbaCode(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            moduleName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("not found", GetTextFromResult(result));
    }

    [Fact]
    public void GetVbaCode_WithEmptyCode_ReturnsSuccessWithEmptyCode()
    {
        // Arrange
        var moduleName = "EmptyModule";

        _mockComInteropService
            .Setup(x => x.GetVbaCode(_validDatabasePath, moduleName))
            .Returns(string.Empty);

        // Act
        var result = VbaTools.GetVbaCode(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            moduleName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains($"Retrieved VBA code from module '{moduleName}'", GetTextFromResult(result));
    }

    #endregion

    #region SetVbaCode Tests

    [Fact]
    public void SetVbaCode_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var moduleName = "Module1";
        var code = "Public Sub NewTest()\n    Debug.Print \"Test\"\nEnd Sub";

        _mockComInteropService
            .Setup(x => x.SetVbaCode(_validDatabasePath, moduleName, code))
            .Verifiable();

        // Act
        var result = VbaTools.SetVbaCode(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            moduleName,
            code);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains($"Successfully set VBA code in module '{moduleName}'", GetTextFromResult(result));

        _mockComInteropService.Verify(x => x.SetVbaCode(_validDatabasePath, moduleName, code), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SetVbaCode_WithEmptyPath_ReturnsError(string? path)
    {
        // Act
        var result = VbaTools.SetVbaCode(
            _mockComInteropService.Object,
            _mockLogger.Object,
            path!,
            "Module1",
            "code");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Database path", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SetVbaCode_WithEmptyModuleName_ReturnsError(string? moduleName)
    {
        // Act
        var result = VbaTools.SetVbaCode(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            moduleName!,
            "code");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Module name", GetTextFromResult(result));
    }

    [Fact]
    public void SetVbaCode_WithNullCode_SetsEmptyString()
    {
        // Arrange
        var moduleName = "Module1";

        _mockComInteropService
            .Setup(x => x.SetVbaCode(_validDatabasePath, moduleName, string.Empty))
            .Verifiable();

        // Act
        var result = VbaTools.SetVbaCode(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            moduleName,
            null!);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);

        _mockComInteropService.Verify(x => x.SetVbaCode(_validDatabasePath, moduleName, string.Empty), Times.Once);
    }

    [Fact]
    public void SetVbaCode_WithProtectedModule_ReturnsModuleProtectedError()
    {
        // Arrange
        var moduleName = "ProtectedModule";
        var code = "Some code";

        _mockComInteropService
            .Setup(x => x.SetVbaCode(_validDatabasePath, moduleName, code))
            .Throws(new InvalidOperationException("Module is protected and cannot be modified"));

        // Act
        var result = VbaTools.SetVbaCode(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            moduleName,
            code);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("protected", GetTextFromResult(result));
    }

    #endregion

    #region AddVbaProcedure Tests

    [Theory]
    [InlineData("Sub")]
    [InlineData("Function")]
    [InlineData("Property")]
    public void AddVbaProcedure_WithValidProcedureTypes_ReturnsSuccess(string procedureType)
    {
        // Arrange
        var moduleName = "Module1";
        var procedureName = "TestProcedure";
        var code = "    Debug.Print \"Test\"";

        _mockComInteropService
            .Setup(x => x.AddVbaProcedure(_validDatabasePath, moduleName, procedureName, procedureType, code))
            .Verifiable();

        // Act
        var result = VbaTools.AddVbaProcedure(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            moduleName,
            procedureName,
            procedureType,
            code);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains($"Successfully added {procedureType}", GetTextFromResult(result));

        _mockComInteropService.Verify(
            x => x.AddVbaProcedure(_validDatabasePath, moduleName, procedureName, procedureType, code),
            Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AddVbaProcedure_WithEmptyPath_ReturnsError(string? path)
    {
        // Act
        var result = VbaTools.AddVbaProcedure(
            _mockComInteropService.Object,
            _mockLogger.Object,
            path!,
            "Module1",
            "Proc1",
            "Sub",
            "code");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Database path", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AddVbaProcedure_WithEmptyModuleName_ReturnsError(string? moduleName)
    {
        // Act
        var result = VbaTools.AddVbaProcedure(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            moduleName!,
            "Proc1",
            "Sub",
            "code");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Module name", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AddVbaProcedure_WithEmptyProcedureName_ReturnsError(string? procedureName)
    {
        // Act
        var result = VbaTools.AddVbaProcedure(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            "Module1",
            procedureName!,
            "Sub",
            "code");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Procedure name", GetTextFromResult(result));
    }

    [Theory]
    [InlineData("Invalid")]
    [InlineData("Method")]
    [InlineData("Routine")]
    public void AddVbaProcedure_WithInvalidProcedureType_ReturnsError(string procedureType)
    {
        // Act
        var result = VbaTools.AddVbaProcedure(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            "Module1",
            "Proc1",
            procedureType,
            "code");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Invalid procedure type", GetTextFromResult(result));
    }

    [Fact]
    public void AddVbaProcedure_WithNullCode_AddsEmptyProcedure()
    {
        // Arrange
        var moduleName = "Module1";
        var procedureName = "EmptyProc";
        var procedureType = "Sub";

        _mockComInteropService
            .Setup(x => x.AddVbaProcedure(_validDatabasePath, moduleName, procedureName, procedureType, string.Empty))
            .Verifiable();

        // Act
        var result = VbaTools.AddVbaProcedure(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            moduleName,
            procedureName,
            procedureType,
            null!);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);

        _mockComInteropService.Verify(
            x => x.AddVbaProcedure(_validDatabasePath, moduleName, procedureName, procedureType, string.Empty),
            Times.Once);
    }

    #endregion

    #region ExportVbaToFiles Tests

    [Fact]
    public void ExportVbaToFiles_WithValidParameters_ReturnsSuccess()
    {
        // Arrange
        var exportPath = "C:\\Temp\\Export";
        var exportedFiles = new Dictionary<string, string>
        {
            { "Module1", "C:\\Temp\\Export\\Module1.bas" },
            { "Class1", "C:\\Temp\\Export\\Class1.cls" },
            { "Form_Main", "C:\\Temp\\Export\\Form_Main.frm" }
        };

        _mockComInteropService
            .Setup(x => x.ExportVbaToFiles(_validDatabasePath, exportPath))
            .Returns(exportedFiles);

        // Act
        var result = VbaTools.ExportVbaToFiles(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            exportPath);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Successfully exported 3 VBA module(s)", GetTextFromResult(result));

        _mockComInteropService.Verify(x => x.ExportVbaToFiles(_validDatabasePath, exportPath), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ExportVbaToFiles_WithEmptyPath_ReturnsError(string? path)
    {
        // Act
        var result = VbaTools.ExportVbaToFiles(
            _mockComInteropService.Object,
            _mockLogger.Object,
            path!,
            "C:\\Temp");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Database path", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ExportVbaToFiles_WithEmptyExportPath_ReturnsError(string? exportPath)
    {
        // Act
        var result = VbaTools.ExportVbaToFiles(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            exportPath!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Export path", GetTextFromResult(result));
    }

    [Fact]
    public void ExportVbaToFiles_WithNoModules_ReturnsSuccessWithZero()
    {
        // Arrange
        var exportPath = "C:\\Temp\\Export";

        _mockComInteropService
            .Setup(x => x.ExportVbaToFiles(_validDatabasePath, exportPath))
            .Returns(new Dictionary<string, string>());

        // Act
        var result = VbaTools.ExportVbaToFiles(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            exportPath);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Successfully exported 0 VBA module(s)", GetTextFromResult(result));
    }

    #endregion

    #region ImportVbaFromFiles Tests

    [Fact]
    public void ImportVbaFromFiles_WithValidParameters_ReturnsSuccess()
    {
        // Arrange - create temporary directory for import path
        var importPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(importPath);

        try
        {
            var importedModules = new List<string> { "Module1", "Class1", "Form_Main" };

            _mockComInteropService
                .Setup(x => x.ImportVbaFromFiles(_validDatabasePath, importPath))
                .Returns(importedModules);

            // Act
            var result = VbaTools.ImportVbaFromFiles(
                _mockComInteropService.Object,
                _mockLogger.Object,
                _validDatabasePath,
                importPath);

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual(true, result.IsError);
            Assert.Contains("Successfully imported 3 VBA module(s)", GetTextFromResult(result));

            _mockComInteropService.Verify(x => x.ImportVbaFromFiles(_validDatabasePath, importPath), Times.Once);
        }
        finally
        {
            // Clean up temporary directory
            if (Directory.Exists(importPath))
            {
                Directory.Delete(importPath, true);
            }
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ImportVbaFromFiles_WithEmptyPath_ReturnsError(string? path)
    {
        // Act
        var result = VbaTools.ImportVbaFromFiles(
            _mockComInteropService.Object,
            _mockLogger.Object,
            path!,
            "C:\\Temp");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Database path", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ImportVbaFromFiles_WithEmptyImportPath_ReturnsError(string? importPath)
    {
        // Act
        var result = VbaTools.ImportVbaFromFiles(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            importPath!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Import path", GetTextFromResult(result));
    }

    [Fact]
    public void ImportVbaFromFiles_WithNonExistentDirectory_ReturnsError()
    {
        // Arrange
        var importPath = "C:\\NonExistent\\Import";

        // Act
        var result = VbaTools.ImportVbaFromFiles(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath,
            importPath);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Import directory not found", GetTextFromResult(result));
    }

    #endregion

    #region GetVbaReferences Tests

    [Fact]
    public void GetVbaReferences_WithValidPath_ReturnsSuccess()
    {
        // Arrange
        var references = new List<VbaReferenceInfo>
        {
            new() { Name = "VBA", Description = "Visual Basic For Applications", Major = 7, Minor = 1, IsBroken = false, IsBuiltIn = true },
            new() { Name = "Access", Description = "Microsoft Access Object Library", Major = 16, Minor = 0, IsBroken = false, IsBuiltIn = true },
            new() { Name = "DAO", Description = "Microsoft DAO Library", Major = 12, Minor = 0, IsBroken = false, IsBuiltIn = false }
        };

        _mockComInteropService
            .Setup(x => x.GetVbaReferences(_validDatabasePath))
            .Returns(references);

        // Act
        var result = VbaTools.GetVbaReferences(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Found 3 VBA reference(s)", GetTextFromResult(result));

        _mockComInteropService.Verify(x => x.GetVbaReferences(_validDatabasePath), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetVbaReferences_WithEmptyPath_ReturnsError(string? path)
    {
        // Act
        var result = VbaTools.GetVbaReferences(
            _mockComInteropService.Object,
            _mockLogger.Object,
            path!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Database path", GetTextFromResult(result));
    }

    #endregion

    #region CheckBrokenReferences Tests

    [Fact]
    public void CheckBrokenReferences_WithBrokenReferences_ReturnsSuccess()
    {
        // Arrange
        var brokenReferences = new List<VbaReferenceInfo>
        {
            new() { Name = "MissingLib", Description = "Missing Library", IsBroken = true }
        };

        _mockComInteropService
            .Setup(x => x.CheckBrokenReferences(_validDatabasePath))
            .Returns(brokenReferences);

        // Act
        var result = VbaTools.CheckBrokenReferences(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Found 1 broken reference(s)", GetTextFromResult(result));

        _mockComInteropService.Verify(x => x.CheckBrokenReferences(_validDatabasePath), Times.Once);
    }

    [Fact]
    public void CheckBrokenReferences_WithNoBrokenReferences_ReturnsSuccess()
    {
        // Arrange
        _mockComInteropService
            .Setup(x => x.CheckBrokenReferences(_validDatabasePath))
            .Returns(new List<VbaReferenceInfo>());

        // Act
        var result = VbaTools.CheckBrokenReferences(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("No broken references found", GetTextFromResult(result));
    }

    #endregion

    #region CompileVba Tests

    [Fact]
    public void CompileVba_WithSuccessfulCompilation_ReturnsSuccess()
    {
        // Arrange
        var compilationResult = new VbaCompilationResult
        {
            Success = true,
            Message = "VBA project compiled successfully"
        };

        _mockComInteropService
            .Setup(x => x.CompileVba(_validDatabasePath))
            .Returns(compilationResult);

        // Act
        var result = VbaTools.CompileVba(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("compiled successfully", GetTextFromResult(result));

        _mockComInteropService.Verify(x => x.CompileVba(_validDatabasePath), Times.Once);
    }

    [Fact]
    public void CompileVba_WithCompilationErrors_ReturnsSuccessWithErrors()
    {
        // Arrange
        var compilationResult = new VbaCompilationResult
        {
            Success = false,
            Message = "Compilation failed",
            Errors = new List<VbaCompilationError>
            {
                new() { ModuleName = "Module1", LineNumber = 10, Description = "Syntax error", Code = "1001" },
                new() { ModuleName = "Module2", LineNumber = 25, Description = "Variable not defined", Code = "1002" }
            }
        };

        _mockComInteropService
            .Setup(x => x.CompileVba(_validDatabasePath))
            .Returns(compilationResult);

        // Act
        var result = VbaTools.CompileVba(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Compilation failed with 2 error(s)", GetTextFromResult(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CompileVba_WithEmptyPath_ReturnsError(string? path)
    {
        // Act
        var result = VbaTools.CompileVba(
            _mockComInteropService.Object,
            _mockLogger.Object,
            path!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Database path", GetTextFromResult(result));
    }

    #endregion

    #region GetVbaProjectProperties Tests

    [Fact]
    public void GetVbaProjectProperties_WithValidPath_ReturnsSuccess()
    {
        // Arrange
        var projectInfo = new VbaProjectInfo
        {
            Name = "TestProject",
            Description = "Test VBA Project",
            HelpFile = "C:\\Help\\test.chm",
            HelpContextId = 1000,
            IsProtected = false,
            ModuleCount = 5,
            ReferenceCount = 3
        };

        _mockComInteropService
            .Setup(x => x.GetVbaProjectProperties(_validDatabasePath))
            .Returns(projectInfo);

        // Act
        var result = VbaTools.GetVbaProjectProperties(
            _mockComInteropService.Object,
            _mockLogger.Object,
            _validDatabasePath);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.Contains($"Retrieved VBA project properties for '{projectInfo.Name}'", GetTextFromResult(result));

        _mockComInteropService.Verify(x => x.GetVbaProjectProperties(_validDatabasePath), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetVbaProjectProperties_WithEmptyPath_ReturnsError(string? path)
    {
        // Act
        var result = VbaTools.GetVbaProjectProperties(
            _mockComInteropService.Object,
            _mockLogger.Object,
            path!);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(true, result.IsError);
        Assert.Contains("Database path", GetTextFromResult(result));
    }

    #endregion
}
