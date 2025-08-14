Imports System
Imports System.Collections.Generic
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Threading.Tasks
Imports Newtonsoft.Json
Imports PhonePe.Helpers.PhonePe

Class CreatePayment
  Shared environment As String = "uat"
  Shared payment_urls As Dictionary(Of String, String) = New Dictionary(Of String, String) From {
      {"prod", "https://api.phonepe.com/apis/pg/checkout/v2/pay"},
      {"uat", "https://api-preprod.phonepe.com/apis/pg-sandbox/checkout/v2/pay"}
  }
  Shared BACKEND_URL As String = "http://localhost/demo"

  Public Shared Async Function Main() As Task
    Dim merchantOrderId As String = "ORDID_" & Guid.NewGuid().ToString("N")
    Dim token As String = Await Authorization.GetValidTokenAsync()

    If String.IsNullOrEmpty(token) Then
      Console.WriteLine(JsonConvert.SerializeObject(New With {
                .[error] = "OAuth token not available. Please try again later."
            }))
      Return
    End If

    Dim requestData = New With {
            .merchantOrderId = merchantOrderId,
            .amount = 1000,
            .expireAfter = 1200,
            .metaInfo = New Dictionary(Of String, String) From {
                {"udf1", "additional-information-1"},
                {"udf2", "additional-information-2"},
                {"udf3", "additional-information-3"},
                {"udf4", "additional-information-4"},
                {"udf5", "additional-information-5"}
            },
            .paymentFlow = New With {
                .type = "PG_CHECKOUT",
                .message = "Payment message used for collect requests",
                .merchantUrls = New With {
                    .redirectUrl = $"{BACKEND_URL}/redirect/{merchantOrderId}"
                }
            }
        }
    Dim payment_url As String = payment_urls(environment)
    Dim client = New HttpClient()
    Dim request = New HttpRequestMessage(HttpMethod.Post, payment_url)
    request.Content = New StringContent(JsonConvert.SerializeObject(requestData))
    request.Content.Headers.ContentType = New MediaTypeHeaderValue("application/json")
    request.Headers.Add("Accept", "application/json")
    request.Headers.Add("Authorization", $"O-Bearer {token}")
    Dim response As HttpResponseMessage

    Try
      response = Await client.SendAsync(request)
    Catch ex As Exception
      Console.WriteLine(JsonConvert.SerializeObject(New With {
                .success = False,
                .message = "cURL Error",
                .[error] = ex.Message
            }))
      Return
    End Try

    Dim responseBody As String = Await response.Content.ReadAsStringAsync()
    Dim result = JsonConvert.DeserializeObject(Of Dictionary(Of String, Object))(responseBody)

    If CInt(response.StatusCode) = 200 AndAlso result.ContainsKey("data") AndAlso JsonConvert.DeserializeObject(Of Dictionary(Of String, Object))(result("data").ToString()).ContainsKey("redirectUrl") Then
      Dim data = JsonConvert.DeserializeObject(Of Dictionary(Of String, Object))(result("data").ToString())
      Dim redirectUrl As String = data("redirectUrl").ToString()
      Console.WriteLine($"Redirecting to: {redirectUrl}")
      Return
    Else
      Console.WriteLine(JsonConvert.SerializeObject(result, Formatting.Indented))
    End If
  End Function
End Class
