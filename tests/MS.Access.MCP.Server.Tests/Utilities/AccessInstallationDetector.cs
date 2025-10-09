using Microsoft.Win32;
using System;
using System.Runtime.InteropServices;

namespace MS.Access.MCP.Server.Tests.Utilities;

/// <summary>
/// Detects Microsoft Access installation and availability for COM automation.
/// Used to conditionally skip integration tests that require Access installed.
/// </summary>
public static class AccessInstallationDetector
{
    private static bool? _isInstalled;
    private static string? _version;
    private static bool? _vbaAccessEnabled;

    /// <summary>
    /// Gets whether Microsoft Access is installed on the system.
    /// </summary>
    public static bool IsAccessInstalled
    {
        get
        {
            if (_isInstalled.HasValue)
                return _isInstalled.Value;

            _isInstalled = DetectAccessInstallation();
            return _isInstalled.Value;
        }
    }

    /// <summary>
    /// Gets the detected Access version (e.g., "16.0" for Office 2016/2019/365).
    /// Returns null if Access is not installed.
    /// </summary>
    public static string? AccessVersion
    {
        get
        {
            if (!IsAccessInstalled)
                return null;

            if (_version != null)
                return _version;

            _version = DetectAccessVersion();
            return _version;
        }
    }

    /// <summary>
    /// Gets whether VBA project access is enabled.
    /// This is required for Phase 3 (VBA) tests.
    /// </summary>
    public static bool IsVbaAccessEnabled
    {
        get
        {
            if (!IsAccessInstalled)
                return false;

            if (_vbaAccessEnabled.HasValue)
                return _vbaAccessEnabled.Value;

            _vbaAccessEnabled = TestVbaAccess();
            return _vbaAccessEnabled.Value;
        }
    }

    /// <summary>
    /// Gets a skip reason message if Access is not available.
    /// Returns null if Access is available.
    /// </summary>
    public static string? GetSkipReason()
    {
        if (!IsAccessInstalled)
            return "Microsoft Access is not installed on this system";

        return null;
    }

    /// <summary>
    /// Gets a skip reason message if VBA access is not available.
    /// Returns null if VBA access is available.
    /// </summary>
    public static string? GetVbaSkipReason()
    {
        if (!IsAccessInstalled)
            return "Microsoft Access is not installed on this system";

        if (!IsVbaAccessEnabled)
            return "VBA project access is not enabled in Access Trust Center. " +
                   "Go to File > Options > Trust Center > Trust Center Settings > Macro Settings > " +
                   "Enable 'Trust access to the VBA project object model'";

        return null;
    }

    /// <summary>
    /// Detects if Access is installed by checking registry and COM availability.
    /// </summary>
    private static bool DetectAccessInstallation()
    {
        try
        {
            // Method 1: Check registry for Access installation
            var versions = new[] { "16.0", "15.0", "14.0", "12.0", "11.0" };

            foreach (var version in versions)
            {
                // Check 64-bit registry
                var key64 = Registry.LocalMachine.OpenSubKey($@"SOFTWARE\Microsoft\Office\{version}\Access");
                if (key64 != null)
                {
                    key64.Dispose();
                    return true;
                }

                // Check 32-bit registry on 64-bit Windows
                var key32 = Registry.LocalMachine.OpenSubKey($@"SOFTWARE\WOW6432Node\Microsoft\Office\{version}\Access");
                if (key32 != null)
                {
                    key32.Dispose();
                    return true;
                }
            }

            // Method 2: Try to create Access.Application COM object
            try
            {
                var accessType = Type.GetTypeFromProgID("Access.Application");
                if (accessType != null)
                {
                    dynamic? app = Activator.CreateInstance(accessType);
                    if (app != null)
                    {
                        try
                        {
                            Marshal.ReleaseComObject(app);
                        }
                        catch
                        {
                            // Ignore cleanup errors
                        }
                        return true;
                    }
                }
            }
            catch (COMException)
            {
                // COM object creation failed
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Detects the Access version by checking registry.
    /// </summary>
    private static string? DetectAccessVersion()
    {
        try
        {
            var versions = new[] { "16.0", "15.0", "14.0", "12.0", "11.0" };

            foreach (var version in versions)
            {
                // Check 64-bit registry
                var key64 = Registry.LocalMachine.OpenSubKey($@"SOFTWARE\Microsoft\Office\{version}\Access");
                if (key64 != null)
                {
                    key64.Dispose();
                    return MapVersionToName(version);
                }

                // Check 32-bit registry on 64-bit Windows
                var key32 = Registry.LocalMachine.OpenSubKey($@"SOFTWARE\WOW6432Node\Microsoft\Office\{version}\Access");
                if (key32 != null)
                {
                    key32.Dispose();
                    return MapVersionToName(version);
                }
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Tests if VBA project access is enabled by attempting to access VBProject.
    /// </summary>
    private static bool TestVbaAccess()
    {
        dynamic? app = null;
        dynamic? db = null;

        try
        {
            // Create a temporary database and test VBA access
            var tempDbPath = Path.Combine(Path.GetTempPath(), $"test_vba_access_{Guid.NewGuid():N}.accdb");

            try
            {
                var accessType = Type.GetTypeFromProgID("Access.Application");
                if (accessType == null)
                    return false;

                app = Activator.CreateInstance(accessType);
                if (app == null)
                    return false;

                // Create a temporary database
                db = app.NewCurrentDatabase(tempDbPath);

                // Try to access VBProject - this will fail if trust is not enabled
                var vbProject = db.VBProject;
                var name = vbProject.Name; // Access a property to trigger any errors

                return true;
            }
            finally
            {
                // Cleanup
                if (app != null)
                {
                    try
                    {
                        app.CloseCurrentDatabase();
                        app.Quit();
                    }
                    catch
                    {
                        // Ignore cleanup errors
                    }
                }

                if (File.Exists(tempDbPath))
                {
                    try
                    {
                        File.Delete(tempDbPath);
                    }
                    catch
                    {
                        // Ignore cleanup errors
                    }
                }
            }
        }
        catch (COMException)
        {
            // VBA access is not enabled
            return false;
        }
        catch
        {
            return false;
        }
        finally
        {
            if (db != null)
            {
                try { Marshal.ReleaseComObject(db); } catch { }
            }
            if (app != null)
            {
                try { Marshal.ReleaseComObject(app); } catch { }
            }
        }
    }

    /// <summary>
    /// Maps Office version numbers to friendly names.
    /// </summary>
    private static string MapVersionToName(string version)
    {
        return version switch
        {
            "16.0" => "Access 2016/2019/365",
            "15.0" => "Access 2013",
            "14.0" => "Access 2010",
            "12.0" => "Access 2007",
            "11.0" => "Access 2003",
            _ => $"Access {version}"
        };
    }

    /// <summary>
    /// Resets the cached detection results (useful for testing).
    /// </summary>
    public static void ResetCache()
    {
        _isInstalled = null;
        _version = null;
        _vbaAccessEnabled = null;
    }
}
