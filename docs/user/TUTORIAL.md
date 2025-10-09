# Access MCP Server - Tutorial: Managing an Inventory Database

**Version:** 1.0.2
**Last Updated:** 2025-10-09
**Duration:** 30-45 minutes
**Level:** Beginner

---

## Welcome to the Tutorial

This hands-on tutorial will walk you through using the Access MCP Server with Claude to manage a small inventory database. You'll learn essential operations through a practical, real-world scenario.

### What You'll Learn

- Connecting to an Access database
- Exploring database structure
- Querying and filtering data
- Adding and updating records
- Creating new tables and relationships
- Database maintenance tasks
- Best practices for working with Access databases

### Prerequisites

- Access MCP Server installed in Claude Desktop ([User Guide](USER_GUIDE.md))
- Claude Desktop running and connected
- Basic familiarity with databases (helpful but not required)

---

## Scenario: Small Business Inventory

You're managing inventory for a small retail business. You have an Access database with products, categories, and suppliers. Throughout this tutorial, you'll:

1. Connect to the database
2. Explore what's already there
3. Add new products
4. Update pricing
5. Create reports
6. Maintain the database

---

## Part 1: Getting Connected (5 minutes)

### Step 1: Prepare Your Database

For this tutorial, you can use any existing Access database, or create a sample one.

**If you don't have a database:**

Ask Claude:
```
Can you help me create a sample inventory database for this tutorial?
```

Claude will guide you through creating a basic database structure.

**If you have an existing database:**

Note the full path to your database file, for example:
```
C:\Users\YourName\Documents\Inventory.accdb
```

### Step 2: Connect to the Database

Ask Claude:
```
Please connect to my inventory database at:
C:\Users\YourName\Documents\Inventory.accdb
```

**Expected result:**
```
✓ Connected successfully
Connection key: inventory-conn-1
```

### Step 3: Verify the Connection

Ask Claude:
```
Am I connected to the database? What's the connection status?
```

**Expected result:**
Claude confirms the connection and may provide details about the database.

---

## Part 2: Exploring the Database (10 minutes)

### Step 4: See What Tables Exist

Ask Claude:
```
What tables are in this database?
```

**Expected result:**
You'll see a list of tables. Common ones might include:
- Categories
- Products
- Suppliers
- Orders
- Customers

### Step 5: Examine Table Structure

Ask Claude:
```
Show me the schema for the Products table
```

**Expected result:**
You'll see column definitions like:
- ProductID (AutoNumber, Primary Key)
- ProductName (Text)
- CategoryID (Number)
- SupplierID (Number)
- UnitPrice (Currency)
- UnitsInStock (Number)
- Discontinued (Yes/No)

### Step 6: View Sample Data

Ask Claude:
```
Show me 5 products from the Products table
```

**Expected result:**
You'll see a few sample records with actual data.

### Step 7: Understand Relationships

Ask Claude:
```
What relationships exist in this database?
```

**Expected result:**
You'll see foreign key relationships, such as:
- Products.CategoryID → Categories.CategoryID
- Products.SupplierID → Suppliers.SupplierID

**Checkpoint:** You now understand the database structure!

---

## Part 3: Querying Data (10 minutes)

### Step 8: Simple Query

Ask Claude:
```
Show me all products that are currently in stock
```

**Expected result:**
A list of products where UnitsInStock > 0

### Step 9: Filtering with Conditions

Ask Claude:
```
Show me products with price between $10 and $50
```

**Expected result:**
Products where UnitPrice is between 10 and 50

### Step 10: Sorting Results

Ask Claude:
```
Show me all products sorted by price, highest first
```

**Expected result:**
Products ordered by UnitPrice descending

### Step 11: Joining Tables

Ask Claude:
```
Show me all products with their category names
```

**Expected result:**
A joined view showing ProductName and CategoryName together

### Step 12: Aggregate Queries

Ask Claude:
```
How many products are in each category?
```

**Expected result:**
A count of products grouped by category

Ask Claude:
```
What's the average price of all products?
```

**Expected result:**
The calculated average of UnitPrice

**Checkpoint:** You can now query data in multiple ways!

---

## Part 4: Modifying Data (10 minutes)

### Step 13: Adding a New Product

Ask Claude:
```
Add a new product to the Products table:
- ProductName: Wireless Mouse
- CategoryID: 1 (Electronics)
- UnitPrice: 24.99
- UnitsInStock: 50
- Discontinued: No
```

**Expected result:**
```
✓ Product added successfully
New ProductID: 25
```

Verify it was added:
```
Show me the product we just added
```

### Step 14: Updating Existing Data

Ask Claude:
```
The Wireless Mouse is on sale. Update its price to $19.99
```

**Expected result:**
```
✓ Price updated successfully
1 record updated
```

Verify the change:
```
Show me the Wireless Mouse product
```

### Step 15: Updating Multiple Records

Ask Claude:
```
Increase the price of all products in the Electronics category by 10%
```

**Expected result:**
```
✓ Prices updated
5 records updated
```

### Step 16: Deleting Records

Ask Claude:
```
Delete all products that are discontinued and have zero stock
```

**Expected result:**
```
✓ Records deleted
3 products removed
```

**Important:** Always ask Claude to show you what will be deleted before confirming!

**Checkpoint:** You can now add, update, and delete data!

---

## Part 5: Schema Management (10 minutes)

### Step 17: Creating a New Table

Ask Claude:
```
Create a new table called ProductReviews with these columns:
- ReviewID (AutoNumber, primary key)
- ProductID (Number, foreign key to Products)
- CustomerName (Text, 100 characters)
- Rating (Number, 1-5)
- ReviewText (Memo)
- ReviewDate (Date/Time)
```

**Expected result:**
```
✓ Table created successfully
Table: ProductReviews
Columns: 6
```

Verify:
```
Show me the schema for ProductReviews
```

### Step 18: Creating a Relationship

Ask Claude:
```
Create a relationship between:
ProductReviews.ProductID and Products.ProductID
with referential integrity and cascade delete
```

**Expected result:**
```
✓ Relationship created
Products → ProductReviews (one-to-many)
```

### Step 19: Adding a Column to Existing Table

Ask Claude:
```
Add a column called ImageURL (Text, 255 characters) to the Products table
```

**Expected result:**
```
✓ Column added successfully
Products.ImageURL (Text, 255)
```

### Step 20: Creating an Index

Ask Claude:
```
Create an index on the ProductName column in the Products table
to speed up searches
```

**Expected result:**
```
✓ Index created
Name: idx_ProductName
Type: Non-unique
```

**Checkpoint:** You can now modify database structure!

---

## Part 6: Database Maintenance (5 minutes)

### Step 21: Backup the Database

Ask Claude:
```
Create a backup of my database to:
C:\Backups\Inventory_Backup_2025-01-09.accdb
```

**Expected result:**
```
✓ Backup created successfully
Size: 2.5 MB
Location: C:\Backups\Inventory_Backup_2025-01-09.accdb
```

### Step 22: Analyze Database Health

Ask Claude:
```
Analyze my database and give me health recommendations
```

**Expected result:**
A report showing:
- Database size
- Number of objects
- Potential issues
- Recommendations for optimization

### Step 23: Compact the Database

Ask Claude:
```
Compact my database to reclaim space
```

**Expected result:**
```
✓ Database compacted
Space reclaimed: 512 KB
Before: 2.5 MB → After: 2.0 MB
```

### Step 24: Get Database Properties

Ask Claude:
```
Tell me about my database: when it was created, last modified, and file size
```

**Expected result:**
Database metadata including dates, size, and format

**Checkpoint:** You know how to maintain your database!

---

## Part 7: Advanced Tasks (Optional)

### Step 25: Complex Query

Ask Claude:
```
Show me the top 10 most expensive products that are in stock,
along with their category names and supplier names
```

### Step 26: Transaction (Multiple Operations)

Ask Claude:
```
Please do these operations as a single transaction:
1. Add a new supplier called "TechCorp"
2. Add 3 new products from that supplier
3. Update the category descriptions

If anything fails, roll back all changes
```

### Step 27: Generate a Report

Ask Claude:
```
Create a summary report showing:
- Total products by category
- Average price by category
- Total inventory value by category
- Products below reorder level (less than 10 in stock)
```

### Step 28: Export Data

Ask Claude:
```
Can you export the Products table data to show me in a readable format?
```

---

## Part 8: Best Practices Learned

Throughout this tutorial, you've learned several best practices:

### Data Safety
1. ✓ Always backup before major changes
2. ✓ Use transactions for multiple related changes
3. ✓ Preview changes before executing deletes

### Efficiency
1. ✓ Use specific queries instead of fetching all data
2. ✓ Create indexes on frequently searched columns
3. ✓ Regular database maintenance (compact, analyze)

### Organization
1. ✓ Use clear, descriptive names for tables and columns
2. ✓ Establish relationships with referential integrity
3. ✓ Document your database structure

---

## Troubleshooting Tutorial Issues

### "Table doesn't exist"

If a table mentioned in the tutorial doesn't exist in your database:
```
What tables do exist in my database?
```

Then adapt the tutorial examples to match your actual tables.

### "Permission denied" or "Read-only database"

Make sure:
- You have write permissions to the database file
- The database isn't open in Microsoft Access
- The file isn't on a read-only network share

### "Connection lost"

If your connection drops:
```
Reconnect to my database at C:\Path\To\Inventory.accdb
```

---

## What's Next?

### Continue Learning

1. **[User Guide](USER_GUIDE.md)** - Reference for all common tasks
2. **[Tools Reference](TOOLS_REFERENCE.md)** - Complete tool documentation
3. **[FAQ](FAQ.md)** - Common questions and answers *(coming soon)*

### Try These Exercises

Practice what you've learned:

**Exercise 1: Customer Management**
- Create a Customers table
- Add 5 sample customers
- Create a relationship between Orders and Customers
- Query orders by customer

**Exercise 2: Reporting**
- Calculate total sales by product
- Find your best-selling products
- Identify slow-moving inventory
- Generate a low-stock alert report

**Exercise 3: Data Maintenance**
- Update all outdated prices
- Archive old orders to a separate table
- Clean up discontinued products
- Optimize your database

### Advanced Topics

When you're ready to go deeper:

- **VBA Code Manipulation** - [ENABLING_VBA_TESTS.md](ENABLING_VBA_TESTS.md)
- **Forms and Reports** - [TOOLS_REFERENCE.md](TOOLS_REFERENCE.md#forms-management)
- **Database Administration** - [PROJECT_COMPLETE.md](PROJECT_COMPLETE.md)

---

## Tutorial Completion Checklist

Did you complete all the core steps?

- [ ] Connected to a database
- [ ] Explored tables and relationships
- [ ] Queried data with filters and sorting
- [ ] Added new records
- [ ] Updated existing data
- [ ] Created a new table
- [ ] Established a relationship
- [ ] Created a backup
- [ ] Compacted the database

**Congratulations!** You now know the essentials of working with Access databases through Claude!

---

## Feedback

Have suggestions for improving this tutorial?
- Open an issue: https://github.com/fieldcommissioner/Claude-access-mcp/issues
- Tag it with "documentation" and "tutorial"

---

**Last Updated:** 2025-10-09
**Version:** 1.0.2
**Tutorial Length:** 30-45 minutes
