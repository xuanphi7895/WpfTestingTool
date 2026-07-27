//using System.Diagnostics;
//using System.Net;
//using System.Net.Http;
//using System.Net.Sockets;
//using System.Text;
//using System.Text.Json;

//namespace WpfTestingTool.Services;

//public class HttpClientService
//{
//    private readonly HttpClient _httpClient;

//    public HttpClientService()
//    {
//        _httpClient = new HttpClient
//        {
//            Timeout = TimeSpan.FromSeconds(30)
//        };
//    }

//    public async Task<HttpResponseDetails> SendRequestAsync(HttpRequestDetails request)
//    {
//        var stopwatch = Stopwatch.StartNew();

//        try
//        {
//            // Validate URL
//            if (string.IsNullOrWhiteSpace(request.Url) || !Uri.TryCreate(request.Url, UriKind.Absolute, out _))
//            {
//                stopwatch.Stop();
//                return CreateErrorResponse(
//                    errorCode: "INVALID_URL",
//                    statusCode: 0,
//                    message: "Invalid or empty URL provided",
//                    responseTime: stopwatch.ElapsedMilliseconds
//                );
//            }

//            var httpRequest = new HttpRequestMessage(
//                new HttpMethod(request.Method),
//                request.Url);

//            // Add body if present
//            if (!string.IsNullOrEmpty(request.Body))
//            {
//                httpRequest.Content = new StringContent(request.Body, Encoding.UTF8, "application/json");
//            }

//            // Add headers
//            foreach (var header in request.Headers)
//            {
//                try
//                {
//                    if (!httpRequest.Headers.TryAddWithoutValidation(header.Key, header.Value))
//                    {
//                        httpRequest.Content?.Headers.TryAddWithoutValidation(header.Key, header.Value);
//                    }
//                }
//                catch (Exception ex)
//                {
//                    // Continue with other headers if one fails
//                    Console.WriteLine($"Failed to add header {header.Key}: {ex.Message}");
//                }
//            }

//            // Send request
//            var response = await _httpClient.SendAsync(httpRequest);
//            stopwatch.Stop();

//            // Read response body
//            var responseBody = await response.Content.ReadAsStringAsync();

//            // Determine error code based on status code
//            string? errorCode = null;
//            string? errorMessage = null;

//            if (!response.IsSuccessStatusCode)
//            {
//                errorCode = GetErrorCodeFromStatusCode(response.StatusCode);
//                errorMessage = $"HTTP {(int)response.StatusCode} - {response.ReasonPhrase}";
//            }

//            return new HttpResponseDetails
//            {
//                IsSuccess = response.IsSuccessStatusCode,
//                StatusCode = (int)response.StatusCode,
//                StatusText = response.ReasonPhrase ?? response.StatusCode.ToString(),
//                ResponseBody = responseBody,
//                Headers = response.Headers
//                    .Concat(response.Content.Headers)
//                    .ToDictionary(h => h.Key, h => string.Join(", ", h.Value)),
//                ResponseTime = stopwatch.ElapsedMilliseconds,
//                ErrorCode = errorCode,
//                ErrorMessage = errorMessage
//            };
//        }
//        catch (HttpRequestException ex)
//        {
//            stopwatch.Stop();

//            // Network-level errors
//            return ex.InnerException switch
//            {
//                SocketException socketEx => CreateErrorResponse(
//                    errorCode: "NETWORK_ERROR",
//                    statusCode: 0,
//                    message: $"Network error: {socketEx.Message} (Code: {socketEx.ErrorCode})",
//                    details: socketEx.ToString(),
//                    responseTime: stopwatch.ElapsedMilliseconds
//                ),
//                _ => CreateErrorResponse(
//                    errorCode: "HTTP_REQUEST_ERROR",
//                    statusCode: (int?)ex.StatusCode ?? 0,
//                    message: ex.Message,
//                    details: ex.ToString(),
//                    responseTime: stopwatch.ElapsedMilliseconds
//                )
//            };
//        }
//        catch (TaskCanceledException ex)
//        {
//            stopwatch.Stop();

//            // Timeout or cancellation
//            return CreateErrorResponse(
//                errorCode: ex.CancellationToken.IsCancellationRequested ? "CANCELLED" : "TIMEOUT",
//                statusCode: 0,
//                message: ex.CancellationToken.IsCancellationRequested
//                    ? "Request was cancelled"
//                    : "Request timed out (30 seconds)",
//                details: ex.ToString(),
//                responseTime: stopwatch.ElapsedMilliseconds
//            );
//        }
//        catch (InvalidOperationException ex)
//        {
//            stopwatch.Stop();

//            // Invalid request configuration
//            return CreateErrorResponse(
//                errorCode: "INVALID_REQUEST",
//                statusCode: 0,
//                message: $"Invalid request configuration: {ex.Message}",
//                details: ex.ToString(),
//                responseTime: stopwatch.ElapsedMilliseconds
//            );
//        }
//        catch (UriFormatException ex)
//        {
//            stopwatch.Stop();

//            // Malformed URL
//            return CreateErrorResponse(
//                errorCode: "INVALID_URL",
//                statusCode: 0,
//                message: $"Malformed URL: {ex.Message}",
//                details: ex.ToString(),
//                responseTime: stopwatch.ElapsedMilliseconds
//            );
//        }
//        catch (Exception ex)
//        {
//            stopwatch.Stop();

//            // Catch-all for unexpected errors
//            return CreateErrorResponse(
//                errorCode: "UNKNOWN_ERROR",
//                statusCode: 0,
//                message: $"Unexpected error: {ex.Message}",
//                details: ex.ToString(),
//                responseTime: stopwatch.ElapsedMilliseconds
//            );
//        }
//    }

//    private static string GetErrorCodeFromStatusCode(HttpStatusCode statusCode)
//    {
//        return statusCode switch
//        {
//            // 4xx Client Errors
//            HttpStatusCode.BadRequest => "BAD_REQUEST",
//            HttpStatusCode.Unauthorized => "UNAUTHORIZED",
//            HttpStatusCode.PaymentRequired => "PAYMENT_REQUIRED",
//            HttpStatusCode.Forbidden => "FORBIDDEN",
//            HttpStatusCode.NotFound => "NOT_FOUND",
//            HttpStatusCode.MethodNotAllowed => "METHOD_NOT_ALLOWED",
//            HttpStatusCode.NotAcceptable => "NOT_ACCEPTABLE",
//            HttpStatusCode.ProxyAuthenticationRequired => "PROXY_AUTH_REQUIRED",
//            HttpStatusCode.RequestTimeout => "REQUEST_TIMEOUT",
//            HttpStatusCode.Conflict => "CONFLICT",
//            HttpStatusCode.Gone => "GONE",
//            HttpStatusCode.LengthRequired => "LENGTH_REQUIRED",
//            HttpStatusCode.PreconditionFailed => "PRECONDITION_FAILED",
//            HttpStatusCode.RequestEntityTooLarge => "PAYLOAD_TOO_LARGE",
//            HttpStatusCode.RequestUriTooLong => "URI_TOO_LONG",
//            HttpStatusCode.UnsupportedMediaType => "UNSUPPORTED_MEDIA_TYPE",
//            HttpStatusCode.RequestedRangeNotSatisfiable => "RANGE_NOT_SATISFIABLE",
//            HttpStatusCode.ExpectationFailed => "EXPECTATION_FAILED",
//            HttpStatusCode.UnprocessableEntity => "UNPROCESSABLE_ENTITY",
//            HttpStatusCode.Locked => "LOCKED",
//            HttpStatusCode.FailedDependency => "FAILED_DEPENDENCY",
//            HttpStatusCode.UpgradeRequired => "UPGRADE_REQUIRED",
//            HttpStatusCode.PreconditionRequired => "PRECONDITION_REQUIRED",
//            HttpStatusCode.TooManyRequests => "TOO_MANY_REQUESTS",
//            HttpStatusCode.RequestHeaderFieldsTooLarge => "HEADERS_TOO_LARGE",
//            HttpStatusCode.UnavailableForLegalReasons => "UNAVAILABLE_LEGAL",

//            // 5xx Server Errors
//            HttpStatusCode.InternalServerError => "INTERNAL_SERVER_ERROR",
//            HttpStatusCode.NotImplemented => "NOT_IMPLEMENTED",
//            HttpStatusCode.BadGateway => "BAD_GATEWAY",
//            HttpStatusCode.ServiceUnavailable => "SERVICE_UNAVAILABLE",
//            HttpStatusCode.GatewayTimeout => "GATEWAY_TIMEOUT",
//            HttpStatusCode.HttpVersionNotSupported => "HTTP_VERSION_NOT_SUPPORTED",
//            HttpStatusCode.VariantAlsoNegotiates => "VARIANT_ALSO_NEGOTIATES",
//            HttpStatusCode.InsufficientStorage => "INSUFFICIENT_STORAGE",
//            HttpStatusCode.LoopDetected => "LOOP_DETECTED",
//            HttpStatusCode.NotExtended => "NOT_EXTENDED",
//            HttpStatusCode.NetworkAuthenticationRequired => "NETWORK_AUTH_REQUIRED",

//            // Default
//            _ => $"HTTP_ERROR_{(int)statusCode}"
//        };
//    }

//    private static HttpResponseDetails CreateErrorResponse(
//        string errorCode,
//        int statusCode,
//        string message,
//        string? details = null,
//        long responseTime = 0)
//    {
//        var errorBody = new
//        {
//            error = errorCode,
//            message,
//            details,
//            timestamp = DateTime.UtcNow
//        };

//        return new HttpResponseDetails
//        {
//            IsSuccess = false,
//            StatusCode = statusCode,
//            StatusText = errorCode,
//            ResponseBody = JsonSerializer.Serialize(errorBody, new JsonSerializerOptions { WriteIndented = true }),
//            Headers = new Dictionary<string, string>(),
//            ResponseTime = responseTime,
//            ErrorCode = errorCode,
//            ErrorMessage = message,
//            ErrorDetails = details
//        };
//    }
//}

//public record HttpRequestDetails
//{
//    public string Url { get; init; } = string.Empty;
//    public string Method { get; init; } = "GET";
//    public string Body { get; init; } = string.Empty;
//    public Dictionary<string, string> Headers { get; init; } = new();
//}

//public record HttpResponseDetails
//{
//    public bool IsSuccess { get; init; }
//    public int StatusCode { get; init; }
//    public string StatusText { get; init; } = string.Empty;
//    public string ResponseBody { get; init; } = string.Empty;
//    public Dictionary<string, string> Headers { get; init; } = new();
//    public long ResponseTime { get; init; }

//    // Error information
//    public string? ErrorCode { get; init; }
//    public string? ErrorMessage { get; init; }
//    public string? ErrorDetails { get; init; }
//}

using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace WpfTestingTool.Services;

public class HttpClientService
{
    private readonly HttpClient _httpClient;

    public HttpClientService()
    {
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
    }

    public async Task<HttpResponseDetails> SendRequestAsync(HttpRequestDetails request)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            // 1. Validate URL
            if (string.IsNullOrWhiteSpace(request.Url) || !Uri.TryCreate(request.Url, UriKind.Absolute, out _))
            {
                stopwatch.Stop();
                return CreateErrorResponse(
                    errorCode: "INVALID_URL",
                    statusCode: 0,
                    message: "Invalid or empty URL provided",
                    responseTime: stopwatch.ElapsedMilliseconds
                );
            }

            // 2. Validate HTTP Method
            if (!IsValidHttpMethod(request.Method))
            {
                stopwatch.Stop();
                return CreateErrorResponse(
                    errorCode: "INVALID_METHOD",
                    statusCode: 0,
                    message: $"Invalid HTTP method: {request.Method}. Valid methods: GET, POST, PUT, PATCH, DELETE, HEAD, OPTIONS",
                    responseTime: stopwatch.ElapsedMilliseconds
                );
            }

            // 3. Validate Body for methods that require/support it
            if (MethodRequiresBody(request.Method) && string.IsNullOrWhiteSpace(request.Body))
            {
                stopwatch.Stop();
                return CreateErrorResponse(
                    errorCode: "MISSING_BODY",
                    statusCode: 0,
                    message: $"{request.Method} requests typically require a request body",
                    details: "Proceeding without body, but this may cause server errors",
                    responseTime: stopwatch.ElapsedMilliseconds
                );
            }

            // 4. Validate JSON format if content-type is JSON
            var contentType = GetContentType(request.Headers);
            if (!string.IsNullOrEmpty(request.Body) && IsJsonContentType(contentType))
            {
                var jsonValidation = ValidateJson(request.Body);
                if (!jsonValidation.IsValid)
                {
                    stopwatch.Stop();
                    return CreateErrorResponse(
                        errorCode: "INVALID_JSON",
                        statusCode: 0,
                        message: "Request body contains invalid JSON",
                        details: jsonValidation.Error,
                        responseTime: stopwatch.ElapsedMilliseconds
                    );
                }
            }

            // 5. Validate Body should not be sent with GET/DELETE/HEAD
            if (MethodShouldNotHaveBody(request.Method) && !string.IsNullOrWhiteSpace(request.Body))
            {
                stopwatch.Stop();
                return CreateErrorResponse(
                    errorCode: "INVALID_BODY_FOR_METHOD",
                    statusCode: 0,
                    message: $"{request.Method} requests should not have a request body",
                    details: "Body will be ignored by most servers",
                    responseTime: stopwatch.ElapsedMilliseconds
                );
            }

            var httpRequest = new HttpRequestMessage(
                new HttpMethod(request.Method),
                request.Url);

            // 6. Add body with proper content type
            if (!string.IsNullOrEmpty(request.Body) && !MethodShouldNotHaveBody(request.Method))
            {
                var mediaType = string.IsNullOrEmpty(contentType) ? "application/json" : contentType;

                try
                {
                    httpRequest.Content = new StringContent(request.Body, Encoding.UTF8, mediaType);
                }
                catch (Exception ex)
                {
                    stopwatch.Stop();
                    return CreateErrorResponse(
                        errorCode: "INVALID_CONTENT",
                        statusCode: 0,
                        message: "Failed to create request content",
                        details: ex.Message,
                        responseTime: stopwatch.ElapsedMilliseconds
                    );
                }
            }

            // 7. Add headers (skip Content-Type as it's already set)
            foreach (var header in request.Headers.Where(h => !h.Key.Equals("Content-Type", StringComparison.OrdinalIgnoreCase)))
            {
                try
                {
                    if (!httpRequest.Headers.TryAddWithoutValidation(header.Key, header.Value))
                    {
                        httpRequest.Content?.Headers.TryAddWithoutValidation(header.Key, header.Value);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to add header {header.Key}: {ex.Message}");
                }
            }

            // 8. Send request
            var response = await _httpClient.SendAsync(httpRequest);
            stopwatch.Stop();

            // 9. Read response body
            var responseBody = await response.Content.ReadAsStringAsync();

            // 10. Determine error code based on status code
            string? errorCode = null;
            string? errorMessage = null;

            if (!response.IsSuccessStatusCode)
            {
                errorCode = GetErrorCodeFromStatusCode(response.StatusCode);
                errorMessage = $"HTTP {(int)response.StatusCode} - {response.ReasonPhrase}";
            }

            return new HttpResponseDetails
            {
                IsSuccess = response.IsSuccessStatusCode,
                StatusCode = (int)response.StatusCode,
                StatusText = response.ReasonPhrase ?? response.StatusCode.ToString(),
                ResponseBody = responseBody,
                Headers = response.Headers
                    .Concat(response.Content.Headers)
                    .ToDictionary(h => h.Key, h => string.Join(", ", h.Value)),
                ResponseTime = stopwatch.ElapsedMilliseconds,
                ErrorCode = errorCode,
                ErrorMessage = errorMessage
            };
        }
        catch (HttpRequestException ex)
        {
            stopwatch.Stop();

            // Network-level errors
            return ex.InnerException switch
            {
                SocketException socketEx => CreateErrorResponse(
                    errorCode: "NETWORK_ERROR",
                    statusCode: 0,
                    message: $"Network error: {socketEx.Message} (Code: {socketEx.ErrorCode})",
                    details: socketEx.ToString(),
                    responseTime: stopwatch.ElapsedMilliseconds
                ),
                _ => CreateErrorResponse(
                    errorCode: "HTTP_REQUEST_ERROR",
                    statusCode: (int?)ex.StatusCode ?? 0,
                    message: ex.Message,
                    details: ex.ToString(),
                    responseTime: stopwatch.ElapsedMilliseconds
                )
            };
        }
        catch (TaskCanceledException ex)
        {
            stopwatch.Stop();

            // Timeout or cancellation
            return CreateErrorResponse(
                errorCode: ex.CancellationToken.IsCancellationRequested ? "CANCELLED" : "TIMEOUT",
                statusCode: 0,
                message: ex.CancellationToken.IsCancellationRequested
                    ? "Request was cancelled"
                    : "Request timed out (30 seconds)",
                details: ex.ToString(),
                responseTime: stopwatch.ElapsedMilliseconds
            );
        }
        catch (InvalidOperationException ex)
        {
            stopwatch.Stop();

            // Invalid request configuration
            return CreateErrorResponse(
                errorCode: "INVALID_REQUEST",
                statusCode: 0,
                message: $"Invalid request configuration: {ex.Message}",
                details: ex.ToString(),
                responseTime: stopwatch.ElapsedMilliseconds
            );
        }
        catch (UriFormatException ex)
        {
            stopwatch.Stop();

            // Malformed URL
            return CreateErrorResponse(
                errorCode: "INVALID_URL",
                statusCode: 0,
                message: $"Malformed URL: {ex.Message}",
                details: ex.ToString(),
                responseTime: stopwatch.ElapsedMilliseconds
            );
        }
        catch (Exception ex)
        {
            stopwatch.Stop();

            // Catch-all for unexpected errors
            return CreateErrorResponse(
                errorCode: "UNKNOWN_ERROR",
                statusCode: 0,
                message: $"Unexpected error: {ex.Message}",
                details: ex.ToString(),
                responseTime: stopwatch.ElapsedMilliseconds
            );
        }
    }

    // Validation Helper Methods
    private static bool IsValidHttpMethod(string method)
    {
        var validMethods = new[] { "GET", "POST", "PUT", "PATCH", "DELETE", "HEAD", "OPTIONS", "TRACE" };
        return validMethods.Contains(method.ToUpperInvariant());
    }

    private static bool MethodRequiresBody(string method)
    {
        var methodsRequiringBody = new[] { "POST", "PUT", "PATCH" };
        return methodsRequiringBody.Contains(method.ToUpperInvariant());
    }

    private static bool MethodShouldNotHaveBody(string method)
    {
        var methodsWithoutBody = new[] { "GET", "DELETE", "HEAD", "OPTIONS", "TRACE" };
        return methodsWithoutBody.Contains(method.ToUpperInvariant());
    }

    private static string GetContentType(Dictionary<string, string> headers)
    {
        var contentTypeHeader = headers.FirstOrDefault(h =>
            h.Key.Equals("Content-Type", StringComparison.OrdinalIgnoreCase));

        return contentTypeHeader.Value ?? "application/json";
    }

    private static bool IsJsonContentType(string contentType)
    {
        return contentType.Contains("json", StringComparison.OrdinalIgnoreCase);
    }

    private static (bool IsValid, string? Error) ValidateJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return (true, null); // Empty is valid
        }

        try
        {
            using (JsonDocument.Parse(json))
            {
                return (true, null);
            }
        }
        catch (JsonException ex)
        {
            return (false, $"JSON parsing error at line {ex.LineNumber}, position {ex.BytePositionInLine}: {ex.Message}");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    private static string GetErrorCodeFromStatusCode(HttpStatusCode statusCode)
    {
        return statusCode switch
        {
            // 4xx Client Errors
            HttpStatusCode.BadRequest => "BAD_REQUEST",
            HttpStatusCode.Unauthorized => "UNAUTHORIZED",
            HttpStatusCode.PaymentRequired => "PAYMENT_REQUIRED",
            HttpStatusCode.Forbidden => "FORBIDDEN",
            HttpStatusCode.NotFound => "NOT_FOUND",
            HttpStatusCode.MethodNotAllowed => "METHOD_NOT_ALLOWED",
            HttpStatusCode.NotAcceptable => "NOT_ACCEPTABLE",
            HttpStatusCode.ProxyAuthenticationRequired => "PROXY_AUTH_REQUIRED",
            HttpStatusCode.RequestTimeout => "REQUEST_TIMEOUT",
            HttpStatusCode.Conflict => "CONFLICT",
            HttpStatusCode.Gone => "GONE",
            HttpStatusCode.LengthRequired => "LENGTH_REQUIRED",
            HttpStatusCode.PreconditionFailed => "PRECONDITION_FAILED",
            HttpStatusCode.RequestEntityTooLarge => "PAYLOAD_TOO_LARGE",
            HttpStatusCode.RequestUriTooLong => "URI_TOO_LONG",
            HttpStatusCode.UnsupportedMediaType => "UNSUPPORTED_MEDIA_TYPE",
            HttpStatusCode.RequestedRangeNotSatisfiable => "RANGE_NOT_SATISFIABLE",
            HttpStatusCode.ExpectationFailed => "EXPECTATION_FAILED",
            HttpStatusCode.UnprocessableEntity => "UNPROCESSABLE_ENTITY",
            HttpStatusCode.Locked => "LOCKED",
            HttpStatusCode.FailedDependency => "FAILED_DEPENDENCY",
            HttpStatusCode.UpgradeRequired => "UPGRADE_REQUIRED",
            HttpStatusCode.PreconditionRequired => "PRECONDITION_REQUIRED",
            HttpStatusCode.TooManyRequests => "TOO_MANY_REQUESTS",
            HttpStatusCode.RequestHeaderFieldsTooLarge => "HEADERS_TOO_LARGE",
            HttpStatusCode.UnavailableForLegalReasons => "UNAVAILABLE_LEGAL",

            // 5xx Server Errors
            HttpStatusCode.InternalServerError => "INTERNAL_SERVER_ERROR",
            HttpStatusCode.NotImplemented => "NOT_IMPLEMENTED",
            HttpStatusCode.BadGateway => "BAD_GATEWAY",
            HttpStatusCode.ServiceUnavailable => "SERVICE_UNAVAILABLE",
            HttpStatusCode.GatewayTimeout => "GATEWAY_TIMEOUT",
            HttpStatusCode.HttpVersionNotSupported => "HTTP_VERSION_NOT_SUPPORTED",
            HttpStatusCode.VariantAlsoNegotiates => "VARIANT_ALSO_NEGOTIATES",
            HttpStatusCode.InsufficientStorage => "INSUFFICIENT_STORAGE",
            HttpStatusCode.LoopDetected => "LOOP_DETECTED",
            HttpStatusCode.NotExtended => "NOT_EXTENDED",
            HttpStatusCode.NetworkAuthenticationRequired => "NETWORK_AUTH_REQUIRED",

            // Default
            _ => $"HTTP_ERROR_{(int)statusCode}"
        };
    }

    private static HttpResponseDetails CreateErrorResponse(
        string errorCode,
        int statusCode,
        string message,
        string? details = null,
        long responseTime = 0)
    {
        var errorBody = new
        {
            error = errorCode,
            message,
            details,
            timestamp = DateTime.UtcNow,
            suggestion = GetErrorSuggestion(errorCode)
        };

        return new HttpResponseDetails
        {
            IsSuccess = false,
            StatusCode = statusCode,
            StatusText = errorCode,
            ResponseBody = JsonSerializer.Serialize(errorBody, new JsonSerializerOptions { WriteIndented = true }),
            Headers = new Dictionary<string, string>(),
            ResponseTime = responseTime,
            ErrorCode = errorCode,
            ErrorMessage = message,
            ErrorDetails = details
        };
    }

    private static string GetErrorSuggestion(string errorCode)
    {
        return errorCode switch
        {
            "INVALID_JSON" => "Check your JSON syntax. Use a JSON validator or formatter.",
            "MISSING_BODY" => "POST/PUT/PATCH requests usually require a request body.",
            "INVALID_BODY_FOR_METHOD" => "GET/DELETE requests should not have a body. Remove the request body.",
            "INVALID_METHOD" => "Use a valid HTTP method: GET, POST, PUT, PATCH, DELETE.",
            "INVALID_URL" => "Ensure the URL starts with http:// or https://",
            "BAD_REQUEST" => "The server cannot process the request. Check your request body and parameters.",
            "UNAUTHORIZED" => "Add authentication headers (e.g., Authorization: Bearer token).",
            "FORBIDDEN" => "You don't have permission to access this resource.",
            "NOT_FOUND" => "The requested resource was not found. Check the URL.",
            "TIMEOUT" => "The server took too long to respond. Try again or increase timeout.",
            "NETWORK_ERROR" => "Check your internet connection and firewall settings.",
            _ => "Review the error details for more information."
        };
    }
}

public record HttpRequestDetails
{
    public string Url { get; init; } = string.Empty;
    public string Method { get; init; } = "GET";
    public string Body { get; init; } = string.Empty;
    public Dictionary<string, string> Headers { get; init; } = new();
}

public record HttpResponseDetails
{
    public bool IsSuccess { get; init; }
    public int StatusCode { get; init; }
    public string StatusText { get; init; } = string.Empty;
    public string ResponseBody { get; init; } = string.Empty;
    public Dictionary<string, string> Headers { get; init; } = new();
    public long ResponseTime { get; init; }

    // Error information
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }
    public string? ErrorDetails { get; init; }
}