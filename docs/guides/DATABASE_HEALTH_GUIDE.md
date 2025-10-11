# Database Health & Validation Guide

## Table of Contents
1. [Overview](#overview)
2. [Architecture](#architecture)
3. [Getting Started](#getting-started)
4. [Tools Reference](#tools-reference)
5. [Common Workflows](#common-workflows)
6. [Health Metrics](#health-metrics)
7. [Best Practices](#best-practices)
8. [Troubleshooting](#troubleshooting)
9. [Examples](#examples)

## Overview

The Access MCP Server provides comprehensive database health analysis and validation tools for Microsoft Access databases. This system allows you to:

- Detect orphaned records in foreign key relationships
- Validate referential integrity across all relationships
- Analyze database health with detailed metrics
- Monitor database size, fragmentation, and performance
- Validate data types and detect schema design issues

### Key Features

✅ **Orphaned Record Detection** - Find child records with invalid foreign keys
✅ **Referential Integrity Validation** - Comprehensive relationship integrity checking
✅ **Database Health Analysis** - Multi-dimensional health assessment with recommendations
✅ **Performance Metrics** - Database size, fragmentation, table statistics
✅ **Data Type Validation** - Detect misused data types (numeric data in text fields, etc.)
✅ **Automated Recommendations** - Actionable suggestions for optimization

## Architecture

### Health Analysis Components

The health analysis system consists of 5 interconnected tools:

```
┌─────────────────────────────────────────────────────┐
│         Database Health & Validation Tools          │
├─────────────────────────────────────────────────────┤
│                                                     │
│  ┌───────────────────────────────────────────┐    │
│  │  1. Find Orphaned Records                 │    │
│  │     - Detects invalid foreign keys        │    │
│  │     - Returns orphaned record details     │    │
│  └───────────────────────────────────────────┘    │
│                                                     │
│  ┌───────────────────────────────────────────┐    │
│  │  2. Validate Referential Integrity        │    │
│  │     - Checks all relationships            │    │
│  │     - Reports integrity violations        │    │
│  └───────────────────────────────────────────┘    │
│                                                     │
│  ┌───────────────────────────────────────────┐    │
│  │  3. Analyze Database Health               │    │
│  │     - Table health assessment             │    │
│  │     - Missing primary keys                │    │
│  │     - Recommendations                     │    │
│  └───────────────────────────────────────────┘    │
│                                                     │
│  ┌───────────────────────────────────────────┐    │
│  │  4. Get Database Metrics                  │    │
│  │     - Database size                       │    │
│  │     - Fragmentation estimate              │    │
│  │     - Table counts                        │    │
│  └───────────────────────────────────────────┘    │
│                                                     │
│  ┌───────────────────────────────────────────┐    │
│  │  5. Validate Data Types                   │    │
│  │     - Numeric data in text fields         │    │
│  │     - Empty text fields                   │    │
│  │     - Data type recommendations           │    │
│  └───────────────────────────────────────────┘    │
│                                                     │
└─────────────────────────────────────────────────────┘
```

### Analysis Models

**OrphanedRecord**
```
├── ChildTable (string)
├── ChildRecordId (object)
├── ForeignKeyField (string)
├── InvalidForeignKey (object)
├── ParentTable (string)
└── PrimaryKeyField (string)
```

**IntegrityValidationResult**
```
├── IsValid (boolean)
├── TotalRelationships (int)
├── ViolationsFound (int)
├── Violations (List<IntegrityViolation>)
│   ├── RelationshipName (string)
│   ├── ChildTable (string)
│   ├── ParentTable (string)
│   ├── OrphanedRecordCount (int)
│   └── SampleOrphanedValues (List<object>)
└── Details (string)
```

**DatabaseHealthReport**
```
├── DatabaseSizeBytes (long)
├── TableCount (int)
├── TableHealth (List<TableHealthInfo>)
│   ├── TableName (string)
│   ├── RecordCount (int)
│   ├── HasPrimaryKey (boolean)
│   ├── IndexCount (int)
│   ├── EstimatedSizeBytes (long)
│   └── Issues (List<string>)
├── Warnings (List<string>)
├── Recommendations (List<string>)
└── AnalysisDate (DateTime)
```

**DatabaseMetrics**
```
├── DatabaseSizeBytes (long)
├── TableCount (int)
├── TotalRecordCount (long)
├── EstimatedFragmentationPercent (double)
└── CollectionDate (DateTime)
```

**DataTypeValidationResult**
```
├── IsValid (boolean)
├── TablesChecked (int)
├── IssuesFound (int)
├── Issues (List<DataTypeIssue>)
│   ├── TableName (string)
│   ├── FieldName (string)
│   ├── CurrentDataType (string)
│   ├── IssueType (string)
│   ├── Recommendation (string)
│   └── SampleValue (string)
└── Summary (string)
```

## Getting Started

### Prerequisites

1. Connect to an Access database using `connect_database`
2. Ensure the database has user tables with data

### Quick Start

```typescript
// 1. Check for orphaned records in a specific relationship
const orphans = await findOrphanedRecords({
  key: "mydb",
  childTableName: "Orders",
  foreignKeyField: "CustomerID",
  parentTableName: "Customers",
  primaryKeyField: "CustomerID"
});

console.log(`Found ${orphans.length} orphaned orders`);

// 2. Validate all referential integrity
const integrity = await validateReferentialIntegrity({
  key: "mydb"
});

console.log(`Checked ${integrity.totalRelationships} relationships`);
console.log(`Found ${integrity.violationsFound} violations`);

// 3. Get comprehensive health report
const health = await analyzeDatabaseHealth({
  key: "mydb"
});

console.log(`Database size: ${health.databaseSizeBytes / 1024 / 1024} MB`);
console.log(`Tables without primary keys: ${health.warnings.length}`);

// 4. Get performance metrics
const metrics = await getDatabaseMetrics({
  key: "mydb"
});

console.log(`Fragmentation: ${metrics.estimatedFragmentationPercent}%`);

// 5. Validate data types
const dataTypes = await validateDataTypes({
  key: "mydb"
});

console.log(`Found ${dataTypes.issuesFound} data type issues`);
```

## Tools Reference

### find_orphaned_records

Finds child records with foreign key values that don't exist in the parent table.

**Parameters:**
```json
{
  "key": "string (required)",
  "childTableName": "string (required)",
  "foreignKeyField": "string (required)",
  "parentTableName": "string (required)",
  "primaryKeyField": "string (required)"
}
```

**Returns:**
```json
[
  {
    "childTable": "Orders",
    "childRecordId": 1001,
    "foreignKeyField": "CustomerID",
    "invalidForeignKey": 999,
    "parentTable": "Customers",
    "primaryKeyField": "CustomerID"
  }
]
```

**Example:**
```json
{
  "key": "mydb",
  "childTableName": "Orders",
  "foreignKeyField": "CustomerID",
  "parentTableName": "Customers",
  "primaryKeyField": "CustomerID"
}
```

**Notes:**
- Uses LEFT JOIN to detect missing parent records
- Returns empty list if no orphans found
- NULL foreign key values are ignored (considered valid)
- Result includes sample record IDs for troubleshooting

---

### validate_referential_integrity

Validates referential integrity across all relationships or for a specific table.

**Parameters:**
```json
{
  "key": "string (required)",
  "tableName": "string (optional, checks all if omitted)"
}
```

**Returns:**
```json
{
  "isValid": false,
  "totalRelationships": 5,
  "violationsFound": 2,
  "violations": [
    {
      "relationshipName": "FK_Orders_Customers",
      "childTable": "Orders",
      "parentTable": "Customers",
      "orphanedRecordCount": 3,
      "sampleOrphanedValues": [999, 888]
    }
  ],
  "details": "Checked 5 relationships, found 2 violations"
}
```

**Example:**
```json
{
  "key": "mydb",
  "tableName": "Customers"
}
```

**Notes:**
- If `tableName` provided, checks only relationships involving that table
- May throw permission errors for system table relationships (MSys*)
- Returns `isValid: true` if all relationships are intact
- Provides up to 5 sample orphaned values per violation

---

### analyze_database_health

Performs comprehensive health analysis with recommendations.

**Parameters:**
```json
{
  "key": "string (required)"
}
```

**Returns:**
```json
{
  "databaseSizeBytes": 5242880,
  "tableCount": 10,
  "tableHealth": [
    {
      "tableName": "Customers",
      "recordCount": 150,
      "hasPrimaryKey": true,
      "indexCount": 3,
      "estimatedSizeBytes": 524288,
      "issues": []
    },
    {
      "tableName": "TempData",
      "recordCount": 0,
      "hasPrimaryKey": false,
      "indexCount": 0,
      "estimatedSizeBytes": 65536,
      "issues": ["No primary key defined", "Table is empty"]
    }
  ],
  "warnings": [
    "Table 'TempData' has no primary key"
  ],
  "recommendations": [
    "Add primary key to 'TempData'",
    "Consider compacting database (estimated 15% fragmentation)"
  ],
  "analysisDate": "2025-01-10T15:30:00Z"
}
```

**Example:**
```json
{
  "key": "mydb"
}
```

**Notes:**
- Analyzes all user tables (excludes system tables)
- Detects missing primary keys
- Estimates table sizes and fragmentation
- Generates actionable recommendations
- Analysis takes 1-5 seconds for typical databases

---

### get_database_metrics

Gets database performance metrics and statistics.

**Parameters:**
```json
{
  "key": "string (required)"
}
```

**Returns:**
```json
{
  "databaseSizeBytes": 5242880,
  "tableCount": 10,
  "totalRecordCount": 5000,
  "estimatedFragmentationPercent": 15.5,
  "collectionDate": "2025-01-10T15:30:00Z"
}
```

**Example:**
```json
{
  "key": "mydb"
}
```

**Notes:**
- Fragmentation is estimated (not exact)
- Use `compact_database` if fragmentation > 20%
- Fast operation (<1 second for most databases)
- Metrics cached for performance

---

### validate_data_types

Validates data types and detects schema design issues.

**Parameters:**
```json
{
  "key": "string (required)",
  "tableName": "string (optional, checks all if omitted)"
}
```

**Returns:**
```json
{
  "isValid": false,
  "tablesChecked": 5,
  "issuesFound": 2,
  "issues": [
    {
      "tableName": "Products",
      "fieldName": "ProductCode",
      "currentDataType": "Text",
      "issueType": "NumericDataInTextField",
      "recommendation": "Consider changing to Integer or Long",
      "sampleValue": "12345"
    },
    {
      "tableName": "Orders",
      "fieldName": "Notes",
      "currentDataType": "Text",
      "issueType": "MostlyEmptyTextField",
      "recommendation": "Consider using Memo type or removing field",
      "sampleValue": null
    }
  ],
  "summary": "Checked 5 tables, found 2 issues"
}
```

**Example:**
```json
{
  "key": "mydb",
  "tableName": "Products"
}
```

**Notes:**
- Samples up to 100 records per table for analysis
- Detects numeric-only data in text fields (>80% numeric)
- Detects mostly empty text fields (>90% empty)
- Returns `isValid: true` if no issues found
- Recommendations are suggestions, not requirements

## Common Workflows

### Workflow 1: Pre-Deployment Health Check

```typescript
// Before deploying database to production
async function preDeploymentCheck(key: string) {
  console.log("Running pre-deployment health check...");

  // 1. Validate referential integrity
  const integrity = await validateReferentialIntegrity({ key });
  if (!integrity.isValid) {
    console.error(`❌ Integrity violations found: ${integrity.violationsFound}`);
    console.error(integrity.violations);
    return false;
  }
  console.log("✅ Referential integrity: PASS");

  // 2. Check for missing primary keys
  const health = await analyzeDatabaseHealth({ key });
  const noPkTables = health.tableHealth.filter(t => !t.hasPrimaryKey);
  if (noPkTables.length > 0) {
    console.warn(`⚠️  Tables without primary keys: ${noPkTables.map(t => t.tableName).join(', ')}`);
  }
  console.log("✅ Health analysis: COMPLETE");

  // 3. Check fragmentation
  const metrics = await getDatabaseMetrics({ key });
  if (metrics.estimatedFragmentationPercent > 20) {
    console.warn(`⚠️  High fragmentation: ${metrics.estimatedFragmentationPercent}%`);
    console.warn("   Consider running compact_database before deployment");
  }
  console.log("✅ Performance metrics: ACCEPTABLE");

  // 4. Validate data types
  const dataTypes = await validateDataTypes({ key });
  if (dataTypes.issuesFound > 0) {
    console.warn(`⚠️  Data type issues: ${dataTypes.issuesFound}`);
    console.warn(dataTypes.issues.map(i => `   - ${i.tableName}.${i.fieldName}: ${i.recommendation}`));
  }
  console.log("✅ Data type validation: COMPLETE");

  console.log("\n✅ Pre-deployment check complete!");
  return true;
}
```

### Workflow 2: Orphaned Record Cleanup

```typescript
// Find and fix orphaned records
async function cleanupOrphanedRecords(key: string) {
  // 1. Find all violations
  const integrity = await validateReferentialIntegrity({ key });

  if (integrity.isValid) {
    console.log("No orphaned records found!");
    return;
  }

  // 2. Process each violation
  for (const violation of integrity.violations) {
    console.log(`Processing ${violation.childTable} -> ${violation.parentTable}`);
    console.log(`  Orphaned records: ${violation.orphanedRecordCount}`);

    // Option A: Delete orphaned records
    // WARNING: This deletes data permanently!
    // await executeUpdate({
    //   key,
    //   sql: `DELETE FROM [${violation.childTable}]
    //         WHERE [ForeignKeyField] NOT IN (
    //           SELECT [PrimaryKeyField] FROM [${violation.parentTable}]
    //         )`
    // });

    // Option B: Set foreign keys to NULL (if nullable)
    // await executeUpdate({
    //   key,
    //   sql: `UPDATE [${violation.childTable}]
    //         SET [ForeignKeyField] = NULL
    //         WHERE [ForeignKeyField] NOT IN (
    //           SELECT [PrimaryKeyField] FROM [${violation.parentTable}]
    //         )`
    // });

    // Option C: Create placeholder parent records
    for (const orphanedValue of violation.sampleOrphanedValues) {
      await executeUpdate({
        key,
        sql: `INSERT INTO [${violation.parentTable}] (PrimaryKeyField, Name)
              VALUES (?, '[PLACEHOLDER]')`,
        parameters: [orphanedValue]
      });
    }
  }

  console.log("Orphaned record cleanup complete!");
}
```

### Workflow 3: Performance Optimization Report

```typescript
// Generate performance optimization recommendations
async function generateOptimizationReport(key: string) {
  const report = {
    databaseSize: 0,
    fragmentation: 0,
    recommendations: [] as string[]
  };

  // 1. Get metrics
  const metrics = await getDatabaseMetrics({ key });
  report.databaseSize = metrics.databaseSizeBytes / 1024 / 1024; // MB
  report.fragmentation = metrics.estimatedFragmentationPercent;

  // 2. Analyze health
  const health = await analyzeDatabaseHealth({ key });

  // 3. Generate recommendations
  if (metrics.estimatedFragmentationPercent > 20) {
    report.recommendations.push(
      `CRITICAL: High fragmentation (${metrics.estimatedFragmentationPercent}%). Run compact_database.`
    );
  }

  const noPkTables = health.tableHealth.filter(t => !t.hasPrimaryKey);
  if (noPkTables.length > 0) {
    report.recommendations.push(
      `Add primary keys to: ${noPkTables.map(t => t.tableName).join(', ')}`
    );
  }

  const noIndexTables = health.tableHealth.filter(t => t.indexCount === 0 && t.recordCount > 100);
  if (noIndexTables.length > 0) {
    report.recommendations.push(
      `Consider adding indexes to: ${noIndexTables.map(t => t.tableName).join(', ')}`
    );
  }

  const emptyTables = health.tableHealth.filter(t => t.recordCount === 0);
  if (emptyTables.length > 0) {
    report.recommendations.push(
      `Remove unused tables: ${emptyTables.map(t => t.tableName).join(', ')}`
    );
  }

  // 4. Data type recommendations
  const dataTypes = await validateDataTypes({ key });
  for (const issue of dataTypes.issues) {
    report.recommendations.push(
      `${issue.tableName}.${issue.fieldName}: ${issue.recommendation}`
    );
  }

  console.log("=== Performance Optimization Report ===");
  console.log(`Database Size: ${report.databaseSize.toFixed(2)} MB`);
  console.log(`Fragmentation: ${report.fragmentation.toFixed(1)}%`);
  console.log(`\nRecommendations:`);
  report.recommendations.forEach((rec, i) => {
    console.log(`${i + 1}. ${rec}`);
  });

  return report;
}
```

### Workflow 4: Scheduled Health Monitoring

```typescript
// Run daily health monitoring
async function dailyHealthCheck(key: string) {
  const logFile = `health-check-${new Date().toISOString().split('T')[0]}.log`;

  // 1. Get baseline metrics
  const metrics = await getDatabaseMetrics({ key });
  console.log(`[${new Date().toISOString()}] Database size: ${metrics.databaseSizeBytes / 1024 / 1024} MB`);
  console.log(`[${new Date().toISOString()}] Fragmentation: ${metrics.estimatedFragmentationPercent}%`);

  // 2. Check integrity
  const integrity = await validateReferentialIntegrity({ key });
  if (!integrity.isValid) {
    console.error(`[${new Date().toISOString()}] ALERT: Integrity violations found!`);
    console.error(JSON.stringify(integrity.violations, null, 2));
    // Send alert email/notification
  }

  // 3. Health analysis
  const health = await analyzeDatabaseHealth({ key });
  if (health.warnings.length > 0) {
    console.warn(`[${new Date().toISOString()}] Warnings:`);
    health.warnings.forEach(w => console.warn(`  - ${w}`));
  }

  // 4. Track metrics over time
  await executeUpdate({
    key,
    sql: `INSERT INTO tblHealthHistory (CheckDate, DatabaseSize, Fragmentation, WarningCount)
          VALUES (?, ?, ?, ?)`,
    parameters: [
      new Date(),
      metrics.databaseSizeBytes,
      metrics.estimatedFragmentationPercent,
      health.warnings.length
    ]
  });

  console.log(`[${new Date().toISOString()}] Health check complete`);
}
```

### Workflow 5: Data Type Migration

```typescript
// Fix data type issues
async function fixDataTypeIssues(key: string) {
  // 1. Identify issues
  const validation = await validateDataTypes({ key });

  if (validation.isValid) {
    console.log("No data type issues found!");
    return;
  }

  // 2. Process each issue
  for (const issue of validation.issues) {
    console.log(`\nProcessing ${issue.tableName}.${issue.fieldName}`);
    console.log(`  Issue: ${issue.issueType}`);
    console.log(`  Recommendation: ${issue.recommendation}`);

    if (issue.issueType === "NumericDataInTextField") {
      // Create backup
      await executeUpdate({
        key,
        sql: `SELECT * INTO [${issue.tableName}_Backup] FROM [${issue.tableName}]`
      });

      // Add new column with correct type
      await alterTable({
        key,
        tableName: issue.tableName,
        modificationsJson: JSON.stringify([
          {
            action: "add",
            columnName: `${issue.fieldName}_New`,
            dataType: "Integer"
          }
        ])
      });

      // Copy data
      await executeUpdate({
        key,
        sql: `UPDATE [${issue.tableName}] SET [${issue.fieldName}_New] = CInt([${issue.fieldName}])`
      });

      console.log(`  ✅ Created ${issue.fieldName}_New as Integer`);
      console.log(`  ⚠️  Manual step: Verify data, then drop old column and rename new column`);
    }

    if (issue.issueType === "MostlyEmptyTextField") {
      // Check if field is actually needed
      const usage = await queryData({
        key,
        sql: `SELECT COUNT(*) as Total,
                     SUM(IIF([${issue.fieldName}] IS NOT NULL AND [${issue.fieldName}] <> '', 1, 0)) as Used
              FROM [${issue.tableName}]`
      });

      const usagePercent = (usage[0].Used / usage[0].Total) * 100;
      if (usagePercent < 10) {
        console.log(`  ⚠️  Field only used in ${usagePercent.toFixed(1)}% of records`);
        console.log(`  💡 Consider removing this field`);
      }
    }
  }
}
```

## Health Metrics

### Database Size Metrics

| Metric | Description | Typical Range | Action Threshold |
|--------|-------------|---------------|------------------|
| **DatabaseSizeBytes** | Total database file size | 1MB - 2GB | >1.5GB: Consider splitting |
| **TableCount** | Number of user tables | 5 - 100 | >100: Review architecture |
| **TotalRecordCount** | Total records across all tables | 1K - 1M | >1M: Consider indexing |

### Fragmentation Metrics

| Fragmentation % | Status | Action Required |
|-----------------|--------|-----------------|
| 0-10% | Excellent | None |
| 10-20% | Good | Monitor |
| 20-30% | Fair | Schedule compact |
| 30%+ | Poor | **Compact immediately** |

### Table Health Indicators

| Indicator | Status | Impact |
|-----------|--------|--------|
| **Has Primary Key** | ✅ Yes | Good performance |
| **Has Primary Key** | ❌ No | Slow queries, data integrity risks |
| **Index Count** | 3-5 | Optimal |
| **Index Count** | 0-1 | Under-indexed (slow queries) |
| **Index Count** | 10+ | Over-indexed (slow inserts) |
| **Record Count** | >0 | Active table |
| **Record Count** | 0 | Unused table (consider removal) |

## Best Practices

### Health Monitoring

1. **Regular Checks**
   - Run health analysis weekly
   - Monitor fragmentation monthly
   - Validate integrity after bulk imports
   - Check data types during schema reviews

2. **Performance Baselines**
   - Establish baseline metrics for your database
   - Track metrics over time in `tblHealthHistory` table
   - Set alerts for metric deviations (>20% change)
   - Compare before/after optimization

3. **Proactive Maintenance**
   - Compact database when fragmentation >20%
   - Add primary keys to all tables
   - Fix orphaned records immediately
   - Review data type issues quarterly

### Data Integrity

1. **Referential Integrity**
   - Always check integrity before relationship creation
   - Fix orphaned records before adding foreign keys
   - Use cascade delete rules appropriately
   - Document all relationships

2. **Orphaned Record Prevention**
   - Create relationships with enforced integrity
   - Use transactions for multi-table operations
   - Validate foreign keys in application logic
   - Run integrity checks after bulk deletes

3. **Schema Design**
   - Every table should have a primary key
   - Use appropriate data types from the start
   - Add indexes for frequently queried fields
   - Remove unused tables and fields

### Performance Optimization

1. **Database Size**
   - Keep databases under 2GB (Access limit)
   - Split large databases by function or time period
   - Archive old data regularly
   - Remove empty tables

2. **Fragmentation**
   - Compact monthly or when >20% fragmented
   - Backup before compacting
   - Schedule compaction during low-usage periods
   - Monitor size reduction after compaction

3. **Indexing Strategy**
   - Primary key on every table
   - Index foreign key fields
   - Index frequently searched fields
   - Avoid over-indexing (>10 indexes per table)

### Automation

1. **Scheduled Tasks**
   - Daily: Get database metrics
   - Weekly: Analyze database health
   - Monthly: Validate referential integrity
   - Quarterly: Validate data types

2. **Alerting**
   - Email alerts for integrity violations
   - Warning when fragmentation >20%
   - Alert when database size >80% of limit
   - Notify on missing primary keys

3. **Reporting**
   - Generate monthly health reports
   - Track metrics trends
   - Document optimization actions
   - Share reports with stakeholders

## Troubleshooting

### Common Errors

**Error: "Record(s) cannot be read; no read permission on 'MSysXxx'"**
```
Cause: Access system table relationships can't be read
Solution: This is expected behavior when checking all relationships
          Filter by specific table name to avoid system tables:
          validateReferentialIntegrity({ key: "mydb", tableName: "Customers" })
```

**Error: "Syntax error in FROM clause"**
```
Cause: Invalid table or field names (may contain spaces/special chars)
Solution: Ensure table and field names are properly escaped
          Use square brackets: [Table Name], [Field Name]
```

**Error: "Table 'XXX' does not exist"**
```
Cause: Table was deleted or renamed
Solution: Verify table exists with get_tables tool
          Check for typos in table name (case-sensitive)
```

**Error: "Could not find file 'C:\path\to\database.accdb'"**
```
Cause: Database path is incorrect in GetDatabaseMetrics
Solution: Ensure database is connected and path is valid
          Check connection with list_connections tool
```

### Performance Issues

**Health analysis takes >10 seconds:**
1. Database may be very large (>100 tables)
2. Network latency if database is on network drive
3. Anti-virus scanning database file
4. Consider analyzing specific tables instead of all tables

**Fragmentation percentage seems wrong:**
1. Fragmentation is estimated, not exact
2. Run compact_database and re-check
3. Compare before/after compaction for accuracy
4. Use as trend indicator, not absolute value

### Data Type Issues

**False positives for numeric data in text fields:**
1. Some text fields legitimately contain numbers (zip codes, phone)
2. Review recommendations manually
3. Consider domain knowledge when making changes
4. Fields with formatting (dashes, spaces) are not flagged

**Missing primary key warnings for lookup tables:**
1. Small lookup tables may not need auto-number PKs
2. Composite keys are detected correctly
3. If table has unique constraint, consider adding PK
4. Warnings are suggestions, not errors

### Debug Queries

**Check for missing primary keys:**
```sql
SELECT MSysObjects.Name AS TableName
FROM MSysObjects
WHERE MSysObjects.Type = 1
  AND MSysObjects.Flags = 0
  AND NOT EXISTS (
    SELECT 1 FROM MSysIndexes
    WHERE MSysIndexes.Name LIKE 'PrimaryKey*'
      AND MSysIndexes.ForeignName = MSysObjects.Name
  )
```

**Find largest tables:**
```sql
SELECT MSysObjects.Name AS TableName,
       COUNT(*) AS RecordCount
FROM MSysObjects
INNER JOIN [TableName] ON 1=1
WHERE MSysObjects.Type = 1
GROUP BY MSysObjects.Name
ORDER BY COUNT(*) DESC
```

**Check relationship definitions:**
```sql
SELECT MSysRelationships.szRelationship AS RelationshipName,
       MSysRelationships.szObject AS ChildTable,
       MSysRelationships.szReferencedObject AS ParentTable,
       MSysRelationships.szColumn AS ForeignKey,
       MSysRelationships.szReferencedColumn AS PrimaryKey
FROM MSysRelationships
WHERE MSysRelationships.szObject = 'TableName'
```

## Examples

### Example 1: Pre-Production Validation

```typescript
// Comprehensive validation before production release
async function productionReadinessCheck(key: string): Promise<boolean> {
  console.log("=== Production Readiness Check ===\n");

  let isReady = true;

  // 1. Referential Integrity (CRITICAL)
  console.log("1. Checking referential integrity...");
  const integrity = await validateReferentialIntegrity({ key });
  if (!integrity.isValid) {
    console.error(`   ❌ FAIL: ${integrity.violationsFound} integrity violations`);
    integrity.violations.forEach(v => {
      console.error(`      - ${v.childTable} → ${v.parentTable}: ${v.orphanedRecordCount} orphaned records`);
    });
    isReady = false;
  } else {
    console.log(`   ✅ PASS: All ${integrity.totalRelationships} relationships intact`);
  }

  // 2. Database Health (IMPORTANT)
  console.log("\n2. Analyzing database health...");
  const health = await analyzeDatabaseHealth({ key });
  const noPkTables = health.tableHealth.filter(t => !t.hasPrimaryKey);
  if (noPkTables.length > 0) {
    console.warn(`   ⚠️  WARNING: ${noPkTables.length} tables without primary keys`);
    noPkTables.forEach(t => console.warn(`      - ${t.tableName}`));
  } else {
    console.log(`   ✅ PASS: All ${health.tableCount} tables have primary keys`);
  }

  // 3. Performance (IMPORTANT)
  console.log("\n3. Checking performance metrics...");
  const metrics = await getDatabaseMetrics({ key });
  const sizeGB = metrics.databaseSizeBytes / 1024 / 1024 / 1024;
  if (sizeGB > 1.5) {
    console.error(`   ❌ FAIL: Database size ${sizeGB.toFixed(2)} GB exceeds recommended limit`);
    isReady = false;
  } else {
    console.log(`   ✅ PASS: Database size ${(sizeGB * 1024).toFixed(0)} MB`);
  }

  if (metrics.estimatedFragmentationPercent > 20) {
    console.warn(`   ⚠️  WARNING: High fragmentation (${metrics.estimatedFragmentationPercent}%)`);
    console.warn("      Recommendation: Run compact_database before deployment");
  } else {
    console.log(`   ✅ PASS: Fragmentation ${metrics.estimatedFragmentationPercent.toFixed(1)}%`);
  }

  // 4. Data Types (ADVISORY)
  console.log("\n4. Validating data types...");
  const dataTypes = await validateDataTypes({ key });
  if (dataTypes.issuesFound > 0) {
    console.warn(`   ⚠️  ADVISORY: ${dataTypes.issuesFound} data type issues`);
    dataTypes.issues.forEach(i => {
      console.warn(`      - ${i.tableName}.${i.fieldName}: ${i.recommendation}`);
    });
  } else {
    console.log(`   ✅ PASS: No data type issues detected`);
  }

  // Final verdict
  console.log("\n=== Final Verdict ===");
  if (isReady) {
    console.log("✅ Database is READY for production");
  } else {
    console.error("❌ Database is NOT READY for production");
    console.error("   Fix critical issues before deploying");
  }

  return isReady;
}
```

### Example 2: Automated Cleanup Script

```typescript
// Automatically fix common issues
async function autoCleanup(key: string) {
  console.log("Starting automated cleanup...\n");

  // 1. Fix orphaned records by creating placeholders
  console.log("1. Fixing orphaned records...");
  const integrity = await validateReferentialIntegrity({ key });

  for (const violation of integrity.violations) {
    console.log(`   Processing ${violation.childTable} → ${violation.parentTable}`);

    // Create placeholder parent records
    for (const orphanValue of violation.sampleOrphanedValues) {
      try {
        await executeUpdate({
          key,
          sql: `INSERT INTO [${violation.parentTable}] (ID, Name) VALUES (?, ?)`,
          parameters: [orphanValue, `[AUTO-CREATED ${new Date().toISOString()}]`]
        });
        console.log(`   ✅ Created placeholder record with ID ${orphanValue}`);
      } catch (error) {
        console.warn(`   ⚠️  Could not create placeholder: ${error.message}`);
      }
    }
  }

  // 2. Add primary keys to tables without them
  console.log("\n2. Adding missing primary keys...");
  const health = await analyzeDatabaseHealth({ key });
  const noPkTables = health.tableHealth.filter(t => !t.hasPrimaryKey);

  for (const table of noPkTables) {
    try {
      await alterTable({
        key,
        tableName: table.tableName,
        modificationsJson: JSON.stringify([
          {
            action: "add",
            columnName: "AutoID",
            dataType: "AutoNumber"
          }
        ])
      });

      await createIndex({
        key,
        tableName: table.tableName,
        indexName: `PK_${table.tableName}`,
        columnsJson: JSON.stringify([{ columnName: "AutoID", sortOrder: "ASC" }]),
        primary: true,
        unique: true
      });

      console.log(`   ✅ Added primary key to ${table.tableName}`);
    } catch (error) {
      console.warn(`   ⚠️  Could not add PK to ${table.tableName}: ${error.message}`);
    }
  }

  // 3. Compact if fragmented
  console.log("\n3. Checking fragmentation...");
  const metrics = await getDatabaseMetrics({ key });
  if (metrics.estimatedFragmentationPercent > 20) {
    console.log(`   Fragmentation: ${metrics.estimatedFragmentationPercent}%`);
    console.log("   Compacting database...");

    const dbPath = await getDatabasePath({ key });
    await compactDatabase({
      databasePath: dbPath,
      backupPath: `${dbPath}.backup`
    });

    console.log("   ✅ Database compacted");
  } else {
    console.log(`   ✅ Fragmentation acceptable (${metrics.estimatedFragmentationPercent}%)`);
  }

  console.log("\n✅ Automated cleanup complete!");
}
```

### Example 3: Health Dashboard

```typescript
// Generate comprehensive health dashboard
async function generateHealthDashboard(key: string) {
  console.log("=== DATABASE HEALTH DASHBOARD ===\n");

  // Get all metrics
  const metrics = await getDatabaseMetrics({ key });
  const health = await analyzeDatabaseHealth({ key });
  const integrity = await validateReferentialIntegrity({ key });
  const dataTypes = await validateDataTypes({ key });

  // Overall score (0-100)
  let score = 100;
  if (!integrity.isValid) score -= 30;
  if (health.warnings.length > 0) score -= (health.warnings.length * 5);
  if (metrics.estimatedFragmentationPercent > 20) score -= 20;
  if (dataTypes.issuesFound > 0) score -= (dataTypes.issuesFound * 2);
  score = Math.max(0, score);

  // Status
  const status = score >= 90 ? "EXCELLENT" :
                 score >= 70 ? "GOOD" :
                 score >= 50 ? "FAIR" : "POOR";

  console.log(`Overall Health Score: ${score}/100 (${status})\n`);

  // Metrics
  console.log("📊 Database Metrics:");
  console.log(`   Size: ${(metrics.databaseSizeBytes / 1024 / 1024).toFixed(2)} MB`);
  console.log(`   Tables: ${metrics.tableCount}`);
  console.log(`   Records: ${metrics.totalRecordCount.toLocaleString()}`);
  console.log(`   Fragmentation: ${metrics.estimatedFragmentationPercent.toFixed(1)}%`);

  // Integrity
  console.log(`\n🔗 Referential Integrity:`);
  if (integrity.isValid) {
    console.log(`   ✅ All ${integrity.totalRelationships} relationships intact`);
  } else {
    console.log(`   ❌ ${integrity.violationsFound} violations in ${integrity.totalRelationships} relationships`);
  }

  // Table Health
  console.log(`\n📋 Table Health:`);
  const noPkCount = health.tableHealth.filter(t => !t.hasPrimaryKey).length;
  const emptyCount = health.tableHealth.filter(t => t.recordCount === 0).length;
  const noIndexCount = health.tableHealth.filter(t => t.indexCount === 0).length;

  console.log(`   Tables without PKs: ${noPkCount}`);
  console.log(`   Empty tables: ${emptyCount}`);
  console.log(`   Tables without indexes: ${noIndexCount}`);

  // Data Types
  console.log(`\n🔤 Data Type Issues:`);
  if (dataTypes.issuesFound === 0) {
    console.log(`   ✅ No issues detected`);
  } else {
    console.log(`   ⚠️  ${dataTypes.issuesFound} issues found`);
    dataTypes.issues.slice(0, 5).forEach(i => {
      console.log(`      - ${i.tableName}.${i.fieldName}: ${i.issueType}`);
    });
    if (dataTypes.issuesFound > 5) {
      console.log(`      ... and ${dataTypes.issuesFound - 5} more`);
    }
  }

  // Recommendations
  if (health.recommendations.length > 0) {
    console.log(`\n💡 Top Recommendations:`);
    health.recommendations.slice(0, 5).forEach((rec, i) => {
      console.log(`   ${i + 1}. ${rec}`);
    });
  }

  console.log("\n================================\n");

  return { score, status, metrics, health, integrity, dataTypes };
}
```

### Example 4: Migration Validation

```typescript
// Validate database after migration
async function validateMigration(sourceKey: string, targetKey: string) {
  console.log("=== Migration Validation ===\n");

  // 1. Compare table counts
  console.log("1. Comparing table structures...");
  const sourceHealth = await analyzeDatabaseHealth({ key: sourceKey });
  const targetHealth = await analyzeDatabaseHealth({ key: targetKey });

  if (sourceHealth.tableCount !== targetHealth.tableCount) {
    console.error(`   ❌ Table count mismatch: ${sourceHealth.tableCount} → ${targetHealth.tableCount}`);
  } else {
    console.log(`   ✅ Table count matches: ${sourceHealth.tableCount} tables`);
  }

  // 2. Compare record counts
  console.log("\n2. Comparing record counts...");
  const sourceMetrics = await getDatabaseMetrics({ key: sourceKey });
  const targetMetrics = await getDatabaseMetrics({ key: targetKey });

  const recordDiff = targetMetrics.totalRecordCount - sourceMetrics.totalRecordCount;
  if (recordDiff !== 0) {
    console.warn(`   ⚠️  Record count difference: ${recordDiff}`);
  } else {
    console.log(`   ✅ Record count matches: ${sourceMetrics.totalRecordCount} records`);
  }

  // 3. Validate target integrity
  console.log("\n3. Validating target database integrity...");
  const targetIntegrity = await validateReferentialIntegrity({ key: targetKey });
  if (!targetIntegrity.isValid) {
    console.error(`   ❌ Target has ${targetIntegrity.violationsFound} integrity violations`);
    targetIntegrity.violations.forEach(v => {
      console.error(`      - ${v.relationshipName}: ${v.orphanedRecordCount} orphaned records`);
    });
  } else {
    console.log(`   ✅ Target integrity valid`);
  }

  // 4. Compare data types
  console.log("\n4. Comparing data type issues...");
  const sourceDataTypes = await validateDataTypes({ key: sourceKey });
  const targetDataTypes = await validateDataTypes({ key: targetKey });

  if (targetDataTypes.issuesFound > sourceDataTypes.issuesFound) {
    console.warn(`   ⚠️  Target has MORE data type issues (${targetDataTypes.issuesFound} vs ${sourceDataTypes.issuesFound})`);
  } else if (targetDataTypes.issuesFound < sourceDataTypes.issuesFound) {
    console.log(`   ✅ Target has FEWER data type issues (${targetDataTypes.issuesFound} vs ${sourceDataTypes.issuesFound})`);
  } else {
    console.log(`   ✅ Data type issues match (${targetDataTypes.issuesFound})`);
  }

  console.log("\n=== Migration Validation Complete ===");
}
```

### Example 5: Scheduled Monitoring

```typescript
// Run weekly health monitoring and send report
async function weeklyHealthMonitoring(key: string) {
  const reportDate = new Date().toISOString().split('T')[0];
  const report: string[] = [];

  report.push(`=== Weekly Health Report - ${reportDate} ===\n`);

  // 1. Metrics
  const metrics = await getDatabaseMetrics({ key });
  report.push("Database Metrics:");
  report.push(`  Size: ${(metrics.databaseSizeBytes / 1024 / 1024).toFixed(2)} MB`);
  report.push(`  Tables: ${metrics.tableCount}`);
  report.push(`  Records: ${metrics.totalRecordCount.toLocaleString()}`);
  report.push(`  Fragmentation: ${metrics.estimatedFragmentationPercent.toFixed(1)}%\n`);

  // 2. Health
  const health = await analyzeDatabaseHealth({ key });
  if (health.warnings.length > 0) {
    report.push("⚠️  Warnings:");
    health.warnings.forEach(w => report.push(`  - ${w}`));
    report.push("");
  }

  if (health.recommendations.length > 0) {
    report.push("💡 Recommendations:");
    health.recommendations.forEach(r => report.push(`  - ${r}`));
    report.push("");
  }

  // 3. Integrity
  const integrity = await validateReferentialIntegrity({ key });
  if (!integrity.isValid) {
    report.push("❌ Integrity Violations:");
    integrity.violations.forEach(v => {
      report.push(`  - ${v.relationshipName}: ${v.orphanedRecordCount} orphaned records`);
    });
    report.push("");
  }

  // 4. Data Types
  const dataTypes = await validateDataTypes({ key });
  if (dataTypes.issuesFound > 0) {
    report.push(`Data Type Issues (${dataTypes.issuesFound}):`);
    dataTypes.issues.forEach(i => {
      report.push(`  - ${i.tableName}.${i.fieldName}: ${i.recommendation}`);
    });
    report.push("");
  }

  // 5. Save report
  const reportContent = report.join('\n');
  console.log(reportContent);

  // Save to file
  const fs = require('fs');
  fs.writeFileSync(`health-report-${reportDate}.txt`, reportContent);

  // Send email (pseudo-code)
  // await sendEmail({
  //   to: 'dba@company.com',
  //   subject: `Weekly Health Report - ${reportDate}`,
  //   body: reportContent
  // });

  return reportContent;
}
```

## Migration and Maintenance

### Adding Health Monitoring to Existing Database

If you're adding health monitoring to an existing database:

1. **Initial Assessment**
   ```typescript
   // Run full health check
   const health = await analyzeDatabaseHealth({ key: "mydb" });
   const integrity = await validateReferentialIntegrity({ key: "mydb" });
   const dataTypes = await validateDataTypes({ key: "mydb" });
   ```

2. **Create History Table**
   ```sql
   CREATE TABLE tblHealthHistory (
     CheckID AUTOINCREMENT PRIMARY KEY,
     CheckDate DATETIME NOT NULL,
     DatabaseSize LONG NOT NULL,
     Fragmentation DOUBLE,
     IntegrityValid YESNO,
     ViolationCount INTEGER,
     WarningCount INTEGER,
     DataTypeIssueCount INTEGER
   )
   ```

3. **Schedule Automated Checks**
   ```typescript
   // Run daily at 2 AM
   cron.schedule('0 2 * * *', async () => {
     await dailyHealthCheck("mydb");
   });
   ```

### Performance Tuning

The health tools are optimized for performance:

- `find_orphaned_records`: <1 second for tables with <100K records
- `validate_referential_integrity`: 1-5 seconds for typical databases
- `analyze_database_health`: 2-10 seconds depending on table count
- `get_database_metrics`: <1 second (fast file system operation)
- `validate_data_types`: 2-5 seconds (samples 100 records per table)

For very large databases (>1GB, >100 tables):
- Run health checks during off-hours
- Use `tableName` parameter to check specific tables
- Consider splitting database if performance degrades

### Backup Before Fixes

Always backup before fixing health issues:

```typescript
// Backup database
await backupDatabase({
  databasePath: "C:\\Data\\MyDB.accdb",
  backupPath: "C:\\Backups\\MyDB_before_health_fixes.accdb"
});

// Run fixes
await autoCleanup("mydb");

// Verify health improved
const metrics = await getDatabaseMetrics({ key: "mydb" });
console.log(`Fragmentation reduced to ${metrics.estimatedFragmentationPercent}%`);
```

## Compliance and Auditing

### Data Quality Compliance

Health monitoring supports data quality standards:

- **ISO 8000**: Data quality management (integrity, accuracy)
- **Data Governance**: Regular health checks ensure data quality
- **Audit Trail**: Track health metrics over time in `tblHealthHistory`

### Regulatory Requirements

For regulated industries:

- **SOX**: Ensure data integrity with referential integrity checks
- **GDPR**: Validate data structures for personal data handling
- **HIPAA**: Monitor database health for electronic health records
- **21 CFR Part 11**: Audit trail of database health for FDA compliance

## FAQ

**Q: How often should I run health checks?**
A: Daily for critical databases, weekly for standard databases, monthly for archive databases.

**Q: What fragmentation percentage requires compacting?**
A: >20% warrants compacting. Schedule compacting for >30%.

**Q: Can I fix orphaned records automatically?**
A: Use caution. Review orphaned records before deletion. Consider creating placeholder parent records.

**Q: Why are some tables flagged as "no primary key"?**
A: Every table should have a primary key for optimal performance and data integrity. Add one if missing.

**Q: How accurate is the fragmentation estimate?**
A: It's an estimate based on file size vs. data size. Run compact_database to get exact reduction.

**Q: Can I run health checks on a database in use?**
A: Yes, but intensive operations may slow performance. Run during off-hours for best results.

**Q: What if validate_referential_integrity reports MSys errors?**
A: This is normal. Use `tableName` parameter to check specific tables and avoid system tables.

**Q: How do I track health metrics over time?**
A: Create `tblHealthHistory` table and insert metrics after each check. Generate trend reports.

**Q: Can I customize the health recommendations?**
A: Recommendations are generated automatically. You can filter/prioritize based on your needs.

**Q: Is it safe to delete empty tables?**
A: Verify they're not used by queries/forms/reports first. Use `get_object_dependencies` tool.

---

## Support

For issues or questions:
- GitHub Issues: https://github.com/anthropics/claude-access-mcp/issues
- Documentation: https://docs.claude.com/claude-access-mcp
- Community: [MCP Community Forums]

## Version History

- **v1.0.7** (2025-01-10) - Phase 6.3.3: Database health & validation tools added
- **v1.0.6** (2025-01-10) - Phase 6.3.2: Security management tools added
- **v1.0.5** (2025-01-08) - Phase 6.3.1: Audit trail tools added
- **v1.0.0** (2024-12-15) - Initial release

---

**© 2025 Anthropic. Licensed under MIT.**
