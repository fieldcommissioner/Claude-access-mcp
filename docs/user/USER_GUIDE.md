# Access MCP Server - User Guide

**Version:** 1.2.0
**Last Updated:** 2025-10-10
**Audience:** End Users (non-developers)

---

## Welcome

This guide will help you install and use the Access MCP Server to enable Claude to work with your Microsoft Access databases. No programming experience required!

## Table of Contents

1. [What is Access MCP Server?](#what-is-access-mcp-server)
2. [What You'll Need](#what-youll-need)
3. [Installation](#installation)
4. [First Steps](#first-steps)
5. [Common Tasks](#common-tasks)
6. [Tips and Best Practices](#tips-and-best-practices)
7. [Troubleshooting](#troubleshooting)
8. [Implementing Audit Trails](#implementing-audit-trails)
9. [Managing Security](#managing-security)
10. [Database Health Monitoring](#database-health-monitoring)

---

## What is Access MCP Server?

Access MCP Server allows Claude (your AI assistant) to directly interact with Microsoft Access databases. With it, Claude can:

- **Read your data** - Query tables and view records
- **Modify your data** - Add, update, or delete records
- **Manage your schema** - Create or modify tables, relationships, and indexes
- **Work with VBA code** - View, edit, or export Visual Basic code
- **Manage forms and reports** - Inspect and export your Access forms and reports
- **Maintain your database** - Compact, repair, backup, and analyze your database
- **Track changes** - Implement audit trails to track who changed what and when
- **Manage security** - Set up role-based access control for users and permissions
- **Monitor health** - Detect orphaned records, validate integrity, and optimize performance

Think of it as giving Claude the ability to use Microsoft Access on your behalf, through conversation.

---

## What You'll Need

### Required Software

1. **Windows Computer**
   - Windows 10 or Windows 11 (64-bit)
   - Windows Server 2016 or later also works

2. **Claude Desktop**
   - Download from: https://claude.ai/download
   - Free to install and use

3. **Microsoft Access Database Engine**
   - Download from: https://www.microsoft.com/download/details.aspx?id=54920
   - Choose the **64-bit version**
   - This is required even if you don't have Microsoft Access installed

### Optional Software

4. **Microsoft Access** (optional)
   - Only needed if you want to work with VBA code or forms/reports
   - Basic database operations work without Access installed

---

## Installation

### Step 1: Install Prerequisites

1. **Install Claude Desktop**
   - Download and install from https://claude.ai/download
   - Follow the installation wizard
   - Sign in with your Anthropic account

2. **Install Access Database Engine**
   - Download the 64-bit version from Microsoft
   - Run the installer
   - Accept the license agreement
   - Complete the installation

### Step 2: Install Access MCP Server

**Option A: Using .mcpb Bundle (Easiest)**

1. Download the latest `access-mcp-server-v1.0.2.mcpb` file from:
   - https://github.com/fieldcommissioner/Claude-access-mcp/releases

2. In Claude Desktop:
   - Click the menu icon (≡) in the top left
   - Go to **Settings** → **Developer** → **MCP Servers**
   - Click **"Install from file"**
   - Select the `.mcpb` file you downloaded
   - Wait for installation to complete (may take a minute)

3. Restart Claude Desktop

4. Verify installation:
   - The Access MCP Server should appear in your MCP servers list
   - You should see "Connected" status

**Option B: Manual Installation (Advanced)**

If the .mcpb bundle doesn't work, see [packaging/README.md](../packaging/README.md) for manual installation instructions.

### Step 3: Test the Installation

Ask Claude:
```
Are you connected to the Access MCP Server?
```

Claude should confirm the connection and tell you about the available tools.

---

## First Steps

### Connecting to Your Database

1. **Locate your Access database file**
   - Find your `.accdb` or `.mdb` file
   - Note the full path (e.g., `C:\Users\YourName\Documents\MyDatabase.accdb`)

2. **Ask Claude to connect**:
   ```
   Please connect to my Access database at:
   C:\Users\YourName\Documents\MyDatabase.accdb
   ```

3. **Claude will connect** and confirm with a connection key

### Exploring Your Database

Once connected, try these questions:

**See what tables exist:**
```
What tables are in this database?
```

**View table structure:**
```
Show me the schema for the Customers table
```

**See relationships:**
```
What relationships exist between tables?
```

**View some data:**
```
Show me the first 10 records from the Orders table
```

---

## Common Tasks

### Querying Data

**Simple queries:**
```
Show me all customers from California
```

**Filtering and sorting:**
```
Show me products with price over $100, sorted by price descending
```

**Counting records:**
```
How many orders were placed in 2024?
```

**Joining tables:**
```
Show me all orders with customer names and order dates
```

### Modifying Data

**Adding records:**
```
Add a new customer:
- Name: John Smith
- Email: john@example.com
- Phone: 555-1234
```

**Updating records:**
```
Update the customer with ID 5 to change their email to newemail@example.com
```

**Deleting records:**
```
Delete all orders from before 2020
```

### Managing Tables

**Creating a table:**
```
Create a new table called Products with these columns:
- ProductID (AutoNumber, primary key)
- ProductName (Text, 50 characters)
- Price (Currency)
- InStock (Yes/No)
```

**Adding a column:**
```
Add a column called Description (Memo) to the Products table
```

**Creating relationships:**
```
Create a relationship between Orders.CustomerID and Customers.CustomerID
```

### Database Maintenance

**Backup your database:**
```
Create a backup of my database to:
C:\Backups\MyDatabase_Backup.accdb
```

**Compact and repair:**
```
Compact my database to reclaim space
```

**Analyze database health:**
```
Analyze my database and give me recommendations
```

**Get database information:**
```
Tell me about my database: size, number of tables, last modified date
```

### Working with VBA (Requires Microsoft Access)

**List VBA modules:**
```
What VBA modules are in this database?
```

**View VBA code:**
```
Show me the code in the UtilityFunctions module
```

**Export VBA for backup:**
```
Export all VBA code to text files in:
C:\Backups\VBA\
```

### Working with Forms and Reports (Requires Microsoft Access)

**List forms:**
```
What forms are in this database?
```

**Inspect a form:**
```
Show me the controls on the CustomerEntry form
```

**Export forms for version control:**
```
Export the CustomerEntry form to a text file
```

---

## Implementing Audit Trails

Audit trails track who changed what and when in your database - essential for compliance (GDPR, HIPAA, SOX) and debugging.

### Creating a Comprehensive Audit Table

The **Allen Browne method** creates a separate audit table that mirrors your source table:

```
Create an audit table for my Customers table using the comprehensive method
```

This creates:
- `Customers_Audit` table with all customer fields
- Special audit fields: `audID`, `audType`, `audDate`, `audUser`
- Audit types: "Insert", "EditFrom", "EditTo", "Delete"

**What you get:**
- Complete before/after snapshots for updates
- Continuous sequence (detects tampering)
- Full change history

### Adding Simple Audit Fields

For less critical tables, add audit fields directly to the table:

```
Add audit fields to my Products table
```

This adds:
- `CreateBy` - Who created the record
- `CreateDate` - When it was created
- `ModBy` - Who last modified it
- `ModDate` - When it was modified

**Simpler but:**
- Doesn't track deletions
- Doesn't show before/after values
- Less suitable for compliance

### Logging Audit Events

After setting up audit tables, manually log changes:

```
Log an audit event:
- Audit table: Customers_Audit
- Type: Insert
- User: john.smith
- Customer data: ID=123, Name="Acme Corp", City="Boston"
```

### Querying Audit History

See what changed:

```
Show me all changes to customer ID 123 from last month
```

```
Show me all deletions from the Orders table in 2024
```

### Validating Audit Integrity

Check for tampering:

```
Validate the integrity of the Customers_Audit table
```

This checks for:
- Gaps in the sequence (missing audID values)
- Date inconsistencies
- Potential tampering

### Creating Error Log Tables

Track application errors:

```
Create an error log table called tblErrors
```

**For detailed guidance:** See [AUDIT_TRAIL_GUIDE.md](AUDIT_TRAIL_GUIDE.md)

---

## Managing Security

Set up role-based access control (RBAC) to manage who can do what in your database.

### Creating the Security Schema

First, create the security tables:

```
Create a security schema in my database with login history tracking
```

This creates 5 tables:
- `tblUsers` - User accounts
- `tblRoles` - Security roles (Administrator, Editor, Viewer, Guest)
- `tblUserRoles` - User-role assignments
- `tblPermissions` - Object-level permissions
- `tblLoginHistory` - Login tracking (optional)

### Creating User Accounts

Add users to your database:

```
Create a user:
- Username: john.smith
- Full name: John Smith
- Email: john@example.com
- Roles: Editor
```

### Assigning Roles

Give users multiple roles:

```
Assign the Administrator role to user john.smith
```

**Default Roles:**
- **Administrator** - Full access to everything
- **Editor** - Can read, create, and update
- **Viewer** - Read-only access
- **Guest** - Limited read access

You can also create custom roles.

### Setting Permissions

Configure what each role can do:

```
Set permissions for the Editor role on the Customers table:
- Can read: Yes
- Can create: Yes
- Can update: Yes
- Can delete: No
```

```
Set read-only permissions for Viewer role on all tables
```

### Checking Permissions

Before allowing an operation, check permissions:

```
Check if user john.smith can update the Orders table
```

```
Can user mary.jones delete records from the Customers table?
```

**Response will show:**
- Whether permission is granted
- Which role(s) granted it
- Why it was denied (if denied)

### Permission Model

**Multi-role users:**
- Users can have multiple roles
- If ANY role grants permission, user has that permission
- Inactive users are denied all permissions

**Best Practices:**
- Use the principle of least privilege
- Assign multiple roles for flexibility
- Regular audit user permissions

**For detailed guidance:** See [SECURITY_MANAGEMENT_GUIDE.md](../guides/SECURITY_MANAGEMENT_GUIDE.md)

---

## Database Health Monitoring

Monitor your database health, detect issues, and get optimization recommendations.

### Finding Orphaned Records

Detect records with invalid foreign keys:

```
Find orphaned records in the Orders table where CustomerID doesn't exist in Customers
```

**Example:**
- Child table: Orders
- Foreign key: CustomerID
- Parent table: Customers
- Primary key: CustomerID

**Results show:**
- Which orders have invalid customer IDs
- What those invalid IDs are
- How many orphaned records exist

### Validating Referential Integrity

Check all relationships at once:

```
Validate referential integrity for my entire database
```

Or for a specific table:

```
Check integrity for the Orders table and its relationships
```

**This checks:**
- Orphaned child records
- Missing parent records
- Circular reference issues
- Cascade delete safety

### Analyzing Database Health

Get a comprehensive health assessment:

```
Analyze my database health and give me recommendations
```

**Analysis includes:**
- Database size and growth trends
- Tables without primary keys
- Missing foreign key indexes
- Large text/memo fields that should be normalized
- Tables approaching 2GB limit
- Estimated fragmentation

**Example recommendations:**
- "Add primary key to table XYZ"
- "Create index on Orders.CustomerID for better join performance"
- "Consider compacting - estimated 45% fragmentation"

### Getting Database Metrics

Quick metrics overview:

```
Show me database metrics and statistics
```

**Returns:**
- Total database size (bytes)
- Table/query/form/report/module counts
- VBA lines of code
- Last compact date
- Estimated fragmentation percentage

### Validating Data Types

Find data type misuse:

```
Validate data types in my database
```

```
Check for data type issues in the Customers table
```

**Detects:**
- Numeric data stored in text fields
- Dates stored as text
- Boolean data stored as text (Y/N, Yes/No, True/False)
- Field names suggesting wrong types

**Example issues found:**
- Table: Products, Column: Price (Text) → Should be Currency
- Table: Orders, Column: OrderDate (Text) → Should be Date/Time
- Table: Customers, Column: IsActive (Text) → Should be Yes/No

### Regular Health Checks

**Weekly:**
```
Analyze database health
```

**Monthly:**
```
Validate referential integrity
Check for orphaned records
```

**Before major changes:**
```
Create a backup
Analyze database health
Validate data types
```

**For detailed guidance:** See [DATABASE_HEALTH_GUIDE.md](../guides/DATABASE_HEALTH_GUIDE.md)

---

## Tips and Best Practices

### Safety First

1. **Always backup before major changes**
   ```
   Create a backup of my database before we make changes
   ```

2. **Test on a copy first**
   - Make a copy of your database
   - Test your changes on the copy
   - Apply to the original once confirmed

3. **Use transactions for multiple changes**
   ```
   Please make these changes in a single transaction:
   1. Update prices in Products table
   2. Add new records to Orders table
   3. Update customer information
   ```

### Working Efficiently

1. **Be specific with paths**
   - Use full paths: `C:\Users\YourName\Documents\Database.accdb`
   - Not relative paths: `.\Database.accdb`

2. **Ask for explanations**
   ```
   What would happen if I delete this table?
   ```

3. **Request summaries**
   ```
   Show me a summary of what tables exist and how many records each has
   ```

4. **Use natural language**
   - You don't need to know SQL
   - Claude will translate your requests

### Managing Connections

**Check connection status:**
```
Am I still connected to the database?
```

**Disconnect when done:**
```
Please disconnect from the database
```

**Multiple databases:**
```
Connect to my Orders database at C:\Data\Orders.accdb
Connect to my Inventory database at C:\Data\Inventory.accdb
Show me which databases I'm connected to
```

---

## Troubleshooting

### "Access Database Engine not found"

**Problem:** The server can't find the Access Database Engine.

**Solution:**
1. Download the 64-bit Access Database Engine from Microsoft
2. Install it
3. Restart Claude Desktop
4. Try connecting again

### "Database requires newer version of Access"

**Problem:** Your database was created with a newer version of Access.

**Solution:**
1. Upgrade your Access Database Engine to version 2016 or later
2. Or, open the database in Access and save it in an older format

### "Can't open database - file is locked"

**Problem:** The database is open in another application.

**Solution:**
1. Close Microsoft Access if it's open
2. Close any other programs using the database
3. Try connecting again

### "VBA tools not working"

**Problem:** VBA-related operations fail.

**Solution:**
1. Make sure Microsoft Access is installed (not just the Database Engine)
2. Enable VBA access in Access:
   - Open Access → File → Options → Trust Center → Trust Center Settings
   - Macro Settings → Check "Trust access to the VBA project object model"

### Connection drops or times out

**Problem:** Connection to database is lost.

**Solution:**
1. Check if the database file still exists
2. Check if network drive is still connected (for network databases)
3. Reconnect:
   ```
   Disconnect from all databases
   Reconnect to C:\Path\To\Database.accdb
   ```

### Claude says it can't perform an operation

**Possible reasons:**
- Database is read-only or on a read-only drive
- File permissions prevent access
- Database is password-protected (not currently supported)
- Operation requires Microsoft Access but it's not installed

### Getting More Help

1. **Check the FAQ**: [docs/FAQ.md](FAQ.md) *(coming soon)*
2. **Review known issues**: [docs/BUG_REMEDIATION_PLAN.md](BUG_REMEDIATION_PLAN.md)
3. **Report a bug**: https://github.com/fieldcommissioner/Claude-access-mcp/issues

---

## What's Next?

### Learn More

- **[Tutorial](TUTORIAL.md)** - Step-by-step walkthrough with a sample database
- **[Tools Reference](../reference/TOOLS_REFERENCE.md)** - Complete list of all 68 available tools
- **[FAQ](FAQ.md)** - Frequently asked questions *(coming soon)*

### Advanced Topics

- **[Audit Trail Guide](AUDIT_TRAIL_GUIDE.md)** - Comprehensive audit trail implementation
- **[Security Management Guide](../guides/SECURITY_MANAGEMENT_GUIDE.md)** - Role-based access control setup
- **[Database Health Guide](../guides/DATABASE_HEALTH_GUIDE.md)** - Health monitoring and validation
- **[VBA Code Manipulation](ENABLING_VBA_TESTS.md)** - Working with Visual Basic code
- **[Database Administration](../project/PROJECT_COMPLETE.md)** - Advanced database management
- **[Forms and Reports](../reference/TOOLS_REFERENCE.md#forms-management)** - Working with UI objects

---

## Quick Reference Card

### Essential Commands

| What I Want | What to Say |
|-------------|-------------|
| Connect | "Connect to my database at C:\Path\To\Database.accdb" |
| List tables | "What tables are in this database?" |
| View data | "Show me records from the Customers table" |
| Add data | "Add a new record to Orders table with..." |
| Update data | "Update customer ID 5 to change their email" |
| Create table | "Create a table called Products with columns..." |
| Backup | "Create a backup to C:\Backups\Database.accdb" |
| Compact | "Compact my database" |
| Create audit table | "Create an audit table for my Customers table" |
| Create security schema | "Create a security schema in my database" |
| Check database health | "Analyze my database health and give recommendations" |
| Find orphaned records | "Find orphaned records in Orders table" |
| Disconnect | "Disconnect from the database" |

---

## Support

**Having trouble?**
- Check [Troubleshooting](#troubleshooting) above
- Review the [FAQ](FAQ.md) *(coming soon)*
- Open an [issue on GitHub](https://github.com/fieldcommissioner/Claude-access-mcp/issues)

**Want to learn more?**
- See [TOOLS_REFERENCE.md](../reference/TOOLS_REFERENCE.md) for all 68 available tools
- Read [AUDIT_TRAIL_GUIDE.md](AUDIT_TRAIL_GUIDE.md) for compliance features
- Read [PROJECT_COMPLETE.md](../project/PROJECT_COMPLETE.md) for technical details

---

**Happy database management with Claude!**

---

**Last Updated:** 2025-10-10
**Version:** 1.2.0
**For:** End Users
