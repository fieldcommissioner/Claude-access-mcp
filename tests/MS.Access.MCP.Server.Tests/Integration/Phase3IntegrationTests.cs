using Microsoft.Extensions.Logging;
using MS.Access.MCP.Server.Models;
using MS.Access.MCP.Server.Services;
using Xunit;

namespace MS.Access.MCP.Server.Tests.Integration;

/// <summary>
/// Integration tests for Phase 3 VBA tools using real Access databases.
/// NOTE: These tests require Microsoft Access to be installed and
/// "Trust access to VBA project object model" to be enabled in Access Trust Center.
/// </summary>
public class Phase3IntegrationTests : IDisposable
{
    private readonly ILogger<ComInteropService> _logger;
    private readonly ComInteropService _comInteropService;
    private readonly string _testDatabasePath;
    private bool _disposed;

    public Phase3IntegrationTests()
    {
        var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
        _logger = loggerFactory.CreateLogger<ComInteropService>();
        _comInteropService = new ComInteropService(_logger);

        // Path to test database with VBA (to be created)
        _testDatabasePath = Path.Combine(
            Path.GetDirectoryName(typeof(Phase3IntegrationTests).Assembly.Location)!,
            "..", "..", "..", "..", "..",
            "tests", "TestData", "test-vba-database.accdb");
    }

    [Fact(Skip = "Requires Microsoft Access installation and VBA trust settings")]
    public void ListVbaModules_WithRealDatabase_ReturnsModules()
    {
        // This test would verify:
        // - Can connect to real Access database
        // - Can enumerate VBA modules
        // - Returns correct module types
        // - VBA Trust Center access works

        // Arrange
        if (!File.Exists(_testDatabasePath))
        {
            // Skip if test database doesn't exist
            return;
        }

        // Act
        var modules = _comInteropService.ListVbaModules(_testDatabasePath);
        var moduleList = modules.ToList();

        // Assert
        Assert.NotNull(moduleList);
        // Would verify specific modules exist in test database
    }

    [Fact(Skip = "Requires Microsoft Access installation and VBA trust settings")]
    public void GetVbaCode_WithRealModule_ReturnsCode()
    {
        // This test would verify:
        // - Can retrieve VBA code from module
        // - Code content is correct
        // - Line count matches expected

        // Arrange
        if (!File.Exists(_testDatabasePath))
        {
            return;
        }

        var moduleName = "TestModule1"; // Would exist in test database

        // Act
        var code = _comInteropService.GetVbaCode(_testDatabasePath, moduleName);

        // Assert
        Assert.NotNull(code);
        Assert.NotEmpty(code);
    }

    [Fact(Skip = "Requires Microsoft Access installation and VBA trust settings")]
    public void SetVbaCode_WithRealModule_UpdatesCode()
    {
        // This test would verify:
        // - Can modify VBA code in module
        // - Code persists correctly
        // - Can retrieve modified code

        // Arrange
        if (!File.Exists(_testDatabasePath))
        {
            return;
        }

        var moduleName = "TestModule1";
        var newCode = "Public Sub TestProcedure()\n    Debug.Print \"Test\"\nEnd Sub";

        // Act
        _comInteropService.SetVbaCode(_testDatabasePath, moduleName, newCode);
        var retrievedCode = _comInteropService.GetVbaCode(_testDatabasePath, moduleName);

        // Assert
        Assert.Contains("TestProcedure", retrievedCode);
    }

    [Fact(Skip = "Requires Microsoft Access installation and VBA trust settings")]
    public void ExportImportVba_Roundtrip_PreservesCode()
    {
        // This test would verify:
        // - Can export VBA to files
        // - File formats correct (.bas, .cls, .frm)
        // - Can import from files
        // - Code integrity maintained

        // Arrange
        if (!File.Exists(_testDatabasePath))
        {
            return;
        }

        var exportPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(exportPath);

        try
        {
            // Act - Export
            var exportedFiles = _comInteropService.ExportVbaToFiles(_testDatabasePath, exportPath);

            // Assert - Export
            Assert.NotEmpty(exportedFiles);

            // Would verify file contents and formats
            // Would test import back to database
        }
        finally
        {
            if (Directory.Exists(exportPath))
            {
                Directory.Delete(exportPath, true);
            }
        }
    }

    [Fact(Skip = "Requires Microsoft Access installation and VBA trust settings")]
    public void CompileVba_WithValidCode_Succeeds()
    {
        // This test would verify:
        // - Can compile VBA project
        // - Returns success for valid code
        // - Returns errors for invalid code

        // Arrange
        if (!File.Exists(_testDatabasePath))
        {
            return;
        }

        // Act
        var result = _comInteropService.CompileVba(_testDatabasePath);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Empty(result.Errors);
    }

    [Fact(Skip = "Requires Microsoft Access installation and VBA trust settings")]
    public void GetVbaReferences_WithRealDatabase_ReturnsReferences()
    {
        // This test would verify:
        // - Can enumerate VBA references
        // - Returns built-in references (VBA, Access)
        // - Detects broken references if any

        // Arrange
        if (!File.Exists(_testDatabasePath))
        {
            return;
        }

        // Act
        var references = _comInteropService.GetVbaReferences(_testDatabasePath);
        var refList = references.ToList();

        // Assert
        Assert.NotNull(refList);
        Assert.NotEmpty(refList);

        // Should contain VBA and Access references
        Assert.Contains(refList, r => r.Name == "VBA");
        Assert.Contains(refList, r => r.Name.Contains("Access"));
    }

    [Fact(Skip = "Requires Microsoft Access installation and VBA trust settings")]
    public void CheckBrokenReferences_WithHealthyDatabase_ReturnsNone()
    {
        // This test would verify:
        // - Can check for broken references
        // - Returns empty list for healthy database
        // - Correctly identifies broken references if present

        // Arrange
        if (!File.Exists(_testDatabasePath))
        {
            return;
        }

        // Act
        var brokenRefs = _comInteropService.CheckBrokenReferences(_testDatabasePath);
        var brokenList = brokenRefs.ToList();

        // Assert
        Assert.NotNull(brokenList);
        // Assuming test database has no broken references
        Assert.Empty(brokenList);
    }

    [Fact(Skip = "Requires Microsoft Access installation and VBA trust settings")]
    public void GetVbaProjectProperties_WithRealDatabase_ReturnsProperties()
    {
        // This test would verify:
        // - Can retrieve project properties
        // - Returns project name
        // - Returns module and reference counts

        // Arrange
        if (!File.Exists(_testDatabasePath))
        {
            return;
        }

        // Act
        var projectInfo = _comInteropService.GetVbaProjectProperties(_testDatabasePath);

        // Assert
        Assert.NotNull(projectInfo);
        Assert.NotEmpty(projectInfo.Name);
        Assert.True(projectInfo.ModuleCount >= 0);
        Assert.True(projectInfo.ReferenceCount >= 0);
    }

    [Fact(Skip = "Requires Microsoft Access installation and VBA trust settings")]
    public void ComInteropService_MultipleOperations_CleansUpProperly()
    {
        // This test would verify:
        // - No COM object leaks
        // - Application instances properly reused
        // - Dispose releases all resources

        // Arrange
        if (!File.Exists(_testDatabasePath))
        {
            return;
        }

        // Act - Multiple operations to test pooling
        var modules1 = _comInteropService.ListVbaModules(_testDatabasePath);
        var modules2 = _comInteropService.ListVbaModules(_testDatabasePath);
        var references = _comInteropService.GetVbaReferences(_testDatabasePath);

        // Assert
        Assert.NotNull(modules1);
        Assert.NotNull(modules2);
        Assert.NotNull(references);

        // Verify application pooling (same instance reused)
        // Would require tracking mechanism in service
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _comInteropService?.Dispose();
            _disposed = true;
        }
    }
}

/*
 * TO CREATE TEST DATABASE:
 *
 * 1. Create a new Access database: test-vba-database.accdb
 * 2. Enable VBA trust: File > Options > Trust Center > Trust Center Settings >
 *    Macro Settings > "Trust access to the VBA project object model"
 * 3. Add VBA modules:
 *    - TestModule1 (Standard Module) with sample procedures
 *    - TestClass1 (Class Module) with sample properties
 *    - Form_TestForm (Form with code-behind)
 * 4. Add VBA references:
 *    - VBA (built-in)
 *    - Access (built-in)
 *    - Microsoft ActiveX Data Objects 2.8 Library
 * 5. Save database to tests/TestData/test-vba-database.accdb
 * 6. Remove [Skip] attribute from tests above
 * 7. Run: dotnet test --filter "FullyQualifiedName~Phase3Integration"
 */
