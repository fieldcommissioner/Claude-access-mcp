# Comprehensive Test Database Design

**Purpose:** Comprehensive test database with all Access object types for thorough testing of all 52 MCP tools

**Business Scenario:** Small retail company management system (NorthwindLite)

**Created:** 2025-10-10
**Sprint:** Sprint 3 - Comprehensive Test Database Creation

---

## Database Schema

### Tables (12 tables)

#### 1. Customers
**Purpose:** Customer information
```sql
CREATE TABLE Customers (
    CustomerID INTEGER PRIMARY KEY AUTOINCREMENT,
    CustomerCode TEXT(10) NOT NULL UNIQUE,
    CompanyName TEXT(50) NOT NULL,
    ContactName TEXT(50),
    ContactTitle TEXT(30),
    Address TEXT(60),
    City TEXT(15),
    Region TEXT(15),
    PostalCode TEXT(10),
    Country TEXT(15),
    Phone TEXT(24),
    Email TEXT(50),
    CreditLimit CURRENCY DEFAULT 5000.00,
    IsActive BIT DEFAULT TRUE,
    Notes MEMO,
    CreatedDate DATETIME DEFAULT Now(),
    CreatedBy TEXT(50) DEFAULT CurrentUser(),
    ModifiedDate DATETIME,
    ModifiedBy TEXT(50)
)
```
**Indexes:**
- PK on CustomerID
- Unique on CustomerCode
- Index on CompanyName
- Index on City

**Sample Data:** 25 customers (mix of US/Canada/UK)

---

#### 2. Employees
**Purpose:** Employee information
```sql
CREATE TABLE Employees (
    EmployeeID INTEGER PRIMARY KEY AUTOINCREMENT,
    LastName TEXT(20) NOT NULL,
    FirstName TEXT(10) NOT NULL,
    Title TEXT(30),
    TitleOfCourtesy TEXT(25),
    BirthDate DATETIME,
    HireDate DATETIME,
    Address TEXT(60),
    City TEXT(15),
    Region TEXT(15),
    PostalCode TEXT(10),
    Country TEXT(15),
    HomePhone TEXT(24),
    Extension TEXT(4),
    Photo OLEOBJECT,
    Notes MEMO,
    ReportsTo INTEGER,
    Salary CURRENCY,
    IsActive BIT DEFAULT TRUE,
    FOREIGN KEY (ReportsTo) REFERENCES Employees(EmployeeID)
)
```
**Indexes:**
- PK on EmployeeID
- Index on LastName, FirstName
- Index on ReportsTo

**Relationships:**
- Self-referencing: ReportsTo → EmployeeID (manager hierarchy)

**Sample Data:** 10 employees with 3-level hierarchy

---

#### 3. Categories
**Purpose:** Product categories
```sql
CREATE TABLE Categories (
    CategoryID INTEGER PRIMARY KEY AUTOINCREMENT,
    CategoryName TEXT(15) NOT NULL UNIQUE,
    Description MEMO,
    Picture OLEOBJECT
)
```
**Sample Data:** 8 categories (Beverages, Condiments, Confections, Dairy, Grains, Meat, Produce, Seafood)

---

#### 4. Suppliers
**Purpose:** Product suppliers
```sql
CREATE TABLE Suppliers (
    SupplierID INTEGER PRIMARY KEY AUTOINCREMENT,
    CompanyName TEXT(40) NOT NULL,
    ContactName TEXT(30),
    ContactTitle TEXT(30),
    Address TEXT(60),
    City TEXT(15),
    Region TEXT(15),
    PostalCode TEXT(10),
    Country TEXT(15),
    Phone TEXT(24),
    Fax TEXT(24),
    HomePage MEMO,
    IsActive BIT DEFAULT TRUE
)
```
**Sample Data:** 15 suppliers

---

#### 5. Products
**Purpose:** Product catalog
```sql
CREATE TABLE Products (
    ProductID INTEGER PRIMARY KEY AUTOINCREMENT,
    ProductName TEXT(40) NOT NULL,
    SupplierID INTEGER,
    CategoryID INTEGER,
    QuantityPerUnit TEXT(20),
    UnitPrice CURRENCY DEFAULT 0.00,
    UnitsInStock INTEGER DEFAULT 0,
    UnitsOnOrder INTEGER DEFAULT 0,
    ReorderLevel INTEGER DEFAULT 0,
    Discontinued BIT DEFAULT FALSE,
    FOREIGN KEY (SupplierID) REFERENCES Suppliers(SupplierID) ON UPDATE CASCADE,
    FOREIGN KEY (CategoryID) REFERENCES Categories(CategoryID) ON UPDATE CASCADE
)
```
**Indexes:**
- PK on ProductID
- Index on ProductName
- Index on SupplierID
- Index on CategoryID
- Index on UnitPrice

**Relationships:**
- Products → Suppliers (many-to-one, cascade update)
- Products → Categories (many-to-one, cascade update)

**Sample Data:** 50 products across all categories

---

#### 6. Orders
**Purpose:** Customer orders
```sql
CREATE TABLE Orders (
    OrderID INTEGER PRIMARY KEY AUTOINCREMENT,
    CustomerID INTEGER NOT NULL,
    EmployeeID INTEGER,
    OrderDate DATETIME DEFAULT Now(),
    RequiredDate DATETIME,
    ShippedDate DATETIME,
    ShipVia INTEGER,
    Freight CURRENCY DEFAULT 0.00,
    ShipName TEXT(40),
    ShipAddress TEXT(60),
    ShipCity TEXT(15),
    ShipRegion TEXT(15),
    ShipPostalCode TEXT(10),
    ShipCountry TEXT(15),
    OrderStatus TEXT(20) DEFAULT 'Pending',
    FOREIGN KEY (CustomerID) REFERENCES Customers(CustomerID) ON DELETE NO ACTION,
    FOREIGN KEY (EmployeeID) REFERENCES Employees(EmployeeID) ON UPDATE CASCADE,
    FOREIGN KEY (ShipVia) REFERENCES Shippers(ShipperID)
)
```
**Indexes:**
- PK on OrderID
- Index on CustomerID
- Index on EmployeeID
- Index on OrderDate
- Index on ShippedDate

**Relationships:**
- Orders → Customers (many-to-one, no cascade delete)
- Orders → Employees (many-to-one, cascade update)
- Orders → Shippers (many-to-one)

**Sample Data:** 100 orders (last 12 months)

---

#### 7. OrderDetails
**Purpose:** Order line items
```sql
CREATE TABLE OrderDetails (
    OrderID INTEGER NOT NULL,
    ProductID INTEGER NOT NULL,
    UnitPrice CURRENCY NOT NULL DEFAULT 0.00,
    Quantity INTEGER NOT NULL DEFAULT 1,
    Discount SINGLE NOT NULL DEFAULT 0.0,
    PRIMARY KEY (OrderID, ProductID),
    FOREIGN KEY (OrderID) REFERENCES Orders(OrderID) ON DELETE CASCADE,
    FOREIGN KEY (ProductID) REFERENCES Products(ProductID) ON UPDATE CASCADE
)
```
**Indexes:**
- Composite PK on (OrderID, ProductID)
- Index on OrderID
- Index on ProductID

**Relationships:**
- OrderDetails → Orders (many-to-one, cascade delete)
- OrderDetails → Products (many-to-one, cascade update)

**Sample Data:** 250 order detail records (2-5 items per order)

---

#### 8. Shippers
**Purpose:** Shipping companies
```sql
CREATE TABLE Shippers (
    ShipperID INTEGER PRIMARY KEY AUTOINCREMENT,
    CompanyName TEXT(40) NOT NULL,
    Phone TEXT(24)
)
```
**Sample Data:** 3 shippers (FedEx, UPS, USPS)

---

#### 9. Regions
**Purpose:** Geographic regions
```sql
CREATE TABLE Regions (
    RegionID INTEGER PRIMARY KEY,
    RegionDescription TEXT(50) NOT NULL
)
```
**Sample Data:** 4 regions (Eastern, Western, Northern, Southern)

---

#### 10. Territories
**Purpose:** Sales territories
```sql
CREATE TABLE Territories (
    TerritoryID TEXT(20) PRIMARY KEY,
    TerritoryDescription TEXT(50) NOT NULL,
    RegionID INTEGER NOT NULL,
    FOREIGN KEY (RegionID) REFERENCES Regions(RegionID) ON DELETE CASCADE
)
```
**Sample Data:** 12 territories

---

#### 11. EmployeeTerritories
**Purpose:** Employee-territory assignments (many-to-many)
```sql
CREATE TABLE EmployeeTerritories (
    EmployeeID INTEGER NOT NULL,
    TerritoryID TEXT(20) NOT NULL,
    PRIMARY KEY (EmployeeID, TerritoryID),
    FOREIGN KEY (EmployeeID) REFERENCES Employees(EmployeeID) ON DELETE CASCADE,
    FOREIGN KEY (TerritoryID) REFERENCES Territories(TerritoryID) ON DELETE CASCADE
)
```
**Sample Data:** 20 assignments

---

#### 12. AuditLog
**Purpose:** Audit trail example (Allen Browne method)
```sql
CREATE TABLE AuditLog (
    AuditID INTEGER PRIMARY KEY AUTOINCREMENT,
    TableName TEXT(50) NOT NULL,
    RecordID LONG NOT NULL,
    FieldName TEXT(50),
    OldValue MEMO,
    NewValue MEMO,
    ChangeType TEXT(10) NOT NULL,
    ChangedBy TEXT(50) NOT NULL,
    ChangedDate DATETIME NOT NULL DEFAULT Now()
)
```
**Indexes:**
- PK on AuditID
- Index on TableName, RecordID
- Index on ChangedDate

**Sample Data:** 50 audit records

---

## Entity Relationship Diagram

```
Customers (1) ────────── (M) Orders (M) ────────── (1) Employees
                                 │                        │
                                 │                     ReportsTo
                                 │                   (self-ref)
                         (1) ────┴──── (M)
                              OrderDetails
                                 │
                         (M) ────┴──── (1)
                              Products
                                 │
                   ┌─────────────┴─────────────┐
                   │                           │
           (M) ────┴──── (1)          (M) ────┴──── (1)
              Suppliers                  Categories

Employees (M) ──────── (M) EmployeeTerritories (M) ──────── (1) Territories
                                                                     │
                                                            (M) ────┴──── (1)
                                                                   Regions

Orders (M) ──────── (1) Shippers
```

---

## Saved Queries (12 queries)

### 1. qryCustomerOrders (SELECT with JOIN)
```sql
SELECT
    c.CustomerID,
    c.CompanyName,
    c.ContactName,
    COUNT(o.OrderID) AS OrderCount,
    SUM(od.Quantity * od.UnitPrice * (1 - od.Discount)) AS TotalSales
FROM (Customers c
    LEFT JOIN Orders o ON c.CustomerID = o.CustomerID)
    LEFT JOIN OrderDetails od ON o.OrderID = od.OrderID
GROUP BY c.CustomerID, c.CompanyName, c.ContactName
ORDER BY TotalSales DESC;
```

### 2. qryProductSales (SELECT with multiple JOINs)
```sql
SELECT
    p.ProductID,
    p.ProductName,
    c.CategoryName,
    s.CompanyName AS Supplier,
    SUM(od.Quantity) AS TotalQuantitySold,
    SUM(od.Quantity * od.UnitPrice * (1 - od.Discount)) AS TotalRevenue
FROM ((Products p
    INNER JOIN Categories c ON p.CategoryID = c.CategoryID)
    LEFT JOIN Suppliers s ON p.SupplierID = s.SupplierID)
    LEFT JOIN OrderDetails od ON p.ProductID = od.ProductID
GROUP BY p.ProductID, p.ProductName, c.CategoryName, s.CompanyName
ORDER BY TotalRevenue DESC;
```

### 3. qryOrdersByEmployee (SELECT with aggregation)
```sql
SELECT
    e.EmployeeID,
    e.FirstName & " " & e.LastName AS EmployeeName,
    COUNT(o.OrderID) AS OrderCount,
    SUM(od.Quantity * od.UnitPrice * (1 - od.Discount)) AS TotalSales,
    AVG(od.Quantity * od.UnitPrice * (1 - od.Discount)) AS AvgOrderValue
FROM (Employees e
    LEFT JOIN Orders o ON e.EmployeeID = o.EmployeeID)
    LEFT JOIN OrderDetails od ON o.OrderID = od.OrderID
WHERE o.OrderDate >= DateAdd("m", -3, Date())
GROUP BY e.EmployeeID, e.FirstName, e.LastName
ORDER BY TotalSales DESC;
```

### 4. qryLowStockProducts (SELECT with WHERE)
```sql
SELECT
    p.ProductID,
    p.ProductName,
    c.CategoryName,
    p.UnitsInStock,
    p.ReorderLevel,
    p.UnitsOnOrder
FROM Products p
    INNER JOIN Categories c ON p.CategoryID = c.CategoryID
WHERE p.UnitsInStock <= p.ReorderLevel
  AND p.Discontinued = FALSE
ORDER BY p.UnitsInStock, p.ReorderLevel;
```

### 5. qryRecentOrders (SELECT with date filter)
```sql
SELECT
    o.OrderID,
    c.CompanyName,
    e.FirstName & " " & e.LastName AS SalesPerson,
    o.OrderDate,
    o.RequiredDate,
    o.ShippedDate,
    o.OrderStatus,
    SUM(od.Quantity * od.UnitPrice * (1 - od.Discount)) AS OrderTotal
FROM ((Orders o
    INNER JOIN Customers c ON o.CustomerID = c.CustomerID)
    INNER JOIN Employees e ON o.EmployeeID = e.EmployeeID)
    INNER JOIN OrderDetails od ON o.OrderID = od.OrderID
WHERE o.OrderDate >= DateAdd("d", -30, Date())
GROUP BY o.OrderID, c.CompanyName, e.FirstName, e.LastName, o.OrderDate, o.RequiredDate, o.ShippedDate, o.OrderStatus
ORDER BY o.OrderDate DESC;
```

### 6. qrySalesByCategory (SELECT with grouping)
```sql
SELECT
    c.CategoryID,
    c.CategoryName,
    COUNT(DISTINCT p.ProductID) AS ProductCount,
    SUM(od.Quantity) AS UnitsSold,
    SUM(od.Quantity * od.UnitPrice * (1 - od.Discount)) AS CategoryRevenue
FROM (Categories c
    INNER JOIN Products p ON c.CategoryID = p.CategoryID)
    INNER JOIN OrderDetails od ON p.ProductID = od.ProductID
GROUP BY c.CategoryID, c.CategoryName
ORDER BY CategoryRevenue DESC;
```

### 7. qryTopCustomers (SELECT TOP with subquery)
```sql
SELECT TOP 10
    c.CustomerID,
    c.CompanyName,
    c.ContactName,
    c.City,
    c.Country,
    (SELECT COUNT(*) FROM Orders WHERE CustomerID = c.CustomerID) AS OrderCount,
    (SELECT SUM(od.Quantity * od.UnitPrice * (1 - od.Discount))
     FROM Orders o INNER JOIN OrderDetails od ON o.OrderID = od.OrderID
     WHERE o.CustomerID = c.CustomerID) AS TotalPurchases
FROM Customers c
WHERE c.IsActive = TRUE
ORDER BY TotalPurchases DESC;
```

### 8. qryEmployeeHierarchy (SELECT with self-join)
```sql
SELECT
    e1.EmployeeID,
    e1.FirstName & " " & e1.LastName AS EmployeeName,
    e1.Title,
    e2.FirstName & " " & e2.LastName AS ManagerName,
    e2.Title AS ManagerTitle
FROM Employees e1
    LEFT JOIN Employees e2 ON e1.ReportsTo = e2.EmployeeID
ORDER BY e2.EmployeeID, e1.LastName;
```

### 9. qryOrderDetails (SELECT with calculated fields)
```sql
SELECT
    od.OrderID,
    p.ProductName,
    od.UnitPrice,
    od.Quantity,
    od.Discount,
    od.Quantity * od.UnitPrice AS Subtotal,
    od.Quantity * od.UnitPrice * od.Discount AS DiscountAmount,
    od.Quantity * od.UnitPrice * (1 - od.Discount) AS LineTotal
FROM OrderDetails od
    INNER JOIN Products p ON od.ProductID = p.ProductID
ORDER BY od.OrderID, p.ProductName;
```

### 10. qryParameterCustomerOrders (PARAMETER query)
```sql
PARAMETERS [Enter Customer ID] Long;
SELECT
    o.OrderID,
    o.OrderDate,
    o.RequiredDate,
    o.ShippedDate,
    o.OrderStatus,
    SUM(od.Quantity * od.UnitPrice * (1 - od.Discount)) AS OrderTotal
FROM Orders o
    INNER JOIN OrderDetails od ON o.OrderID = od.OrderID
WHERE o.CustomerID = [Enter Customer ID]
GROUP BY o.OrderID, o.OrderDate, o.RequiredDate, o.ShippedDate, o.OrderStatus
ORDER BY o.OrderDate DESC;
```

### 11. qryUpdateInventory (UPDATE action query)
```sql
UPDATE Products
SET UnitsInStock = UnitsInStock - 1
WHERE ProductID IN (
    SELECT od.ProductID
    FROM OrderDetails od
        INNER JOIN Orders o ON od.OrderID = o.OrderID
    WHERE o.OrderDate = Date()
);
```

### 12. qryCrosstabSalesByCategory (CROSSTAB query)
```sql
TRANSFORM SUM(od.Quantity * od.UnitPrice * (1 - od.Discount)) AS Sales
SELECT c.CategoryName
FROM (Categories c
    INNER JOIN Products p ON c.CategoryID = p.CategoryID)
    INNER JOIN (Orders o
        INNER JOIN OrderDetails od ON o.OrderID = od.OrderID)
    ON p.ProductID = od.ProductID
WHERE Year(o.OrderDate) = Year(Date())
GROUP BY c.CategoryName
PIVOT Format(o.OrderDate, "mmmm");
```

---

## VBA Modules (6 modules)

### 1. modUtilities (Standard Module)
**Purpose:** General utility functions
```vba
Option Compare Database
Option Explicit

' Format currency value with proper symbol
Public Function FormatCurrency(value As Currency) As String
    FormatCurrency = Format(value, "Currency")
End Function

' Calculate discount amount
Public Function CalculateDiscount(price As Currency, discount As Single) As Currency
    CalculateDiscount = price * discount
End Function

' Get current user name
Public Function GetCurrentUser() As String
    GetCurrentUser = Environ("USERNAME")
End Function

' Log message to debug window
Public Sub LogMessage(msg As String)
    Debug.Print Now & " - " & msg
End Sub

' Validate email format
Public Function IsValidEmail(email As String) As Boolean
    IsValidEmail = email Like "*@*.*"
End Function
```

### 2. modBusinessLogic (Standard Module)
**Purpose:** Business logic functions
```vba
Option Compare Database
Option Explicit

' Check if product needs reorder
Public Function NeedsReorder(productID As Long) As Boolean
    Dim db As DAO.Database
    Dim rs As DAO.Recordset

    Set db = CurrentDb
    Set rs = db.OpenRecordset("SELECT UnitsInStock, ReorderLevel FROM Products WHERE ProductID = " & productID)

    If Not rs.EOF Then
        NeedsReorder = (rs!UnitsInStock <= rs!ReorderLevel)
    Else
        NeedsReorder = False
    End If

    rs.Close
    Set rs = Nothing
    Set db = Nothing
End Function

' Calculate order total
Public Function CalculateOrderTotal(orderID As Long) As Currency
    Dim db As DAO.Database
    Dim rs As DAO.Recordset
    Dim total As Currency

    Set db = CurrentDb
    Set rs = db.OpenRecordset( _
        "SELECT SUM(Quantity * UnitPrice * (1 - Discount)) AS Total " & _
        "FROM OrderDetails WHERE OrderID = " & orderID)

    If Not rs.EOF And Not IsNull(rs!Total) Then
        total = rs!Total
    Else
        total = 0
    End If

    rs.Close
    Set rs = Nothing
    Set db = Nothing

    CalculateOrderTotal = total
End Function

' Get customer credit available
Public Function GetCreditAvailable(customerID As Long) As Currency
    Dim db As DAO.Database
    Dim rs As DAO.Recordset

    Set db = CurrentDb
    Set rs = db.OpenRecordset( _
        "SELECT c.CreditLimit, " & _
        "       (SELECT SUM(od.Quantity * od.UnitPrice * (1 - od.Discount)) " & _
        "        FROM Orders o INNER JOIN OrderDetails od ON o.OrderID = od.OrderID " & _
        "        WHERE o.CustomerID = c.CustomerID AND o.OrderStatus = 'Pending') AS UsedCredit " & _
        "FROM Customers c WHERE c.CustomerID = " & customerID)

    If Not rs.EOF Then
        If IsNull(rs!UsedCredit) Then
            GetCreditAvailable = rs!CreditLimit
        Else
            GetCreditAvailable = rs!CreditLimit - rs!UsedCredit
        End If
    Else
        GetCreditAvailable = 0
    End If

    rs.Close
    Set rs = Nothing
    Set db = Nothing
End Function
```

### 3. modDataValidation (Standard Module)
**Purpose:** Data validation functions
```vba
Option Compare Database
Option Explicit

' Validate customer code format (2 letters + 3 numbers)
Public Function ValidateCustomerCode(code As String) As Boolean
    ValidateCustomerCode = (Len(code) = 5 And code Like "[A-Z][A-Z]###")
End Function

' Validate phone number format
Public Function ValidatePhone(phone As String) As Boolean
    ' Simple validation: 10+ digits
    ValidatePhone = (Len(phone) >= 10)
End Function

' Check if date is in valid range
Public Function IsValidDate(checkDate As Date, minDate As Date, maxDate As Date) As Boolean
    IsValidDate = (checkDate >= minDate And checkDate <= maxDate)
End Function
```

### 4. clsCustomer (Class Module)
**Purpose:** Customer business object
```vba
Option Compare Database
Option Explicit

Private m_CustomerID As Long
Private m_CompanyName As String
Private m_ContactName As String
Private m_CreditLimit As Currency
Private m_IsActive As Boolean

' Properties
Public Property Get CustomerID() As Long
    CustomerID = m_CustomerID
End Property

Public Property Let CustomerID(value As Long)
    m_CustomerID = value
End Property

Public Property Get CompanyName() As String
    CompanyName = m_CompanyName
End Property

Public Property Let CompanyName(value As String)
    m_CompanyName = value
End Property

Public Property Get ContactName() As String
    ContactName = m_ContactName
End Property

Public Property Let ContactName(value As String)
    m_ContactName = value
End Property

Public Property Get CreditLimit() As Currency
    CreditLimit = m_CreditLimit
End Property

Public Property Let CreditLimit(value As Currency)
    If value >= 0 Then
        m_CreditLimit = value
    Else
        Err.Raise vbObjectError + 1, "clsCustomer", "Credit limit must be non-negative"
    End If
End Property

Public Property Get IsActive() As Boolean
    IsActive = m_IsActive
End Property

Public Property Let IsActive(value As Boolean)
    m_IsActive = value
End Property

' Methods
Public Sub LoadFromDatabase(customerID As Long)
    Dim db As DAO.Database
    Dim rs As DAO.Recordset

    Set db = CurrentDb
    Set rs = db.OpenRecordset("SELECT * FROM Customers WHERE CustomerID = " & customerID)

    If Not rs.EOF Then
        m_CustomerID = rs!CustomerID
        m_CompanyName = rs!CompanyName
        m_ContactName = rs!ContactName & ""
        m_CreditLimit = rs!CreditLimit
        m_IsActive = rs!IsActive
    End If

    rs.Close
    Set rs = Nothing
    Set db = Nothing
End Sub

Public Function GetOrderCount() As Long
    Dim db As DAO.Database
    Dim rs As DAO.Recordset

    Set db = CurrentDb
    Set rs = db.OpenRecordset( _
        "SELECT COUNT(*) AS OrderCount FROM Orders WHERE CustomerID = " & m_CustomerID)

    If Not rs.EOF Then
        GetOrderCount = rs!OrderCount
    Else
        GetOrderCount = 0
    End If

    rs.Close
    Set rs = Nothing
    Set db = Nothing
End Function
```

### 5. Form_frmCustomers (Form Module)
**Purpose:** Customer form code-behind
```vba
Option Compare Database
Option Explicit

Private Sub Form_BeforeUpdate(Cancel As Integer)
    ' Validate customer code
    If Not modDataValidation.ValidateCustomerCode(Me.CustomerCode) Then
        MsgBox "Customer code must be 2 letters followed by 3 numbers (e.g., AB123)", vbExclamation
        Cancel = True
        Exit Sub
    End If

    ' Update audit fields
    If Me.NewRecord Then
        Me.CreatedDate = Now
        Me.CreatedBy = modUtilities.GetCurrentUser()
    Else
        Me.ModifiedDate = Now
        Me.ModifiedBy = modUtilities.GetCurrentUser()
    End If
End Sub

Private Sub cmdSave_Click()
    DoCmd.RunCommand acCmdSaveRecord
End Sub

Private Sub cmdCancel_Click()
    DoCmd.RunCommand acCmdUndo
End Sub

Private Sub cmdDelete_Click()
    If MsgBox("Are you sure you want to delete this customer?", vbYesNo + vbQuestion) = vbYes Then
        DoCmd.RunCommand acCmdDeleteRecord
    End If
End Sub
```

### 6. Form_frmOrders (Form Module)
**Purpose:** Order form code-behind
```vba
Option Compare Database
Option Explicit

Private Sub Form_Current()
    ' Display order total
    If Not Me.NewRecord Then
        Me.txtOrderTotal = modBusinessLogic.CalculateOrderTotal(Me.OrderID)
    End If
End Sub

Private Sub cboCustomerID_AfterUpdate()
    ' Check customer credit
    Dim creditAvailable As Currency
    creditAvailable = modBusinessLogic.GetCreditAvailable(Me.cboCustomerID)

    If creditAvailable <= 0 Then
        MsgBox "Warning: This customer has reached their credit limit!", vbExclamation
    End If
End Sub

Private Sub cmdAddDetail_Click()
    DoCmd.GoToControl "subOrderDetails"
    DoCmd.GoToRecord , , acNewRec
End Sub

Private Sub Form_BeforeUpdate(Cancel As Integer)
    ' Set default order date
    If IsNull(Me.OrderDate) Then
        Me.OrderDate = Date
    End If

    ' Set default order status
    If IsNull(Me.OrderStatus) Then
        Me.OrderStatus = "Pending"
    End If
End Sub
```

---

## Forms (5 forms)

### 1. frmCustomers (Main Form)
**Purpose:** Customer data entry and management
**Type:** Single Form
**Record Source:** Customers
**Controls:**
- Text boxes: CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit
- Check box: IsActive
- Memo: Notes
- Command buttons: Save, Cancel, Delete, New
- Labels for all fields
**Subforms:** None
**VBA:** Form_frmCustomers module

### 2. frmOrders (Main Form with Subform)
**Purpose:** Order entry and management
**Type:** Single Form
**Record Source:** Orders
**Controls:**
- Combo box: cboCustomerID (lookup from Customers)
- Combo box: cboEmployeeID (lookup from Employees)
- Text boxes: OrderDate, RequiredDate, ShippedDate, Freight
- Combo box: ShipVia (lookup from Shippers)
- Text boxes: ShipName, ShipAddress, ShipCity, ShipRegion, ShipPostalCode, ShipCountry
- Combo box: OrderStatus (value list: Pending, Processing, Shipped, Delivered, Cancelled)
- Text box: txtOrderTotal (calculated, locked)
- Subform: subOrderDetails (displays OrderDetails for current order)
- Command buttons: Save, Cancel, Delete, New, Add Detail Line
**Subforms:** subOrderDetails (continuous form showing OrderDetails records)
**VBA:** Form_frmOrders module

### 3. subOrderDetails (Subform - Continuous)
**Purpose:** Order detail line items
**Type:** Continuous Form
**Record Source:** OrderDetails
**Controls:**
- Combo box: cboProductID (lookup from Products)
- Text boxes: UnitPrice, Quantity, Discount
- Text box: LineTotal (calculated: Quantity * UnitPrice * (1 - Discount))
**Parent:** frmOrders
**Link Fields:** OrderID (Master) → OrderID (Child)

### 4. frmProducts (Main Form with Tab Control)
**Purpose:** Product catalog management
**Type:** Single Form
**Record Source:** Products
**Controls:**
- **Tab Control with 3 pages:**
  - **Page 1 (General):**
    - Text box: ProductName
    - Combo box: SupplierID (lookup)
    - Combo box: CategoryID (lookup)
    - Text box: QuantityPerUnit
    - Text box: UnitPrice
    - Check box: Discontinued
  - **Page 2 (Inventory):**
    - Text boxes: UnitsInStock, UnitsOnOrder, ReorderLevel
    - Text box: ReorderStatus (calculated)
  - **Page 3 (History):**
    - Subform showing recent orders for this product
- Command buttons: Save, Cancel, Delete, New
**VBA:** Basic form events

### 5. frmSwitchboard (Navigation Form)
**Purpose:** Main menu for navigation
**Type:** Unbound Form
**Controls:**
- 6 command buttons:
  - Customers (opens frmCustomers)
  - Products (opens frmProducts)
  - Orders (opens frmOrders)
  - Reports (opens report menu)
  - Queries (opens query list)
  - Exit (closes database)
- Label: Welcome message with current user
- Label: Database version and last compact date
**VBA:** Button click events for navigation

---

## Reports (3 reports)

### 1. rptCustomerOrders (Grouped Report)
**Purpose:** Customer order summary with grouping
**Record Source:** qryCustomerOrders
**Grouping:** By CustomerID (with header and footer)
**Sorting:** By TotalSales (descending)
**Sections:**
- **Report Header:** Title, Date, Filters
- **Page Header:** Column headers
- **Group Header (CustomerID):** Customer name and contact
- **Detail:** Order count and total sales
- **Group Footer (CustomerID):** Subtotal for customer
- **Page Footer:** Page number
- **Report Footer:** Grand total, record count
**Calculations:**
- Sum of TotalSales in Group Footer
- Grand Sum of TotalSales in Report Footer
- Count of customers

### 2. rptProductCatalog (Report with Subreport)
**Purpose:** Product catalog with sales history
**Record Source:** Products
**Grouping:** By CategoryID (with header)
**Sections:**
- **Report Header:** Title, logo, date range
- **Page Header:** Column headers
- **Group Header (CategoryID):** Category name and description
- **Detail:**
  - Product information (name, supplier, price, stock)
  - Subreport: srptProductSales (shows sales history for product)
- **Group Footer (CategoryID):** Category totals
- **Page Footer:** Page X of Y
- **Report Footer:** Catalog summary
**Subreport:** srptProductSales
  - **Record Source:** Query based on OrderDetails
  - **Link:** ProductID (Master) → ProductID (Child)
  - **Shows:** Date, Order#, Quantity, Total for each sale

### 3. rptMonthlySales (Report with Calculated Fields)
**Purpose:** Monthly sales analysis with charts
**Record Source:** Query grouping orders by month
**Grouping:** By Month (with header and footer)
**Sections:**
- **Report Header:** Title, fiscal year, date range
- **Page Header:** Column headers
- **Group Header (Month):** Month name
- **Detail:** Daily sales figures
- **Group Footer (Month):**
  - Monthly totals
  - Average daily sales
  - Transaction count
  - Chart showing daily trend (if supported)
- **Page Footer:** Page number
- **Report Footer:**
  - Year-to-date totals
  - Best month / Worst month
  - Growth percentage
**Calculated Fields:**
- Sales per day
- Average order value
- Month-over-month change percentage

---

## Indexes Summary

### Primary Keys (12)
1. Customers.CustomerID
2. Employees.EmployeeID
3. Categories.CategoryID
4. Suppliers.SupplierID
5. Products.ProductID
6. Orders.OrderID
7. OrderDetails (OrderID, ProductID) - Composite
8. Shippers.ShipperID
9. Regions.RegionID
10. Territories.TerritoryID
11. EmployeeTerritories (EmployeeID, TerritoryID) - Composite
12. AuditLog.AuditID

### Unique Indexes (2)
1. Customers.CustomerCode
2. Categories.CategoryName

### Foreign Key Indexes (11)
1. Products.SupplierID
2. Products.CategoryID
3. Orders.CustomerID
4. Orders.EmployeeID
5. Orders.ShipVia
6. OrderDetails.OrderID
7. OrderDetails.ProductID
8. Territories.RegionID
9. EmployeeTerritories.EmployeeID
10. EmployeeTerritories.TerritoryID
11. Employees.ReportsTo

### Performance Indexes (8)
1. Customers.CompanyName
2. Customers.City
3. Products.ProductName
4. Products.UnitPrice
5. Employees.LastName, FirstName
6. Orders.OrderDate
7. Orders.ShippedDate
8. AuditLog (TableName, RecordID)

**Total Indexes:** 33

---

## Relationships Summary

### Foreign Key Relationships (11)

1. **Products → Suppliers**
   - Type: Many-to-One
   - Update Rule: Cascade
   - Delete Rule: None

2. **Products → Categories**
   - Type: Many-to-One
   - Update Rule: Cascade
   - Delete Rule: None

3. **Orders → Customers**
   - Type: Many-to-One
   - Update Rule: None
   - Delete Rule: None (prevent accidental deletion of customers with orders)

4. **Orders → Employees**
   - Type: Many-to-One
   - Update Rule: Cascade
   - Delete Rule: None

5. **Orders → Shippers**
   - Type: Many-to-One
   - Update Rule: None
   - Delete Rule: None

6. **OrderDetails → Orders**
   - Type: Many-to-One
   - Update Rule: Cascade
   - Delete Rule: **Cascade** (delete details when order deleted)

7. **OrderDetails → Products**
   - Type: Many-to-One
   - Update Rule: Cascade
   - Delete Rule: None

8. **Territories → Regions**
   - Type: Many-to-One
   - Update Rule: None
   - Delete Rule: **Cascade**

9. **EmployeeTerritories → Employees**
   - Type: Many-to-One
   - Update Rule: None
   - Delete Rule: **Cascade**

10. **EmployeeTerritories → Territories**
    - Type: Many-to-One
    - Update Rule: None
    - Delete Rule: **Cascade**

11. **Employees → Employees** (Self-Referencing)
    - Type: Self-Join (Reports To)
    - Update Rule: None
    - Delete Rule: None

---

## Sample Data Summary

| Table | Record Count | Notes |
|-------|--------------|-------|
| Customers | 25 | Mix of US/Canada/UK companies |
| Employees | 10 | 3-level hierarchy (1 CEO, 3 managers, 6 employees) |
| Categories | 8 | All standard Northwind categories |
| Suppliers | 15 | Various countries |
| Products | 50 | Distributed across all categories |
| Orders | 100 | Last 12 months, various statuses |
| OrderDetails | 250 | 2-5 items per order average |
| Shippers | 3 | FedEx, UPS, USPS |
| Regions | 4 | Geographic regions |
| Territories | 12 | 3 per region |
| EmployeeTerritories | 20 | 2-3 territories per employee |
| AuditLog | 50 | Sample audit records |

**Total Records:** ~550

---

## Data Types Used

**Testing coverage for all Access data types:**
- ✅ Text (various sizes: 10, 15, 20, 30, 40, 50, 60)
- ✅ Integer (AUTOINCREMENT PKs)
- ✅ Long (large integers)
- ✅ Currency (prices, totals)
- ✅ Single (discount percentages)
- ✅ DateTime (dates, timestamps)
- ✅ Bit/Boolean (flags)
- ✅ Memo (long text fields)
- ✅ OLE Object (photos, pictures)

---

## Testing Coverage

### Tools Testable with Comprehensive.accdb

**Phase 1 - Core Data (15/15 tools):**
- ✅ All connection management tools
- ✅ All schema discovery tools
- ✅ All data operation tools

**Phase 2 - DDL (10/10 tools):**
- ✅ All table management tools (can test with new tables)
- ✅ All relationship tools (existing relationships to test)
- ✅ All index tools (existing indexes to test)

**Phase 3 - VBA (10/10 tools):**
- ✅ All VBA tools (6 modules with substantial code)

**Phase 4 - Forms/Reports (8/8 tools):**
- ✅ All form tools (5 forms with various control types)
- ✅ All report tools (3 reports with grouping/subreports)

**Phase 5 - Admin (7/7 tools):**
- ✅ All admin tools (complex database structure to analyze)

**Total:** 50/50 core tools fully testable (100%)

---

## Implementation Steps

### Step 1: Create Database Structure
1. Create blank Comprehensive.accdb
2. Create all 12 tables with field definitions
3. Set primary keys
4. Create all indexes (unique and performance)
5. Create all relationships with cascade rules

### Step 2: Add VBA Code
1. Create 6 VBA modules
2. Add code to each module
3. Test compilation

### Step 3: Create Forms
1. Create 5 forms
2. Add controls with proper names
3. Set tab orders
4. Add form VBA code
5. Test form functionality

### Step 4: Create Reports
1. Create 3 reports
2. Add grouping and sorting
3. Add calculated fields
4. Create subreport
5. Test report generation

### Step 5: Create Saved Queries
1. Create all 12 queries
2. Test query execution
3. Verify parameter query prompts

### Step 6: Populate Sample Data
1. Insert category data
2. Insert supplier data
3. Insert customer data
4. Insert employee data (with hierarchy)
5. Insert product data
6. Insert shipper/region/territory data
7. Insert order and order detail data
8. Insert audit log sample data
9. Create employee territory assignments

### Step 7: Verification
1. Verify all relationships enforce referential integrity
2. Test cascade rules
3. Verify all indexes exist
4. Test all queries run without errors
5. Test all forms open and display data
6. Test all reports generate correctly
7. Compile all VBA code
8. Compact and repair database

---

## Success Criteria

- [x] All 12 tables created with correct schema
- [x] All 33 indexes created
- [x] All 11 relationships created with proper cascade rules
- [x] ~550 sample records populated
- [x] All 6 VBA modules created with working code
- [x] All 5 forms created and functional
- [x] All 3 reports created and generate correctly
- [x] All 12 saved queries execute without errors
- [x] Database compacts successfully
- [x] All 50 core MCP tools testable with this database

---

**File Location:** `tests/TestDatabases/Comprehensive.accdb`
**Documentation:** This file (`COMPREHENSIVE_DB_DESIGN.md`)
**Created:** Sprint 3 - 2025-10-10
