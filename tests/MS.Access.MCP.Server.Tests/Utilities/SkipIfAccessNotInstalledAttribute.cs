using Xunit;

namespace MS.Access.MCP.Server.Tests.Utilities;

/// <summary>
/// xUnit attribute to skip tests if Microsoft Access is not installed.
/// Use for integration tests that require Access COM automation (Phases 3, 4, 5).
/// </summary>
public sealed class SkipIfAccessNotInstalledAttribute : FactAttribute
{
    public SkipIfAccessNotInstalledAttribute()
    {
        var skipReason = AccessInstallationDetector.GetSkipReason();
        if (skipReason != null)
        {
            Skip = skipReason;
        }
    }
}

/// <summary>
/// xUnit theory attribute to skip tests if Microsoft Access is not installed.
/// Use for parameterized integration tests that require Access COM automation.
/// </summary>
public sealed class SkipTheoryIfAccessNotInstalledAttribute : TheoryAttribute
{
    public SkipTheoryIfAccessNotInstalledAttribute()
    {
        var skipReason = AccessInstallationDetector.GetSkipReason();
        if (skipReason != null)
        {
            Skip = skipReason;
        }
    }
}

/// <summary>
/// xUnit attribute to skip tests if VBA project access is not enabled.
/// Use for Phase 3 (VBA) integration tests.
/// </summary>
public sealed class SkipIfVbaAccessNotEnabledAttribute : FactAttribute
{
    public SkipIfVbaAccessNotEnabledAttribute()
    {
        var skipReason = AccessInstallationDetector.GetVbaSkipReason();
        if (skipReason != null)
        {
            Skip = skipReason;
        }
    }
}

/// <summary>
/// xUnit theory attribute to skip tests if VBA project access is not enabled.
/// Use for parameterized Phase 3 (VBA) integration tests.
/// </summary>
public sealed class SkipTheoryIfVbaAccessNotEnabledAttribute : TheoryAttribute
{
    public SkipTheoryIfVbaAccessNotEnabledAttribute()
    {
        var skipReason = AccessInstallationDetector.GetVbaSkipReason();
        if (skipReason != null)
        {
            Skip = skipReason;
        }
    }
}
