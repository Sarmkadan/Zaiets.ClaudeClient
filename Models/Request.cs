// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

using System.Text.Json.Serialization;

namespace Zaiets.ClaudeClient.Models;

/// <summary>Request payload sent to the Claude Messages API.</summary>
public sealed record MessageRequest
{
    [JsonPropertyName("model")]
    public string Model { get; init; } = ClaudeModels.Sonnet4;

    [JsonPropertyName("messages")]
    public IReadOnlyList<Message> Messages { get; init; } = Array.Empty<Message>();

    [JsonPropertyName("max_tokens")]
    public int MaxTokens { get; init; } = 1024;

    [JsonPropertyName("system")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? System { get; init; }

    [JsonPropertyName("temperature")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Temperature { get; init; }

    [JsonPropertyName("top_p")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? TopP { get; init; }

    [JsonPropertyName("top_k")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? TopK { get; init; }

    [JsonPropertyName("tools")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<Tool>? Tools { get; init; }

    [JsonPropertyName("tool_choice")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ToolChoice? ToolChoice { get; init; }

    [JsonPropertyName("stream")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Stream { get; init; }

    [JsonPropertyName("stop_sequences")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? StopSequences { get; init; }

    [JsonPropertyName("metadata")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public RequestMetadata? Metadata { get; init; }
}

/// <summary>Optional metadata attached to a request (e.g. for user attribution).</summary>
public sealed class RequestMetadata
{
    [JsonPropertyName("user_id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? UserId { get; init; }
}

/// <summary>Fluent builder for <see cref="MessageRequest"/>.</summary>
public sealed class MessageRequestBuilder
{
    private string _model = ClaudeModels.Sonnet4;
    private readonly List<Message> _messages = new();
    private int _maxTokens = 1024;
    private string? _system;
    private double? _temperature;
    private double? _topP;
    private int? _topK;
    private readonly List<Tool> _tools = new();
    private ToolChoice? _toolChoice;
    private readonly List<string> _stopSequences = new();
    private string? _userId;

    public MessageRequestBuilder WithModel(string model) { _model = model; return this; }
    public MessageRequestBuilder WithMaxTokens(int tokens) { _maxTokens = tokens; return this; }
    public MessageRequestBuilder WithSystem(string prompt) { _system = prompt; return this; }
    public MessageRequestBuilder WithTemperature(double temp) { _temperature = temp; return this; }
    public MessageRequestBuilder WithTopP(double topP) { _topP = topP; return this; }
    public MessageRequestBuilder WithTopK(int topK) { _topK = topK; return this; }
    public MessageRequestBuilder WithUserId(string userId) { _userId = userId; return this; }

    public MessageRequestBuilder AddMessage(Message message) { _messages.Add(message); return this; }
    public MessageRequestBuilder AddUserMessage(string text) { _messages.Add(Message.User(text)); return this; }
    public MessageRequestBuilder AddAssistantMessage(string text) { _messages.Add(Message.Assistant(text)); return this; }

    public MessageRequestBuilder AddTool(Tool tool) { _tools.Add(tool); return this; }
    public MessageRequestBuilder WithToolChoice(ToolChoice choice) { _toolChoice = choice; return this; }
    public MessageRequestBuilder AddStopSequence(string seq) { _stopSequences.Add(seq); return this; }

    public MessageRequest Build(bool stream = false) => new()
    {
        Model = _model,
        Messages = _messages.AsReadOnly(),
        MaxTokens = _maxTokens,
        System = _system,
        Temperature = _temperature,
        TopP = _topP,
        TopK = _topK,
        Tools = _tools.Count > 0 ? _tools.AsReadOnly() : null,
        ToolChoice = _toolChoice,
        StopSequences = _stopSequences.Count > 0 ? _stopSequences.AsReadOnly() : null,
        Metadata = _userId is not null ? new RequestMetadata { UserId = _userId } : null,
        Stream = stream
    };
}

/// <summary>Well-known Claude model identifiers.</summary>
public static class ClaudeModels
{
    public const string Opus4 = "claude-opus-4-5";
    public const string Sonnet4 = "claude-sonnet-4-5";
    public const string Haiku4 = "claude-haiku-4-5";
    public const string Sonnet37 = "claude-3-7-sonnet-20250219";
    public const string Opus3 = "claude-3-opus-20240229";
    public const string Sonnet35 = "claude-3-5-sonnet-20241022";
    public const string Haiku35 = "claude-3-5-haiku-20241022";
}
