# Test Utilities

This directory contains utilities for managing integration tests that depend on external software installation.

## Access Installation Detection

### Overview

The `AccessInstallationDetector` and related skip attributes provide automatic detection of Microsoft Access installation and VBA project access settings. This allows integration tests to be conditionally skipped when the required environment is not available.

### Components

#### 1. AccessInstallationDetector

Static utility class that detects:
- **Access Installation**: Whether Microsoft Access is installed on the system
- **Access Version**: The version of Access installed (e.g., "Access 2016/2019/365")
- **VBA Access**: Whether "Trust access to VBA project object model" is enabled

**Detection Methods:**
- Registry checks for Office installation
- COM object creation attempts (`Access.Application`)
- VBA project access test (creates temporary database and accesses VBProject)

**Properties:**
- `IsAccessInstalled` - Boolean indicating if Access is available
- `AccessVersion` - String with Access version (null if not installed)
- `IsVbaAccessEnabled` - Boolean indicating if VBA trust is enabled

**Methods:**
- `GetSkipReason()` - Returns skip message if Access not installed
- `GetVbaSkipReason()` - Returns skip message if VBA access not enabled
- `ResetCache()` - Clears cached detection results (for testing)

#### 2. Skip Attributes

xUnit attributes that automatically skip tests based on Access availability:

**`[SkipIfAccessNotInstalled]`**
- Use for: Phase 4 (Forms & Reports) and Phase 5 (Database Admin) tests
- Skips if: Access is not installed
- Example skip message: "Microsoft Access is not installed on this system"

**`[SkipTheoryIfAccessNotInstalled]`**
- Use for: Parameterized tests (Theory) that need Access
- Same behavior as `[SkipIfAccessNotInstalled]` but for Theory tests

**`[SkipIfVbaAccessNotEnabled]`**
- Use for: Phase 3 (VBA) tests
- Skips if: Access not installed OR VBA access not enabled
- Example skip message: "VBA project access is not enabled in Access Trust Center. Go to File > Options > Trust Center > Trust Center Settings > Macro Settings > Enable 'Trust access to the VBA project object model'"

**`[SkipTheoryIfVbaAccessNotEnabled]`**
- Use for: Parameterized Phase 3 (VBA) tests
- Same behavior as `[SkipIfVbaAccessNotEnabled]` but for Theory tests

### Usage Examples

#### Phase 3 (VBA) Tests

```csharp
using MS.Access.MCP.Server.Tests.Utilities;
using Xunit;

public class VbaIntegrationTests
{
    [SkipIfVbaAccessNotEnabled]
    public void ListVbaModules_ReturnsModules()
    {
        // This test requires:
        // 1. Access installed
        // 2. VBA project access enabled

        var modules = comInteropService.ListVbaModules(dbPath);
        Assert.NotEmpty(modules);
    }

    [SkipTheoryIfVbaAccessNotEnabled]
    [InlineData("Module1")]
    [InlineData("Module2")]
    public void GetVbaCode_ReturnsCode(string moduleName)
    {
        // Parameterized test that requires VBA access
        var code = comInteropService.GetVbaCode(dbPath, moduleName);
        Assert.NotEmpty(code);
    }
}
```

#### Phase 4 (Forms & Reports) Tests

```csharp
using MS.Access.MCP.Server.Tests.Utilities;
using Xunit;

public class FormsIntegrationTests
{
    [SkipIfAccessNotInstalled]
    public void ListForms_ReturnsForms()
    {
        // This test requires Access installed but not VBA access
        var forms = comInteropService.ListForms(dbPath);
        Assert.NotEmpty(forms);
    }

    [SkipTheoryIfAccessNotInstalled]
    [InlineData("MainForm")]
    [InlineData("SubForm")]
    public void GetFormProperties_ReturnsProperties(string formName)
    {
        // Parameterized test that requires Access
        var props = comInteropService.GetFormProperties(dbPath, formName);
        Assert.NotNull(props);
    }
}
```

#### Phase 5 (Database Admin) Tests

```csharp
using MS.Access.MCP.Server.Tests.Utilities;
using Xunit;

public class AdminIntegrationTests
{
    [SkipIfAccessNotInstalled]
    public void CompactDatabase_CompactsSuccessfully()
    {
        // Many admin operations use COM Interop requiring Access
        comInteropService.CompactDatabase(dbPath);
        Assert.True(File.Exists(dbPath));
    }
}
```

### Test Execution Behavior

**When Access is Installed:**
- Tests run normally
- VBA tests skip if trust setting not enabled
- Forms/Reports/Admin tests run if Access is present

**When Access is Not Installed:**
- All Phase 3, 4, 5 tests skip automatically
- Clear skip messages explain why
- No test failures, just skips
- CI/CD pipelines won't fail due to missing Access

**On Developer Machine:**
- Enable VBA access to run Phase 3 tests:
  1. Open Microsoft Access
  2. Go to File > Options
  3. Trust Center > Trust Center Settings
  4. Macro Settings > Check "Trust access to the VBA project object model"
  5. Restart Access
  6. Re-run tests

**In CI/CD:**
- Tests automatically skip if Access not available
- No manual configuration needed
- Build still passes

### Performance

**Caching:**
- Detection results are cached after first check
- Subsequent checks use cached values
- Very fast after initial detection

**Detection Time:**
- First check: ~100-500ms (includes COM object creation)
- Cached checks: <1ms
- VBA access check: ~1-2 seconds (creates temp database)

**Reset Cache:**
```csharp
// Only needed in test utilities themselves
AccessInstallationDetector.ResetCache();
```

### Troubleshooting

**Problem: Tests skip even though Access is installed**

Solution: Check if Access is properly registered:
```powershell
# Check registry
Get-ItemProperty -Path "HKLM:\SOFTWARE\Microsoft\Office\16.0\Access" -ErrorAction SilentlyContinue

# Try creating COM object
$access = New-Object -ComObject Access.Application
$access.Version
$access.Quit()
```

**Problem: VBA tests skip even though Access is installed**

Solution: Enable VBA project access:
1. Open Access
2. File > Options > Trust Center > Trust Center Settings
3. Macro Settings > Enable "Trust access to the VBA project object model"
4. Click OK and restart Access

**Problem: Detection is slow**

Solution: This is normal on first run. Detection results are cached, so subsequent runs are fast.

### Design Decisions

**Why not use xUnit Skip property directly?**
- Skip property is evaluated at compile time, not runtime
- Our detection needs to run at test execution time
- Custom attributes allow dynamic skip messages

**Why cache detection results?**
- Avoid repeated registry checks
- Avoid repeated COM object creation
- Significant performance improvement

**Why separate VBA vs Access checks?**
- Phase 4/5 need Access but not VBA trust
- Phase 3 needs both Access AND VBA trust
- Different skip messages help users understand what's needed

**Why not mock Access in tests?**
- These are integration tests, not unit tests
- Goal is to test real COM automation
- Mocking defeats the purpose of integration testing

### Future Enhancements

Potential improvements for future consideration:

1. **Parallel Detection**: Run registry and COM checks in parallel
2. **Configuration Override**: Allow manual override via environment variable
3. **Detailed Version Info**: Detect specific Access build numbers
4. **Office Suite Detection**: Detect full Office vs standalone Access
5. **Bitness Detection**: Warn about 32-bit vs 64-bit mismatches

### Related Files

- `AccessInstallationDetector.cs` - Core detection logic
- `SkipIfAccessNotInstalledAttribute.cs` - xUnit skip attributes
- `Phase3IntegrationTests.cs` - Example usage for VBA tests
- `Phase4IntegrationTests.cs` - Example usage for Forms/Reports tests
- `Phase5IntegrationTests.cs` - Example usage for Admin tests

### Testing the Detector

To verify the detector works correctly:

```csharp
[Fact]
public void AccessDetector_CanDetectInstallation()
{
    // This test doesn't skip - it tests the detector itself
    var isInstalled = AccessInstallationDetector.IsAccessInstalled;
    var version = AccessInstallationDetector.AccessVersion;

    // On machines with Access, these should have values
    // On machines without Access, isInstalled should be false

    if (isInstalled)
    {
        Assert.NotNull(version);
        Assert.Contains("Access", version);
    }
    else
    {
        Assert.Null(version);
    }
}
```

### Summary

This detection system provides:
- ✅ Automatic test skipping when environment unavailable
- ✅ Clear messages explaining why tests were skipped
- ✅ No CI/CD failures due to missing software
- ✅ Easy to use - just add attribute to test method
- ✅ Fast performance with caching
- ✅ Separate detection for Access vs VBA access
