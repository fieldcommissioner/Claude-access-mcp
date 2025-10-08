namespace MS.Access.MCP.Server.Models;

/// <summary>
/// Represents information about a VBA module
/// </summary>
public class VbaModuleInfo
{
    public string Name { get; set; } = string.Empty;
    public VbaModuleType Type { get; set; }
    public int LineCount { get; set; }
    public bool HasCode { get; set; }
}

/// <summary>
/// VBA module type enumeration
/// </summary>
public enum VbaModuleType
{
    StandardModule = 1,
    ClassModule = 2,
    MSFormModule = 3,
    DocumentModule = 100
}

/// <summary>
/// Represents information about a VBA reference
/// </summary>
public class VbaReferenceInfo
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string FullPath { get; set; } = string.Empty;
    public string Guid { get; set; } = string.Empty;
    public int Major { get; set; }
    public int Minor { get; set; }
    public bool IsBroken { get; set; }
    public bool IsBuiltIn { get; set; }
}

/// <summary>
/// Represents VBA compilation result
/// </summary>
public class VbaCompilationResult
{
    public bool Success { get; set; }
    public List<VbaCompilationError> Errors { get; set; } = new();
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Represents a VBA compilation error
/// </summary>
public class VbaCompilationError
{
    public string ModuleName { get; set; } = string.Empty;
    public int LineNumber { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}

/// <summary>
/// Represents VBA project properties
/// </summary>
public class VbaProjectInfo
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string HelpFile { get; set; } = string.Empty;
    public int HelpContextId { get; set; }
    public bool IsProtected { get; set; }
    public int ModuleCount { get; set; }
    public int ReferenceCount { get; set; }
}

/// <summary>
/// Represents information about an Access form
/// </summary>
public class FormInfo
{
    public string Name { get; set; } = string.Empty;
    public bool IsLoaded { get; set; }
    public DateTime DateCreated { get; set; }
    public DateTime DateModified { get; set; }
    public string Type { get; set; } = string.Empty;
}

/// <summary>
/// Represents information about an Access report
/// </summary>
public class ReportInfo
{
    public string Name { get; set; } = string.Empty;
    public bool IsLoaded { get; set; }
    public DateTime DateCreated { get; set; }
    public DateTime DateModified { get; set; }
    public string Type { get; set; } = string.Empty;
}

/// <summary>
/// Represents information about a form or report control
/// </summary>
public class ControlInfo
{
    public string Name { get; set; } = string.Empty;
    public string ControlType { get; set; } = string.Empty;
    public int Left { get; set; }
    public int Top { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public string Caption { get; set; } = string.Empty;
    public bool Visible { get; set; }
    public bool Enabled { get; set; }
}

/// <summary>
/// Represents database analysis results
/// </summary>
public class DatabaseAnalysisResult
{
    public long FileSize { get; set; }
    public long DataSize { get; set; }
    public long FreeSpace { get; set; }
    public int TableCount { get; set; }
    public int QueryCount { get; set; }
    public int FormCount { get; set; }
    public int ReportCount { get; set; }
    public int ModuleCount { get; set; }
    public List<string> Recommendations { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
}

/// <summary>
/// Represents database split operation result
/// </summary>
public class DatabaseSplitResult
{
    public bool Success { get; set; }
    public string FrontendPath { get; set; } = string.Empty;
    public string BackendPath { get; set; } = string.Empty;
    public int TablesLinked { get; set; }
    public List<string> Messages { get; set; } = new();
}

/// <summary>
/// Represents object dependency information
/// </summary>
public class ObjectDependencyInfo
{
    public string ObjectName { get; set; } = string.Empty;
    public string ObjectType { get; set; } = string.Empty;
    public List<DependencyItem> Dependencies { get; set; } = new();
    public List<DependencyItem> Dependents { get; set; } = new();
}

/// <summary>
/// Represents a single dependency relationship
/// </summary>
public class DependencyItem
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string RelationshipType { get; set; } = string.Empty;
}
