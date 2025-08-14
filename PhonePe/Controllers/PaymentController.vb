Imports System.IO
Imports System.Net
Imports System.Web.Http
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq
Imports PhonePe.Helpers
Imports PhonePe.Models

Public Class PaymentController
	Inherits ApiController

	Private ReadOnly clientId As String = ConfigurationManager.AppSettings("PhonePe_ClientId")
	Private ReadOnly clientSecret As String = ConfigurationManager.AppSettings("PhonePe_ClientSecret")
	Private ReadOnly clientVersion As String = ConfigurationManager.AppSettings("PhonePe_ClientVersion")
	Private ReadOnly baseUrl As String = ConfigurationManager.AppSettings("PhonePe_BaseUrl")
	Private ReadOnly redirectUrl As String = ConfigurationManager.AppSettings("PhonePe_RedirectUrl")
	'Private ReadOnly callbackUrl As String = ConfigurationManager.AppSettings("PhonePe_CallbackUrl")


	<HttpPost>
	<Route("api/payment/initiate")>
	Public Function InitiatePayment(request As PaymentRequestModel) As IHttpActionResult

		Dim endpointPath As String = "/checkout/v2/pay"
		Dim apiUrl As String = baseUrl.TrimEnd("/") & endpointPath

		' First get auth token (Already have GetPhonePeAuthToken)
		'Dim authResponse As PhonePeAuthResponse = PhonePeHelper.GetPhonePeAuthToken(baseUrl, clientId, clientVersion, clientSecret)
		'If authResponse Is Nothing OrElse String.IsNullOrEmpty(authResponse.Accesstoken) Then
		'	Return BadRequest("Failed to obtain authorization token.")
		'End If

		' Get the auth token
		Dim authResponse As PhonePeAuthResponse = PhonePeHelper.GetPhonePeAuthToken(baseUrl, clientId, clientVersion, clientSecret)
		If authResponse Is Nothing OrElse String.IsNullOrEmpty(authResponse.Accesstoken) Then
			Return Ok(New With {
								.success = False,
								.message = "Failed to obtain authorization token.",
								.data = Nothing
						})
		End If

		Dim tokenType As String = If(String.IsNullOrEmpty(authResponse.TokenType), "O-Bearer", authResponse.TokenType)
		Dim accessToken As String = authResponse.Accesstoken

		' Prepare payload exactly as phonepe documents
		Dim payload = New With {
		.merchantOrderId = request.OrderId,
		.amount = CInt(request.Amount * 100),    ' paise
		.expireAfter = 3600,
		.metaInfo = New With {
			.udf1 = request.Mobile,
			.udf2 = "new param2",
			.udf3 = "test3"
		},
		.paymentFlow = New With {
			.type = "PG_CHECKOUT",
			.message = "Payment message used for collect requests",
			.merchantUrls = New With {
				.redirectUrl = redirectUrl
			}
		}
	}
		Dim responseJson As String = PhonePeHelper.InitiatePaymentCheckoutV2(apiUrl, tokenType, accessToken, payload, "")

		Dim parsed = JsonConvert.DeserializeObject(Of JObject)(responseJson)
		Dim redirectUrlValue As String = parsed("redirectUrl")?.ToString()

		Return Ok(New With {
				.success = Not String.IsNullOrEmpty(redirectUrlValue),
				.tokenUrl = redirectUrlValue,
				.data = parsed
		})
	End Function


	'<Route("api/payment/status/{merchantOrderId}")>
	<HttpPost>
	<Route("api/payment/status")>
	Public Function GetPaymentStatus(<FromBody> payload As JObject) As IHttpActionResult
		Try
			Dim merchantOrderId As String = payload("merchantOrderId")?.ToString()
			If String.IsNullOrEmpty(merchantOrderId) Then
				Return Ok(New With {
								.success = False,
								.message = "Order ID is required.",
								.data = Nothing
						})
			End If

			' Get the auth token
			Dim authResponse As PhonePeAuthResponse = PhonePeHelper.GetPhonePeAuthToken(baseUrl, clientId, clientVersion, clientSecret)
			If authResponse Is Nothing OrElse String.IsNullOrEmpty(authResponse.Accesstoken) Then
				Return Ok(New With {
								.success = False,
								.message = "Failed to obtain authorization token.",
								.data = Nothing
						})
			End If

			Dim tokenType As String = If(String.IsNullOrEmpty(authResponse.TokenType), "O-Bearer", authResponse.TokenType)
			Dim accessToken As String = authResponse.Accesstoken

			' Build request to PhonePe		
			Dim endpoint As String = $"/checkout/v2/order/{merchantOrderId}/status"
			Dim apiUrl As String = baseUrl.TrimEnd("/") & endpoint

			Dim responseJson As String = PhonePeHelper.checkPaymentStatus(apiUrl, tokenType, accessToken, merchantOrderId)

			If String.IsNullOrWhiteSpace(responseJson) Then
				Return Ok(New With {
								.success = False,
								.message = $"No payment information found for Order ID '{merchantOrderId}'.",
								.data = Nothing
						})
			End If

			' Parse and wrap data
			Dim dataObj = JsonConvert.DeserializeObject(Of Object)(responseJson)

			Return Ok(New With {
						.success = True,
						.message = "Payment status retrieved successfully.",
						.data = dataObj
				})

		Catch ex As Exception
			Return Ok(New With {
						.success = False,
						.message = "An error occurred while fetching payment status.",
						.error = ex.Message
				})
		End Try
	End Function

	' POST api/payment/callback
	<HttpPost>
	<Route("api/payment/callback")>
	Public Function PaymentCallback(<FromBody> callbackData As Object) As IHttpActionResult
		Dim json As String = JsonConvert.SerializeObject(callbackData)
		' TODO: Persist json to DB or log for audit
		Return Ok(New With {.status = "Callback received", .data = callbackData})
	End Function
End Class
