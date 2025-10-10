using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MS.Access.MCP.Server.Configuration;
using MS.Access.MCP.Server.Models;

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
    public Task<SecuritySchemaInfo> CreateSecuritySchemaAsync(
        string key,
        bool includeLoginHistory = true)
    {
        _logger.LogInformation(
            "Creating security schema (includeLoginHistory: {IncludeHistory})",
            includeLoginHistory);

        // TODO: Implement security schema creation
        throw new NotImplementedException("Security schema creation not yet implemented");
    }

    /// <inheritdoc/>
    public Task<int> CreateUserAsync(
        string key,
        string userName,
        string? fullName = null,
        string? email = null,
        string[]? roles = null)
    {
        _logger.LogInformation(
            "Creating user {UserName}",
            userName);

        // TODO: Implement user creation
        throw new NotImplementedException("User creation not yet implemented");
    }

    /// <inheritdoc/>
    public Task<bool> AssignRoleAsync(
        string key,
        string userName,
        string roleName)
    {
        _logger.LogInformation(
            "Assigning role {Role} to user {User}",
            roleName, userName);

        // TODO: Implement role assignment
        throw new NotImplementedException("Role assignment not yet implemented");
    }

    /// <inheritdoc/>
    public Task<int> SetPermissionAsync(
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

        // TODO: Implement permission setting
        throw new NotImplementedException("Permission setting not yet implemented");
    }

    /// <inheritdoc/>
    public Task<PermissionCheckResult> CheckUserPermissionAsync(
        string key,
        string userName,
        string objectName,
        string operation)
    {
        _logger.LogInformation(
            "Checking permission for user {User} to {Operation} {Object}",
            userName, operation, objectName);

        // TODO: Implement permission checking
        throw new NotImplementedException("Permission checking not yet implemented");
    }

    #endregion

    #region Database Health & Validation Methods

    /// <inheritdoc/>
    public Task<List<OrphanedRecord>> FindOrphanedRecordsAsync(
        string key,
        string childTableName,
        string foreignKeyField,
        string parentTableName,
        string primaryKeyField)
    {
        _logger.LogInformation(
            "Finding orphaned records in {ChildTable}.{ForeignKey} -> {ParentTable}.{PrimaryKey}",
            childTableName, foreignKeyField, parentTableName, primaryKeyField);

        // TODO: Implement orphaned record detection
        throw new NotImplementedException("Orphaned record detection not yet implemented");
    }

    /// <inheritdoc/>
    public Task<IntegrityValidationResult> ValidateReferentialIntegrityAsync(
        string key,
        string? tableName = null)
    {
        _logger.LogInformation(
            "Validating referential integrity {TableFilter}",
            tableName != null ? $"for table {tableName}" : "for all tables");

        // TODO: Implement referential integrity validation
        throw new NotImplementedException("Referential integrity validation not yet implemented");
    }

    /// <inheritdoc/>
    public Task<DatabaseHealthReport> AnalyzeDatabaseHealthAsync(string key)
    {
        _logger.LogInformation("Analyzing database health");

        // TODO: Implement database health analysis
        throw new NotImplementedException("Database health analysis not yet implemented");
    }

    /// <inheritdoc/>
    public Task<DatabaseMetrics> GetDatabaseMetricsAsync(string key)
    {
        _logger.LogInformation("Retrieving database metrics");

        // TODO: Implement database metrics retrieval
        throw new NotImplementedException("Database metrics retrieval not yet implemented");
    }

    /// <inheritdoc/>
    public Task<DataTypeValidationResult> ValidateDataTypesAsync(
        string key,
        string? tableName = null)
    {
        _logger.LogInformation(
            "Validating data types {TableFilter}",
            tableName != null ? $"for table {tableName}" : "for all tables");

        // TODO: Implement data type validation
        throw new NotImplementedException("Data type validation not yet implemented");
    }

    #endregion
}
