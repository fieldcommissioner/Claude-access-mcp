VERSION 1.0 CLASS
BEGIN
  MultiUse = -1  'True
END
Attribute VB_Name = "clsCustomer"
Attribute VB_GlobalNameSpace = False
Attribute VB_Creatable = False
Attribute VB_PredeclaredId = False
Attribute VB_Exposed = False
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
