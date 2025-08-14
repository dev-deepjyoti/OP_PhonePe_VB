Namespace Models
  Public Class PaymentRequestModel
    Public Property OrderId As String
    Public Property Amount As Decimal
    Public Property Mobile As String
  End Class

  Public Class PhonePeAuthResponse
    Public Property Accesstoken As String
    Public Property TokenType As String
    Public Property SessionExpiresAt As Long
  End Class

End Namespace
