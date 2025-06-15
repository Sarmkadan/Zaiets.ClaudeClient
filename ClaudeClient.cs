// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Zaiets.ClaudeClient.Exceptions;
using Zaiets.ClaudeClient.Models;
using Zaiets.ClaudeClient.Streaming;

namespace Zaiets.ClaudeClient;

/// <summary>
/// The primary entry point for the Zaiets.ClaudeClient library.
/// Supports chat completions, streaming, tool use, and vision.
/// </summary>
public sealed class ClaudeClient : IDisposable
{
    private static readonly JsonSerializerOptions _jsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _http;
    private readonly ClaudeClientOptions _options;
    private readonly ILogger<ClaudeClient> _logger;
    private readonly bool _ownsHttpClient;

    private const string MessagesEndpoint = "/v1/messages";

    /// <summary>Creates a new <see cref="ClaudeClient"/> with explicit options.</summary>
    public ClaudeClient(ClaudeClientOptions options, ILogger<ClaudeClient>? logger = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? NullLogger<ClaudeClient>.Instance;
        _http = BuildHttpClient(options);
        _ownsHttpClient = true;
    }

    /// <summary>Creates a new <see cref="ClaudeClient"/> using an existing <see cref="HttpClient"/> (for DI scenarios).</summary>
    public ClaudeClient(HttpClient httpClient, ClaudeClientOptions options, ILogger<ClaudeClient>? logger = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? NullLogger<ClaudeClient>.Instance;
        _http = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _ownsHttpClient = false;
        ConfigureHttpClient(_http, options);
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>Sends a single user message and returns the full response.</summary>
    public Task<MessageResponse> CompleteAsync(
        string userMessage,
        string? system = null,
        string? model = null,
        int? maxTokens = null,
        CancellationToken cancellationToken = default)
    {
        var request = new MessageRequestBuilder()
            .WithModel(model ?? _options.DefaultModel)
            .WithMaxTokens(maxTokens ?? _options.DefaultMaxTokens)
            .WithSystem(system ?? string.Empty)
            .AddUserMessage(userMessage)
            .Build();

        return SendAsync(request, cancellationToken);
    }

    /// <summary>Sends a fully configured request and returns the full response.</summary>
    public async Task<MessageResponse> SendAsync(MessageRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        int attempt = 0;
        while (true)
        {
            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(_options.Timeout);

                _logger.LogDebug("Sending request to Claude ({Model}, maxTokens={Max})",
                    request.Model, request.MaxTokens);

                var httpResponse = await _http
                    .PostAsJsonAsync(MessagesEndpoint, request, _jsonOpts, cts.Token)
                    .ConfigureAwait(false);

                await EnsureSuccessAsync(httpResponse, cancellationToken).ConfigureAwait(false);

                var result = await httpResponse.Content
                    .ReadFromJsonAsync<MessageResponse>(_jsonOpts, cts.Token)
                    .ConfigureAwait(false)
                    ?? throw new ClaudeException("Received an empty response body.");

                _logger.LogDebug("Response received: stopReason={Stop}, tokens={Total}",
                    result.StopReason, result.Usage?.TotalTokens);

                return result;
            }
            catch (ClaudeRateLimitException ex) when (attempt < _options.MaxRetries)
            {
                attempt++;
                var delay = ex.RetryAfterSeconds.HasValue
                    ? TimeSpan.FromSeconds(ex.RetryAfterSeconds.Value)
                    : _options.RetryDelay * (int)Math.Pow(2, attempt - 1);

                _logger.LogWarning("Rate limited. Retrying in {Delay}s (attempt {A}/{Max}).",
                    delay.TotalSeconds, attempt, _options.MaxRetries);

                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            }
            catch (ClaudeOverloadedException) when (attempt < _options.MaxRetries)
            {
                attempt++;
                var delay = _options.RetryDelay * (int)Math.Pow(2, attempt - 1);
                _logger.LogWarning("API overloaded. Retrying in {Delay}s.", delay.TotalSeconds);
                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// Streams a response token-by-token, yielding each text delta as it arrives.
    /// Use this for real-time output in chat interfaces.
    /// </summary>
    public async IAsyncEnumerable<string> StreamTextAsync(
        string userMessage,
        string? system = null,
        string? model = null,
        int? maxTokens = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var request = new MessageRequestBuilder()
            .WithModel(model ?? _options.DefaultModel)
            .WithMaxTokens(maxTokens ?? _options.DefaultMaxTokens)
            .WithSystem(system ?? string.Empty)
            .AddUserMessage(userMessage)
            .Build(stream: true);

        await foreach (var evt in StreamEventsAsync(request, cancellationToken).ConfigureAwait(false))
        {
            if (evt is ContentBlockDeltaEvent { Delta: TextDelta td })
                yield return td.Text;
        }
    }

    /// <summary>
    /// Streams low-level <see cref="StreamEvent"/> objects for full control over
    /// tool use, usage stats, and partial JSON accumulation.
    /// </summary>
    public async IAsyncEnumerable<StreamEvent> StreamEventsAsync(
        MessageRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(_options.StreamingTimeout);

        var streamRequest = request with { Stream = true };

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, MessagesEndpoint)
        {
            Content = JsonContent.Create(streamRequest, options: _jsonOpts)
        };
        httpRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

        using var httpResponse = await _http
            .SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cts.Token)
            .ConfigureAwait(false);

        await EnsureSuccessAsync(httpResponse, cancellationToken).ConfigureAwait(false);

        await using var stream = await httpResponse.Content
            .ReadAsStreamAsync(cts.Token)
            .ConfigureAwait(false);

        await foreach (var evt in SseParser.ParseAsync(stream, cts.Token).ConfigureAwait(false))
            yield return evt;
    }

    // ── Internal helpers ──────────────────────────────────────────────────────

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode) return;

        var body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
            throw new ClaudeAuthenticationException();

        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            int? retryAfter = null;
            if (response.Headers.TryGetValues("Retry-After", out var values)
                && int.TryParse(values.FirstOrDefault(), out var seconds))
                retryAfter = seconds;

            throw new ClaudeRateLimitException("Rate limit exceeded.", retryAfter);
        }

        if (response.StatusCode is HttpStatusCode.ServiceUnavailable or (HttpStatusCode)529)
            throw new ClaudeOverloadedException();

        ErrorResponse? err = null;
        try { err = JsonSerializer.Deserialize<ErrorResponse>(body); } catch { /* swallow */ }

        throw new ClaudeApiException(
            response.StatusCode,
            err?.Error.Type ?? "unknown_error",
            err?.Error.Message ?? body);
    }

    private static HttpClient BuildHttpClient(ClaudeClientOptions opts)
    {
        var client = new HttpClient { BaseAddress = new Uri(opts.BaseUrl) };
        ConfigureHttpClient(client, opts);
        return client;
    }

    private static void ConfigureHttpClient(HttpClient client, ClaudeClientOptions opts)
    {
        client.BaseAddress ??= new Uri(opts.BaseUrl);
        client.DefaultRequestHeaders.Add("x-api-key", opts.ResolvedApiKey);
        client.DefaultRequestHeaders.Add("anthropic-version", opts.ApiVersion);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public void Dispose()
    {
        if (_ownsHttpClient) _http.Dispose();
    }
}
