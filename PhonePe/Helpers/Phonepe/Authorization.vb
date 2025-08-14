Imports System
Imports System.Collections.Generic
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Threading.Tasks
Imports System.Web
Imports Newtonsoft.Json


Namespace Helpers.PhonePe

  Public Class Authorization

    Private Shared ReadOnly environment As String = "uat"
    Private Shared ReadOnly authUrls As Dictionary(Of String, String) = New Dictionary(Of String, String) From {
        {"prod", "https://api.phonepe.com/apis/identity-manager/v1/oauth/token"},
        {"uat", "https://api-preprod.phonepe.com/apis/pg-sandbox/v1/oauth/token"}
    }
    Private Shared ReadOnly authUrl As String = authUrls(environment)
    Private Shared ReadOnly payload As Dictionary(Of String, String) = New Dictionary(Of String, String) From {
        {"client_id", ""},
        {"client_version", ""},
        {"client_secret", ""},
        {"grant_type", "client_credentials"}
    }

    Private Shared accessToken As String = Nothing
    Private Shared tokenExpiry As Long? = Nothing
    Private Shared ReadOnly httpClient As HttpClient = New HttpClient()

    Public Shared Async Function GetValidTokenAsync() As Task(Of String)
      Dim currentTime As Long = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()

      If tokenExpiry Is Nothing OrElse tokenExpiry - currentTime <= 5 * 60 * 1000 Then
        Await FetchOAuthTokenAsync()
      End If

      Return accessToken
    End Function

    Private Shared Async Function FetchOAuthTokenAsync() As Task
      Dim content = New FormUrlEncodedContent(payload)
      Dim request = New HttpRequestMessage(HttpMethod.Post, authUrl) With {
          .Content = content
      }
      request.Headers.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))

      Try
        Dim response As HttpResponseMessage = Await httpClient.SendAsync(request)
        Dim responseBody As String = Await response.Content.ReadAsStringAsync()

        If response.IsSuccessStatusCode Then
          Dim result = JsonConvert.DeserializeObject(Of PhonePeTokenResponse)(responseBody)

          If result IsNot Nothing AndAlso Not String.IsNullOrEmpty(result.access_token) Then
            accessToken = result.access_token
            tokenExpiry = result.expires_at * 1000
          Else
            Console.[Error].WriteLine("Missing token or expiry in response.")
          End If
        Else
          Console.[Error].WriteLine($"Failed to fetch token. Status: {response.StatusCode}, Body: {responseBody}")
        End If

      Catch ex As Exception
        Console.[Error].WriteLine($"Exception during token fetch: {ex.Message}")
      End Try
    End Function

    Public Shared Async Function PrintTokenResponseAsync() As Task
      Dim token As String = Await GetValidTokenAsync()

      If Not String.IsNullOrEmpty(token) AndAlso tokenExpiry IsNot Nothing Then
        Dim expiresIn As Long = (tokenExpiry.Value - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()) / 1000
        Dim response = New With {
                  .access_token = token,
                  .expires_in = expiresIn
              }
        Console.WriteLine(JsonConvert.SerializeObject(response, Formatting.Indented))
      Else
        Console.WriteLine(JsonConvert.SerializeObject(New With {
                  .[error] = "Token not available or expired"
              }))
      End If
    End Function
  End Class
End Namespace

Public Class PhonePeTokenResponse
  Public Property access_token As String
  Public Property expires_at As Long
End Class
