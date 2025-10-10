using MS.Access.MCP.Server.Models;

namespace MS.Access.MCP.Server.Services;

/// <summary>
/// Service interface for COM Interop operations on Access databases.
/// Provides VBA code manipulation, form/report management, and advanced database operations
/// through Microsoft.Office.Interop.Access COM automation.
/// </summary>
public interface IComInteropService
{
    // ========== VBA CODE MANIPULATION ==========

    /// <summary>
    /// Get list of all VBA modules in the database.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <returns>List of module names and types</returns>
    IEnumerable<VbaModuleInfo> ListVbaModules(string databasePath);

    /// <summary>
    /// Get VBA code from a specific module.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <param name="moduleName">Name of the module</param>
    /// <returns>Module code as string</returns>
    string GetVbaCode(string databasePath, string moduleName);

    /// <summary>
    /// Set/replace VBA code in a module.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <param name="moduleName">Name of the module</param>
    /// <param name="code">VBA code to set</param>
    void SetVbaCode(string databasePath, string moduleName, string code);

    /// <summary>
    /// Add a new VBA procedure to a module.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <param name="moduleName">Name of the module</param>
    /// <param name="procedureName">Name of the procedure</param>
    /// <param name="procedureType">Type (Sub, Function, Property)</param>
    /// <param name="code">Procedure code</param>
    void AddVbaProcedure(string databasePath, string moduleName, string procedureName, string procedureType, string code);

    /// <summary>
    /// Export all VBA modules to text files.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <param name="exportPath">Directory to export modules to</param>
    /// <returns>Dictionary of module names to file paths</returns>
    Dictionary<string, string> ExportVbaToFiles(string databasePath, string exportPath);

    /// <summary>
    /// Import VBA modules from text files.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <param name="importPath">Directory containing module files</param>
    /// <returns>List of imported module names</returns>
    IEnumerable<string> ImportVbaFromFiles(string databasePath, string importPath);

    /// <summary>
    /// Get list of VBA references in the project.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <returns>List of reference information</returns>
    IEnumerable<VbaReferenceInfo> GetVbaReferences(string databasePath);

    /// <summary>
    /// Check for broken VBA references.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <returns>List of broken references</returns>
    IEnumerable<VbaReferenceInfo> CheckBrokenReferences(string databasePath);

    /// <summary>
    /// Compile all VBA code in the project.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <returns>Compilation result with errors if any</returns>
    VbaCompilationResult CompileVba(string databasePath);

    /// <summary>
    /// Get VBA project properties.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <returns>Project properties</returns>
    VbaProjectInfo GetVbaProjectProperties(string databasePath);

    // ========== FORMS AND REPORTS ==========

    /// <summary>
    /// Get list of all forms in the database.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <returns>List of form information</returns>
    IEnumerable<FormInfo> ListForms(string databasePath);

    /// <summary>
    /// Get list of all reports in the database.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <returns>List of report information</returns>
    IEnumerable<ReportInfo> ListReports(string databasePath);

    /// <summary>
    /// Get controls on a form.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <param name="formName">Name of the form</param>
    /// <returns>List of control information</returns>
    IEnumerable<ControlInfo> GetFormControls(string databasePath, string formName);

    /// <summary>
    /// Get properties of a specific control.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <param name="formName">Name of the form</param>
    /// <param name="controlName">Name of the control</param>
    /// <returns>Dictionary of property names to values</returns>
    Dictionary<string, object> GetControlProperties(string databasePath, string formName, string controlName);

    /// <summary>
    /// Export form to text file for version control.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <param name="formName">Name of the form</param>
    /// <param name="exportPath">Path to export file</param>
    void ExportFormToText(string databasePath, string formName, string exportPath);

    /// <summary>
    /// Import form from text file.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <param name="formName">Name for the imported form</param>
    /// <param name="importPath">Path to import file</param>
    void ImportFormFromText(string databasePath, string formName, string importPath);

    /// <summary>
    /// Export report to text file for version control.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <param name="reportName">Name of the report</param>
    /// <param name="exportPath">Path to export file</param>
    void ExportReportToText(string databasePath, string reportName, string exportPath);

    /// <summary>
    /// Import report from text file.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <param name="reportName">Name for the imported report</param>
    /// <param name="importPath">Path to import file</param>
    void ImportReportFromText(string databasePath, string reportName, string importPath);

    // ========== ADVANCED DATABASE OPERATIONS ==========

    /// <summary>
    /// Compact and repair database.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <param name="backupPath">Optional path for backup before compacting</param>
    void CompactDatabase(string databasePath, string? backupPath = null);

    /// <summary>
    /// Analyze database and provide recommendations.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <returns>Analysis results with recommendations</returns>
    DatabaseAnalysisResult AnalyzeDatabase(string databasePath);

    /// <summary>
    /// Get database properties.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <returns>Dictionary of property names to values</returns>
    Dictionary<string, object> GetDatabaseProperties(string databasePath);

    /// <summary>
    /// Create backup of database.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <param name="backupPath">Path for backup file</param>
    void BackupDatabase(string databasePath, string backupPath);

    /// <summary>
    /// Split database into front-end and back-end.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <param name="backendPath">Path for backend database</param>
    /// <returns>Split result with details</returns>
    DatabaseSplitResult SplitDatabase(string databasePath, string backendPath);

    /// <summary>
    /// Query Access system tables for metadata.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <param name="tableName">System table name</param>
    /// <returns>Query results as dictionary list</returns>
    IEnumerable<Dictionary<string, object>> QuerySystemTables(string databasePath, string tableName);

    /// <summary>
    /// Get dependency graph for database objects.
    /// </summary>
    /// <param name="databasePath">Path to Access database</param>
    /// <param name="objectName">Object name to analyze</param>
    /// <returns>Dependency information</returns>
    ObjectDependencyInfo GetObjectDependencies(string databasePath, string objectName);

    // ========== PROCESS MANAGEMENT ==========

    /// <summary>
    /// Close COM Interop connection to a specific database, terminating any MSACCESS.EXE processes.
    /// Call this when disconnecting from a database to ensure file locks are fully released.
    /// </summary>
    /// <param name="databasePath">Path to the database to close</param>
    void CloseDatabase(string databasePath);

    /// <summary>
    /// Kill all orphaned MSACCESS.EXE processes that are not actively tracked.
    /// Useful for cleanup after abnormal termination or file lock issues.
    /// </summary>
    /// <returns>Number of processes killed</returns>
    int KillOrphanedProcesses();
}
