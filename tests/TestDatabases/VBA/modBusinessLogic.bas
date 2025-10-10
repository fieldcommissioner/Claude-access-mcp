Attribute VB_Name = "modBusinessLogic"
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
