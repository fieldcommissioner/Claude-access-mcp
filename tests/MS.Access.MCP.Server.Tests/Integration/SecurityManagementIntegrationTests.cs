using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MS.Access.MCP.Server.Configuration;
using MS.Access.MCP.Server.Services;
using Xunit;

namespace MS.Access.MCP.Server.Tests.Integration;

/// <summary>
/// Integration tests for Security Management using a real Access database.
/// These tests verify end-to-end RBAC functionality with actual database operations.
/// </summary>
public class SecurityManagementIntegrationTests : IDisposable
{
    private readonly string _testDatabasePath;
    private readonly IOleDbService _oleDbService;
    private readonly IAdoxService _adoxService;
    private readonly IAuditSecurityService _auditSecurityService;
    private readonly IConnectionRegistry _connectionRegistry;
    private readonly string _testConnectionKey;

    public SecurityManagementIntegrationTests()
    {
        // Path to test database
        _testDatabasePath = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "..", "..", "..", "..",
                "TestDatabases", "Minimal.accdb"
            )
        );

        // Verify database exists
        if (!File.Exists(_testDatabasePath))
        {
            throw new FileNotFoundException(
                $"Test database not found at: {_testDatabasePath}"
            );
        }

        // Initialize services
        _connectionRegistry = new ConnectionRegistry();
        _adoxService = new AdoxService(NullLogger<AdoxService>.Instance);
        var options = Options.Create(new AccessMcpOptions());
        var oleDbLogger = NullLogger<OleDbService>.Instance;
        _oleDbService = new OleDbService(_connectionRegistry, _adoxService, options, oleDbLogger);

        var auditLogger = NullLogger<AuditSecurityService>.Instance;
        _auditSecurityService = new AuditSecurityService(
            _connectionRegistry, _oleDbService, _adoxService, options, auditLogger);

        _testConnectionKey = $"test_{Guid.NewGuid():N}";

        // Connect to database
        _oleDbService.Connect(_testConnectionKey, _testDatabasePath, false);
    }

    public void Dispose()
    {
        // Clean up security tables if they exist
        try
        {
            var securityTables = new[] { "tblLoginHistory", "tblPermissions", "tblUserRoles", "tblRoles", "tblUsers" };
            foreach (var table in securityTables)
            {
                if (_oleDbService.TableExists(_testConnectionKey, table))
                {
                    _oleDbService.ExecuteNonQuery(_testConnectionKey, $"DROP TABLE [{table}]");
                }
            }

            _oleDbService.Disconnect(_testConnectionKey);
        }
        catch
        {
            // Ignore cleanup errors
        }

        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task CompleteWorkflow_CreateSchemaAndUsers_WorksEndToEnd()
    {
        // This test verifies the complete RBAC workflow:
        // 1. Create security schema
        // 2. Create users
        // 3. Assign roles
        // 4. Set permissions
        // 5. Check permissions

        // Step 1: Create security schema
        var schemaResult = await _auditSecurityService.CreateSecuritySchemaAsync(
            _testConnectionKey,
            includeLoginHistory: true
        );

        Assert.NotNull(schemaResult);
        Assert.Equal(5, schemaResult.TablesCreated.Count);
        Assert.True(_oleDbService.TableExists(_testConnectionKey, "tblUsers"));
        Assert.True(_oleDbService.TableExists(_testConnectionKey, "tblRoles"));
        Assert.True(_oleDbService.TableExists(_testConnectionKey, "tblUserRoles"));
        Assert.True(_oleDbService.TableExists(_testConnectionKey, "tblPermissions"));
        Assert.True(_oleDbService.TableExists(_testConnectionKey, "tblLoginHistory"));

        // Verify default roles were created
        var rolesQuery = _oleDbService.ExecuteQuery(
            _testConnectionKey,
            "SELECT COUNT(*) as RoleCount FROM [tblRoles]"
        );
        Assert.Equal(4, Convert.ToInt32(rolesQuery.Rows[0]["RoleCount"])); // Administrator, Editor, Viewer, Guest

        // Step 2: Create users
        var adminUserId = await _auditSecurityService.CreateUserAsync(
            _testConnectionKey,
            "admin.user",
            "Admin User",
            "admin@example.com",
            new[] { "Administrator" }
        );
        Assert.True(adminUserId > 0);

        var editorUserId = await _auditSecurityService.CreateUserAsync(
            _testConnectionKey,
            "editor.user",
            "Editor User",
            "editor@example.com",
            new[] { "Editor" }
        );
        Assert.True(editorUserId > 0);

        var viewerUserId = await _auditSecurityService.CreateUserAsync(
            _testConnectionKey,
            "viewer.user",
            "Viewer User",
            "viewer@example.com",
            new[] { "Viewer" }
        );
        Assert.True(viewerUserId > 0);

        // Step 3: Verify role assignments
        var adminRoles = _oleDbService.ExecuteQuery(
            _testConnectionKey,
            $"SELECT COUNT(*) as RoleCount FROM [tblUserRoles] WHERE [UserID] = {adminUserId}"
        );
        Assert.Equal(1, Convert.ToInt32(adminRoles.Rows[0]["RoleCount"]));

        // Step 4: Set permissions for a test table
        var testTableName = "Customers";

        // Administrator: Full access
        var adminPermId = await _auditSecurityService.SetPermissionAsync(
            _testConnectionKey,
            "Administrator",
            testTableName,
            "Table",
            canRead: true,
            canCreate: true,
            canUpdate: true,
            canDelete: true
        );
        Assert.True(adminPermId > 0);

        // Editor: Read, Create, Update
        var editorPermId = await _auditSecurityService.SetPermissionAsync(
            _testConnectionKey,
            "Editor",
            testTableName,
            "Table",
            canRead: true,
            canCreate: true,
            canUpdate: true,
            canDelete: false
        );
        Assert.True(editorPermId > 0);

        // Viewer: Read only
        var viewerPermId = await _auditSecurityService.SetPermissionAsync(
            _testConnectionKey,
            "Viewer",
            testTableName,
            "Table",
            canRead: true,
            canCreate: false,
            canUpdate: false,
            canDelete: false
        );
        Assert.True(viewerPermId > 0);

        // Step 5: Check permissions for each user

        // Admin can delete
        var adminDeleteCheck = await _auditSecurityService.CheckUserPermissionAsync(
            _testConnectionKey,
            "admin.user",
            testTableName,
            "Delete"
        );
        Assert.True(adminDeleteCheck.HasPermission);
        Assert.Contains("Administrator", adminDeleteCheck.Roles);

        // Editor can update
        var editorUpdateCheck = await _auditSecurityService.CheckUserPermissionAsync(
            _testConnectionKey,
            "editor.user",
            testTableName,
            "Update"
        );
        Assert.True(editorUpdateCheck.HasPermission);

        // Editor cannot delete
        var editorDeleteCheck = await _auditSecurityService.CheckUserPermissionAsync(
            _testConnectionKey,
            "editor.user",
            testTableName,
            "Delete"
        );
        Assert.False(editorDeleteCheck.HasPermission);

        // Viewer can read
        var viewerReadCheck = await _auditSecurityService.CheckUserPermissionAsync(
            _testConnectionKey,
            "viewer.user",
            testTableName,
            "Read"
        );
        Assert.True(viewerReadCheck.HasPermission);

        // Viewer cannot update
        var viewerUpdateCheck = await _auditSecurityService.CheckUserPermissionAsync(
            _testConnectionKey,
            "viewer.user",
            testTableName,
            "Update"
        );
        Assert.False(viewerUpdateCheck.HasPermission);
    }

    [Fact]
    public async Task MultiRoleUser_HasCombinedPermissions()
    {
        // Create schema
        await _auditSecurityService.CreateSecuritySchemaAsync(_testConnectionKey);

        // Create user without roles
        var userId = await _auditSecurityService.CreateUserAsync(
            _testConnectionKey,
            "multi.role.user",
            "Multi Role User"
        );

        // Assign multiple roles
        var assigned1 = await _auditSecurityService.AssignRoleAsync(
            _testConnectionKey,
            "multi.role.user",
            "Editor"
        );
        Assert.True(assigned1);

        var assigned2 = await _auditSecurityService.AssignRoleAsync(
            _testConnectionKey,
            "multi.role.user",
            "Viewer"
        );
        Assert.True(assigned2);

        // Set different permissions for different roles
        await _auditSecurityService.SetPermissionAsync(
            _testConnectionKey,
            "Editor",
            "TableA",
            "Table",
            canRead: true,
            canUpdate: true
        );

        await _auditSecurityService.SetPermissionAsync(
            _testConnectionKey,
            "Viewer",
            "TableB",
            "Table",
            canRead: true
        );

        // Verify user has access to both tables
        var tableACheck = await _auditSecurityService.CheckUserPermissionAsync(
            _testConnectionKey,
            "multi.role.user",
            "TableA",
            "Update"
        );
        Assert.True(tableACheck.HasPermission);
        Assert.Contains("Editor", tableACheck.Roles);
        Assert.Contains("Viewer", tableACheck.Roles);

        var tableBCheck = await _auditSecurityService.CheckUserPermissionAsync(
            _testConnectionKey,
            "multi.role.user",
            "TableB",
            "Read"
        );
        Assert.True(tableBCheck.HasPermission);
    }

    [Fact]
    public async Task PermissionUpdate_ModifiesExistingPermission()
    {
        // Create schema
        await _auditSecurityService.CreateSecuritySchemaAsync(_testConnectionKey);

        // Set initial permission (read only)
        var permId1 = await _auditSecurityService.SetPermissionAsync(
            _testConnectionKey,
            "Editor",
            "TestTable",
            "Table",
            canRead: true,
            canCreate: false,
            canUpdate: false,
            canDelete: false
        );

        // Update permission to include update
        var permId2 = await _auditSecurityService.SetPermissionAsync(
            _testConnectionKey,
            "Editor",
            "TestTable",
            "Table",
            canRead: true,
            canCreate: false,
            canUpdate: true,
            canDelete: false
        );

        // Should return same permission ID (UPSERT)
        Assert.Equal(permId1, permId2);

        // Verify permission was updated in database
        var permCheck = _oleDbService.ExecuteQuery(
            _testConnectionKey,
            $"SELECT [CanUpdate] FROM [tblPermissions] WHERE [PermissionID] = {permId1}"
        );
        Assert.True(Convert.ToBoolean(permCheck.Rows[0]["CanUpdate"]));
    }

    [Fact]
    public async Task InactiveUser_DeniedPermissions()
    {
        // Create schema and user
        await _auditSecurityService.CreateSecuritySchemaAsync(_testConnectionKey);
        var userId = await _auditSecurityService.CreateUserAsync(
            _testConnectionKey,
            "inactive.user",
            roles: new[] { "Editor" }
        );

        // Set permission
        await _auditSecurityService.SetPermissionAsync(
            _testConnectionKey,
            "Editor",
            "TestTable",
            "Table",
            canRead: true
        );

        // Deactivate user
        _oleDbService.ExecuteNonQuery(
            _testConnectionKey,
            $"UPDATE [tblUsers] SET [IsActive] = False WHERE [UserID] = {userId}"
        );

        // Check permission - should be denied
        var permCheck = await _auditSecurityService.CheckUserPermissionAsync(
            _testConnectionKey,
            "inactive.user",
            "TestTable",
            "Read"
        );

        Assert.False(permCheck.HasPermission);
        Assert.Contains("not active", permCheck.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DuplicateRoleAssignment_DoesNotCreateDuplicate()
    {
        // Create schema and user
        await _auditSecurityService.CreateSecuritySchemaAsync(_testConnectionKey);
        var userId = await _auditSecurityService.CreateUserAsync(
            _testConnectionKey,
            "test.user"
        );

        // Assign role first time
        var result1 = await _auditSecurityService.AssignRoleAsync(
            _testConnectionKey,
            "test.user",
            "Editor"
        );
        Assert.True(result1);

        // Try to assign same role again
        var result2 = await _auditSecurityService.AssignRoleAsync(
            _testConnectionKey,
            "test.user",
            "Editor"
        );
        Assert.False(result2); // Should return false for duplicate

        // Verify only one assignment exists
        var assignmentCount = _oleDbService.ExecuteQuery(
            _testConnectionKey,
            $"SELECT COUNT(*) as AssignmentCount FROM [tblUserRoles] WHERE [UserID] = {userId}"
        );
        Assert.Equal(1, Convert.ToInt32(assignmentCount.Rows[0]["AssignmentCount"]));
    }

    [Fact]
    public async Task PermissionCheck_WithNoRoles_ReturnsFalse()
    {
        // Create schema and user (no roles)
        await _auditSecurityService.CreateSecuritySchemaAsync(_testConnectionKey);
        await _auditSecurityService.CreateUserAsync(
            _testConnectionKey,
            "norole.user"
        );

        // Check permission
        var permCheck = await _auditSecurityService.CheckUserPermissionAsync(
            _testConnectionKey,
            "norole.user",
            "TestTable",
            "Read"
        );

        Assert.False(permCheck.HasPermission);
        Assert.Contains("no roles", permCheck.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SchemaCreation_WithoutLoginHistory_SkipsHistoryTable()
    {
        // Create schema without login history
        var schemaResult = await _auditSecurityService.CreateSecuritySchemaAsync(
            _testConnectionKey,
            includeLoginHistory: false
        );

        Assert.Equal(4, schemaResult.TablesCreated.Count);
        Assert.False(schemaResult.TablesCreated.ContainsKey("tblLoginHistory"));
        Assert.False(_oleDbService.TableExists(_testConnectionKey, "tblLoginHistory"));
    }

    [Fact]
    public async Task MultipleObjectTypes_PermissionsWork()
    {
        // Create schema
        await _auditSecurityService.CreateSecuritySchemaAsync(_testConnectionKey);

        // Set permissions for different object types
        await _auditSecurityService.SetPermissionAsync(
            _testConnectionKey,
            "Editor",
            "CustomersTable",
            "Table",
            canRead: true
        );

        await _auditSecurityService.SetPermissionAsync(
            _testConnectionKey,
            "Editor",
            "SalesQuery",
            "Query",
            canRead: true
        );

        await _auditSecurityService.SetPermissionAsync(
            _testConnectionKey,
            "Editor",
            "ReportsForm",
            "Form",
            canRead: true
        );

        // Verify all permissions exist
        var permCount = _oleDbService.ExecuteQuery(
            _testConnectionKey,
            "SELECT COUNT(*) as PermCount FROM [tblPermissions] WHERE [RoleID] IN (SELECT [RoleID] FROM [tblRoles] WHERE [RoleName] = 'Editor')"
        );
        Assert.Equal(3, Convert.ToInt32(permCount.Rows[0]["PermCount"]));
    }

    [Fact]
    public async Task CreateUser_WithSpecialCharactersInName_HandlesCorrectly()
    {
        // Create schema
        await _auditSecurityService.CreateSecuritySchemaAsync(_testConnectionKey);

        // Create user with special characters (apostrophe handling test)
        var userId = await _auditSecurityService.CreateUserAsync(
            _testConnectionKey,
            "o'brien.user",
            "O'Brien User",
            "obrien@example.com"
        );

        Assert.True(userId > 0);

        // Verify user was created
        var userCheck = _oleDbService.ExecuteQuery(
            _testConnectionKey,
            $"SELECT [UserName] FROM [tblUsers] WHERE [UserID] = {userId}"
        );
        Assert.Equal("o'brien.user", userCheck.Rows[0]["UserName"].ToString());
    }
}
