using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MS.Access.MCP.Server.Configuration;
using MS.Access.MCP.Server.Models;
using System.Data;

namespace MS.Access.MCP.Server.Services;

/// <summary>
/// Implementation of audit trail, security management, and database health operations.
/// </summary>
public class AuditSecurityService : IAuditSecurityService
{
    private readonly IConnectionRegistry _registry;
    private readonly IOleDbService _oleDbService;
    private readonly IAdoxService _adoxService;
    private readonly AccessMcpOptions _options;
    private readonly ILogger<AuditSecurityService> _logger;

    public AuditSecurityService(
        IConnectionRegistry registry,
        IOleDbService oleDbService,
        IAdoxService adoxService,
        IOptions<AccessMcpOptions> options,
        ILogger<AuditSecurityService> logger)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _oleDbService = oleDbService ?? throw new ArgumentNullException(nameof(oleDbService));
        _adoxService = adoxService ?? throw new ArgumentNullException(nameof(adoxService));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    #region Audit Trail Methods

    /// <inheritdoc/>
    public async Task<AuditTableInfo> CreateAuditTableAsync(
        string key,
        string sourceTableName,
        string? auditTableName = null,
        string auditMethod = "comprehensive")
    {
        _logger.LogInformation(
            "Creating audit table for {SourceTable} with method {Method}",
            sourceTableName, auditMethod);

        try
        {
            // Validate connection
            if (!_oleDbService.IsConnected(key))
            {
                throw new InvalidOperationException($"No active connection found for key: {key}");
            }

            // Validate source table exists
            if (!_oleDbService.TableExists(key, sourceTableName))
            {
                throw new ArgumentException($"Source table '{sourceTableName}' does not exist", nameof(sourceTableName));
            }

            // Validate audit method
            if (auditMethod != "comprehensive" && auditMethod != "simplified")
            {
                throw new ArgumentException(
                    "Audit method must be 'comprehensive' or 'simplified'",
                    nameof(auditMethod));
            }

            // Get source table schema
            var sourceSchema = _oleDbService.GetTableSchema(key, sourceTableName);
            _logger.LogDebug("Retrieved schema for {SourceTable} with {ColumnCount} columns",
                sourceTableName, sourceSchema.Columns.Count);

            // Determine audit table name
            var finalAuditTableName = auditTableName ?? $"{sourceTableName}_Audit";

            // Check if audit table already exists
            if (_oleDbService.TableExists(key, finalAuditTableName))
            {
                throw new InvalidOperationException(
                    $"Audit table '{finalAuditTableName}' already exists. " +
                    "Please drop it first or use a different name.");
            }

            // Build audit table definition (Allen Browne comprehensive method)
            var auditTableDef = new TableDefinition
            {
                TableName = finalAuditTableName,
                Columns = new List<ColumnDefinition>()
            };

            // Add audit metadata fields first
            auditTableDef.Columns.Add(new ColumnDefinition
            {
                Name = "audID",
                DataType = "AutoNumber",
                IsAutoIncrement = false, // AutoNumber type handles this
                IsPrimaryKey = false, // Primary key added via ADOX after table creation
                IsNullable = false,
                Description = "Audit record unique identifier"
            });

            auditTableDef.Columns.Add(new ColumnDefinition
            {
                Name = "audType",
                DataType = "Text",
                Size = 50,
                IsNullable = false,
                Description = "Audit event type: Insert, EditFrom, EditTo, Delete"
            });

            auditTableDef.Columns.Add(new ColumnDefinition
            {
                Name = "audDate",
                DataType = "DateTime",
                IsNullable = false,
                Description = "Audit event timestamp"
            });

            auditTableDef.Columns.Add(new ColumnDefinition
            {
                Name = "audUser",
                DataType = "Text",
                Size = 100,
                IsNullable = false,
                Description = "User who performed the action"
            });

            // Add all source table columns (convert ColumnInfo to ColumnDefinition)
            var auditFields = new List<string>();
            foreach (var sourceColumn in sourceSchema.Columns)
            {
                // Convert AutoIncrement primary key to regular field in audit table
                var auditColumn = new ColumnDefinition
                {
                    Name = sourceColumn.Name,
                    DataType = sourceColumn.DataType,
                    Size = sourceColumn.MaxLength,
                    IsNullable = true, // All source fields nullable in audit table
                    IsAutoIncrement = false, // No auto-increment in audit table
                    IsPrimaryKey = false, // Not a primary key in audit table
                    DefaultValue = null,
                    Description = $"From source table: {sourceTableName}"
                };

                auditTableDef.Columns.Add(auditColumn);
                auditFields.Add(sourceColumn.Name);
            }

            _logger.LogInformation(
                "Creating audit table {AuditTable} with {ColumnCount} columns",
                finalAuditTableName, auditTableDef.Columns.Count);

            // Create the audit table
            _oleDbService.CreateTable(key, auditTableDef);

            // Create primary key index on audID
            try
            {
                _oleDbService.CreateIndex(key, finalAuditTableName, new IndexDefinition
                {
                    IndexName = $"PK_{finalAuditTableName}",
                    Columns = new List<string> { "audID" },
                    IsUnique = true,
                    IsPrimaryKey = true
                });

                _logger.LogDebug("Created primary key index on audit table {AuditTable}",
                    finalAuditTableName);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to create primary key index on audit table {AuditTable}",
                    finalAuditTableName);
                // Continue - not critical for basic functionality
            }

            // Create performance indexes on audit metadata fields
            try
            {
                _oleDbService.CreateIndex(key, finalAuditTableName, new IndexDefinition
                {
                    IndexName = $"idx_{finalAuditTableName}_audDate",
                    Columns = new List<string> { "audDate" },
                    IsUnique = false,
                    IsPrimaryKey = false
                });

                _oleDbService.CreateIndex(key, finalAuditTableName, new IndexDefinition
                {
                    IndexName = $"idx_{finalAuditTableName}_audUser",
                    Columns = new List<string> { "audUser" },
                    IsUnique = false,
                    IsPrimaryKey = false
                });

                _logger.LogDebug("Created performance indexes on audit table {AuditTable}",
                    finalAuditTableName);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Failed to create performance indexes on audit table {AuditTable}. " +
                    "Table created successfully but indexes missing.", finalAuditTableName);
            }

            // Return audit table info
            var result = new AuditTableInfo
            {
                AuditTableName = finalAuditTableName,
                SourceTableName = sourceTableName,
                AuditMethod = auditMethod,
                AuditFields = auditFields,
                HasAutoNumber = true
            };

            _logger.LogInformation(
                "Successfully created audit table {AuditTable} for source table {SourceTable}",
                finalAuditTableName, sourceTableName);

            return await Task.FromResult(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to create audit table for {SourceTable}: {Error}",
                sourceTableName, ex.Message);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<List<string>> AddAuditFieldsAsync(
        string key,
        string tableName,
        bool includeCreate = true,
        bool includeModify = true)
    {
        _logger.LogInformation(
            "Adding audit fields to table {TableName}",
            tableName);

        try
        {
            // Validate connection
            if (!_oleDbService.IsConnected(key))
            {
                throw new InvalidOperationException($"No active connection found for key: {key}");
            }

            // Validate table exists
            if (!_oleDbService.TableExists(key, tableName))
            {
                throw new ArgumentException($"Table '{tableName}' does not exist", nameof(tableName));
            }

            // Get current table schema to check for existing fields
            var tableSchema = _oleDbService.GetTableSchema(key, tableName);
            var existingColumns = tableSchema.Columns.Select(c => c.Name.ToLowerInvariant()).ToHashSet();

            var modificationsToApply = new List<TableModification>();
            var fieldsAdded = new List<string>();

            // Add CreateBy field (Text 100)
            if (includeCreate && !existingColumns.Contains("createby"))
            {
                modificationsToApply.Add(new TableModification
                {
                    OperationType = "AddColumn",
                    ColumnName = "CreateBy",
                    NewColumnDefinition = new ColumnDefinition
                    {
                        Name = "CreateBy",
                        DataType = "Text",
                        Size = 100,
                        IsNullable = true,
                        Description = "User who created the record"
                    }
                });
                fieldsAdded.Add("CreateBy");
            }

            // Add CreateDate field (Date/Time)
            if (includeCreate && !existingColumns.Contains("createdate"))
            {
                modificationsToApply.Add(new TableModification
                {
                    OperationType = "AddColumn",
                    ColumnName = "CreateDate",
                    NewColumnDefinition = new ColumnDefinition
                    {
                        Name = "CreateDate",
                        DataType = "DateTime",
                        IsNullable = true,
                        Description = "Date/time record was created"
                    }
                });
                fieldsAdded.Add("CreateDate");
            }

            // Add ModBy field (Text 100)
            if (includeModify && !existingColumns.Contains("modby"))
            {
                modificationsToApply.Add(new TableModification
                {
                    OperationType = "AddColumn",
                    ColumnName = "ModBy",
                    NewColumnDefinition = new ColumnDefinition
                    {
                        Name = "ModBy",
                        DataType = "Text",
                        Size = 100,
                        IsNullable = true,
                        Description = "User who last modified the record"
                    }
                });
                fieldsAdded.Add("ModBy");
            }

            // Add ModDate field (Date/Time)
            if (includeModify && !existingColumns.Contains("moddate"))
            {
                modificationsToApply.Add(new TableModification
                {
                    OperationType = "AddColumn",
                    ColumnName = "ModDate",
                    NewColumnDefinition = new ColumnDefinition
                    {
                        Name = "ModDate",
                        DataType = "DateTime",
                        IsNullable = true,
                        Description = "Date/time record was last modified"
                    }
                });
                fieldsAdded.Add("ModDate");
            }

            // Apply modifications if any fields need to be added
            if (modificationsToApply.Count > 0)
            {
                _logger.LogInformation(
                    "Adding {FieldCount} audit fields to table {TableName}: {Fields}",
                    modificationsToApply.Count, tableName, string.Join(", ", fieldsAdded));

                _oleDbService.AlterTable(key, tableName, modificationsToApply.ToArray());

                _logger.LogInformation(
                    "Successfully added {FieldCount} audit fields to table {TableName}",
                    fieldsAdded.Count, tableName);
            }
            else
            {
                _logger.LogInformation(
                    "No audit fields added to table {TableName} - all requested fields already exist",
                    tableName);
            }

            return await Task.FromResult(fieldsAdded);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to add audit fields to table {TableName}: {Error}",
                tableName, ex.Message);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<ErrorLogInfo> CreateErrorLogTableAsync(
        string key,
        string tableName = "tblErrorLog")
    {
        _logger.LogInformation(
            "Creating error log table {TableName}",
            tableName);

        try
        {
            // Validate connection
            if (!_oleDbService.IsConnected(key))
            {
                throw new InvalidOperationException($"No active connection found for key: {key}");
            }

            // Check if error log table already exists
            if (_oleDbService.TableExists(key, tableName))
            {
                throw new InvalidOperationException(
                    $"Error log table '{tableName}' already exists. " +
                    "Please drop it first or use a different name.");
            }

            // Build error log table definition
            var errorLogTableDef = new TableDefinition
            {
                TableName = tableName,
                Description = "Standardized error logging table",
                Columns = new List<ColumnDefinition>
                {
                    new ColumnDefinition
                    {
                        Name = "ErrorID",
                        DataType = "AutoNumber",
                        IsAutoIncrement = false, // AutoNumber type handles this
                        IsPrimaryKey = false, // Primary key added via ADOX after table creation
                        IsNullable = false,
                        Description = "Unique error record identifier"
                    },
                    new ColumnDefinition
                    {
                        Name = "ErrorDate",
                        DataType = "DateTime",
                        IsNullable = false,
                        Description = "Date/time error occurred"
                    },
                    new ColumnDefinition
                    {
                        Name = "ErrorNumber",
                        DataType = "Integer",
                        IsNullable = true,
                        Description = "VBA/System error number"
                    },
                    new ColumnDefinition
                    {
                        Name = "ErrorDescription",
                        DataType = "Text",
                        Size = 255,
                        IsNullable = true,
                        Description = "Error description text"
                    },
                    new ColumnDefinition
                    {
                        Name = "ErrorSource",
                        DataType = "Text",
                        Size = 255,
                        IsNullable = true,
                        Description = "Source of error (form, module, etc.)"
                    },
                    new ColumnDefinition
                    {
                        Name = "ProcedureName",
                        DataType = "Text",
                        Size = 255,
                        IsNullable = true,
                        Description = "Procedure where error occurred"
                    },
                    new ColumnDefinition
                    {
                        Name = "UserName",
                        DataType = "Text",
                        Size = 100,
                        IsNullable = true,
                        Description = "User who encountered the error"
                    },
                    new ColumnDefinition
                    {
                        Name = "AdditionalInfo",
                        DataType = "Memo",
                        IsNullable = true,
                        Description = "Additional error context information"
                    }
                }
            };

            _logger.LogInformation(
                "Creating error log table {TableName} with {ColumnCount} columns",
                tableName, errorLogTableDef.Columns.Count);

            // Create the error log table
            _oleDbService.CreateTable(key, errorLogTableDef);

            // Create primary key index on ErrorID
            try
            {
                _oleDbService.CreateIndex(key, tableName, new IndexDefinition
                {
                    IndexName = $"PK_{tableName}",
                    Columns = new List<string> { "ErrorID" },
                    IsUnique = true,
                    IsPrimaryKey = true
                });

                _logger.LogDebug("Created primary key index on error log table {TableName}", tableName);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to create primary key index on error log table {TableName}", tableName);
                // Continue - not critical for basic functionality
            }

            // Create performance index on ErrorDate
            try
            {
                _oleDbService.CreateIndex(key, tableName, new IndexDefinition
                {
                    IndexName = $"idx_{tableName}_ErrorDate",
                    Columns = new List<string> { "ErrorDate" },
                    IsUnique = false,
                    IsPrimaryKey = false
                });

                _logger.LogDebug("Created performance index on error log table {TableName}", tableName);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Failed to create performance index on error log table {TableName}. " +
                    "Table created successfully but index missing.", tableName);
            }

            // Return error log info
            var result = new ErrorLogInfo
            {
                TableName = tableName,
                Fields = errorLogTableDef.Columns.Select(c => c.Name).ToList()
            };

            _logger.LogInformation(
                "Successfully created error log table {TableName}",
                tableName);

            return await Task.FromResult(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to create error log table {TableName}: {Error}",
                tableName, ex.Message);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<int> LogAuditEventAsync(
        string key,
        string auditTableName,
        string auditType,
        string userName,
        Dictionary<string, object?> recordData)
    {
        _logger.LogInformation(
            "Logging {AuditType} event to {AuditTable} for user {User}",
            auditType, auditTableName, userName);

        try
        {
            // Validate connection
            if (!_oleDbService.IsConnected(key))
            {
                throw new InvalidOperationException($"No active connection found for key: {key}");
            }

            // Validate audit table exists
            if (!_oleDbService.TableExists(key, auditTableName))
            {
                throw new ArgumentException(
                    $"Audit table '{auditTableName}' does not exist",
                    nameof(auditTableName));
            }

            // Validate audit type
            var validAuditTypes = new[] { "Insert", "EditFrom", "EditTo", "Delete" };
            if (!validAuditTypes.Contains(auditType, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    $"Audit type must be one of: {string.Join(", ", validAuditTypes)}",
                    nameof(auditType));
            }

            // Small delay to ensure unique timestamps for rapid successive audit entries
            // Access DATETIME has second-level precision, so we need to ensure
            // records inserted within the same second have distinguishable timestamps
            System.Threading.Thread.Sleep(1000); // 1 second delay to ensure distinct timestamps

            // Build INSERT statement without parameters (embedded values) to test
            var columns = new List<string> { "[audType]", "[audDate]", "[audUser]" };
            var values = new List<string>
            {
                $"'{auditType.Replace("'", "''")}'",  // Escape single quotes
                $"#{DateTime.Now:MM/dd/yyyy HH:mm:ss}#",  // Access date format
                $"'{userName.Replace("'", "''")}'"  // Escape single quotes
            };

            // Add record data columns and values
            foreach (var kvp in recordData)
            {
                columns.Add($"[{kvp.Key}]");

                // Format value based on type
                var formattedValue = kvp.Value switch
                {
                    null => "NULL",
                    string s => $"'{s.Replace("'", "''")}'",
                    DateTime dt => $"#{dt:MM/dd/yyyy HH:mm:ss}#",
                    bool b => b ? "True" : "False",
                    _ => kvp.Value.ToString()
                };
                values.Add(formattedValue);
            }

            // Build SQL INSERT statement with embedded values
            var sql = $"INSERT INTO [{auditTableName}] " +
                      $"({string.Join(", ", columns)}) " +
                      $"VALUES ({string.Join(", ", values)})";

            _logger.LogDebug(
                "Inserting audit record into {AuditTable}: {SQL}",
                auditTableName, sql);

            // Execute INSERT without parameters
            var rowsAffected = _oleDbService.ExecuteNonQuery(key, sql, (List<object?>?)null);

            if (rowsAffected != 1)
            {
                _logger.LogWarning(
                    "Expected 1 row to be inserted but {RowsAffected} were affected",
                    rowsAffected);
            }

            // Get the auto-generated audit ID
            var getIdSql = "SELECT @@IDENTITY";
            var idResult = _oleDbService.ExecuteQuery(key, getIdSql);
            var auditId = idResult.Rows.Count > 0
                ? Convert.ToInt32(idResult.Rows[0][0])
                : 0;

            _logger.LogInformation(
                "Successfully logged {AuditType} audit event to {AuditTable} (ID: {AuditId})",
                auditType, auditTableName, auditId);

            return await Task.FromResult(auditId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to log audit event to {AuditTable}: {Error}",
                auditTableName, ex.Message);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<List<AuditRecord>> QueryAuditTrailAsync(
        string key,
        string auditTableName,
        Dictionary<string, object?>? filters = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        string? auditType = null)
    {
        _logger.LogInformation(
            "Querying audit trail from {AuditTable}",
            auditTableName);

        try
        {
            // Validate connection
            if (!_oleDbService.IsConnected(key))
            {
                throw new InvalidOperationException($"No active connection found for key: {key}");
            }

            // Validate audit table exists
            if (!_oleDbService.TableExists(key, auditTableName))
            {
                throw new ArgumentException(
                    $"Audit table '{auditTableName}' does not exist",
                    nameof(auditTableName));
            }

            // Build SELECT query with WHERE clauses
            var whereClauses = new List<string>();
            var parameters = new Dictionary<string, object?>();

            // Add date range filters
            if (startDate.HasValue)
            {
                whereClauses.Add("audDate >= @startDate");
                parameters["@startDate"] = startDate.Value;
            }

            if (endDate.HasValue)
            {
                whereClauses.Add("audDate <= @endDate");
                parameters["@endDate"] = endDate.Value;
            }

            // Add audit type filter
            if (!string.IsNullOrWhiteSpace(auditType))
            {
                whereClauses.Add("audType = @auditType");
                parameters["@auditType"] = auditType;
            }

            // Add custom field filters
            if (filters != null && filters.Count > 0)
            {
                int filterIndex = 0;
                foreach (var kvp in filters)
                {
                    var paramName = $"@f{filterIndex++}";
                    whereClauses.Add($"[{kvp.Key}] = {paramName}");
                    parameters[paramName] = kvp.Value;
                }
            }

            // Build complete SQL query
            var whereClause = whereClauses.Count > 0
                ? $"WHERE {string.Join(" AND ", whereClauses)}"
                : string.Empty;

            var sql = $"SELECT audID, audType, audDate, audUser, * " +
                      $"FROM [{auditTableName}] " +
                      $"{whereClause} " +
                      $"ORDER BY audDate DESC, audID DESC";

            _logger.LogDebug(
                "Querying audit trail: {SQL} with {ParameterCount} parameters",
                sql, parameters.Count);

            // Execute query
            var resultTable = _oleDbService.ExecuteQuery(key, sql, parameters);

            // Convert DataTable to List<AuditRecord>
            var auditRecords = new List<AuditRecord>();
            foreach (System.Data.DataRow row in resultTable.Rows)
            {
                var record = new AuditRecord
                {
                    AuditId = Convert.ToInt32(row["audID"]),
                    AuditType = row["audType"]?.ToString() ?? string.Empty,
                    AuditDate = row["audDate"] != DBNull.Value
                        ? Convert.ToDateTime(row["audDate"])
                        : DateTime.MinValue,
                    AuditUser = row["audUser"]?.ToString() ?? string.Empty,
                    RecordData = new Dictionary<string, object?>()
                };

                // Add all other columns as record data (excluding audit metadata)
                var auditMetadataColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "audID", "audType", "audDate", "audUser"
                };

                foreach (System.Data.DataColumn column in resultTable.Columns)
                {
                    if (!auditMetadataColumns.Contains(column.ColumnName))
                    {
                        record.RecordData[column.ColumnName] = row[column.ColumnName] == DBNull.Value
                            ? null
                            : row[column.ColumnName];
                    }
                }

                auditRecords.Add(record);
            }

            _logger.LogInformation(
                "Retrieved {RecordCount} audit records from {AuditTable}",
                auditRecords.Count, auditTableName);

            return await Task.FromResult(auditRecords);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to query audit trail from {AuditTable}: {Error}",
                auditTableName, ex.Message);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<AuditValidationResult> ValidateAuditTrailAsync(
        string key,
        string auditTableName)
    {
        _logger.LogInformation(
            "Validating audit trail {AuditTable}",
            auditTableName);

        try
        {
            // Validate connection
            if (!_oleDbService.IsConnected(key))
            {
                throw new InvalidOperationException($"No active connection found for key: {key}");
            }

            // Validate audit table exists
            if (!_oleDbService.TableExists(key, auditTableName))
            {
                throw new ArgumentException(
                    $"Audit table '{auditTableName}' does not exist",
                    nameof(auditTableName));
            }

            var validationResult = new AuditValidationResult
            {
                IsValid = true,
                MissingIds = new List<int>(),
                Issues = new List<string>()
            };

            // Get total record count
            var totalRecords = _oleDbService.GetRecordCount(key, auditTableName);
            validationResult.TotalRecords = (int)totalRecords;

            if (totalRecords == 0)
            {
                validationResult.Issues.Add("Audit table is empty - no records to validate");
                _logger.LogInformation("Audit table {AuditTable} is empty", auditTableName);
                return await Task.FromResult(validationResult);
            }

            // Get earliest and latest dates
            var dateRangeSql = $"SELECT MIN(audDate) AS EarliestDate, MAX(audDate) AS LatestDate " +
                              $"FROM [{auditTableName}]";
            var dateRangeResult = _oleDbService.ExecuteQuery(key, dateRangeSql);

            if (dateRangeResult.Rows.Count > 0)
            {
                var row = dateRangeResult.Rows[0];
                validationResult.EarliestDate = row["EarliestDate"] != DBNull.Value
                    ? Convert.ToDateTime(row["EarliestDate"])
                    : null;
                validationResult.LatestDate = row["LatestDate"] != DBNull.Value
                    ? Convert.ToDateTime(row["LatestDate"])
                    : null;
            }

            // Check for gaps in audID sequence (AutoNumber)
            var idsSql = $"SELECT audID FROM [{auditTableName}] ORDER BY audID";
            var idsResult = _oleDbService.ExecuteQuery(key, idsSql);

            if (idsResult.Rows.Count > 0)
            {
                var ids = new List<int>();
                foreach (System.Data.DataRow row in idsResult.Rows)
                {
                    ids.Add(Convert.ToInt32(row["audID"]));
                }

                var minId = ids.Min();
                var maxId = ids.Max();

                // Check for gaps in sequence
                var expectedIds = Enumerable.Range(minId, maxId - minId + 1).ToHashSet();
                var actualIds = ids.ToHashSet();
                var missingIds = expectedIds.Except(actualIds).ToList();

                if (missingIds.Count > 0)
                {
                    validationResult.IsValid = false;
                    validationResult.MissingIds = missingIds;
                    validationResult.Issues.Add(
                        $"Found {missingIds.Count} gap(s) in audit ID sequence. " +
                        $"Missing IDs: {string.Join(", ", missingIds.Take(10))}" +
                        (missingIds.Count > 10 ? $" (and {missingIds.Count - 10} more)" : ""));

                    _logger.LogWarning(
                        "Audit trail {AuditTable} has {GapCount} gaps in ID sequence",
                        auditTableName, missingIds.Count);
                }
            }

            // Check for null audit metadata
            var nullMetadataSql = $"SELECT COUNT(*) AS NullCount FROM [{auditTableName}] " +
                                 $"WHERE audType IS NULL OR audUser IS NULL OR audDate IS NULL";
            var nullResult = _oleDbService.ExecuteQuery(key, nullMetadataSql);

            if (nullResult.Rows.Count > 0)
            {
                var nullCount = Convert.ToInt32(nullResult.Rows[0]["NullCount"]);
                if (nullCount > 0)
                {
                    validationResult.IsValid = false;
                    validationResult.Issues.Add(
                        $"Found {nullCount} record(s) with null audit metadata (audType, audUser, or audDate)");

                    _logger.LogWarning(
                        "Audit trail {AuditTable} has {NullCount} records with null metadata",
                        auditTableName, nullCount);
                }
            }

            // Check for date continuity issues (future dates)
            var now = DateTime.Now;
            var futureDatesSql = $"SELECT COUNT(*) AS FutureCount FROM [{auditTableName}] " +
                                $"WHERE audDate > #{now:MM/dd/yyyy HH:mm:ss}#";
            var futureResult = _oleDbService.ExecuteQuery(key, futureDatesSql);

            if (futureResult.Rows.Count > 0)
            {
                var futureCount = Convert.ToInt32(futureResult.Rows[0]["FutureCount"]);
                if (futureCount > 0)
                {
                    validationResult.Issues.Add(
                        $"Warning: Found {futureCount} record(s) with future dates");

                    _logger.LogWarning(
                        "Audit trail {AuditTable} has {FutureCount} records with future dates",
                        auditTableName, futureCount);
                }
            }

            // Summary logging
            if (validationResult.IsValid)
            {
                _logger.LogInformation(
                    "Audit trail {AuditTable} validation passed: {RecordCount} records, no issues found",
                    auditTableName, validationResult.TotalRecords);
            }
            else
            {
                _logger.LogWarning(
                    "Audit trail {AuditTable} validation failed: {IssueCount} issue(s) found",
                    auditTableName, validationResult.Issues.Count);
            }

            return await Task.FromResult(validationResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to validate audit trail {AuditTable}: {Error}",
                auditTableName, ex.Message);
            throw;
        }
    }

    #endregion

    #region Security Management Methods

    /// <inheritdoc/>
    public async Task<SecuritySchemaInfo> CreateSecuritySchemaAsync(
        string key,
        bool includeLoginHistory = true)
    {
        _logger.LogInformation(
            "Creating security schema (includeLoginHistory: {IncludeHistory})",
            includeLoginHistory);

        try
        {
            // Validate connection
            if (!_oleDbService.IsConnected(key))
            {
                throw new InvalidOperationException($"No active connection found for key: {key}");
            }

            var schemaInfo = new SecuritySchemaInfo();

            // Check if security tables already exist
            var existingTables = new[] { "tblUsers", "tblRoles", "tblUserRoles", "tblPermissions", "tblLoginHistory" };
            foreach (var table in existingTables)
            {
                if (_oleDbService.TableExists(key, table))
                {
                    throw new InvalidOperationException(
                        $"Security schema table '{table}' already exists. " +
                        "Please drop existing security tables first or use a different database.");
                }
            }

            // 1. Create tblUsers table
            _logger.LogInformation("Creating tblUsers table");
            var tblUsersDef = new TableDefinition
            {
                TableName = "tblUsers",
                Description = "Security user accounts",
                Columns = new List<ColumnDefinition>
                {
                    new() { Name = "UserID", DataType = "AutoNumber", IsNullable = false, Description = "Unique user identifier" },
                    new() { Name = "UserName", DataType = "Text", Size = 50, IsNullable = false, Description = "Login username" },
                    new() { Name = "FullName", DataType = "Text", Size = 100, IsNullable = true, Description = "Display name" },
                    new() { Name = "Email", DataType = "Text", Size = 100, IsNullable = true, Description = "Email address" },
                    new() { Name = "IsActive", DataType = "Boolean", IsNullable = false, Description = "Active status" },
                    new() { Name = "CreatedDate", DataType = "DateTime", IsNullable = false, Description = "Creation timestamp" },
                    new() { Name = "ModifiedDate", DataType = "DateTime", IsNullable = true, Description = "Last modification" }
                }
            };
            _oleDbService.CreateTable(key, tblUsersDef);
            schemaInfo.TablesCreated["tblUsers"] = tblUsersDef.Columns.Select(c => c.Name).ToList();

            // Create indexes for tblUsers
            _oleDbService.CreateIndex(key, "tblUsers", new IndexDefinition
            {
                IndexName = "PK_tblUsers",
                Columns = new List<string> { "UserID" },
                IsUnique = true,
                IsPrimaryKey = true
            });

            _oleDbService.CreateIndex(key, "tblUsers", new IndexDefinition
            {
                IndexName = "idx_tblUsers_UserName",
                Columns = new List<string> { "UserName" },
                IsUnique = true,
                IsPrimaryKey = false
            });

            _oleDbService.CreateIndex(key, "tblUsers", new IndexDefinition
            {
                IndexName = "idx_tblUsers_IsActive",
                Columns = new List<string> { "IsActive" },
                IsUnique = false,
                IsPrimaryKey = false
            });

            _logger.LogInformation("Created tblUsers table with indexes");

            // 2. Create tblRoles table
            _logger.LogInformation("Creating tblRoles table");
            var tblRolesDef = new TableDefinition
            {
                TableName = "tblRoles",
                Description = "Security roles",
                Columns = new List<ColumnDefinition>
                {
                    new() { Name = "RoleID", DataType = "AutoNumber", IsNullable = false, Description = "Unique role identifier" },
                    new() { Name = "RoleName", DataType = "Text", Size = 50, IsNullable = false, Description = "Role name" },
                    new() { Name = "Description", DataType = "Text", Size = 255, IsNullable = true, Description = "Role description" }
                }
            };
            _oleDbService.CreateTable(key, tblRolesDef);
            schemaInfo.TablesCreated["tblRoles"] = tblRolesDef.Columns.Select(c => c.Name).ToList();

            // Create indexes for tblRoles
            _oleDbService.CreateIndex(key, "tblRoles", new IndexDefinition
            {
                IndexName = "PK_tblRoles",
                Columns = new List<string> { "RoleID" },
                IsUnique = true,
                IsPrimaryKey = true
            });

            _oleDbService.CreateIndex(key, "tblRoles", new IndexDefinition
            {
                IndexName = "idx_tblRoles_RoleName",
                Columns = new List<string> { "RoleName" },
                IsUnique = true,
                IsPrimaryKey = false
            });

            _logger.LogInformation("Created tblRoles table with indexes");

            // Insert default roles using non-parameterized SQL
            _logger.LogInformation("Inserting default roles");
            var now = DateTime.Now;
            var defaultRoles = new[]
            {
                ("Administrator", "Full access to all objects and operations"),
                ("Editor", "Read, create, and update access"),
                ("Viewer", "Read-only access"),
                ("Guest", "Limited read access")
            };

            System.Threading.Thread.Sleep(50); // Small delay to ensure timestamp uniqueness

            foreach (var (roleName, description) in defaultRoles)
            {
                var sql = $"INSERT INTO [tblRoles] ([RoleName], [Description]) " +
                         $"VALUES ('{roleName.Replace("'", "''")}', '{description.Replace("'", "''")}')";
                _oleDbService.ExecuteNonQuery(key, sql, (List<object?>?)null);
                System.Threading.Thread.Sleep(50); // Delay between inserts
            }

            _logger.LogInformation("Inserted {RoleCount} default roles", defaultRoles.Length);

            // 3. Create tblUserRoles junction table
            _logger.LogInformation("Creating tblUserRoles junction table");
            var tblUserRolesDef = new TableDefinition
            {
                TableName = "tblUserRoles",
                Description = "User-Role assignments",
                Columns = new List<ColumnDefinition>
                {
                    new() { Name = "UserRoleID", DataType = "AutoNumber", IsNullable = false, Description = "Unique assignment identifier" },
                    new() { Name = "UserID", DataType = "Integer", IsNullable = false, Description = "User reference" },
                    new() { Name = "RoleID", DataType = "Integer", IsNullable = false, Description = "Role reference" },
                    new() { Name = "AssignedDate", DataType = "DateTime", IsNullable = false, Description = "Assignment timestamp" }
                }
            };
            _oleDbService.CreateTable(key, tblUserRolesDef);
            schemaInfo.TablesCreated["tblUserRoles"] = tblUserRolesDef.Columns.Select(c => c.Name).ToList();

            // Create indexes for tblUserRoles
            _oleDbService.CreateIndex(key, "tblUserRoles", new IndexDefinition
            {
                IndexName = "PK_tblUserRoles",
                Columns = new List<string> { "UserRoleID" },
                IsUnique = true,
                IsPrimaryKey = true
            });

            _oleDbService.CreateIndex(key, "tblUserRoles", new IndexDefinition
            {
                IndexName = "idx_tblUserRoles_User",
                Columns = new List<string> { "UserID" },
                IsUnique = false,
                IsPrimaryKey = false
            });

            _oleDbService.CreateIndex(key, "tblUserRoles", new IndexDefinition
            {
                IndexName = "idx_tblUserRoles_Role",
                Columns = new List<string> { "RoleID" },
                IsUnique = false,
                IsPrimaryKey = false
            });

            _oleDbService.CreateIndex(key, "tblUserRoles", new IndexDefinition
            {
                IndexName = "UQ_tblUserRoles_UserRole",
                Columns = new List<string> { "UserID", "RoleID" },
                IsUnique = true,
                IsPrimaryKey = false
            });

            _logger.LogInformation("Created tblUserRoles table with indexes");

            // 4. Create tblPermissions table
            _logger.LogInformation("Creating tblPermissions table");
            var tblPermissionsDef = new TableDefinition
            {
                TableName = "tblPermissions",
                Description = "Role-based object permissions",
                Columns = new List<ColumnDefinition>
                {
                    new() { Name = "PermissionID", DataType = "AutoNumber", IsNullable = false, Description = "Unique permission identifier" },
                    new() { Name = "RoleID", DataType = "Integer", IsNullable = false, Description = "Role reference" },
                    new() { Name = "ObjectName", DataType = "Text", Size = 100, IsNullable = false, Description = "Table/query/form name" },
                    new() { Name = "ObjectType", DataType = "Text", Size = 20, IsNullable = false, Description = "Object type" },
                    new() { Name = "CanRead", DataType = "Boolean", IsNullable = false, Description = "Read permission" },
                    new() { Name = "CanCreate", DataType = "Boolean", IsNullable = false, Description = "Create permission" },
                    new() { Name = "CanUpdate", DataType = "Boolean", IsNullable = false, Description = "Update permission" },
                    new() { Name = "CanDelete", DataType = "Boolean", IsNullable = false, Description = "Delete permission" }
                }
            };
            _oleDbService.CreateTable(key, tblPermissionsDef);
            schemaInfo.TablesCreated["tblPermissions"] = tblPermissionsDef.Columns.Select(c => c.Name).ToList();

            // Create indexes for tblPermissions
            _oleDbService.CreateIndex(key, "tblPermissions", new IndexDefinition
            {
                IndexName = "PK_tblPermissions",
                Columns = new List<string> { "PermissionID" },
                IsUnique = true,
                IsPrimaryKey = true
            });

            _oleDbService.CreateIndex(key, "tblPermissions", new IndexDefinition
            {
                IndexName = "idx_tblPermissions_Role",
                Columns = new List<string> { "RoleID" },
                IsUnique = false,
                IsPrimaryKey = false
            });

            _oleDbService.CreateIndex(key, "tblPermissions", new IndexDefinition
            {
                IndexName = "idx_tblPermissions_Object",
                Columns = new List<string> { "ObjectName", "ObjectType" },
                IsUnique = false,
                IsPrimaryKey = false
            });

            _oleDbService.CreateIndex(key, "tblPermissions", new IndexDefinition
            {
                IndexName = "UQ_tblPermissions_RoleObject",
                Columns = new List<string> { "RoleID", "ObjectName", "ObjectType" },
                IsUnique = true,
                IsPrimaryKey = false
            });

            _logger.LogInformation("Created tblPermissions table with indexes");

            // 5. Create tblLoginHistory table (optional)
            if (includeLoginHistory)
            {
                _logger.LogInformation("Creating tblLoginHistory table");
                var tblLoginHistoryDef = new TableDefinition
                {
                    TableName = "tblLoginHistory",
                    Description = "User login/logout history",
                    Columns = new List<ColumnDefinition>
                    {
                        new() { Name = "LoginID", DataType = "AutoNumber", IsNullable = false, Description = "Unique login identifier" },
                        new() { Name = "UserID", DataType = "Integer", IsNullable = false, Description = "User reference" },
                        new() { Name = "LoginDate", DataType = "DateTime", IsNullable = false, Description = "Login timestamp" },
                        new() { Name = "LogoutDate", DataType = "DateTime", IsNullable = true, Description = "Logout timestamp" },
                        new() { Name = "IPAddress", DataType = "Text", Size = 45, IsNullable = true, Description = "IPv4/IPv6 address" }
                    }
                };
                _oleDbService.CreateTable(key, tblLoginHistoryDef);
                schemaInfo.TablesCreated["tblLoginHistory"] = tblLoginHistoryDef.Columns.Select(c => c.Name).ToList();

                // Create indexes for tblLoginHistory
                _oleDbService.CreateIndex(key, "tblLoginHistory", new IndexDefinition
                {
                    IndexName = "PK_tblLoginHistory",
                    Columns = new List<string> { "LoginID" },
                    IsUnique = true,
                    IsPrimaryKey = true
                });

                _oleDbService.CreateIndex(key, "tblLoginHistory", new IndexDefinition
                {
                    IndexName = "idx_tblLoginHistory_User",
                    Columns = new List<string> { "UserID" },
                    IsUnique = false,
                    IsPrimaryKey = false
                });

                _oleDbService.CreateIndex(key, "tblLoginHistory", new IndexDefinition
                {
                    IndexName = "idx_tblLoginHistory_Date",
                    Columns = new List<string> { "LoginDate" },
                    IsUnique = false,
                    IsPrimaryKey = false
                });

                _logger.LogInformation("Created tblLoginHistory table with indexes");
            }

            _logger.LogInformation(
                "Successfully created security schema with {TableCount} tables",
                schemaInfo.TablesCreated.Count);

            return await Task.FromResult(schemaInfo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to create security schema: {Error}",
                ex.Message);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<int> CreateUserAsync(
        string key,
        string userName,
        string? fullName = null,
        string? email = null,
        string[]? roles = null)
    {
        _logger.LogInformation(
            "Creating user {UserName}",
            userName);

        try
        {
            // Validate connection
            if (!_oleDbService.IsConnected(key))
            {
                throw new InvalidOperationException($"No active connection found for key: {key}");
            }

            // Validate tblUsers exists
            if (!_oleDbService.TableExists(key, "tblUsers"))
            {
                throw new InvalidOperationException(
                    "Security schema does not exist. Call CreateSecuritySchemaAsync first.");
            }

            // Validate userName not empty
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new ArgumentException("UserName cannot be empty", nameof(userName));
            }

            // Check if userName already exists
            var checkSql = $"SELECT COUNT(*) FROM [tblUsers] WHERE [UserName] = '{userName.Replace("'", "''")}'";
            var checkResult = _oleDbService.ExecuteQuery(key, checkSql);
            var existingCount = checkResult.Rows.Count > 0
                ? Convert.ToInt32(checkResult.Rows[0][0])
                : 0;

            if (existingCount > 0)
            {
                throw new InvalidOperationException($"User '{userName}' already exists");
            }

            // Insert user using non-parameterized SQL
            var now = DateTime.Now;
            var fullNameValue = fullName != null ? $"'{fullName.Replace("'", "''")}'" : "NULL";
            var emailValue = email != null ? $"'{email.Replace("'", "''")}'" : "NULL";

            var insertSql = $"INSERT INTO [tblUsers] " +
                           $"([UserName], [FullName], [Email], [IsActive], [CreatedDate]) " +
                           $"VALUES ('{userName.Replace("'", "''")}', {fullNameValue}, {emailValue}, True, #{now:MM/dd/yyyy HH:mm:ss}#)";

            _logger.LogDebug("Inserting user: {SQL}", insertSql);
            _oleDbService.ExecuteNonQuery(key, insertSql, (List<object?>?)null);

            // Get the auto-generated UserID
            var getIdSql = "SELECT @@IDENTITY";
            var idResult = _oleDbService.ExecuteQuery(key, getIdSql);
            var userId = idResult.Rows.Count > 0
                ? Convert.ToInt32(idResult.Rows[0][0])
                : 0;

            _logger.LogInformation("Created user '{UserName}' with ID {UserID}", userName, userId);

            // Assign roles if provided
            if (roles != null && roles.Length > 0)
            {
                foreach (var roleName in roles)
                {
                    try
                    {
                        await AssignRoleAsync(key, userName, roleName);
                        _logger.LogDebug("Assigned role '{Role}' to user '{User}'", roleName, userName);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex,
                            "Failed to assign role '{Role}' to user '{User}': {Error}",
                            roleName, userName, ex.Message);
                    }
                }
            }

            return await Task.FromResult(userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to create user '{UserName}': {Error}",
                userName, ex.Message);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<bool> AssignRoleAsync(
        string key,
        string userName,
        string roleName)
    {
        _logger.LogInformation(
            "Assigning role {Role} to user {User}",
            roleName, userName);

        try
        {
            // Validate connection
            if (!_oleDbService.IsConnected(key))
            {
                throw new InvalidOperationException($"No active connection found for key: {key}");
            }

            // Validate security schema exists
            if (!_oleDbService.TableExists(key, "tblUsers") ||
                !_oleDbService.TableExists(key, "tblRoles") ||
                !_oleDbService.TableExists(key, "tblUserRoles"))
            {
                throw new InvalidOperationException(
                    "Security schema does not exist. Call CreateSecuritySchemaAsync first.");
            }

            // Get UserID from userName
            var userSql = $"SELECT [UserID] FROM [tblUsers] WHERE [UserName] = '{userName.Replace("'", "''")}'";
            var userResult = _oleDbService.ExecuteQuery(key, userSql);

            if (userResult.Rows.Count == 0)
            {
                throw new ArgumentException($"User '{userName}' does not exist", nameof(userName));
            }

            var userId = Convert.ToInt32(userResult.Rows[0]["UserID"]);

            // Get RoleID from roleName
            var roleSql = $"SELECT [RoleID] FROM [tblRoles] WHERE [RoleName] = '{roleName.Replace("'", "''")}'";
            var roleResult = _oleDbService.ExecuteQuery(key, roleSql);

            if (roleResult.Rows.Count == 0)
            {
                throw new ArgumentException($"Role '{roleName}' does not exist", nameof(roleName));
            }

            var roleId = Convert.ToInt32(roleResult.Rows[0]["RoleID"]);

            // Check if assignment already exists
            var checkSql = $"SELECT COUNT(*) FROM [tblUserRoles] WHERE [UserID] = {userId} AND [RoleID] = {roleId}";
            var checkResult = _oleDbService.ExecuteQuery(key, checkSql);
            var existingCount = checkResult.Rows.Count > 0
                ? Convert.ToInt32(checkResult.Rows[0][0])
                : 0;

            if (existingCount > 0)
            {
                _logger.LogInformation(
                    "Role '{Role}' already assigned to user '{User}'",
                    roleName, userName);
                return await Task.FromResult(false);
            }

            // Insert role assignment using non-parameterized SQL
            var now = DateTime.Now;
            var insertSql = $"INSERT INTO [tblUserRoles] ([UserID], [RoleID], [AssignedDate]) " +
                           $"VALUES ({userId}, {roleId}, #{now:MM/dd/yyyy HH:mm:ss}#)";

            _logger.LogDebug("Assigning role: {SQL}", insertSql);
            _oleDbService.ExecuteNonQuery(key, insertSql, (List<object?>?)null);

            _logger.LogInformation(
                "Successfully assigned role '{Role}' to user '{User}'",
                roleName, userName);

            return await Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to assign role '{Role}' to user '{User}': {Error}",
                roleName, userName, ex.Message);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<int> SetPermissionAsync(
        string key,
        string roleName,
        string objectName,
        string objectType,
        bool canRead = true,
        bool canCreate = false,
        bool canUpdate = false,
        bool canDelete = false)
    {
        _logger.LogInformation(
            "Setting permission for role {Role} on {ObjectType} {Object}",
            roleName, objectType, objectName);

        try
        {
            // Validate connection
            if (!_oleDbService.IsConnected(key))
            {
                throw new InvalidOperationException($"No active connection found for key: {key}");
            }

            // Validate security schema exists
            if (!_oleDbService.TableExists(key, "tblRoles") ||
                !_oleDbService.TableExists(key, "tblPermissions"))
            {
                throw new InvalidOperationException(
                    "Security schema does not exist. Call CreateSecuritySchemaAsync first.");
            }

            // Validate objectType
            var validObjectTypes = new[] { "Table", "Query", "Form", "Report" };
            if (!validObjectTypes.Contains(objectType, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    $"ObjectType must be one of: {string.Join(", ", validObjectTypes)}",
                    nameof(objectType));
            }

            // Get RoleID from roleName
            var roleSql = $"SELECT [RoleID] FROM [tblRoles] WHERE [RoleName] = '{roleName.Replace("'", "''")}'";
            var roleResult = _oleDbService.ExecuteQuery(key, roleSql);

            if (roleResult.Rows.Count == 0)
            {
                throw new ArgumentException($"Role '{roleName}' does not exist", nameof(roleName));
            }

            var roleId = Convert.ToInt32(roleResult.Rows[0]["RoleID"]);

            // Check if permission already exists (UPSERT pattern)
            var checkSql = $"SELECT [PermissionID] FROM [tblPermissions] " +
                          $"WHERE [RoleID] = {roleId} " +
                          $"AND [ObjectName] = '{objectName.Replace("'", "''")}' " +
                          $"AND [ObjectType] = '{objectType.Replace("'", "''")}'";
            var checkResult = _oleDbService.ExecuteQuery(key, checkSql);

            int permissionId;

            if (checkResult.Rows.Count > 0)
            {
                // UPDATE existing permission
                permissionId = Convert.ToInt32(checkResult.Rows[0]["PermissionID"]);

                var updateSql = $"UPDATE [tblPermissions] SET " +
                               $"[CanRead] = {canRead}, " +
                               $"[CanCreate] = {canCreate}, " +
                               $"[CanUpdate] = {canUpdate}, " +
                               $"[CanDelete] = {canDelete} " +
                               $"WHERE [PermissionID] = {permissionId}";

                _logger.LogDebug("Updating permission: {SQL}", updateSql);
                _oleDbService.ExecuteNonQuery(key, updateSql, (List<object?>?)null);

                _logger.LogInformation(
                    "Updated permission for role '{Role}' on {ObjectType} '{Object}'",
                    roleName, objectType, objectName);
            }
            else
            {
                // INSERT new permission
                var insertSql = $"INSERT INTO [tblPermissions] " +
                               $"([RoleID], [ObjectName], [ObjectType], [CanRead], [CanCreate], [CanUpdate], [CanDelete]) " +
                               $"VALUES ({roleId}, '{objectName.Replace("'", "''")}', '{objectType.Replace("'", "''")}', " +
                               $"{canRead}, {canCreate}, {canUpdate}, {canDelete})";

                _logger.LogDebug("Inserting permission: {SQL}", insertSql);
                _oleDbService.ExecuteNonQuery(key, insertSql, (List<object?>?)null);

                // Get the auto-generated PermissionID
                var getIdSql = "SELECT @@IDENTITY";
                var idResult = _oleDbService.ExecuteQuery(key, getIdSql);
                permissionId = idResult.Rows.Count > 0
                    ? Convert.ToInt32(idResult.Rows[0][0])
                    : 0;

                _logger.LogInformation(
                    "Created permission for role '{Role}' on {ObjectType} '{Object}' (ID: {PermissionID})",
                    roleName, objectType, objectName, permissionId);
            }

            return await Task.FromResult(permissionId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to set permission for role '{Role}' on {ObjectType} '{Object}': {Error}",
                roleName, objectType, objectName, ex.Message);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<PermissionCheckResult> CheckUserPermissionAsync(
        string key,
        string userName,
        string objectName,
        string operation)
    {
        _logger.LogInformation(
            "Checking permission for user {User} to {Operation} {Object}",
            userName, operation, objectName);

        try
        {
            // Validate connection
            if (!_oleDbService.IsConnected(key))
            {
                throw new InvalidOperationException($"No active connection found for key: {key}");
            }

            // Validate security schema exists
            if (!_oleDbService.TableExists(key, "tblUsers") ||
                !_oleDbService.TableExists(key, "tblRoles") ||
                !_oleDbService.TableExists(key, "tblUserRoles") ||
                !_oleDbService.TableExists(key, "tblPermissions"))
            {
                throw new InvalidOperationException(
                    "Security schema does not exist. Call CreateSecuritySchemaAsync first.");
            }

            // Validate operation
            var validOperations = new[] { "Read", "Create", "Update", "Delete" };
            if (!validOperations.Contains(operation, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    $"Operation must be one of: {string.Join(", ", validOperations)}",
                    nameof(operation));
            }

            var result = new PermissionCheckResult
            {
                UserName = userName,
                ObjectName = objectName,
                Operation = operation,
                HasPermission = false,
                Roles = new List<string>(),
                Reason = string.Empty
            };

            // Get user and check if active
            var userSql = $"SELECT [UserID], [IsActive] FROM [tblUsers] WHERE [UserName] = '{userName.Replace("'", "''")}'";
            var userResult = _oleDbService.ExecuteQuery(key, userSql);

            if (userResult.Rows.Count == 0)
            {
                result.Reason = $"User '{userName}' does not exist";
                _logger.LogWarning("Permission check failed: {Reason}", result.Reason);
                return await Task.FromResult(result);
            }

            var userId = Convert.ToInt32(userResult.Rows[0]["UserID"]);
            var isActive = Convert.ToBoolean(userResult.Rows[0]["IsActive"]);

            if (!isActive)
            {
                result.Reason = $"User '{userName}' is not active";
                _logger.LogWarning("Permission check failed: {Reason}", result.Reason);
                return await Task.FromResult(result);
            }

            // Get user's roles
            var rolesSql = $"SELECT r.[RoleName] FROM [tblUserRoles] ur INNER JOIN [tblRoles] r ON ur.[RoleID] = r.[RoleID] WHERE ur.[UserID] = {userId}";
            var rolesResult = _oleDbService.ExecuteQuery(key, rolesSql);

            if (rolesResult.Rows.Count == 0)
            {
                result.Reason = $"User '{userName}' has no roles assigned";
                _logger.LogWarning("Permission check failed: {Reason}", result.Reason);
                return await Task.FromResult(result);
            }

            // Collect user's roles
            var userRoles = new List<string>();
            foreach (System.Data.DataRow row in rolesResult.Rows)
            {
                userRoles.Add(row["RoleName"].ToString() ?? string.Empty);
            }
            result.Roles = userRoles;

            // Check permissions for user's roles
            var operationColumn = operation.ToLowerInvariant() switch
            {
                "read" => "CanRead",
                "create" => "CanCreate",
                "update" => "CanUpdate",
                "delete" => "CanDelete",
                _ => throw new ArgumentException($"Invalid operation: {operation}", nameof(operation))
            };

            // Access SQL requires parentheses for multiple JOINs
            var permissionsSql = $"SELECT p.[{operationColumn}], r.[RoleName] FROM ([tblPermissions] p INNER JOIN [tblRoles] r ON p.[RoleID] = r.[RoleID]) INNER JOIN [tblUserRoles] ur ON ur.[RoleID] = r.[RoleID] WHERE ur.[UserID] = {userId} AND p.[ObjectName] = '{objectName.Replace("'", "''")}'";

            var permissionsResult = _oleDbService.ExecuteQuery(key, permissionsSql);

            if (permissionsResult.Rows.Count == 0)
            {
                result.Reason = $"No permissions defined for '{objectName}' for user's roles: {string.Join(", ", userRoles)}";
                _logger.LogInformation("Permission check denied: {Reason}", result.Reason);
                return await Task.FromResult(result);
            }

            // Check if ANY role grants the permission
            foreach (System.Data.DataRow row in permissionsResult.Rows)
            {
                var hasPermission = Convert.ToBoolean(row[operationColumn]);
                var roleName = row["RoleName"].ToString() ?? string.Empty;

                if (hasPermission)
                {
                    result.HasPermission = true;
                    result.Reason = $"Permission granted by role '{roleName}'";
                    _logger.LogInformation(
                        "Permission check granted: User '{User}' can {Operation} '{Object}' via role '{Role}'",
                        userName, operation, objectName, roleName);
                    return await Task.FromResult(result);
                }
            }

            // No role granted permission
            result.Reason = $"No role grants {operation} permission for '{objectName}'. User roles: {string.Join(", ", userRoles)}";
            _logger.LogInformation("Permission check denied: {Reason}", result.Reason);
            return await Task.FromResult(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to check permission for user '{User}' to {Operation} '{Object}': {Error}",
                userName, operation, objectName, ex.Message);
            throw;
        }
    }

    #endregion

    #region Database Health & Validation Methods

    /// <inheritdoc/>
    public async Task<List<OrphanedRecord>> FindOrphanedRecordsAsync(
        string key,
        string childTableName,
        string foreignKeyField,
        string parentTableName,
        string primaryKeyField)
    {
        _logger.LogInformation(
            "Finding orphaned records in {ChildTable}.{ForeignKey} -> {ParentTable}.{PrimaryKey}",
            childTableName, foreignKeyField, parentTableName, primaryKeyField);

        await Task.CompletedTask;

        // Find child records with FK values that don't exist in parent PK
        // Use LEFT JOIN and check for NULL parent records
        var orphanedRecordsSql = $@"
SELECT c.[{primaryKeyField}] AS ChildRecordId, c.[{foreignKeyField}] AS InvalidForeignKey
FROM [{childTableName}] c
LEFT JOIN [{parentTableName}] p ON c.[{foreignKeyField}] = p.[{primaryKeyField}]
WHERE p.[{primaryKeyField}] IS NULL AND c.[{foreignKeyField}] IS NOT NULL";

        var orphanedData = _oleDbService.ExecuteQuery(key, orphanedRecordsSql);

        var orphanedRecords = new List<OrphanedRecord>();
        foreach (DataRow row in orphanedData.Rows)
        {
            orphanedRecords.Add(new OrphanedRecord
            {
                ChildTable = childTableName,
                ForeignKeyField = foreignKeyField,
                ChildRecordId = row["ChildRecordId"],
                InvalidForeignKey = row["InvalidForeignKey"],
                ParentTable = parentTableName
            });
        }

        _logger.LogInformation(
            "Found {OrphanCount} orphaned records in {ChildTable}.{ForeignKey}",
            orphanedRecords.Count, childTableName, foreignKeyField);

        return orphanedRecords;
    }

    /// <inheritdoc/>
    public async Task<IntegrityValidationResult> ValidateReferentialIntegrityAsync(
        string key,
        string? tableName = null)
    {
        _logger.LogInformation(
            "Validating referential integrity {TableFilter}",
            tableName != null ? $"for table {tableName}" : "for all tables");

        var result = new IntegrityValidationResult
        {
            IsValid = true,
            TotalRelationships = 0,
            ViolationsFound = 0,
            Violations = new List<IntegrityViolation>()
        };

        // Get all relationships from the database
        var relationships = _oleDbService.GetRelationships(key).ToList();

        // Filter by table if specified
        if (tableName != null)
        {
            relationships = relationships
                .Where(r => r.TableName.Equals(tableName, StringComparison.OrdinalIgnoreCase) ||
                           r.ReferencedTable.Equals(tableName, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        result.TotalRelationships = relationships.Count;

        _logger.LogInformation(
            "Checking {RelationshipCount} relationships for integrity violations",
            relationships.Count);

        // Check each relationship for orphaned records
        foreach (var relationship in relationships)
        {
            var orphanedRecords = await FindOrphanedRecordsAsync(
                key,
                relationship.TableName,
                relationship.ColumnName,
                relationship.ReferencedTable,
                relationship.ReferencedColumn
            );

            if (orphanedRecords.Count > 0)
            {
                result.IsValid = false;
                result.ViolationsFound++;

                var violation = new IntegrityViolation
                {
                    RelationshipName = relationship.RelationshipName,
                    ChildTable = relationship.TableName,
                    ParentTable = relationship.ReferencedTable,
                    OrphanedRecordCount = orphanedRecords.Count,
                    OrphanedRecordIds = orphanedRecords
                        .Select(r => r.ChildRecordId!)
                        .Take(100) // Limit to first 100 IDs
                        .ToList()
                };

                result.Violations.Add(violation);
            }
        }

        _logger.LogInformation(
            "Referential integrity validation complete: {ViolationCount} violations in {RelationshipCount} relationships",
            result.ViolationsFound, result.TotalRelationships);

        return result;
    }

    /// <inheritdoc/>
    public async Task<DatabaseHealthReport> AnalyzeDatabaseHealthAsync(string key)
    {
        _logger.LogInformation("Analyzing database health");

        await Task.CompletedTask;

        var report = new DatabaseHealthReport
        {
            TableHealth = new List<TableHealthInfo>(),
            Warnings = new List<string>(),
            Recommendations = new List<string>()
        };

        // Get database path and size
        var dbPath = _registry.GetDatabasePath(key);
        if (File.Exists(dbPath))
        {
            var fileInfo = new FileInfo(dbPath);
            report.DatabaseSizeBytes = fileInfo.Length;
        }

        // Count database objects
        var tables = _oleDbService.GetTables(key).ToList();
        report.TableCount = tables.Count;

        // Get query count using MSysObjects
        try
        {
            var queryCountSql = "SELECT COUNT(*) AS QueryCount FROM MSysObjects WHERE Type = 5";
            var queryCountData = _oleDbService.ExecuteQuery(key, queryCountSql);
            report.QueryCount = Convert.ToInt32(queryCountData.Rows[0]["QueryCount"]);
        }
        catch
        {
            report.QueryCount = 0;
        }

        // Get form, report, module counts (approximation via catalog)
        report.FormCount = 0; // Would need VBA/forms access
        report.ReportCount = 0; // Would need VBA/reports access
        report.ModuleCount = 0; // Would need VBA access

        // Analyze each table
        foreach (var table in tables)
        {
            var tableHealth = new TableHealthInfo
            {
                TableName = table,
                Issues = new List<string>()
            };

            // Get record count
            try
            {
                var countSql = $"SELECT COUNT(*) AS RecordCount FROM [{table}]";
                var countData = _oleDbService.ExecuteQuery(key, countSql);
                tableHealth.RecordCount = Convert.ToInt64(countData.Rows[0]["RecordCount"]);
            }
            catch
            {
                tableHealth.RecordCount = 0;
                tableHealth.Issues.Add("Unable to count records");
            }

            // Check for primary key
            var schema = _oleDbService.GetTableSchema(key, table);
            tableHealth.HasPrimaryKey = schema.Columns.Any(c => c.IsPrimaryKey);

            if (!tableHealth.HasPrimaryKey)
            {
                tableHealth.Issues.Add("No primary key defined");
                report.Warnings.Add($"Table '{table}' has no primary key");
            }

            // Count indexes
            var indexes = _oleDbService.GetIndexes(key, table).ToList();
            tableHealth.IndexCount = indexes.Count;

            // Estimate table size (rough approximation)
            tableHealth.SizeBytes = tableHealth.RecordCount * 100; // Rough estimate

            // Performance warnings
            if (tableHealth.RecordCount > 100000 && tableHealth.IndexCount < 2)
            {
                tableHealth.Issues.Add("Large table with few indexes may have performance issues");
                report.Warnings.Add($"Table '{table}' has {tableHealth.RecordCount} records but only {tableHealth.IndexCount} index(es)");
            }

            report.TableHealth.Add(tableHealth);
        }

        // Generate recommendations
        if (report.DatabaseSizeBytes > 1_000_000_000) // > 1 GB
        {
            report.Recommendations.Add("Database exceeds 1GB - consider compacting or splitting into front/back-end");
        }

        var tablesWithoutPK = report.TableHealth.Count(t => !t.HasPrimaryKey);
        if (tablesWithoutPK > 0)
        {
            report.Recommendations.Add($"{tablesWithoutPK} table(s) lack primary keys - add PKs for better performance and data integrity");
        }

        var largeTablesWithFewIndexes = report.TableHealth.Count(t => t.RecordCount > 10000 && t.IndexCount < 2);
        if (largeTablesWithFewIndexes > 0)
        {
            report.Recommendations.Add($"{largeTablesWithFewIndexes} large table(s) have insufficient indexes - add indexes on frequently queried fields");
        }

        _logger.LogInformation(
            "Database health analysis complete: {TableCount} tables, {WarningCount} warnings, {RecommendationCount} recommendations",
            report.TableCount, report.Warnings.Count, report.Recommendations.Count);

        return report;
    }

    /// <inheritdoc/>
    public async Task<DatabaseMetrics> GetDatabaseMetricsAsync(string key)
    {
        _logger.LogInformation("Retrieving database metrics");

        await Task.CompletedTask;

        var metrics = new DatabaseMetrics
        {
            LastCompactDate = null,
            EstimatedFragmentationPercent = 0.0
        };

        // Get database path and size
        var dbPath = _registry.GetDatabasePath(key);
        if (File.Exists(dbPath))
        {
            var fileInfo = new FileInfo(dbPath);
            metrics.DatabaseSizeBytes = fileInfo.Length;

            // Estimate fragmentation based on file size vs data size
            // This is a rough heuristic: if file is much larger than expected, fragmentation likely
            var tablesToCount = _oleDbService.GetTables(key).ToList();
            long totalRecords = 0;
            foreach (var table in tablesToCount)
            {
                try
                {
                    var countSql = $"SELECT COUNT(*) AS RecordCount FROM [{table}]";
                    var countData = _oleDbService.ExecuteQuery(key, countSql);
                    totalRecords += Convert.ToInt64(countData.Rows[0]["RecordCount"]);
                }
                catch
                {
                    // Ignore errors
                }
            }

            // Rough estimate: 200 bytes per record average
            var estimatedMinSize = totalRecords * 200;
            if (estimatedMinSize > 0)
            {
                var fragmentation = ((double)(metrics.DatabaseSizeBytes - estimatedMinSize) / metrics.DatabaseSizeBytes) * 100;
                metrics.EstimatedFragmentationPercent = Math.Max(0, Math.Min(100, fragmentation));
            }
        }

        // Count database objects
        var tables = _oleDbService.GetTables(key).ToList();
        metrics.TableCount = tables.Count;

        // Get query count using MSysObjects
        try
        {
            var queryCountSql = "SELECT COUNT(*) AS QueryCount FROM MSysObjects WHERE Type = 5";
            var queryCountData = _oleDbService.ExecuteQuery(key, queryCountSql);
            metrics.QueryCount = Convert.ToInt32(queryCountData.Rows[0]["QueryCount"]);
        }
        catch
        {
            metrics.QueryCount = 0;
        }

        // Get form count using MSysObjects
        try
        {
            var formCountSql = "SELECT COUNT(*) AS FormCount FROM MSysObjects WHERE Type = -32768";
            var formCountData = _oleDbService.ExecuteQuery(key, formCountSql);
            metrics.FormCount = Convert.ToInt32(formCountData.Rows[0]["FormCount"]);
        }
        catch
        {
            metrics.FormCount = 0;
        }

        // Get report count using MSysObjects
        try
        {
            var reportCountSql = "SELECT COUNT(*) AS ReportCount FROM MSysObjects WHERE Type = -32764";
            var reportCountData = _oleDbService.ExecuteQuery(key, reportCountSql);
            metrics.ReportCount = Convert.ToInt32(reportCountData.Rows[0]["ReportCount"]);
        }
        catch
        {
            metrics.ReportCount = 0;
        }

        // Get module count using MSysObjects
        try
        {
            var moduleCountSql = "SELECT COUNT(*) AS ModuleCount FROM MSysObjects WHERE Type = -32761";
            var moduleCountData = _oleDbService.ExecuteQuery(key, moduleCountSql);
            metrics.ModuleCount = Convert.ToInt32(moduleCountData.Rows[0]["ModuleCount"]);
        }
        catch
        {
            metrics.ModuleCount = 0;
        }

        // VBA lines of code estimation
        // This is a rough estimate: assume 100 lines per module on average
        metrics.VbaLinesOfCode = metrics.ModuleCount * 100;

        _logger.LogInformation(
            "Database metrics retrieved: Size={SizeBytes}B, Tables={TableCount}, Queries={QueryCount}, Fragmentation={Fragmentation}%",
            metrics.DatabaseSizeBytes, metrics.TableCount, metrics.QueryCount, metrics.EstimatedFragmentationPercent);

        return metrics;
    }

    /// <inheritdoc/>
    public async Task<DataTypeValidationResult> ValidateDataTypesAsync(
        string key,
        string? tableName = null)
    {
        _logger.LogInformation(
            "Validating data types {TableFilter}",
            tableName != null ? $"for table {tableName}" : "for all tables");

        await Task.CompletedTask;

        var result = new DataTypeValidationResult
        {
            IsValid = true,
            TablesChecked = 0,
            IssuesFound = 0,
            Issues = new List<DataTypeIssue>()
        };

        // Get tables to check
        var tables = tableName != null
            ? new List<string> { tableName }
            : _oleDbService.GetTables(key).ToList();

        result.TablesChecked = tables.Count;

        // Check each table
        foreach (var table in tables)
        {
            try
            {
                var schema = _oleDbService.GetTableSchema(key, table);
                var recordCountSql = $"SELECT COUNT(*) AS RecordCount FROM [{table}]";
                var recordCountData = _oleDbService.ExecuteQuery(key, recordCountSql);
                var recordCount = Convert.ToInt32(recordCountData.Rows[0]["RecordCount"]);

                if (recordCount == 0)
                {
                    continue; // Skip empty tables
                }

                // Check each text field for potential data type issues
                foreach (var column in schema.Columns.Where(c => c.DataType == "Text" || c.DataType == "Memo"))
                {
                    // Sample first 100 non-null values
                    var sampleSql = $"SELECT TOP 100 [{column.Name}] FROM [{table}] WHERE [{column.Name}] IS NOT NULL";
                    var sampleData = _oleDbService.ExecuteQuery(key, sampleSql);

                    if (sampleData.Rows.Count == 0)
                    {
                        continue;
                    }

                    var values = sampleData.Rows.Cast<DataRow>()
                        .Select(r => r[column.Name]?.ToString() ?? "")
                        .Where(v => !string.IsNullOrWhiteSpace(v))
                        .ToList();

                    if (values.Count == 0)
                    {
                        continue;
                    }

                    // Check if all values are numeric
                    var allNumeric = values.All(v => double.TryParse(v, out _));
                    if (allNumeric && values.Count > 5) // Require at least 6 samples
                    {
                        result.IsValid = false;
                        result.IssuesFound++;
                        result.Issues.Add(new DataTypeIssue
                        {
                            TableName = table,
                            FieldName = column.Name,
                            CurrentDataType = column.DataType,
                            IssueType = "NumericDataInTextField",
                            Description = $"Field contains only numeric values but is defined as {column.DataType}",
                            Recommendation = "Consider changing field type to Number or Currency for better performance and validation",
                            AffectedRecords = recordCount
                        });
                    }

                    // Check if all values are dates
                    var allDates = values.All(v => DateTime.TryParse(v, out _));
                    if (allDates && !allNumeric && values.Count > 5)
                    {
                        result.IsValid = false;
                        result.IssuesFound++;
                        result.Issues.Add(new DataTypeIssue
                        {
                            TableName = table,
                            FieldName = column.Name,
                            CurrentDataType = column.DataType,
                            IssueType = "DateDataInTextField",
                            Description = $"Field contains only date values but is defined as {column.DataType}",
                            Recommendation = "Consider changing field type to Date/Time for better validation and querying",
                            AffectedRecords = recordCount
                        });
                    }

                    // Check for excessively long text field size
                    var maxLength = values.Max(v => v.Length);
                    if (column.MaxLength > 255 && maxLength < column.MaxLength / 10)
                    {
                        result.IsValid = false;
                        result.IssuesFound++;
                        result.Issues.Add(new DataTypeIssue
                        {
                            TableName = table,
                            FieldName = column.Name,
                            CurrentDataType = column.DataType,
                            IssueType = "OversizedTextField",
                            Description = $"Field size is {column.MaxLength} but maximum used length is only {maxLength}",
                            Recommendation = $"Consider reducing field size to {Math.Max(50, maxLength * 2)} to save space",
                            AffectedRecords = recordCount
                        });
                    }
                }

                // Check for Number fields with only integer values (could be Integer instead of Double)
                foreach (var column in schema.Columns.Where(c => c.DataType == "Double" || c.DataType == "Single"))
                {
                    var sampleSql = $"SELECT TOP 100 [{column.Name}] FROM [{table}] WHERE [{column.Name}] IS NOT NULL";
                    var sampleData = _oleDbService.ExecuteQuery(key, sampleSql);

                    if (sampleData.Rows.Count == 0)
                    {
                        continue;
                    }

                    var values = sampleData.Rows.Cast<DataRow>()
                        .Select(r => r[column.Name])
                        .Where(v => v != DBNull.Value)
                        .ToList();

                    if (values.Count < 6)
                    {
                        continue;
                    }

                    var allIntegers = values.All(v =>
                    {
                        var d = Convert.ToDouble(v);
                        return Math.Abs(d - Math.Floor(d)) < 0.0001; // Check if effectively an integer
                    });

                    if (allIntegers)
                    {
                        result.IssuesFound++;
                        result.Issues.Add(new DataTypeIssue
                        {
                            TableName = table,
                            FieldName = column.Name,
                            CurrentDataType = column.DataType,
                            IssueType = "IntegerDataInFloatingPointField",
                            Description = $"Field contains only integer values but is defined as {column.DataType}",
                            Recommendation = "Consider changing to Integer or Long Integer type to save space",
                            AffectedRecords = recordCount
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error validating data types for table {TableName}", table);
            }
        }

        _logger.LogInformation(
            "Data type validation complete: {TablesChecked} tables checked, {IssuesFound} issues found",
            result.TablesChecked, result.IssuesFound);

        return result;
    }

    #endregion
}
