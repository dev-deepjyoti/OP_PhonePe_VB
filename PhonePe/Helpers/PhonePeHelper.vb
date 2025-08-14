Imports System.IO
Imports System.Net
Imports System.Security.Cryptography
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq
Imports PhonePe.Models

Namespace Helpers
  Public Class PhonePeHelper

    Public Shared Function GetPhonePeAuthToken(baseUrl As String,
                                       clientId As String,
                                        clientVersion As String,
                                        clientSecret As String) As PhonePeAuthResponse

      Dim endPoint As String = "/v1/oauth/token"
      Dim apiUrl As String = baseUrl & endPoint

      Dim payload As String = $"client_id={clientId}&client_version={clientVersion}&client_secret={clientSecret}&grant_type=client_credentials"

      Dim req As Net.HttpWebRequest = CType(Net.WebRequest.Create(apiUrl), Net.HttpWebRequest)
      req.Method = "POST"
      req.ContentType = "application/x-www-form-urlencoded"
      Using sw As New IO.StreamWriter(req.GetRequestStream())
        sw.Write(payload)
      End Using

      Using response As HttpWebResponse = CType(req.GetResponse(), HttpWebResponse)
        Using reader As New StreamReader(response.GetResponseStream())
          Dim jsonResponse As String = reader.ReadToEnd()
          ' Deserialize into our typed object
          'Dim authData As PhonePeAuthResponse = JsonConvert.DeserializeObject(Of PhonePeAuthResponse)(jsonResponse)
          'Return authData

          Dim jObj As JObject = JObject.Parse(jsonResponse)

          Dim authData As New PhonePeAuthResponse With {
                .Accesstoken = jObj.Value(Of String)("access_token"),
                .TokenType = jObj.Value(Of String)("token_type"),
                .SessionExpiresAt = jObj.Value(Of Long)("session_expires_at")
          }
          Return authData
        End Using
      End Using
    End Function

    ''' <summary>
    ''' Call PhonePe /checkout/v2/pay with raw JSON body and Authorization header.
    ''' </summary>
    Public Shared Function InitiatePaymentCheckoutV2(apiUrl As String,
                                                   tokenType As String,
                                                   accessToken As String,
                                                   payload As Object,
                                                   Optional merchantId As String = Nothing) As String
      ' Ensure TLS1.2 (useful for older .NET frameworks)
      ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol Or SecurityProtocolType.Tls12

      Dim retval As String = String.Empty

      ' Serialize payload to JSON (NOT base64)
      Dim jsonPayload As String = JsonConvert.SerializeObject(payload)

      Try
        Dim req As HttpWebRequest = CType(WebRequest.Create(apiUrl), HttpWebRequest)
        req.Method = "POST"
        req.ContentType = "application/json"

        ' Authorization header - match exactly what you used in Postman (O-Bearer <token>)
        req.Headers("Authorization") = $"{tokenType} {accessToken}"

        ' Optional: some integrations also want X-MERCHANT-ID header; add if needed
        If Not String.IsNullOrEmpty(merchantId) Then
          req.Headers("X-MERCHANT-ID") = merchantId
        End If

        ' Write JSON body bytes correctly
        Dim requestBody As Byte() = Encoding.UTF8.GetBytes(jsonPayload)
        req.ContentLength = requestBody.Length
        Using reqStream = req.GetRequestStream()
          reqStream.Write(requestBody, 0, requestBody.Length)
        End Using

        ' Read response
        Using resp As HttpWebResponse = CType(req.GetResponse(), HttpWebResponse)
          Using sr As New StreamReader(resp.GetResponseStream(), Encoding.UTF8)
            retval = sr.ReadToEnd()
          End Using
        End Using

      Catch ex As WebException
        ' Try to read error response body if any (PhonePe will often send JSON with error cause)
        If ex.Response IsNot Nothing Then
          Using errResp As HttpWebResponse = CType(ex.Response, HttpWebResponse)
            Using sr As New StreamReader(errResp.GetResponseStream(), Encoding.UTF8)
              retval = sr.ReadToEnd()
            End Using
          End Using
        Else
          retval = $"ERROR: {ex.Message}"
        End If
      Catch ex2 As Exception
        retval = $"ERROR: {ex2.Message}"
      End Try
      Return retval
    End Function


    ''' <summary>
    ''' Call PhonePe "/checkout/v2/order/status" with raw JSON body and Authorization header.
    ''' </summary>
    Public Shared Function checkPaymentStatus(apiUrl As String,
                                              tokenType As String,
                                              accessToken As String,
                                              merchantOrderId As String) As String
      ' Ensure TLS1.2 (useful for older .NET frameworks)
      ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol Or SecurityProtocolType.Tls12

      Dim retval As String = String.Empty

      Try
        Dim req As HttpWebRequest = CType(WebRequest.Create(apiUrl), HttpWebRequest)
        req.Method = "GET"
        req.ContentType = "application/json"
        req.Headers("Authorization") = $"{tokenType} {accessToken}"

        '    ' Payload
        '    Dim payload = New JObject From {
        '    {"details", False},
        '    {"errorContext", True},
        '    {"merchantOrderId", merchantOrderId}
        '}

        '    ' Serialize payload to JSON (NOT base64)
        '    Dim jsonPayload As String = JsonConvert.SerializeObject(payload)

        '    Dim requestBody As Byte() = Encoding.UTF8.GetBytes(jsonPayload)
        '    req.ContentLength = requestBody.Length
        '    Using reqStream = req.GetRequestStream()
        '      reqStream.Write(requestBody, 0, requestBody.Length)
        '    End Using

        ' Read response
        Using resp As HttpWebResponse = CType(req.GetResponse(), HttpWebResponse)
          Using sr As New StreamReader(resp.GetResponseStream(), Encoding.UTF8)
            retval = sr.ReadToEnd()
          End Using
        End Using

      Catch ex As WebException
        ' Try to read error response body if any (PhonePe will often send JSON with error cause)
        If ex.Response IsNot Nothing Then
          Using errResp As HttpWebResponse = CType(ex.Response, HttpWebResponse)
            Using sr As New StreamReader(errResp.GetResponseStream(), Encoding.UTF8)
              retval = sr.ReadToEnd()
            End Using
          End Using
        Else
          retval = $"ERROR: {ex.Message}"
        End If
      Catch ex2 As Exception
        retval = $"ERROR: {ex2.Message}"
      End Try
      Return retval
    End Function


    Public Shared Function GenerateSHA256Hash(input As String) As String
      Using sha As SHA256 = SHA256Managed.Create()
        Dim bytes As Byte() = Encoding.UTF8.GetBytes(input)
        Dim hash As Byte() = sha.ComputeHash(bytes)
        Dim builder As New StringBuilder()
        For Each b As Byte In hash
          builder.Append(b.ToString("x2"))
        Next
        Return builder.ToString()
      End Using
    End Function

  End Class
End Namespace
