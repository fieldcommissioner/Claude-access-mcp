Attribute VB_Name = "modDataValidation"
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
