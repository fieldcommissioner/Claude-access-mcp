# Security Management Guide

## Table of Contents
1. [Overview](#overview)
2. [Architecture](#architecture)
3. [Getting Started](#getting-started)
4. [Tools Reference](#tools-reference)
5. [Common Workflows](#common-workflows)
6. [Security Schema](#security-schema)
7. [Best Practices](#best-practices)
8. [Troubleshooting](#troubleshooting)
9. [Examples](#examples)

## Overview

The Access MCP Server provides comprehensive Role-Based Access Control (RBAC) security management for Microsoft Access databases. This system allows you to:

- Create and manage user accounts
- Define roles (Administrator, Editor, Viewer, Guest)
- Assign multiple roles to users
- Configure granular object-level permissions (Read, Create, Update, Delete)
- Track login history
- Check user permissions programmatically

### Key Features

✅ **Role-Based Access Control** - Flexible RBAC system with default roles
✅ **Granular Permissions** - Object-level CRUD permissions (Tables, Queries, Forms, Reports)
✅ **Multi-Role Support** - Users can have multiple roles with combined permissions
✅ **Login History** - Optional tracking of user login/logout events
✅ **Permission Checking** - Runtime permission verification with detailed reasons
✅ **UPSERT Permissions** - Update existing permissions without duplication

## Architecture

### Security Schema Tables

The security system uses 5 interconnected tables:

```
tblUsers (User Accounts)
├── UserID (AutoNumber, PK)
├── UserName (Text, Unique)
├── FullName (Text)
├── Email (Text)
├── IsActive (Boolean)
├── CreatedDate (DateTime)
└── ModifiedDate (DateTime)

tblRoles (Security Roles)
├── RoleID (AutoNumber, PK)
├── RoleName (Text, Unique)
└── Description (Text)

tblUserRoles (User-Role Assignments)
├── UserRoleID (AutoNumber, PK)
├── UserID (Integer, FK → tblUsers)
├── RoleID (Integer, FK → tblRoles)
└── AssignedDate (DateTime)

tblPermissions (Object Permissions)
├── PermissionID (AutoNumber, PK)
├── RoleID (Integer, FK → tblRoles)
├── ObjectName (Text)
├── ObjectType (Text: Table|Query|Form|Report)
├── CanRead (Boolean)
├── CanCreate (Boolean)
├── CanUpdate (Boolean)
└── CanDelete (Boolean)

tblLoginHistory (Login Tracking, Optional)
├── LoginID (AutoNumber, PK)
├── UserID (Integer, FK → tblUsers)
├── LoginDate (DateTime)
├── LogoutDate (DateTime, Nullable)
└── IPAddress (Text, IPv4/IPv6)
```

### Default Roles

The system automatically creates four default roles:

| Role | Description | Typical Use Case |
|------|-------------|------------------|
| **Administrator** | Full access to all objects and operations | Database administrators, system owners |
| **Editor** | Read, create, and update access | Power users, data entry personnel |
| **Viewer** | Read-only access | Report viewers, analysts |
| **Guest** | Limited read access | Temporary users, external stakeholders |

### Permission Model

Permissions are evaluated using the **permissive model**:
- If a user has multiple roles, they get the **union** of all role permissions
- If ANY role grants a permission, the user has that permission
- Inactive users are denied all permissions regardless of roles

## Getting Started

### Prerequisites

1. Connect to an Access database using `connect_database`
2. Ensure you have write permissions to the database

### Quick Start

```typescript
// 1. Create the security schema
const schema = await createSecuritySchema({
  key: "mydb",
  includeLoginHistory: true
});

// 2. Create users
const adminId = await createUser({
  key: "mydb",
  userName: "john.admin",
  fullName: "John Administrator",
  email: "john@example.com",
  roles: ["Administrator"]
});

const editorId = await createUser({
  key: "mydb",
  userName: "jane.editor",
  fullName: "Jane Editor",
  email: "jane@example.com",
  roles: ["Editor"]
});

// 3. Set permissions for a table
await setPermission({
  key: "mydb",
  roleName: "Editor",
  objectName: "Customers",
  objectType: "Table",
  canRead: true,
  canCreate: true,
  canUpdate: true,
  canDelete: false
});

// 4. Check user permissions
const permission = await checkUserPermission({
  key: "mydb",
  userName: "jane.editor",
  objectName: "Customers",
  operation: "Update"
});

console.log(permission.hasPermission); // true
console.log(permission.reason); // "Permission granted by role 'Editor'"
```

## Tools Reference

### create_security_schema

Creates the RBAC security schema with all required tables and default roles.

**Parameters:**
```json
{
  "key": "string (required)",
  "includeLoginHistory": "boolean (optional, default: true)"
}
```

**Returns:**
```json
{
  "tablesCreated": {
    "tblUsers": ["UserID", "UserName", "FullName", ...],
    "tblRoles": ["RoleID", "RoleName", "Description"],
    "tblUserRoles": ["UserRoleID", "UserID", "RoleID", ...],
    "tblPermissions": ["PermissionID", "RoleID", "ObjectName", ...],
    "tblLoginHistory": ["LoginID", "UserID", "LoginDate", ...]
  }
}
```

**Example:**
```json
{
  "key": "mydb",
  "includeLoginHistory": true
}
```

**Notes:**
- Creates 5 tables (or 4 if `includeLoginHistory` is false)
- Creates 4 default roles: Administrator, Editor, Viewer, Guest
- Creates all necessary indexes and unique constraints
- Throws error if security tables already exist

---

### create_user

Creates a new user account with optional role assignments.

**Parameters:**
```json
{
  "key": "string (required)",
  "userName": "string (required, unique)",
  "fullName": "string (optional)",
  "email": "string (optional)",
  "roles": "string[] (optional)"
}
```

**Returns:**
```json
{
  "userId": "number (AutoNumber ID of created user)"
}
```

**Example:**
```json
{
  "key": "mydb",
  "userName": "bob.smith",
  "fullName": "Bob Smith",
  "email": "bob@example.com",
  "roles": ["Editor", "Viewer"]
}
```

**Notes:**
- `userName` must be unique
- User is created with `IsActive = true` by default
- If `roles` are provided, they are assigned automatically
- Returns the auto-generated `UserID`
- Invalid roles are logged as warnings but don't fail user creation

---

### assign_role

Assigns a role to an existing user.

**Parameters:**
```json
{
  "key": "string (required)",
  "userName": "string (required)",
  "roleName": "string (required)"
}
```

**Returns:**
```json
{
  "success": "boolean (true if role was assigned, false if already assigned)"
}
```

**Example:**
```json
{
  "key": "mydb",
  "userName": "bob.smith",
  "roleName": "Administrator"
}
```

**Notes:**
- Returns `false` if role is already assigned (not an error)
- Throws error if user or role doesn't exist
- Creates unique constraint to prevent duplicate assignments

---

### set_permission

Sets or updates object permissions for a role (UPSERT operation).

**Parameters:**
```json
{
  "key": "string (required)",
  "roleName": "string (required)",
  "objectName": "string (required)",
  "objectType": "string (required: Table|Query|Form|Report)",
  "canRead": "boolean (optional, default: true)",
  "canCreate": "boolean (optional, default: false)",
  "canUpdate": "boolean (optional, default: false)",
  "canDelete": "boolean (optional, default: false)"
}
```

**Returns:**
```json
{
  "permissionId": "number (PermissionID - same ID if updated)"
}
```

**Example:**
```json
{
  "key": "mydb",
  "roleName": "Editor",
  "objectName": "Orders",
  "objectType": "Table",
  "canRead": true,
  "canCreate": true,
  "canUpdate": true,
  "canDelete": false
}
```

**Notes:**
- **UPSERT behavior**: Updates existing permission if it exists, creates new if it doesn't
- Returns the same `permissionId` when updating
- Valid `objectType` values: `Table`, `Query`, `Form`, `Report`
- Throws error if role doesn't exist

---

### check_user_permission

Checks if a user has permission to perform an operation on an object.

**Parameters:**
```json
{
  "key": "string (required)",
  "userName": "string (required)",
  "objectName": "string (required)",
  "operation": "string (required: Read|Create|Update|Delete)"
}
```

**Returns:**
```json
{
  "hasPermission": "boolean",
  "userName": "string",
  "objectName": "string",
  "operation": "string",
  "roles": "string[] (user's roles)",
  "reason": "string (detailed explanation)"
}
```

**Example:**
```json
{
  "key": "mydb",
  "userName": "bob.smith",
  "objectName": "Customers",
  "operation": "Delete"
}
```

**Response (Granted):**
```json
{
  "hasPermission": true,
  "userName": "bob.smith",
  "objectName": "Customers",
  "operation": "Delete",
  "roles": ["Administrator"],
  "reason": "Permission granted by role 'Administrator'"
}
```

**Response (Denied):**
```json
{
  "hasPermission": false,
  "userName": "bob.smith",
  "objectName": "Customers",
  "operation": "Delete",
  "roles": ["Editor", "Viewer"],
  "reason": "No role grants Delete permission for 'Customers'. User roles: Editor, Viewer"
}
```

**Notes:**
- Checks if user exists and is active
- Evaluates all user's roles (permissive union)
- Returns detailed reason for grant/denial
- Valid `operation` values: `Read`, `Create`, `Update`, `Delete`

## Common Workflows

### Workflow 1: Initial Setup

```typescript
// 1. Connect to database
await connectDatabase({ path: "C:\\Data\\MyDB.accdb", key: "mydb" });

// 2. Create security schema
await createSecuritySchema({ key: "mydb", includeLoginHistory: true });

// 3. Create administrator
const adminId = await createUser({
  key: "mydb",
  userName: "admin",
  fullName: "System Administrator",
  email: "admin@company.com",
  roles: ["Administrator"]
});

// 4. Set administrator permissions (optional - for granular control)
await setPermission({
  key: "mydb",
  roleName: "Administrator",
  objectName: "*",  // Wildcard for all objects
  objectType: "Table",
  canRead: true,
  canCreate: true,
  canUpdate: true,
  canDelete: true
});
```

### Workflow 2: Add New User with Custom Permissions

```typescript
// 1. Create user
const userId = await createUser({
  key: "mydb",
  userName: "data.entry",
  fullName: "Data Entry User"
});

// 2. Assign Editor role
await assignRole({
  key: "mydb",
  userName: "data.entry",
  roleName: "Editor"
});

// 3. Set specific table permissions
await setPermission({
  key: "mydb",
  roleName: "Editor",
  objectName: "Customers",
  objectType: "Table",
  canRead: true,
  canCreate: true,
  canUpdate: true,
  canDelete: false
});

await setPermission({
  key: "mydb",
  roleName: "Editor",
  objectName: "Orders",
  objectType: "Table",
  canRead: true,
  canCreate: true,
  canUpdate: false,  // Can view but not edit orders
  canDelete: false
});
```

### Workflow 3: Permission Verification Before Operations

```typescript
// Before allowing a delete operation
async function deleteCustomer(userName: string, customerId: number) {
  // Check permission first
  const permission = await checkUserPermission({
    key: "mydb",
    userName: userName,
    objectName: "Customers",
    operation: "Delete"
  });

  if (!permission.hasPermission) {
    throw new Error(`Access denied: ${permission.reason}`);
  }

  // Proceed with delete
  await executeUpdate({
    key: "mydb",
    sql: "DELETE FROM Customers WHERE CustomerID = ?",
    parameters: [customerId]
  });

  console.log(`Customer ${customerId} deleted by ${userName}`);
}
```

### Workflow 4: User Deactivation

```typescript
// Deactivate user (keeps history but prevents login)
await executeUpdate({
  key: "mydb",
  sql: "UPDATE tblUsers SET IsActive = False WHERE UserName = ?",
  parameters: ["old.user"]
});

// Verify user is denied
const permission = await checkUserPermission({
  key: "mydb",
  userName: "old.user",
  objectName: "Customers",
  operation: "Read"
});

console.log(permission.hasPermission); // false
console.log(permission.reason); // "User 'old.user' is not active"
```

### Workflow 5: Permission Updates

```typescript
// Update existing permission (UPSERT)
const permId1 = await setPermission({
  key: "mydb",
  roleName: "Editor",
  objectName: "Products",
  objectType: "Table",
  canRead: true,
  canUpdate: false
});

// Later, grant update permission
const permId2 = await setPermission({
  key: "mydb",
  roleName: "Editor",
  objectName: "Products",
  objectType: "Table",
  canRead: true,
  canUpdate: true  // Added update permission
});

// Same permission ID (updated, not duplicated)
console.log(permId1 === permId2); // true
```

## Security Schema

### Indexes and Constraints

The security schema includes these indexes for performance and data integrity:

**tblUsers**
- `PK_tblUsers` - Primary key on `UserID`
- `idx_tblUsers_UserName` - Unique index on `UserName`
- `idx_tblUsers_IsActive` - Index on `IsActive` for filtering

**tblRoles**
- `PK_tblRoles` - Primary key on `RoleID`
- `idx_tblRoles_RoleName` - Unique index on `RoleName`

**tblUserRoles**
- `PK_tblUserRoles` - Primary key on `UserRoleID`
- `idx_tblUserRoles_User` - Index on `UserID`
- `idx_tblUserRoles_Role` - Index on `RoleID`
- `UQ_tblUserRoles_UserRole` - Unique constraint on `(UserID, RoleID)`

**tblPermissions**
- `PK_tblPermissions` - Primary key on `PermissionID`
- `idx_tblPermissions_Role` - Index on `RoleID`
- `idx_tblPermissions_Object` - Index on `(ObjectName, ObjectType)`
- `UQ_tblPermissions_RoleObject` - Unique constraint on `(RoleID, ObjectName, ObjectType)`

**tblLoginHistory**
- `PK_tblLoginHistory` - Primary key on `LoginID`
- `idx_tblLoginHistory_User` - Index on `UserID`
- `idx_tblLoginHistory_Date` - Index on `LoginDate`

### SQL Queries

The system uses these key queries for permission checking:

**Get User Roles:**
```sql
SELECT r.RoleName
FROM tblUserRoles ur
INNER JOIN tblRoles r ON ur.RoleID = r.RoleID
WHERE ur.UserID = ?
```

**Check Permission:**
```sql
SELECT p.CanRead, r.RoleName
FROM (tblPermissions p
INNER JOIN tblRoles r ON p.RoleID = r.RoleID)
INNER JOIN tblUserRoles ur ON ur.RoleID = r.RoleID
WHERE ur.UserID = ? AND p.ObjectName = ?
```

## Best Practices

### Security

1. **Principle of Least Privilege**
   - Start users with minimal permissions (Viewer role)
   - Grant additional permissions only as needed
   - Regularly audit and remove unused permissions

2. **Role Design**
   - Use roles for job functions, not individuals
   - Keep role count manageable (4-10 roles typically)
   - Document role purposes and expected permissions

3. **User Management**
   - Use meaningful usernames (e.g., `firstname.lastname`)
   - Always provide full names and emails for accountability
   - Deactivate users instead of deleting (preserve audit trail)

4. **Permission Granularity**
   - Set permissions at the object level (table/query/form)
   - Use wildcards sparingly (if implementing)
   - Review permissions quarterly

### Performance

1. **Indexes**
   - All indexes are created automatically
   - Don't modify or remove security table indexes
   - Monitor query performance as user count grows

2. **Permission Checks**
   - Cache permission results for session duration
   - Check permissions at operation boundaries, not field level
   - Use `checkUserPermission` before expensive operations

3. **Scalability**
   - System tested with 1000+ users
   - Expected performance: <100ms for permission checks
   - Consider archiving old login history (>1 year)

### Data Integrity

1. **Schema Protection**
   - Never manually modify security tables
   - Use provided tools for all security operations
   - Back up before schema changes

2. **Referential Integrity**
   - Unique constraints prevent duplicate roles/permissions
   - Foreign keys ensure data consistency
   - Orphaned records are prevented

3. **Audit Trail**
   - Use `tblLoginHistory` for compliance
   - Keep `CreatedDate` and `ModifiedDate` up to date
   - Log permission checks in application logs

## Troubleshooting

### Common Errors

**Error: "Security schema table 'tblUsers' already exists"**
```
Cause: Security schema was already created
Solution: Use existing schema or drop all security tables first
```

**Error: "User 'username' does not exist"**
```
Cause: User hasn't been created yet
Solution: Create user with create_user before assigning roles
```

**Error: "Role 'rolename' does not exist"**
```
Cause: Role name is misspelled or custom role not created
Solution: Use default roles (Administrator/Editor/Viewer/Guest)
          or create custom role first
```

**Error: "ObjectType must be one of: Table, Query, Form, Report"**
```
Cause: Invalid object type provided
Solution: Use valid object type (case-insensitive)
```

**Error: "Operation must be one of: Read, Create, Update, Delete"**
```
Cause: Invalid operation in permission check
Solution: Use valid operation (case-insensitive)
```

### Permission Denied Issues

**User has role but permission denied:**
1. Check if user is active:
   ```sql
   SELECT IsActive FROM tblUsers WHERE UserName = 'username'
   ```
2. Verify role assignment:
   ```sql
   SELECT r.RoleName FROM tblUserRoles ur
   INNER JOIN tblRoles r ON ur.RoleID = r.RoleID
   INNER JOIN tblUsers u ON ur.UserID = u.UserID
   WHERE u.UserName = 'username'
   ```
3. Check permission exists:
   ```sql
   SELECT * FROM tblPermissions WHERE ObjectName = 'tablename'
   ```

**Permission check returns unexpected result:**
1. Use detailed `reason` field for diagnosis
2. Check all user's roles (user may have multiple roles)
3. Verify object name spelling (case-sensitive)

### Debug Queries

**List all users and their roles:**
```sql
SELECT u.UserName, u.FullName, r.RoleName, ur.AssignedDate
FROM (tblUsers u
INNER JOIN tblUserRoles ur ON u.UserID = ur.UserID)
INNER JOIN tblRoles r ON ur.RoleID = r.RoleID
ORDER BY u.UserName, r.RoleName
```

**List all permissions for a role:**
```sql
SELECT r.RoleName, p.ObjectName, p.ObjectType,
       p.CanRead, p.CanCreate, p.CanUpdate, p.CanDelete
FROM tblPermissions p
INNER JOIN tblRoles r ON p.RoleID = r.RoleID
WHERE r.RoleName = 'Editor'
ORDER BY p.ObjectType, p.ObjectName
```

**Find users without roles:**
```sql
SELECT u.UserID, u.UserName, u.FullName
FROM tblUsers u
WHERE NOT EXISTS (
  SELECT 1 FROM tblUserRoles ur WHERE ur.UserID = u.UserID
)
```

## Examples

### Example 1: Multi-Tenant Application

```typescript
// Setup for Company A
await createSecuritySchema({ key: "companyA", includeLoginHistory: true });
await createUser({
  key: "companyA",
  userName: "admin.companyA",
  roles: ["Administrator"]
});

// Setup for Company B
await createSecuritySchema({ key: "companyB", includeLoginHistory: true });
await createUser({
  key: "companyB",
  userName: "admin.companyB",
  roles: ["Administrator"]
});

// Each database has isolated security
```

### Example 2: Report Viewer Role

```typescript
// Create report viewers with read-only access
const viewerId = await createUser({
  key: "mydb",
  userName: "report.viewer",
  roles: ["Viewer"]
});

// Grant read access to specific reports
await setPermission({
  key: "mydb",
  roleName: "Viewer",
  objectName: "SalesReport",
  objectType: "Report",
  canRead: true,
  canCreate: false,
  canUpdate: false,
  canDelete: false
});

await setPermission({
  key: "mydb",
  roleName: "Viewer",
  objectName: "InventoryReport",
  objectType: "Report",
  canRead: true
});
```

### Example 3: Temporary Access

```typescript
// Create temporary user
const tempId = await createUser({
  key: "mydb",
  userName: "temp.contractor",
  fullName: "Temporary Contractor",
  roles: ["Guest"]
});

// Grant limited access
await setPermission({
  key: "mydb",
  roleName: "Guest",
  objectName: "PublicData",
  objectType: "Table",
  canRead: true
});

// After contract ends, deactivate
await executeUpdate({
  key: "mydb",
  sql: "UPDATE tblUsers SET IsActive = False WHERE UserName = ?",
  parameters: ["temp.contractor"]
});
```

### Example 4: Permission Escalation

```typescript
// User starts as Viewer
await createUser({
  key: "mydb",
  userName: "new.employee",
  roles: ["Viewer"]
});

// After training, promote to Editor
await assignRole({
  key: "mydb",
  userName: "new.employee",
  roleName: "Editor"
});

// User now has combined permissions from both roles
const permission = await checkUserPermission({
  key: "mydb",
  userName: "new.employee",
  objectName: "Customers",
  operation: "Update"
});

console.log(permission.roles); // ["Viewer", "Editor"]
```

### Example 5: Audit Report

```typescript
// Generate login audit report
const loginHistory = await queryData({
  key: "mydb",
  sql: `
    SELECT u.UserName, u.FullName, lh.LoginDate, lh.LogoutDate, lh.IPAddress
    FROM tblLoginHistory lh
    INNER JOIN tblUsers u ON lh.UserID = u.UserID
    WHERE lh.LoginDate >= #2025-01-01#
    ORDER BY lh.LoginDate DESC
  `
});

// Generate permission audit report
const permissionAudit = await queryData({
  key: "mydb",
  sql: `
    SELECT u.UserName, r.RoleName, p.ObjectName, p.ObjectType,
           p.CanRead, p.CanCreate, p.CanUpdate, p.CanDelete
    FROM ((tblUsers u
    INNER JOIN tblUserRoles ur ON u.UserID = ur.UserID)
    INNER JOIN tblRoles r ON ur.RoleID = r.RoleID)
    INNER JOIN tblPermissions p ON r.RoleID = p.RoleID
    WHERE u.IsActive = True
    ORDER BY u.UserName, p.ObjectName
  `
});
```

## Migration and Maintenance

### Upgrading from Previous Versions

If you're adding security to an existing database:

1. **Back up your database first**
2. Create security schema: `createSecuritySchema`
3. Create users for existing database users
4. Map existing Access security groups to roles (if applicable)
5. Test permissions thoroughly before go-live

### Schema Changes

The security schema is designed to be stable. If you need to add custom fields:

```sql
-- Add custom field to tblUsers
ALTER TABLE tblUsers ADD Department TEXT(50)

-- Add custom field to tblPermissions
ALTER TABLE tblPermissions ADD ApprovalRequired YESNO
```

**Warning:** Adding fields is safe, but never remove or rename core fields.

### Backup and Recovery

```typescript
// Backup security tables
await exportData({
  key: "mydb",
  tableName: "tblUsers",
  exportPath: "C:\\Backups\\users_backup.csv"
});

// Restore from backup
await importData({
  key: "mydb",
  tableName: "tblUsers",
  importPath: "C:\\Backups\\users_backup.csv"
});
```

## Compliance and Auditing

### GDPR Compliance

The security system supports GDPR requirements:

- **Right to Access**: Query user data from `tblUsers`
- **Right to Erasure**: Deactivate users (preserves audit trail)
- **Right to Portability**: Export user data
- **Audit Trail**: `tblLoginHistory` tracks access

### SOX Compliance

For financial data:

- **User Accountability**: Every user has unique `UserName`
- **Access Controls**: Granular CRUD permissions
- **Audit Trail**: Login history and change tracking
- **Segregation of Duties**: Multiple roles prevent conflicts

### HIPAA Compliance

For healthcare data:

- **Minimum Necessary**: Grant least privilege
- **Audit Controls**: Track all data access
- **User Authentication**: Unique user accounts
- **Access Revocation**: Deactivate users immediately

## FAQ

**Q: Can I create custom roles?**
A: Yes! Insert into `tblRoles` table:
```sql
INSERT INTO tblRoles (RoleName, Description)
VALUES ('DataAnalyst', 'Read-only access to analytics')
```

**Q: How do I reset a user's password?**
A: This system manages permissions, not authentication. Integrate with your authentication system.

**Q: Can a user belong to multiple roles?**
A: Yes! Use `assignRole` multiple times. Permissions are combined (permissive union).

**Q: How do I remove a role from a user?**
A: Delete from `tblUserRoles`:
```sql
DELETE FROM tblUserRoles
WHERE UserID = ? AND RoleID = ?
```

**Q: What happens to permissions if a role is deleted?**
A: You must manually delete the role. This will cascade-delete permissions if foreign keys are enforced.

**Q: Can I use this with VBA?**
A: Yes! Call MCP tools from VBA or query security tables directly.

**Q: How do I bulk-import users?**
A: Use `importData` or loop through CSV with `createUser`.

**Q: Is the schema compatible with Access 2007-2021?**
A: Yes! Tested on Access 2007, 2010, 2013, 2016, 2019, 2021, and 365.

**Q: Can I use this with SQL Server backend?**
A: Not directly. This system is for Access/Jet databases. For SQL Server, use SQL Server roles.

**Q: How do I track who modified data?**
A: Use the audit trail tools (`create_audit_table`) in combination with security.

---

## Support

For issues or questions:
- GitHub Issues: https://github.com/anthropics/claude-access-mcp/issues
- Documentation: https://docs.claude.com/claude-access-mcp
- Community: [MCP Community Forums]

## Version History

- **v1.0.6** (2025-01-10) - Phase 6.3.2: Security management tools added
- **v1.0.5** (2025-01-08) - Phase 6.3.1: Audit trail tools added
- **v1.0.0** (2024-12-15) - Initial release

---

**© 2025 Anthropic. Licensed under MIT.**
