// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

using System.Net;

namespace Zaiets.ClaudeClient.Exceptions;

/// <summary>Base exception for all errors originating from the Claude API client.</summary>
public class ClaudeException : Exception
{
    public ClaudeException(string message) : base(message) { }
    public ClaudeException(string message, Exception inner) : base(message, inner) { }
}

/// <summary>Thrown when the API returns a non-success HTTP status code.</summary>
public class ClaudeApiException : ClaudeException
{
    /// <summary>The HTTP status code returned by the API.</summary>
    public HttpStatusCode StatusCode { get; }

    /// <summary>The error type returned by the API (e.g. "invalid_request_error").</summary>
    public string ErrorType { get; }

    public ClaudeApiException(HttpStatusCode statusCode, string errorType, string message)
        : base($"Claude API error [{(int)statusCode} {errorType}]: {message}")
    {
        StatusCode = statusCode;
        ErrorType = errorType;
    }
}

/// <summary>Thrown when the API key is missing or rejected.</summary>
public sealed class ClaudeAuthenticationException : ClaudeException
{
    public ClaudeAuthenticationException()
        : base("Authentication failed. Check that your ANTHROPIC_API_KEY is correct.") { }

    public ClaudeAuthenticationException(string message) : base(message) { }
}

/// <summary>Thrown when the API returns 429 Too Many Requests.</summary>
public sealed class ClaudeRateLimitException : ClaudeApiException
{
    /// <summary>Seconds to wait before retrying, if the server provided a Retry-After header.</summary>
    public int? RetryAfterSeconds { get; }

    public ClaudeRateLimitException(string message, int? retryAfterSeconds = null)
        : base(HttpStatusCode.TooManyRequests, "rate_limit_error", message)
    {
        RetryAfterSeconds = retryAfterSeconds;
    }
}

/// <summary>Thrown when the API returns 529 or 503 (overloaded).</summary>
public sealed class ClaudeOverloadedException : ClaudeApiException
{
    public ClaudeOverloadedException()
        : base((HttpStatusCode)529, "overloaded_error",
            "Anthropic's API is temporarily overloaded. Please retry after a short delay.") { }
}

/// <summary>Thrown when response streaming is interrupted unexpectedly.</summary>
public sealed class ClaudeStreamException : ClaudeException
{
    public ClaudeStreamException(string message) : base(message) { }
    public ClaudeStreamException(string message, Exception inner) : base(message, inner) { }
}
