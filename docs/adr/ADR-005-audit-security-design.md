# ADR-005: Audit Trail, Security & Health Management Design

**Status:** Accepted

**Date:** 2025-10-10

**Deciders:** Project Lead, Development Team

**Technical Story:** Phase 6.3 - Audit & Security Enhancements

---

## Context

The Access MCP Server needs comprehensive audit trail, security management, and database health tools to support compliance requirements (GDPR, HIPAA, SOX, PCI DSS) and database maintenance. We need to decide on the architecture and implementation patterns for these 16 new tools.

### Problem

Organizations using Access databases need to:
- Track all data changes for compliance and debugging
- Implement role-based access control (RBAC) for security
- Monitor database health and detect integrity issues
- Validate data types and referential integrity
- Support regulatory compliance requirements

Without these capabilities, the MCP server cannot support enterprise and regulated environments.

### Constraints

- Must work with both .accdb and .mdb formats
- Must not require VBA for basic functionality
- Must be accessible via MCP protocol only
- Must integrate with existing service layer
- Must maintain backward compatibility
- Must support both comprehensive and simplified approaches
- Performance must be acceptable for large databases (1GB+)

---

## Decision

We will implement a **tri-partite system** with 16 new tools organized into three categories:

1. **Audit Trail Tools** (6 tools) - Allen Browne comprehensive method + simplified alternatives
2. **Security Management Tools** (5 tools) - Role-Based Access Control (RBAC) schema
3. **Database Health Tools** (5 tools) - Integrity validation and health monitoring

### Architecture Components

#### 1. New Service: IAuditSecurityService

**Lifetime:** Singleton (shares connection registry)

**Responsibilities:**
- Audit table creation and management
- Security schema creation and management
- Database health analysis and validation

**Design Pattern:** Service facade over existing IOleDbService

#### 2. New Models: AuditSecurityModels.cs

18 model classes organized by category:
- **Audit:** AuditTableInfo, AuditRecord, AuditValidationResult, ErrorLogInfo
- **Security:** UserInfo, RoleInfo, PermissionInfo, PermissionCheckResult, SecuritySchemaInfo
- **Health:** OrphanedRecord, IntegrityValidationResult, DatabaseHealthReport, DatabaseMetrics, etc.

#### 3. Tool Layer: AuditSecurityTools.cs

16 MCP tools following standard patterns:
- Parameter validation via ValidationHelper
- Response formatting via CallToolResultFactory
- Error handling with proper categories
- No infrastructure parameter leakage

---

## Considered Options

### Audit Trail Implementation

#### Option 1: VBA-Based Triggers

**Description:**
Use VBA Form_AfterUpdate, Form_AfterInsert, etc. triggers

**Pros:**
- Automatic logging
- Standard Access pattern
- Integrated with forms

**Cons:**
- **Not accessible via MCP** (critical)
- Requires VBA maintenance
- Tied to UI layer
- Doesn't work for programmatic changes
- Hard to test

**Decision:** ❌ Rejected - VBA not accessible via MCP protocol

#### Option 2: External Audit System

**Description:**
Log to external database or file system

**Pros:**
- Separate audit storage
- Could support multiple databases
- More scalable

**Cons:**
- **Tight coupling issues**
- Complex configuration
- Additional dependencies
- Slower performance
- Doesn't work offline

**Decision:** ❌ Rejected - Too complex, external dependencies

#### Option 3: Allen Browne Comprehensive Method

**Description:**
Create mirrored audit table with metadata fields (audID, audType, audDate, audUser)

**Pros:**
- ✅ **Industry standard for Access**
- ✅ Complete before/after snapshots
- ✅ Continuous sequence (tampering detection)
- ✅ Self-contained (no external deps)
- ✅ Works with all data access methods
- ✅ Excellent for compliance

**Cons:**
- Requires more storage
- Manual logging via MCP tools
- Slightly more complex setup

**Decision:** ✅ **Selected as primary method**

#### Option 4: Simplified Audit Fields

**Description:**
Add CreateBy/CreateDate/ModBy/ModDate to existing tables

**Pros:**
- ✅ Lightweight
- ✅ Quick setup
- ✅ Less storage
- ✅ Good for non-critical tables

**Cons:**
- Only tracks create/modify, not deletes
- No before/after values
- Limited compliance support

**Decision:** ✅ **Selected as alternative method** (for less critical tables)

---

### Security Management Implementation

#### Option 1: Built-in Access Security (.mdw)

**Description:**
Use Access workgroup security system

**Pros:**
- Built into Access
- User/group management
- Object permissions

**Cons:**
- **Only works with .mdb** (not .accdb)
- **Deprecated by Microsoft**
- Complex user management
- Not MCP-accessible
- Difficult to automate

**Decision:** ❌ Rejected - Deprecated, .mdb only

#### Option 2: Custom Security Schema (RBAC)

**Description:**
Create tblUsers, tblRoles, tblPermissions schema with CRUD permissions

**Pros:**
- ✅ **Works with .accdb and .mdb**
- ✅ Fully MCP-accessible
- ✅ Flexible RBAC model
- ✅ Easy to query programmatically
- ✅ Standard database pattern
- ✅ Supports multi-role users

**Cons:**
- Requires manual enforcement in applications
- Not enforced by Access engine

**Decision:** ✅ **Selected** - Modern, flexible, MCP-accessible

**Security Schema Design:**
- **tblUsers** - User accounts (UserName, FullName, Email, IsActive)
- **tblRoles** - Security roles (Administrator, Editor, Viewer, Guest + custom)
- **tblUserRoles** - Many-to-many junction (users can have multiple roles)
- **tblPermissions** - Object-level CRUD permissions (canRead, canCreate, canUpdate, canDelete)
- **tblLoginHistory** - Optional login tracking

**Permission Model:** Permissive (ANY role grants permission)

---

### Database Health Implementation

#### Option 1: Manual Queries Only

**Description:**
Provide query tools, let users write SQL for validation

**Pros:**
- Flexible
- No preset assumptions

**Cons:**
- Requires SQL expertise
- Inconsistent validation
- No recommendations
- Error-prone

**Decision:** ❌ Rejected - Too manual, not user-friendly

#### Option 2: Comprehensive Health Service

**Description:**
Automated validation with recommendations

**Pros:**
- ✅ **Automated detection**
- ✅ Actionable recommendations
- ✅ Standard health metrics
- ✅ Orphaned record detection
- ✅ Data type validation
- ✅ Integrity checking

**Cons:**
- More complex implementation
- Performance overhead for large DBs

**Decision:** ✅ **Selected** - Automated, comprehensive, valuable

**Health Checks Implemented:**
1. **FindOrphanedRecordsAsync** - Invalid foreign key detection
2. **ValidateReferentialIntegrityAsync** - All relationships validation
3. **AnalyzeDatabaseHealthAsync** - Multi-dimensional health assessment
4. **GetDatabaseMetricsAsync** - Performance and size metrics
5. **ValidateDataTypesAsync** - Data type misuse detection

---

## Implementation Details

### Key Design Decisions

#### 1. Non-Parameterized SQL After DDL

**Problem:** Parameterized queries fail immediately after CREATE TABLE due to schema cache

**Solution:** Use embedded SQL with escaped values for INSERT/UPDATE after DDL operations

**Pattern:**
```csharp
// After CREATE TABLE
_adoxService.RefreshConnectionAfterAdoxOperation(key);

// Use non-parameterized INSERT
var sql = $"INSERT INTO tblUsers (UserName, FullName) " +
          $"VALUES ('{userName.Replace("'", "''")}', '{fullName.Replace("'", "''")}')";
```

**Rationale:** Lesson learned from Phase 6.3.1 implementation

#### 2. Index Creation via IOleDbService

**Problem:** Direct ADOX calls bypass connection refresh

**Solution:** Use `_oleDbService.CreateIndex()` wrapper

**Rationale:** Service layer handles connection refresh automatically

#### 3. Timestamp Delays for Chronological Ordering

**Problem:** Audit records created too quickly have same timestamp

**Solution:** Add `Task.Delay(50)` between inserts when order matters

**Rationale:** Ensures chronological ordering in audit trails

#### 4. Allen Browne Field Nullability

**Problem:** Source table fields may have constraints incompatible with audit table

**Solution:** All source fields nullable in audit table

**Rationale:** Audit table stores partial snapshots (EditFrom may have different fields than EditTo)

### Compliance Support

**GDPR Requirements:**
- ✅ Audit trail for data access/modification
- ✅ User identification in audit records
- ✅ Data deletion tracking ("Delete" audit type)

**HIPAA Requirements:**
- ✅ Complete audit trail for PHI access
- ✅ User authentication tracking
- ✅ Integrity validation

**SOX Requirements:**
- ✅ Tamper-evident audit trail (continuous sequence)
- ✅ Audit trail validation
- ✅ Before/after value tracking

**PCI DSS Requirements:**
- ✅ Access control via RBAC
- ✅ Audit trail for cardholder data
- ✅ User account management

---

## Consequences

### Positive

1. **Compliance Support** - Enables regulatory compliance for enterprises
2. **Standard Patterns** - Allen Browne method is industry-standard for Access
3. **Flexibility** - Two audit methods (comprehensive + simplified) for different needs
4. **Modern Security** - RBAC works with both .accdb and .mdb
5. **Automated Health** - Reduces manual database maintenance
6. **MCP-First Design** - All features accessible via MCP protocol
7. **Backward Compatible** - No breaking changes to existing tools
8. **Testable** - Comprehensive test coverage (166 new tests)

### Negative

1. **Storage Overhead** - Audit tables require additional space (mitigated by simplified option)
2. **Manual Enforcement** - Security permissions must be checked by applications
3. **Performance Impact** - Health analysis can be slow on large databases (mitigated by optional table filtering)
4. **Learning Curve** - Users must understand RBAC and audit concepts
5. **No Automatic Logging** - Audit events must be logged manually via MCP tools (VBA limitation)

### Mitigation Strategies

**Storage Overhead:**
- Provide simplified audit method for less critical tables
- Document audit table maintenance strategies
- Support audit table archiving workflows

**Manual Enforcement:**
- Document permission checking patterns
- Provide `check_user_permission` tool for easy verification
- Example code in user guides

**Performance Impact:**
- Support table-specific validation (not always full DB)
- Provide progress indication in tool descriptions
- Document performance characteristics

**Learning Curve:**
- Comprehensive user guides (3 guides: Audit, Security, Health)
- Tutorial with step-by-step examples
- Common workflow documentation

---

## Alternatives Considered But Rejected

### 1. Row-Level Security via Views

**Rationale for rejection:** Overly complex, performance issues, hard to manage via MCP

### 2. Blockchain-Based Audit Trail

**Rationale for rejection:** Overkill for Access databases, complex, no clear benefit

### 3. Third-Party Audit Tools Integration

**Rationale for rejection:** External dependencies, licensing, not self-contained

### 4. Database Triggers Instead of Manual Logging

**Rationale for rejection:** Access doesn't support database triggers (only VBA form triggers)

---

## Related Decisions

- **ADR-001** - ADOX for DDL (audit table creation uses ADOX)
- **ADR-002** - COM Without PIA (not needed for Phase 6.3)
- **ADR-003** - Service Layer Design (IAuditSecurityService follows established patterns)
- **ADR-004** - Stdio Transport (all 16 tools use stdio MCP transport)

---

## References

### Documentation

- **Allen Browne Audit Trail Article** - http://allenbrowne.com/ser-64.html (industry standard)
- **Access Security Best Practices** - Microsoft Access documentation
- **RBAC Design Patterns** - Standard database security patterns

### Standards

- **GDPR** - General Data Protection Regulation
- **HIPAA** - Health Insurance Portability and Accountability Act
- **SOX** - Sarbanes-Oxley Act
- **PCI DSS** - Payment Card Industry Data Security Standard

### Implementation

- **Phase 6.3 Feature Plan** - docs/project/FEATURE_PLAN_AUDIT_SECURITY.md
- **Phase 6.3.2 Plan** - docs/project/PHASE_6.3.2_PLAN.md
- **User Guides:**
  - docs/user/AUDIT_TRAIL_GUIDE.md
  - docs/guides/SECURITY_MANAGEMENT_GUIDE.md
  - docs/guides/DATABASE_HEALTH_GUIDE.md

---

## Decision Log

| Date | Decision | Rationale |
|------|----------|-----------|
| 2025-10-10 | Use Allen Browne comprehensive method | Industry standard, complete audit trail |
| 2025-10-10 | Provide simplified audit alternative | Flexibility for less critical tables |
| 2025-10-10 | Implement RBAC security schema | Modern, flexible, MCP-accessible |
| 2025-10-10 | Automated health analysis | Reduce manual maintenance burden |
| 2025-10-10 | Non-parameterized SQL after DDL | Avoid schema cache issues |
| 2025-10-10 | Use IOleDbService for indexes | Proper connection refresh handling |

---

**Status:** Accepted and Implemented (Phase 6.3.1-6.3.3 complete)

**Last Updated:** 2025-10-10

**Next Review:** v1.3.0 planning (evaluate user feedback on Phase 6.3 tools)
