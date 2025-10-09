# Enabling Phase 3 VBA Integration Tests

## ⚠️ SECURITY WARNING ⚠️

**ONLY enable this setting in development/test environments!**

Enabling "Trust access to the VBA project object model" allows applications to programmatically access and modify VBA code in your Access databases. This creates security risks:

- ❌ **Malicious code** can inject macros into your databases
- ❌ **Malware** can steal or modify VBA code
- ❌ **Unauthorized applications** can alter your database logic

**DO NOT enable this on:**
- Production systems
- Systems handling sensitive data
- Shared/network computers
- Systems without proper security controls

**ONLY enable this for:**
- ✅ Development machines with proper security
- ✅ Isolated test environments
- ✅ Temporary testing (disable immediately after)

---

## Purpose

Phase 3 integration tests require VBA project access to test the following tools:
- `list_vba_modules` - List VBA modules in a database
- `get_vba_code` - Retrieve VBA code from modules
- `set_vba_code` - Modify VBA code in modules
- `add_vba_procedure` - Add new VBA procedures
- `export_vba_module` - Export VBA modules to files
- `import_vba_module` - Import VBA modules from files
- `get_vba_references` - List VBA library references
- `compile_vba` - Compile VBA code
- `get_vba_project_properties` - Get VBA project properties
- `check_broken_references` - Check for broken VBA references

These tests use COM Interop to access the VBProject object, which requires explicit trust.

---

## Current Test Status

Without VBA trust enabled:
- **Total Tests:** 501
- **Passing:** 492 (98.2%)
- **Skipped:** 9 (Phase 3 VBA tests)

With VBA trust enabled:
- **Total Tests:** 501
- **Passing:** Expected 501 (100%)
- **Skipped:** 0

---

## Step-by-Step Instructions

### Step 1: Verify Access is Installed

First, confirm Microsoft Access is installed on your system:

```powershell
# Check if Access is installed
$accessType = [Type]::GetTypeFromProgID("Access.Application")
if ($accessType -ne $null) {
    Write-Host "✅ Microsoft Access is installed"
} else {
    Write-Host "❌ Microsoft Access is NOT installed"
    Write-Host "   Phase 3 tests require Microsoft Access 2016 or later"
    exit
}
```

### Step 2: Enable VBA Project Access

**Method 1: Via Access UI (Recommended)**

1. **Open Microsoft Access**
   - Launch Access (any database or blank database)

2. **Navigate to Trust Center**
   - Click **File** > **Options**
   - Select **Trust Center** (left sidebar)
   - Click **Trust Center Settings** button

3. **Enable VBA Access**
   - Select **Macro Settings** (left sidebar)
   - Check the box: **"Trust access to the VBA project object model"**
   - Click **OK**
   - Click **OK** again to close Options

4. **Restart Access** (Optional but recommended)
   - Close all Access windows
   - Reopen Access to ensure setting takes effect

**Visual Guide:**

```
File > Options > Trust Center > Trust Center Settings...
    ↓
Macro Settings
    ↓
[✓] Trust access to the VBA project object model
    ↓
OK > OK
```

### Step 3: Verify the Setting

Run this PowerShell script to verify VBA access is enabled:

```powershell
# Test VBA project access
$tempDb = Join-Path $env:TEMP "test_vba_access_$(New-Guid).accdb"

try {
    $accessType = [Type]::GetTypeFromProgID("Access.Application")
    $app = [Activator]::CreateInstance($accessType)
    $db = $app.NewCurrentDatabase($tempDb)

    # Try to access VBProject (will fail if trust not enabled)
    $vbProject = $db.VBProject
    $name = $vbProject.Name

    Write-Host "✅ VBA project access is ENABLED"
    Write-Host "   VBProject name: $name"

    $app.CloseCurrentDatabase()
    $app.Quit()
    [System.Runtime.InteropServices.Marshal]::ReleaseComObject($app) | Out-Null

    if (Test-Path $tempDb) {
        Remove-Item $tempDb -Force
    }

} catch {
    Write-Host "❌ VBA project access is NOT enabled"
    Write-Host "   Error: $($_.Exception.Message)"
    Write-Host ""
    Write-Host "Please follow the steps above to enable VBA access."

    if ($app -ne $null) {
        try { $app.Quit() } catch {}
        try { [System.Runtime.InteropServices.Marshal]::ReleaseComObject($app) } catch {}
    }
}
```

### Step 4: Run Phase 3 Tests

Once VBA access is enabled, run the Phase 3 tests:

```bash
# Run only Phase 3 tests
dotnet test tests/MS.Access.MCP.Server.Tests/MS.Access.MCP.Server.Tests.csproj --filter "FullyQualifiedName~Phase3IntegrationTests"

# Or run all tests
dotnet test tests/MS.Access.MCP.Server.Tests/MS.Access.MCP.Server.Tests.csproj
```

Expected output:
```
Test Run Successful.
Total tests: 501
     Passed: 501
    Skipped: 0
```

---

## Disabling VBA Access After Testing

**IMPORTANT:** Disable this setting when testing is complete!

1. Open Microsoft Access
2. File > Options > Trust Center > Trust Center Settings
3. Macro Settings
4. **Uncheck**: "Trust access to the VBA project object model"
5. Click OK > OK
6. Close Access

---

## Troubleshooting

### Problem: Setting doesn't seem to work after enabling

**Solution:**
- Restart Access completely (close all Access windows)
- Restart your IDE/terminal
- In rare cases, restart your computer

### Problem: Tests still skip after enabling

**Solution:**
```powershell
# Reset the AccessInstallationDetector cache
# The detector caches results, so it may not detect the change immediately
# Simply run tests again - the cache expires after first detection
dotnet test tests/MS.Access.MCP.Server.Tests/MS.Access.MCP.Server.Tests.csproj --filter "FullyQualifiedName~Phase3IntegrationTests"
```

### Problem: COM exception "Cannot access VBProject"

**Error Message:**
```
Programmatic Access to Visual Basic Project is not trusted
HRESULT = 0x800A17B4 (-2146822220)
```

**Solution:**
1. **Check Trust Center setting:**
   - Ensure the checkbox is checked in Trust Center
   - Try unchecking, clicking OK, reopening, and checking again

2. **Check for Group Policy override:**
   ```powershell
   # Check if corporate policy is blocking VBA access
   $policyKey = "HKLM:\Software\Policies\Microsoft\Office\16.0\Access\Security"
   if (Test-Path $policyKey) {
       $value = (Get-ItemProperty -Path $policyKey -Name "AccessVBOM" -ErrorAction SilentlyContinue).AccessVBOM
       if ($value -eq 0) {
           Write-Host "❌ Group Policy is blocking VBA access"
           Write-Host "   Contact your IT administrator"
       } elseif ($value -eq 1) {
           Write-Host "✅ Group Policy allows VBA access"
       } else {
           Write-Host "ℹ️ No Group Policy restriction found"
       }
   } else {
       Write-Host "ℹ️ No Group Policy restriction found"
   }
   ```

3. **Check user setting:**
   ```powershell
   # Verify user-level registry setting
   $userKey = "HKCU:\Software\Microsoft\Office\16.0\Access\Security"
   if (Test-Path $userKey) {
       $value = (Get-ItemProperty -Path $userKey -Name "AccessVBOM" -ErrorAction SilentlyContinue).AccessVBOM
       if ($value -eq 1) {
           Write-Host "✅ User setting is enabled"
       } else {
           Write-Host "❌ User setting is disabled or not set"
           Write-Host "   Re-enable via Access Trust Center"
       }
   } else {
       Write-Host "⚠️ Registry key not found - setting may not have been applied"
   }
   ```

4. **Other checks:**
   - Try creating a new database manually and accessing Developer tab
   - Check Windows Event Viewer for Access errors
   - Ensure Access is fully closed before running tests

### Problem: Access crashes when running tests

**Solution:**
- Close all Access instances before running tests
- Disable any Access add-ins that might interfere
- Run tests one at a time to identify problematic test:
  ```bash
  dotnet test --filter "FullyQualifiedName~Phase3IntegrationTests.ListVbaModules_WithRealDatabase_ReturnsModules"
  ```

---

## Alternative: Running Tests in CI/CD

For automated testing in CI/CD pipelines without enabling VBA trust:

### Option 1: Accept Skipped Tests
- Phase 3 tests will be skipped automatically
- No configuration needed
- Builds will still pass (skipped ≠ failed)

### Option 2: Conditional Test Execution
```bash
# Only run Phase 3 tests if environment variable is set
if [ "$ENABLE_VBA_TESTS" = "true" ]; then
    dotnet test --filter "FullyQualifiedName~Phase3IntegrationTests"
else
    echo "Skipping Phase 3 VBA tests (ENABLE_VBA_TESTS not set)"
fi
```

### Option 3: Separate Test Categories
```bash
# Run only non-VBA tests in CI
dotnet test --filter "FullyQualifiedName!~Phase3IntegrationTests"

# Run VBA tests manually on dev machines
dotnet test --filter "FullyQualifiedName~Phase3IntegrationTests"
```

---

## Security Best Practices

If you must enable VBA access for development:

1. **Use a dedicated development machine**
   - Don't enable on machines with production databases
   - Use a VM or isolated environment

2. **Enable only when testing**
   - Disable immediately after running tests
   - Don't leave it enabled permanently

3. **Monitor for suspicious activity**
   - Check your databases for unexpected VBA changes
   - Review Access security event logs

4. **Use version control**
   - Commit VBA code to source control
   - Review diffs for unauthorized changes

5. **Restrict database access**
   - Don't open untrusted databases with VBA access enabled
   - Use Windows Defender or antivirus to scan database files

6. **Document when enabled**
   - Keep a log of when VBA access is enabled/disabled
   - Require justification for enabling in team environments

---

## Technical Details

### What the Setting Does

The "Trust access to the VBA project object model" setting controls access to the following COM interfaces:
- `VBProject` - VBA project properties
- `VBComponents` - Collection of VBA modules
- `VBComponent` - Individual module/form/report code
- `CodeModule` - VBA code content
- `References` - VBA library references

Without this setting enabled:
- Attempting to access `Database.VBProject` throws a COM exception
- Error code: `0x800A9C68` or similar security-related errors
- Tests automatically skip using `AccessInstallationDetector.IsVbaAccessEnabled`

### Registry Location (For Reference Only)

**⚠️ DO NOT modify registry directly - use Access UI only!**

For informational purposes, the setting is stored at:

**User-level setting (HKEY_CURRENT_USER):**
```
Path: HKEY_CURRENT_USER\Software\Microsoft\Office\16.0\Access\Security
Value Name: AccessVBOM
Type: REG_DWORD (32-bit)
Values:
  0 = Disabled (default, secure)
  1 = Enabled (allows VBA access)
```

**Policy-level override (HKEY_LOCAL_MACHINE):**
```
Path: HKEY_LOCAL_MACHINE\Software\Policies\Microsoft\Office\16.0\Access\Security
Value Name: AccessVBOM
Type: REG_DWORD (32-bit)
Values:
  0 = Disabled (overrides user setting)
  1 = Enabled
```

**Important Notes:**
- If `HKEY_LOCAL_MACHINE` value is set to `0`, the user-level setting is ignored
- Group Policy (HKLM) takes precedence over user preferences (HKCU)
- In corporate environments, IT policy may prevent enabling this setting
- Version `16.0` is used for Office 2016/2019/365/2024

**Why not modify registry directly?**
1. **Security risk**: Scripts that modify this setting could be weaponized by malware
2. **Bypass controls**: Could circumvent corporate security policies
3. **No audit trail**: Manual UI changes are logged in Office telemetry
4. **Group Policy override**: HKLM policy may block registry changes anyway
5. **Best practice**: Microsoft's official guidance is to use UI settings

**Always use the Access UI (Trust Center) to change this setting.**

---

## FAQ

**Q: Why don't the tests enable this automatically via registry/PowerShell?**

A: **Security and best practices.** While it's technically possible to modify the registry value programmatically, this would be irresponsible for several critical reasons:

1. **Attack Vector Creation**: Any script that modifies AccessVBOM could be weaponized by malware to silently enable VBA access, then inject malicious code into Office documents.

2. **Bypasses User Consent**: Microsoft designed this as a user-controlled setting requiring explicit acknowledgment through the UI. Automating it bypasses the security warning built into the Trust Center.

3. **Policy Circumvention**: In corporate environments, Group Policy (HKLM) may disable this setting. A script that modifies HKCU would teach users to bypass corporate security policies.

4. **No Audit Trail**: UI changes are logged in Office telemetry. Registry scripts bypass this audit mechanism.

5. **Microsoft's Guidance**: Microsoft's official documentation explicitly states this is a "per-user and per-application setting" that "denies access by default" to prevent "unauthorized programs" from creating "self-replicating code."

6. **Ethical Responsibility**: As a development tool, we have a responsibility not to normalize risky security practices, even for testing purposes.

**The correct approach:** Require developers to make an informed, conscious decision through the official UI, understanding the risks they're accepting.

**Q: Can I run some Phase 3 tests without VBA access?**
A: No. All Phase 3 tests require VBA project access. They use COM Interop to interact with the VBA object model.

**Q: What if I don't have Microsoft Access installed?**
A: Phase 3 tests will skip automatically. Phase 1, 2, 4, and 5 tests will still run (492/501 tests = 98.2% coverage).

**Q: Is this safe in a corporate environment?**
A: Consult your IT security policy. Most corporate policies prohibit enabling VBA trust on production machines.

**Q: Will this affect my production databases?**
A: Not directly, but enabling VBA access makes your system vulnerable to malicious code that could modify databases.

**Q: How do I know if it's enabled?**
A: Run the verification script in Step 3 above, or check Access Trust Center settings.

---

## Related Documentation

- [Test Utilities README](../tests/MS.Access.MCP.Server.Tests/Utilities/README.md) - Access installation detection
- [Phase 3 Integration Tests](../tests/MS.Access.MCP.Server.Tests/Integration/Phase3IntegrationTests.cs) - Test source code
- [AccessInstallationDetector](../tests/MS.Access.MCP.Server.Tests/Utilities/AccessInstallationDetector.cs) - Detection logic
- [Microsoft: Trust Settings in Office](https://learn.microsoft.com/en-us/office/vba/language/concepts/getting-started/trust-settings-in-office)

---

## Summary

**To enable Phase 3 VBA tests:**
1. ⚠️ Understand the security risks
2. ✅ Open Access > File > Options > Trust Center > Trust Center Settings
3. ✅ Macro Settings > Check "Trust access to the VBA project object model"
4. ✅ Click OK > OK
5. ✅ Run tests: `dotnet test`
6. ⚠️ Disable immediately after testing

**Remember:** Only enable this setting in secure development environments for testing purposes!
