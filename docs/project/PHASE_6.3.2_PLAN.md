# Phase 6.3.2 Implementation Plan: Security Management Tools

**Date:** 2025-10-10
**Phase:** 6.3.2 - Security Management
**Status:** Ready to Start
**Estimated Effort:** 5-7 days

---

## Overview

Implement 5 security management tools for Role-Based Access Control (RBAC) in Access databases, supporting HIPAA, GDPR, and SOX compliance requirements.

### Goals

- Create security schema (tblUsers, tblRoles, tblUserRoles, tblPermissions, tblLoginHistory)
- Implement user management
- Implement role assignment
- Implement permission management
- Implement permission checking

### Success Criteria

- ✅ All 5 security service methods implemented
- ✅ All 5 MCP tools exposed and functional
- ✅ 40+ unit tests passing (100% coverage)
- ✅ 5+ integration tests for complete workflows
- ✅ User guide documentation complete
- ✅ 100% test pass rate maintained

---

## Architecture Review

### Existing Infrastructure (Phase 6.3.0)

**Interface:** `IAuditSecurityService` (already defined)
- `CreateSecuritySchemaAsync()` - Create security tables
- `CreateUserAsync()` - Create user
- `AssignRoleAsync()` - Assign role to user
- `SetPermissionAsync()` - Set role permissions
- `CheckUserPermissionAsync()` - Check user permission

**Models:** `AuditSecurityModels.cs` (already defined)
- `UserInfo` - User data
- `RoleInfo` - Role data
- `PermissionInfo` - Permission data
- `PermissionCheckResult` - Permission check result
- `SecuritySchemaInfo` - Schema creation result

**Tools:** `AuditSecurityTools.cs` (already defined)
- `CreateSecuritySchema` - MCP tool wrapper
- `CreateUser` - MCP tool wrapper
- `AssignRole` - MCP tool wrapper
- `SetPermission` - MCP tool wrapper
- `CheckUserPermission` - MCP tool wrapper

---

## Database Schema Design

### tblUsers Table

| Column | Data Type | Constraints | Description |
|--------|-----------|-------------|-------------|
| UserID | AutoNumber | PRIMARY KEY | Unique user identifier |
| UserName | Text(50) | NOT NULL, UNIQUE | Login username |
| FullName | Text(100) | NULL | Display name |
| Email | Text(100) | NULL | Email address |
| IsActive | Yes/No | NOT NULL, DEFAULT TRUE | Active status |
| CreatedDate | DateTime | NOT NULL | Creation timestamp |
| ModifiedDate | DateTime | NULL | Last modification |

**Indexes:**
- PK_tblUsers (PRIMARY KEY on UserID)
- idx_tblUsers_UserName (UNIQUE on UserName)
- idx_tblUsers_IsActive (on IsActive)

### tblRoles Table

| Column | Data Type | Constraints | Description |
|--------|-----------|-------------|-------------|
| RoleID | AutoNumber | PRIMARY KEY | Unique role identifier |
| RoleName | Text(50) | NOT NULL, UNIQUE | Role name |
| Description | Text(255) | NULL | Role description |

**Indexes:**
- PK_tblRoles (PRIMARY KEY on RoleID)
- idx_tblRoles_RoleName (UNIQUE on RoleName)

**Default Roles:**
- Administrator (full access)
- Editor (read, create, update)
- Viewer (read only)
- Guest (limited read)

### tblUserRoles Table (Junction Table)

| Column | Data Type | Constraints | Description |
|--------|-----------|-------------|-------------|
| UserRoleID | AutoNumber | PRIMARY KEY | Unique assignment identifier |
| UserID | Long | NOT NULL, FK → tblUsers | User reference |
| RoleID | Long | NOT NULL, FK → tblRoles | Role reference |
| AssignedDate | DateTime | NOT NULL | Assignment timestamp |

**Indexes:**
- PK_tblUserRoles (PRIMARY KEY on UserRoleID)
- idx_tblUserRoles_User (on UserID)
- idx_tblUserRoles_Role (on RoleID)
- UQ_tblUserRoles_UserRole (UNIQUE on UserID, RoleID)

**Relationships:**
- FK_UserRoles_Users: UserID → tblUsers.UserID (Cascade Delete)
- FK_UserRoles_Roles: RoleID → tblRoles.RoleID (Cascade Delete)

### tblPermissions Table

| Column | Data Type | Constraints | Description |
|--------|-----------|-------------|-------------|
| PermissionID | AutoNumber | PRIMARY KEY | Unique permission identifier |
| RoleID | Long | NOT NULL, FK → tblRoles | Role reference |
| ObjectName | Text(100) | NOT NULL | Table/query/form name |
| ObjectType | Text(20) | NOT NULL | "Table", "Query", "Form", "Report" |
| CanRead | Yes/No | NOT NULL, DEFAULT FALSE | Read permission |
| CanCreate | Yes/No | NOT NULL, DEFAULT FALSE | Create permission |
| CanUpdate | Yes/No | NOT NULL, DEFAULT FALSE | Update permission |
| CanDelete | Yes/No | NOT NULL, DEFAULT FALSE | Delete permission |

**Indexes:**
- PK_tblPermissions (PRIMARY KEY on PermissionID)
- idx_tblPermissions_Role (on RoleID)
- idx_tblPermissions_Object (on ObjectName, ObjectType)
- UQ_tblPermissions_RoleObject (UNIQUE on RoleID, ObjectName, ObjectType)

**Relationships:**
- FK_Permissions_Roles: RoleID → tblRoles.RoleID (Cascade Delete)

### tblLoginHistory Table (Optional)

| Column | Data Type | Constraints | Description |
|--------|-----------|-------------|-------------|
| LoginID | AutoNumber | PRIMARY KEY | Unique login identifier |
| UserID | Long | NOT NULL, FK → tblUsers | User reference |
| LoginDate | DateTime | NOT NULL | Login timestamp |
| LogoutDate | DateTime | NULL | Logout timestamp |
| IPAddress | Text(45) | NULL | IPv4/IPv6 address |

**Indexes:**
- PK_tblLoginHistory (PRIMARY KEY on LoginID)
- idx_tblLoginHistory_User (on UserID)
- idx_tblLoginHistory_Date (on LoginDate)

**Relationships:**
- FK_LoginHistory_Users: UserID → tblUsers.UserID (Cascade Delete)

---

## Implementation Plan

### Phase 1: CreateSecuritySchemaAsync (Day 1 - 4 hours)

**Service Method:**
```csharp
public async Task<SecuritySchemaInfo> CreateSecuritySchemaAsync(
    string key,
    bool includeLoginHistory = true)
{
    // 1. Validate connection
    // 2. Create tblUsers with indexes
    // 3. Create tblRoles with indexes + default roles
    // 4. Create tblUserRoles with indexes and FKs
    // 5. Create tblPermissions with indexes and FKs
    // 6. Optional: Create tblLoginHistory with indexes and FKs
    // 7. Return SecuritySchemaInfo
}
```

**Key Considerations:**
- Use non-parameterized SQL for INSERT (lesson from Phase 6.3.1)
- Use `_oleDbService.CreateIndex()` not `_adoxService` (lesson from Phase 6.3.1)
- Refresh connection after CREATE TABLE (lesson from Phase 6.3.1)
- Default roles: Insert Administrator, Editor, Viewer, Guest

**Unit Tests (10 tests):**
- CreateSecuritySchema_WithValidConnection_CreatesAllTables
- CreateSecuritySchema_WithLoginHistory_CreatesHistoryTable
- CreateSecuritySchema_WithoutLoginHistory_SkipsHistoryTable
- CreateSecuritySchema_WhenNotConnected_ThrowsException
- CreateSecuritySchema_WhenSchemaExists_ThrowsException
- CreateSecuritySchema_CreatesDefaultRoles
- CreateSecuritySchema_CreatesIndexes
- CreateSecuritySchema_CreatesRelationships
- CreateSecuritySchema_WithConnectionError_ThrowsException
- CreateSecuritySchema_ReturnsCorrectSchemaInfo

---

### Phase 2: CreateUserAsync (Day 1-2 - 3 hours)

**Service Method:**
```csharp
public async Task<int> CreateUserAsync(
    string key,
    string userName,
    string? fullName = null,
    string? email = null,
    string[]? roles = null)
{
    // 1. Validate connection
    // 2. Check tblUsers exists
    // 3. Validate userName not empty
    // 4. Check userName not exists (UNIQUE constraint)
    // 5. INSERT into tblUsers (non-parameterized)
    // 6. Get UserID (SELECT @@IDENTITY)
    // 7. If roles provided, assign each role
    // 8. Return UserID
}
```

**Key Considerations:**
- Use non-parameterized INSERT with embedded values
- Escape single quotes in strings: `.Replace("'", "''")`
- Use Access date format: `#MM/dd/yyyy HH:mm:ss#`
- Validate roles exist before assignment

**Unit Tests (10 tests):**
- CreateUser_WithValidParameters_InsertsUser
- CreateUser_WithRoles_AssignsRoles
- CreateUser_WithoutOptionalFields_InsertsWithNulls
- CreateUser_WhenUserNameExists_ThrowsException
- CreateUser_WhenNotConnected_ThrowsException
- CreateUser_WhenSchemaNotExists_ThrowsException
- CreateUser_WithEmptyUserName_ThrowsException
- CreateUser_WithInvalidRoles_ThrowsException
- CreateUser_WithEmailAndFullName_InsertsBoth
- CreateUser_ReturnsCorrectUserID

---

### Phase 3: AssignRoleAsync (Day 2 - 2 hours)

**Service Method:**
```csharp
public async Task<bool> AssignRoleAsync(
    string key,
    string userName,
    string roleName)
{
    // 1. Validate connection
    // 2. Get UserID from userName
    // 3. Get RoleID from roleName
    // 4. Check assignment not exists
    // 5. INSERT into tblUserRoles (non-parameterized)
    // 6. Return true
}
```

**Key Considerations:**
- Handle case: user doesn't exist → throw exception
- Handle case: role doesn't exist → throw exception
- Handle case: assignment already exists → return false or throw
- Use non-parameterized INSERT

**Unit Tests (8 tests):**
- AssignRole_WithValidParameters_AssignsRole
- AssignRole_WhenUserNotExists_ThrowsException
- AssignRole_WhenRoleNotExists_ThrowsException
- AssignRole_WhenAlreadyAssigned_ReturnsFalse
- AssignRole_WhenNotConnected_ThrowsException
- AssignRole_WhenSchemaNotExists_ThrowsException
- AssignRole_WithMultipleRoles_AssignsAll
- AssignRole_ReturnsTrue

---

### Phase 4: SetPermissionAsync (Day 2-3 - 3 hours)

**Service Method:**
```csharp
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
    // 1. Validate connection
    // 2. Get RoleID from roleName
    // 3. Validate objectType ("Table", "Query", "Form", "Report")
    // 4. Check permission exists (UPDATE if exists, INSERT if not)
    // 5. INSERT/UPDATE tblPermissions (non-parameterized)
    // 6. Return PermissionID
}
```

**Key Considerations:**
- Validate objectType against enum
- Use UPSERT pattern: try UPDATE, if 0 rows then INSERT
- Use non-parameterized SQL

**Unit Tests (10 tests):**
- SetPermission_WithValidParameters_SetsPermission
- SetPermission_WhenRoleNotExists_ThrowsException
- SetPermission_WithInvalidObjectType_ThrowsException
- SetPermission_WhenPermissionExists_UpdatesPermission
- SetPermission_WithAllPermissions_SetsAll
- SetPermission_WithReadOnly_SetsReadOnly
- SetPermission_WhenNotConnected_ThrowsException
- SetPermission_WhenSchemaNotExists_ThrowsException
- SetPermission_ReturnsCorrectPermissionID
- SetPermission_ForMultipleObjects_WorksCorrectly

---

### Phase 5: CheckUserPermissionAsync (Day 3 - 3 hours)

**Service Method:**
```csharp
public async Task<PermissionCheckResult> CheckUserPermissionAsync(
    string key,
    string userName,
    string objectName,
    string operation)
{
    // 1. Validate connection
    // 2. Get UserID from userName
    // 3. Get user's roles (JOIN tblUserRoles)
    // 4. Get permissions for roles + object (JOIN tblPermissions)
    // 5. Check operation permission (Read/Create/Update/Delete)
    // 6. Return PermissionCheckResult with details
}
```

**Key Considerations:**
- Operation validation: "Read", "Create", "Update", "Delete"
- Multi-role: user has permission if ANY role grants it
- Return detailed reason (which role granted, or why denied)

**Unit Tests (12 tests):**
- CheckUserPermission_WithReadPermission_ReturnsTrue
- CheckUserPermission_WithoutPermission_ReturnsFalse
- CheckUserPermission_WithMultipleRoles_UsesAnyRole
- CheckUserPermission_WhenUserNotExists_ReturnsFalse
- CheckUserPermission_WhenObjectNotInPermissions_ReturnsFalse
- CheckUserPermission_WithInvalidOperation_ThrowsException
- CheckUserPermission_ForAdminRole_ReturnsTrue
- CheckUserPermission_ForGuestRole_LimitedAccess
- CheckUserPermission_ReturnsCorrectReason
- CheckUserPermission_WhenNotConnected_ThrowsException
- CheckUserPermission_WhenSchemaNotExists_ThrowsException
- CheckUserPermission_WithInactiveUser_ReturnsFalse

---

### Phase 6: Integration Tests (Day 4 - 4 hours)

**Test Scenarios:**

1. **CompleteSecurityWorkflow_CreateSchemaUserRole_WorksCorrectly**
   - Create security schema
   - Create user
   - Assign role
   - Set permission
   - Check permission
   - Verify all operations succeed

2. **SecuritySchema_MultipleUsersAndRoles_WorksCorrectly**
   - Create schema
   - Create 3 users
   - Create custom role
   - Assign different roles to users
   - Set permissions for custom role
   - Verify permission checks work for all users

3. **PermissionInheritance_MultipleRoles_GrantsHighestPermission**
   - Create schema
   - Create user
   - Assign Viewer role (read only)
   - Assign Editor role (read + update)
   - Set permissions for both roles
   - Verify user gets combined permissions

4. **SecuritySchema_LoginHistory_TracksLogins**
   - Create schema with login history
   - Create user
   - Log login event
   - Log logout event
   - Query login history
   - Verify history recorded

5. **PermissionDenial_UnauthorizedUser_BlocksAccess**
   - Create schema
   - Create user with Guest role
   - Set limited permissions
   - Check CRUD operations
   - Verify only allowed operations permitted

---

### Phase 7: Documentation (Day 4-5 - 3 hours)

**File:** `docs/user/SECURITY_MANAGEMENT_GUIDE.md`

**Sections:**
1. Introduction to RBAC in Access
2. Security Schema Overview
3. Creating Security Schema
4. User Management
5. Role Management
6. Permission Management
7. Permission Checking
8. Best Practices
9. Compliance Considerations (HIPAA, GDPR, SOX)
10. Troubleshooting

---

## Testing Strategy

### Unit Test Coverage Target: 40+ tests

**Distribution:**
- CreateSecuritySchemaAsync: 10 tests
- CreateUserAsync: 10 tests
- AssignRoleAsync: 8 tests
- SetPermissionAsync: 10 tests
- CheckUserPermissionAsync: 12 tests

### Integration Test Coverage: 5+ tests

**Focus Areas:**
- Complete workflows
- Multi-user scenarios
- Permission inheritance
- Login history tracking
- Access denial scenarios

---

## Key Lessons from Phase 6.3.1

### ✅ Apply These Patterns

1. **Non-Parameterized SQL** - Use embedded values for INSERT/UPDATE after DDL
2. **Service Layer Architecture** - Use `_oleDbService.CreateIndex()` not `_adoxService`
3. **Connection Refresh** - Call `RefreshConnectionAfterAdoxOperation()` after CREATE TABLE
4. **Timestamp Delays** - Add delays if chronological ordering required
5. **TDD Approach** - Write tests first, implement to pass tests

### 🚫 Avoid These Pitfalls

1. Don't use parameterized queries immediately after CREATE TABLE
2. Don't call ADOX services directly (bypasses connection refresh)
3. Don't forget to escape single quotes in embedded SQL
4. Don't skip integration tests (they catch real issues)

---

## Timeline

**Total Effort:** 5-7 days

| Phase | Effort | Deliverable |
|-------|--------|-------------|
| CreateSecuritySchemaAsync | 4 hours | Method + 10 unit tests |
| CreateUserAsync | 3 hours | Method + 10 unit tests |
| AssignRoleAsync | 2 hours | Method + 8 unit tests |
| SetPermissionAsync | 3 hours | Method + 10 unit tests |
| CheckUserPermissionAsync | 3 hours | Method + 12 unit tests |
| Integration Tests | 4 hours | 5+ end-to-end tests |
| Documentation | 3 hours | SECURITY_MANAGEMENT_GUIDE.md |
| **Total** | **22 hours** | **5 methods, 50 tests, guide** |

---

## Success Metrics

- ✅ All 5 service methods implemented
- ✅ All 5 MCP tools functional
- ✅ 50+ tests passing (40 unit + 5 integration + buffer)
- ✅ 100% test pass rate (548/548 → 598+/598+)
- ✅ User guide complete (~1,000 lines)
- ✅ No regressions in existing tests
- ✅ Build passing with 0 errors

---

## Next Steps After Completion

After Phase 6.3.2 completes:

**Option A:** Phase 6.3.3 - Database Health & Validation Tools (5 tools)
**Option B:** Finish Sprint 3 - Comprehensive Test Database (20% remaining)
**Option C:** Release v1.2.0-beta with Phase 6.3.1 + 6.3.2

**Recommendation:** Continue to Phase 6.3.3 to complete full Phase 6.3, then release v1.2.0.

---

**Document Version:** 1.0
**Last Updated:** 2025-10-10
**Status:** Ready to Implement
