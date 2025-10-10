Attribute VB_Name = "modUtilities"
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
