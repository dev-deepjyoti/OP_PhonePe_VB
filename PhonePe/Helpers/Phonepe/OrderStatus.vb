Imports System
Imports System.Collections.Generic
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Threading.Tasks
Imports Newtonsoft.Json
Imports PhonePe.Helpers.PhonePe

Class OrderStatus
  Shared environment As String = "uat"
  Shared orderStatusUrls As Dictionary(Of String, String) = New Dictionary(Of String, String) From {
      {"prod", "https://api.phonepe.com/apis/pg/checkout/v2/order/{merchantOrderId}/status"},
      {"uat", "https://api-preprod.phonepe.com/apis/pg-sandbox/checkout/v2/order/{merchantOrderId}/status"}
  }
  Shared FRONTEND_URL As String = "http://localhost/frontend"

  Public Shared Async Function Main(ByVal args As String()) As Task
    If args.Length = 0 Then
      Console.WriteLine(JsonConvert.SerializeObject(New With {
                .[error] = "Missing merchantOrderId parameter."
            }))
      Return
    End If

    Dim merchantOrderId As String = args(0)
    Dim token As String = Await Authorization.GetValidTokenAsync()

    If String.IsNullOrEmpty(token) Then
      Console.WriteLine(JsonConvert.SerializeObject(New With {
                .[error] = "OAuth token not available. Please try again later."
            }))
      Return
    End If

    Dim urlTemplate As String = orderStatusUrls(environment)
    Dim url As String = urlTemplate.Replace("{merchantOrderId}", merchantOrderId)
    Dim client = New HttpClient()
    Dim request = New HttpRequestMessage(HttpMethod.[Get], url)
    request.Headers.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
    request.Headers.Add("Content-Type", "application/json")
    request.Headers.Add("Authorization", $"O-Bearer {token}")
    Dim response As HttpResponseMessage = Await client.SendAsync(request)
    Dim responseBody As String = Await response.Content.ReadAsStringAsync()

    If CInt(response.StatusCode) = 200 Then
      Dim data = JsonConvert.DeserializeObject(Of Dictionary(Of String, Object))(responseBody)

      If data.ContainsKey("state") Then
        Dim state As String = data("state").ToString()
        Dim amount As Long = If(data.ContainsKey("amount"), Convert.ToInt64(data("amount")), 0)

        If state = "COMPLETED" Then
          Dim redirectUrl As String = $"{FRONTEND_URL}/success?merchantOrderId={merchantOrderId}&amount={amount / 100}"
          Console.WriteLine($"Redirecting to: {redirectUrl}")
          Return
        ElseIf state = "FAILED" Then
          Dim redirectUrl As String = $"{FRONTEND_URL}/failure?merchantOrderId={merchantOrderId}"
          Console.WriteLine($"Redirecting to: {redirectUrl}")
          Return
        End If
      Else
        Console.WriteLine(JsonConvert.SerializeObject(New With {
                    .message = "Unexpected response from payment gateway."
                }))
      End If
    Else
      Console.WriteLine(JsonConvert.SerializeObject(New With {
                .[error] = "Failed to fetch payment status."
            }))
    End If
  End Function
End Class
