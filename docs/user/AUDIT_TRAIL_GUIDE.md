# Audit Trail Guide

**Version:** 1.2.0
**Last Updated:** 2025-10-10
**Phase:** 6.3.1 Complete

---

## Table of Contents

1. [Overview](#overview)
2. [Why Audit Trails Matter](#why-audit-trails-matter)
3. [Audit Trail Methods](#audit-trail-methods)
4. [Tool Reference](#tool-reference)
5. [Usage Examples](#usage-examples)
6. [Best Practices](#best-practices)
7. [Compliance Considerations](#compliance-considerations)
8. [Troubleshooting](#troubleshooting)

---

## Overview

The Access MCP Server provides comprehensive audit trail functionality to track changes to your database records. This guide covers the 6 audit trail tools that help you implement, manage, and query audit history in Microsoft Access databases.

### What is an Audit Trail?

An audit trail is a chronological record of database activities that provides:

- **Who** made changes (user identification)
- **What** changed (before/after values)
- **When** changes occurred (timestamps)
- **What type** of change (insert, update, delete)

### Available Tools

1. **create_audit_table** - Create comprehensive audit table (Allen Browne method)
2. **add_audit_fields** - Add simplified audit fields to existing tables
3. **create_error_log_table** - Create standardized error logging table
4. **log_audit_event** - Manually log audit events
5. **query_audit_trail** - Query and filter audit history
6. **validate_audit_trail** - Verify audit trail integrity

---

## Why Audit Trails Matter

### Business Requirements

- **Compliance**: GDPR, HIPAA, SOX, PCI DSS regulations often require audit trails
- **Security**: Detect unauthorized access or data tampering
- **Accountability**: Track who made specific changes
- **Debugging**: Understand how data evolved over time
- **Recovery**: Restore previous data states if needed

### Industry Standards

The Access MCP Server implements the **Allen Browne audit trail method**, which is the industry standard for Microsoft Access databases. This method provides:

- Continuous AutoNumber sequence (detect missing records)
- Complete before/after snapshots for updates
- Separate audit table (doesn't bloat source tables)
- Performance indexes for efficient querying

---

## Audit Trail Methods

### Comprehensive Method (Allen Browne)

**Best for:** Mission-critical tables, compliance requirements, complete history

Creates a separate audit table that mirrors your source table structure plus audit metadata fields:

- `audID` (AutoNumber) - Unique audit record identifier
- `audType` (Text) - Event type: "Insert", "EditFrom", "EditTo", "Delete"
- `audDate` (Date/Time) - Timestamp of the change
- `audUser` (Text) - User who made the change
- All source table columns (as nullable fields)

**Advantages:**
- ✅ Complete history with before/after snapshots
- ✅ Continuous AutoNumber sequence (detect tampering)
- ✅ Doesn't modify source table structure
- ✅ Supports complex queries and reporting
- ✅ Industry standard for Access databases

**Disadvantages:**
- ❌ Requires VBA triggers for automatic logging
- ❌ Additional storage space (audit table grows)
- ❌ Slightly more complex setup

### Simplified Method

**Best for:** Less critical tables, lightweight auditing, quick setup

Adds audit fields directly to your existing table:

- `CreateBy` (Text) - User who created the record
- `CreateDate` (Date/Time) - When record was created
- `ModBy` (Text) - User who last modified the record
- `ModDate` (Date/Time) - When record was last modified

**Advantages:**
- ✅ Simple to implement
- ✅ Minimal storage overhead
- ✅ Easy to query (no joins needed)
- ✅ Default values can auto-populate

**Disadvantages:**
- ❌ No history (only current state)
- ❌ Can't track deletions
- ❌ No before/after comparison
- ❌ Modifies source table structure

### Choosing a Method

| Scenario | Recommended Method |
|----------|-------------------|
| Financial records | Comprehensive |
| Patient/medical data | Comprehensive |
| Regulatory compliance | Comprehensive |
| User profiles | Simplified |
| Configuration settings | Simplified |
| Lookup tables | Simplified |

---

## Tool Reference

### 1. create_audit_table

Creates a comprehensive audit table using the Allen Browne method.

**Parameters:**
- `key` (required) - Connection identifier
- `sourceTableName` (required) - Table to audit
- `auditTableName` (optional) - Custom name for audit table (default: `[sourceName]_Audit`)
- `auditMethod` (optional) - "comprehensive" or "simplified" (default: "comprehensive")

**Returns:**
```json
{
  "auditTableName": "Customers_Audit",
  "sourceTableName": "Customers",
  "auditMethod": "comprehensive",
  "auditFields": ["CustomerID", "CustomerName", "Email"],
  "hasAutoNumber": true
}
```

**Performance:**
- Automatically creates indexes on `audDate` and `audUser` for fast querying
- Index creation failure is non-fatal (logs warning, continues)

**Example:**
```python
# Create audit table for Customers table
mcp.call_tool("create_audit_table", {
    "key": "main",
    "sourceTableName": "Customers"
})
# Creates: Customers_Audit table with 4 audit fields + all source columns
```

---

### 2. add_audit_fields

Adds simplified audit fields directly to an existing table.

**Parameters:**
- `key` (required) - Connection identifier
- `tableName` (required) - Table to add audit fields to
- `includeCreate` (optional) - Add CreateBy/CreateDate (default: true)
- `includeModify` (optional) - Add ModBy/ModDate (default: true)

**Returns:**
```json
["CreateBy", "CreateDate", "ModBy", "ModDate"]
```

**Behavior:**
- Case-insensitive field detection (skips if `CREATEBY` or `createby` already exists)
- Returns empty array if all fields already exist
- No error if table already has some audit fields (adds only missing ones)

**Example:**
```python
# Add all 4 audit fields
mcp.call_tool("add_audit_fields", {
    "key": "main",
    "tableName": "Orders"
})

# Add only creation tracking
mcp.call_tool("add_audit_fields", {
    "key": "main",
    "tableName": "Products",
    "includeCreate": True,
    "includeModify": False
})
```

---

### 3. create_error_log_table

Creates a standardized error logging table for VBA error handling.

**Parameters:**
- `key` (required) - Connection identifier
- `tableName` (optional) - Custom name (default: "tblErrorLog")

**Returns:**
```json
{
  "tableName": "tblErrorLog",
  "fields": [
    "ErrorID",
    "ErrorDate",
    "ErrorNumber",
    "ErrorDescription",
    "ErrorSource",
    "ProcedureName",
    "UserName",
    "AdditionalInfo"
  ]
}
```

**Table Structure:**

| Field | Type | Description |
|-------|------|-------------|
| ErrorID | AutoNumber | Unique error record |
| ErrorDate | Date/Time | When error occurred |
| ErrorNumber | Integer | VBA error number |
| ErrorDescription | Text(255) | Error message |
| ErrorSource | Text(255) | Source object (form, module) |
| ProcedureName | Text(255) | Procedure where error occurred |
| UserName | Text(100) | User who encountered error |
| AdditionalInfo | Memo | Additional context |

**Example:**
```python
# Create default error log table
mcp.call_tool("create_error_log_table", {
    "key": "main"
})

# Use in VBA error handler:
# INSERT INTO tblErrorLog (ErrorNumber, ErrorDescription, ProcedureName, UserName)
# VALUES (Err.Number, Err.Description, "ProcessOrder", CurrentUser())
```

---

### 4. log_audit_event

Manually log an audit event to an audit table.

**Parameters:**
- `key` (required) - Connection identifier
- `auditTableName` (required) - Audit table name
- `auditType` (required) - "Insert", "EditFrom", "EditTo", or "Delete"
- `userName` (required) - User performing the action
- `recordDataJson` (required) - JSON object with field/value pairs

**Returns:**
```json
{
  "auditId": 42
}
```

**Audit Types:**

| Type | Description | Use Case |
|------|-------------|----------|
| `Insert` | New record created | Log new customer signup |
| `EditFrom` | Before-update snapshot | Log old values before update |
| `EditTo` | After-update snapshot | Log new values after update |
| `Delete` | Record deleted | Log what was deleted |

**Example:**
```python
# Log a new customer insert
mcp.call_tool("log_audit_event", {
    "key": "main",
    "auditTableName": "Customers_Audit",
    "auditType": "Insert",
    "userName": "john.doe",
    "recordDataJson": '{"CustomerID": 123, "CustomerName": "Acme Corp", "Email": "info@acme.com"}'
})

# Log update (two calls: EditFrom and EditTo)
# 1. Before update
mcp.call_tool("log_audit_event", {
    "auditType": "EditFrom",
    "userName": "jane.smith",
    "recordDataJson": '{"CustomerID": 123, "Email": "old@acme.com"}'
})

# 2. After update
mcp.call_tool("log_audit_event", {
    "auditType": "EditTo",
    "userName": "jane.smith",
    "recordDataJson": '{"CustomerID": 123, "Email": "new@acme.com"}'
})
```

---

### 5. query_audit_trail

Query audit history with optional filters, date ranges, and audit types.

**Parameters:**
- `key` (required) - Connection identifier
- `auditTableName` (required) - Audit table to query
- `filtersJson` (optional) - JSON object with field filters
- `startDate` (optional) - ISO date string (inclusive)
- `endDate` (optional) - ISO date string (inclusive)
- `auditType` (optional) - Filter by audit type

**Returns:**
```json
[
  {
    "auditId": 1,
    "auditType": "Insert",
    "auditDate": "2025-10-10T14:30:00",
    "auditUser": "john.doe",
    "recordData": {
      "CustomerID": 123,
      "CustomerName": "Acme Corp",
      "Email": "info@acme.com"
    }
  },
  {
    "auditId": 2,
    "auditType": "EditFrom",
    "auditDate": "2025-10-10T15:45:00",
    "auditUser": "jane.smith",
    "recordData": {
      "CustomerID": 123,
      "Email": "old@acme.com"
    }
  }
]
```

**Examples:**

```python
# Get all audit records
mcp.call_tool("query_audit_trail", {
    "key": "main",
    "auditTableName": "Customers_Audit"
})

# Get records for specific customer
mcp.call_tool("query_audit_trail", {
    "key": "main",
    "auditTableName": "Customers_Audit",
    "filtersJson": '{"CustomerID": 123}'
})

# Get changes in date range
mcp.call_tool("query_audit_trail", {
    "key": "main",
    "auditTableName": "Orders_Audit",
    "startDate": "2025-01-01",
    "endDate": "2025-12-31"
})

# Get only deletions
mcp.call_tool("query_audit_trail", {
    "key": "main",
    "auditTableName": "Products_Audit",
    "auditType": "Delete"
})

# Complex query: specific customer, recent changes, only updates
mcp.call_tool("query_audit_trail", {
    "key": "main",
    "auditTableName": "Customers_Audit",
    "filtersJson": '{"CustomerID": 123}',
    "startDate": "2025-10-01",
    "auditType": "EditTo"
})
```

---

### 6. validate_audit_trail

Verify audit trail integrity by checking for gaps, null metadata, and anomalies.

**Parameters:**
- `key` (required) - Connection identifier
- `auditTableName` (required) - Audit table to validate

**Returns:**
```json
{
  "isValid": true,
  "totalRecords": 1542,
  "missingIds": [],
  "earliestDate": "2025-01-15T09:00:00",
  "latestDate": "2025-10-10T16:30:00",
  "issues": []
}
```

**Validation Checks:**

1. **AutoNumber Sequence**: Checks for gaps in `audID` sequence
2. **Null Metadata**: Ensures no null values in `audType`, `audUser`, or `audDate`
3. **Future Dates**: Warns if any `audDate` values are in the future
4. **Empty Table**: Reports if audit table has no records

**Example:**
```python
# Validate audit trail
result = mcp.call_tool("validate_audit_trail", {
    "key": "main",
    "auditTableName": "Customers_Audit"
})

# Check result
if result["isValid"]:
    print(f"✅ Audit trail is valid ({result['totalRecords']} records)")
else:
    print(f"❌ Issues found: {result['issues']}")
    if result["missingIds"]:
        print(f"   Missing IDs: {result['missingIds']}")
```

**When to Validate:**

- After database restore/backup
- Before compliance audits
- Monthly maintenance checks
- If you suspect tampering
- After data migrations

---

## Usage Examples

### Example 1: Complete Audit Trail Setup

```python
# 1. Connect to database
mcp.call_tool("connect_database", {
    "key": "main",
    "path": "C:/Databases/Sales.accdb"
})

# 2. Create audit table for Customers
mcp.call_tool("create_audit_table", {
    "key": "main",
    "sourceTableName": "Customers"
})
# Result: Customers_Audit table created

# 3. Manually log an insert (or use VBA triggers)
mcp.call_tool("log_audit_event", {
    "key": "main",
    "auditTableName": "Customers_Audit",
    "auditType": "Insert",
    "userName": "admin",
    "recordDataJson": '{"CustomerID": 1, "Name": "Acme Corp"}'
})

# 4. Query audit history
records = mcp.call_tool("query_audit_trail", {
    "key": "main",
    "auditTableName": "Customers_Audit"
})

# 5. Validate integrity
validation = mcp.call_tool("validate_audit_trail", {
    "key": "main",
    "auditTableName": "Customers_Audit"
})
```

### Example 2: Simplified Audit Fields

```python
# Add audit fields to existing table
mcp.call_tool("add_audit_fields", {
    "key": "main",
    "tableName": "Products"
})
# Result: CreateBy, CreateDate, ModBy, ModDate added

# Use default values in VBA:
# INSERT INTO Products (ProductName, CreateBy, CreateDate)
# VALUES ('Widget', CurrentUser(), Now())
```

### Example 3: Track Specific Customer Changes

```python
# Query all changes for customer #123
history = mcp.call_tool("query_audit_trail", {
    "key": "main",
    "auditTableName": "Customers_Audit",
    "filtersJson": '{"CustomerID": 123}'
})

# Analyze changes
for record in history:
    if record["auditType"] == "EditFrom":
        print(f"Before: {record['recordData']}")
    elif record["auditType"] == "EditTo":
        print(f"After: {record['recordData']}")
```

### Example 4: Compliance Report

```python
# Generate monthly audit report
import datetime

start = datetime.date(2025, 10, 1).isoformat()
end = datetime.date(2025, 10, 31).isoformat()

changes = mcp.call_tool("query_audit_trail", {
    "key": "main",
    "auditTableName": "SensitiveData_Audit",
    "startDate": start,
    "endDate": end
})

# Group by user
users = {}
for change in changes:
    user = change["auditUser"]
    users[user] = users.get(user, 0) + 1

print("October 2025 Audit Summary:")
for user, count in users.items():
    print(f"  {user}: {count} changes")
```

---

## Best Practices

### 1. Choose the Right Method

- **Use Comprehensive** for tables with sensitive data, financial records, or compliance requirements
- **Use Simplified** for configuration tables, lookup data, or non-critical records

### 2. Implement VBA Triggers

For comprehensive audit trails, implement Form-level VBA triggers:

```vba
' In Form_BeforeUpdate event:
Private Sub Form_BeforeUpdate(Cancel As Integer)
    If Me.NewRecord Then
        ' Log Insert
        LogAudit "Customers_Audit", "Insert", Me!CustomerID, Me!CustomerName, Me!Email
    Else
        ' Log EditFrom (before changes)
        LogAudit "Customers_Audit", "EditFrom", Me!CustomerID.OldValue, _
                 Me!CustomerName.OldValue, Me!Email.OldValue
    End If
End Sub

' In Form_AfterUpdate event:
Private Sub Form_AfterUpdate()
    If Not Me.NewRecord Then
        ' Log EditTo (after changes)
        LogAudit "Customers_Audit", "EditTo", Me!CustomerID, Me!CustomerName, Me!Email
    End If
End Sub

' In Form_Delete event:
Private Sub Form_Delete(Cancel As Integer)
    ' Log Delete
    LogAudit "Customers_Audit", "Delete", Me!CustomerID, Me!CustomerName, Me!Email
End Sub
```

### 3. Regular Validation

Schedule monthly validation checks:

```python
# Monthly audit trail validation script
def validate_all_audit_tables():
    audit_tables = ["Customers_Audit", "Orders_Audit", "Products_Audit"]

    for table in audit_tables:
        result = mcp.call_tool("validate_audit_trail", {
            "key": "main",
            "auditTableName": table
        })

        if not result["isValid"]:
            send_alert(f"Audit trail issues in {table}: {result['issues']}")
```

### 4. Archive Old Records

Prevent audit tables from growing too large:

```sql
-- Move records older than 7 years to archive table
INSERT INTO Customers_Audit_Archive
SELECT * FROM Customers_Audit
WHERE audDate < DateAdd("yyyy", -7, Date())

-- Delete archived records
DELETE FROM Customers_Audit
WHERE audDate < DateAdd("yyyy", -7, Date())
```

### 5. Performance Considerations

- **Indexes**: Audit tables automatically get indexes on `audDate` and `audUser`
- **Compact**: Run `compact_database` quarterly to reclaim space
- **Partitioning**: Consider separate audit tables per year for high-volume tables
- **Cleanup**: Archive records beyond retention period

### 6. Security

- **Permissions**: Restrict audit table access to read-only for most users
- **Backup**: Include audit tables in backup schedule
- **Validation**: Run `validate_audit_trail` after database restore
- **Monitoring**: Alert on validation failures or missing records

---

## Compliance Considerations

### GDPR (General Data Protection Regulation)

**Requirements:**
- Article 30: Maintain records of processing activities
- Right to access: Provide audit history on request

**Implementation:**
```python
# Customer data access report
history = mcp.call_tool("query_audit_trail", {
    "key": "main",
    "auditTableName": "Customers_Audit",
    "filtersJson": '{"CustomerID": 123}'
})
# Provide to customer on request
```

### HIPAA (Health Insurance Portability and Accountability Act)

**Requirements:**
- § 164.308(a)(1)(ii)(D): Information system activity review
- § 164.312(b): Audit controls

**Implementation:**
- Use comprehensive audit trail for patient records
- Validate integrity monthly
- Retain for 6 years minimum

### SOX (Sarbanes-Oxley Act)

**Requirements:**
- Section 404: Internal controls over financial reporting
- Continuous monitoring of database changes

**Implementation:**
- Comprehensive audit for all financial tables
- Daily validation checks
- Immediate alerts on integrity violations

### PCI DSS (Payment Card Industry Data Security Standard)

**Requirements:**
- Requirement 10: Track and monitor all access to network resources and cardholder data

**Implementation:**
```python
# Log credit card data access
mcp.call_tool("log_audit_event", {
    "key": "main",
    "auditTableName": "CardData_Audit",
    "auditType": "Insert",
    "userName": "payment.processor",
    "recordDataJson": '{"Action": "ViewCard", "CardLast4": "1234"}'
})
```

---

## Troubleshooting

### Issue: Audit table creation fails with "already exists"

**Cause:** Audit table with that name already exists.

**Solution:**
```python
# Option 1: Use custom name
mcp.call_tool("create_audit_table", {
    "key": "main",
    "sourceTableName": "Customers",
    "auditTableName": "Customers_Audit_v2"
})

# Option 2: Drop existing table first
mcp.call_tool("drop_table", {
    "key": "main",
    "tableName": "Customers_Audit"
})
```

### Issue: add_audit_fields returns empty array

**Cause:** All audit fields already exist in the table.

**Solution:** This is not an error. The table already has audit fields.

```python
# Verify fields exist
schema = mcp.call_tool("get_table_schema", {
    "key": "main",
    "tableName": "Products"
})
# Check for CreateBy, CreateDate, ModBy, ModDate in schema
```

### Issue: validate_audit_trail reports gaps in sequence

**Cause:** Records deleted from audit table (tampering) or database restore issue.

**Investigation:**
```python
result = mcp.call_tool("validate_audit_trail", {
    "key": "main",
    "auditTableName": "Customers_Audit"
})

print(f"Missing IDs: {result['missingIds']}")
# Example: [15, 16, 42]

# Check if records exist in backup
# If not in backup, potential tampering - escalate to security team
```

### Issue: Query returns too many records

**Solution:** Use more specific filters:

```python
# Too broad
all_records = mcp.call_tool("query_audit_trail", {
    "key": "main",
    "auditTableName": "Orders_Audit"
})
# Returns 100,000+ records

# More specific
recent_changes = mcp.call_tool("query_audit_trail", {
    "key": "main",
    "auditTableName": "Orders_Audit",
    "startDate": "2025-10-01",
    "auditType": "EditTo",
    "filtersJson": '{"CustomerID": 123}'
})
# Returns 50 records
```

### Issue: Log_audit_event fails with "invalid audit type"

**Cause:** Typo in auditType parameter.

**Valid values:** "Insert", "EditFrom", "EditTo", "Delete" (case-sensitive)

```python
# ❌ Wrong
mcp.call_tool("log_audit_event", {
    "auditType": "insert"  # lowercase
})

# ✅ Correct
mcp.call_tool("log_audit_event", {
    "auditType": "Insert"  # PascalCase
})
```

---

## See Also

- [Feature Plan: Audit and Security Enhancements](../project/FEATURE_PLAN_AUDIT_SECURITY.md)
- [API Reference: IAuditSecurityService](../developer/API_REFERENCE.md)
- [Best Practices: Access Auditing](../../.claude/access_best_practices_text_markdown.md)
- [Allen Browne Audit Trail Tutorial](http://allenbrowne.com/ser-64.html)

---

**Document Version:** 1.0
**Phase 6.3.1 Status:** ✅ Complete
**Tests:** 46/46 passing
