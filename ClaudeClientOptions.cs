// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

namespace Zaiets.ClaudeClient;

/// <summary>Configuration options for <see cref="ClaudeClient"/>.</summary>
public sealed class ClaudeClientOptions
{
    /// <summary>
    /// Your Anthropic API key. If not set, the client falls back to the
    /// <c>ANTHROPIC_API_KEY</c> environment variable.
    /// </summary>
    public string? ApiKey { get; set; }

    /// <summary>
    /// Base URL for the Anthropic API.
    /// Defaults to <c>https://api.anthropic.com</c>.
    /// Override for proxies or private deployments.
    /// </summary>
    public string BaseUrl { get; set; } = "https://api.anthropic.com";

    /// <summary>Anthropic API version header value. Defaults to <c>2023-06-01</c>.</summary>
    public string ApiVersion { get; set; } = "2023-06-01";

    /// <summary>
    /// Maximum time to wait for a non-streaming response.
    /// Defaults to 60 seconds.
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Maximum time to wait for a streaming response to complete.
    /// Defaults to 10 minutes (long-running generations).
    /// </summary>
    public TimeSpan StreamingTimeout { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>Default model used when none is specified on a request.</summary>
    public string DefaultModel { get; set; } = Models.ClaudeModels.Sonnet4;

    /// <summary>Default maximum token limit when none is specified on a request.</summary>
    public int DefaultMaxTokens { get; set; } = 1024;

    /// <summary>
    /// Maximum number of automatic retries on transient errors (429, 529, 503).
    /// Set to 0 to disable retries.
    /// </summary>
    public int MaxRetries { get; set; } = 2;

    /// <summary>
    /// Initial delay before the first retry. Doubles on each subsequent attempt.
    /// </summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromMilliseconds(500);

    internal string ResolvedApiKey =>
        ApiKey
        ?? Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY")
        ?? throw new InvalidOperationException(
            "No API key found. Set ClaudeClientOptions.ApiKey or the ANTHROPIC_API_KEY environment variable.");
}
