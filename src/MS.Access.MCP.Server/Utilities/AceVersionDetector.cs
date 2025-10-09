using Microsoft.Win32;
using System;
using System.IO;

namespace MS.Access.MCP.Server.Utilities;

/// <summary>
/// Detects and validates Access Database Engine (ACE) installation and version compatibility.
/// </summary>
public class AceVersionDetector
{
    private const string RegistryPath32 = @"SOFTWARE\Microsoft\Office";
    private const string RegistryPath64 = @"SOFTWARE\WOW6432Node\Microsoft\Office";

    /// <summary>
    /// Gets the installed Access Database Engine version information.
    /// </summary>
    public static AceVersionInfo GetInstalledVersion()
    {
        var version = DetectFromRegistry();

        return new AceVersionInfo
        {
            IsInstalled = version != null,
            Version = version ?? "Not Detected",
            MajorVersion = ParseMajorVersion(version),
            IsCompatibleVersion = IsVersionCompatible(version)
        };
    }

    /// <summary>
    /// Validates if a database file is compatible with the installed ACE version.
    /// </summary>
    public static DatabaseCompatibilityResult ValidateDatabaseCompatibility(string databasePath)
    {
        if (!File.Exists(databasePath))
        {
            return new DatabaseCompatibilityResult
            {
                IsCompatible = false,
                ErrorMessage = $"Database file not found: {databasePath}",
                RequiredVersion = "N/A",
                InstalledVersion = "N/A"
            };
        }

        var aceInfo = GetInstalledVersion();

        if (!aceInfo.IsInstalled)
        {
            return new DatabaseCompatibilityResult
            {
                IsCompatible = false,
                ErrorMessage = "Access Database Engine (ACE) is not installed on this system.",
                RequiredVersion = "ACE 2016 or later",
                InstalledVersion = "Not Installed",
                RemediationSteps = new[]
                {
                    "Download and install the Microsoft Access Database Engine:",
                    "  - For 64-bit: https://www.microsoft.com/download/details.aspx?id=54920",
                    "  - For 32-bit: https://www.microsoft.com/download/details.aspx?id=13255",
                    "Restart the MCP server after installation."
                }
            };
        }

        // Detect database format version
        var dbFormat = DetectDatabaseFormat(databasePath);

        // Check compatibility
        if (dbFormat.RequiresMajorVersion > aceInfo.MajorVersion)
        {
            return new DatabaseCompatibilityResult
            {
                IsCompatible = false,
                ErrorMessage = $"The database requires a newer version of Microsoft Access (ACE {dbFormat.FormatName}).",
                RequiredVersion = $"ACE {dbFormat.RequiresMajorVersion}.0 or later",
                InstalledVersion = aceInfo.Version,
                DetectedFormat = dbFormat.FormatName,
                RemediationSteps = new[]
                {
                    $"The database was created with {dbFormat.FormatName}, but your system has ACE {aceInfo.Version}.",
                    "To fix this issue:",
                    "  1. Upgrade to Microsoft Access Database Engine 2016 or later",
                    "  2. Download from: https://www.microsoft.com/download/details.aspx?id=54920",
                    "  3. Restart the MCP server after installation",
                    "Alternatively:",
                    "  - Open the database in Access and save it in an older format",
                    "  - Use 'Save As' and select 'Access 2007-2013 Database (*.accdb)'"
                }
            };
        }

        return new DatabaseCompatibilityResult
        {
            IsCompatible = true,
            ErrorMessage = null,
            RequiredVersion = $"ACE {dbFormat.RequiresMajorVersion}.0 or later",
            InstalledVersion = aceInfo.Version,
            DetectedFormat = dbFormat.FormatName
        };
    }

    /// <summary>
    /// Detects ACE version from Windows Registry.
    /// </summary>
    private static string? DetectFromRegistry()
    {
        // Try to detect from various Office/ACE registry locations
        var versions = new[] { "16.0", "15.0", "14.0", "12.0", "11.0" };

        foreach (var version in versions)
        {
            // Try 64-bit registry first
            var key64 = TryOpenRegistryKey($@"{RegistryPath64}\{version}\Access Connectivity Engine");
            if (key64 != null)
            {
                key64.Dispose();
                return MapVersionToName(version);
            }

            // Try 32-bit registry
            var key32 = TryOpenRegistryKey($@"{RegistryPath32}\{version}\Access Connectivity Engine");
            if (key32 != null)
            {
                key32.Dispose();
                return MapVersionToName(version);
            }

            // Try Office installation paths
            key64 = TryOpenRegistryKey($@"{RegistryPath64}\{version}\Access");
            if (key64 != null)
            {
                key64.Dispose();
                return MapVersionToName(version);
            }

            key32 = TryOpenRegistryKey($@"{RegistryPath32}\{version}\Access");
            if (key32 != null)
            {
                key32.Dispose();
                return MapVersionToName(version);
            }
        }

        return null;
    }

    /// <summary>
    /// Tries to open a registry key, returning null if it doesn't exist.
    /// </summary>
    private static RegistryKey? TryOpenRegistryKey(string path)
    {
        try
        {
            return Registry.LocalMachine.OpenSubKey(path);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Maps Office version numbers to friendly names.
    /// </summary>
    private static string MapVersionToName(string version)
    {
        return version switch
        {
            "16.0" => "ACE 2016/2019/365",
            "15.0" => "ACE 2013",
            "14.0" => "ACE 2010",
            "12.0" => "ACE 2007",
            "11.0" => "ACE 2003",
            _ => $"ACE {version}"
        };
    }

    /// <summary>
    /// Parses the major version number from version string.
    /// </summary>
    private static int ParseMajorVersion(string? version)
    {
        if (version == null) return 0;

        // Extract major version number (e.g., "ACE 2016" -> 16)
        if (version.Contains("2019") || version.Contains("365") || version.Contains("2016"))
            return 16;
        if (version.Contains("2013"))
            return 15;
        if (version.Contains("2010"))
            return 14;
        if (version.Contains("2007"))
            return 12;
        if (version.Contains("2003"))
            return 11;

        return 0;
    }

    /// <summary>
    /// Checks if the detected version meets minimum requirements.
    /// </summary>
    private static bool IsVersionCompatible(string? version)
    {
        var majorVersion = ParseMajorVersion(version);
        return majorVersion >= 14; // Minimum ACE 2010
    }

    /// <summary>
    /// Detects the Access database format version by reading file header.
    /// </summary>
    private static DatabaseFormatInfo DetectDatabaseFormat(string databasePath)
    {
        try
        {
            using var fs = new FileStream(databasePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new BinaryReader(fs);

            // Read the Jet/ACE format identifier at offset 0x14 (byte 20)
            fs.Seek(0x14, SeekOrigin.Begin);
            var formatByte = reader.ReadByte();

            return formatByte switch
            {
                0x00 => new DatabaseFormatInfo { FormatName = "Access 2007-2013 (.accdb)", RequiresMajorVersion = 12 },
                0x01 => new DatabaseFormatInfo { FormatName = "Access 2016-2019 (.accdb)", RequiresMajorVersion = 16 },
                0x02 => new DatabaseFormatInfo { FormatName = "Access 2019/365 (.accdb)", RequiresMajorVersion = 16 },
                _ => new DatabaseFormatInfo { FormatName = "Unknown Format", RequiresMajorVersion = 12 }
            };
        }
        catch
        {
            // If we can't read the format, assume it needs at least ACE 2007
            return new DatabaseFormatInfo { FormatName = "Unknown Format", RequiresMajorVersion = 12 };
        }
    }
}

/// <summary>
/// Information about installed ACE version.
/// </summary>
public class AceVersionInfo
{
    public bool IsInstalled { get; set; }
    public string Version { get; set; } = string.Empty;
    public int MajorVersion { get; set; }
    public bool IsCompatibleVersion { get; set; }
}

/// <summary>
/// Database format information.
/// </summary>
public class DatabaseFormatInfo
{
    public string FormatName { get; set; } = string.Empty;
    public int RequiresMajorVersion { get; set; }
}

/// <summary>
/// Result of database compatibility validation.
/// </summary>
public class DatabaseCompatibilityResult
{
    public bool IsCompatible { get; set; }
    public string? ErrorMessage { get; set; }
    public string RequiredVersion { get; set; } = string.Empty;
    public string InstalledVersion { get; set; } = string.Empty;
    public string? DetectedFormat { get; set; }
    public string[]? RemediationSteps { get; set; }
}
