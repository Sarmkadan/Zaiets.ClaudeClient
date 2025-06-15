// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

using System.Text.Json;
using System.Text.Json.Serialization;
using Zaiets.ClaudeClient.Models;

namespace Zaiets.ClaudeClient.Streaming;

/// <summary>Discriminated base for all server-sent events from the streaming API.</summary>
public abstract class StreamEvent
{
    public abstract string EventType { get; }
}

/// <summary>Fires once at the start of a streaming response with metadata.</summary>
public sealed class MessageStartEvent : StreamEvent
{
    public override string EventType => "message_start";

    [JsonPropertyName("message")]
    public StreamMessageStart Message { get; init; } = default!;
}

public sealed class StreamMessageStart
{
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    [JsonPropertyName("model")]
    public string Model { get; init; } = string.Empty;

    [JsonPropertyName("role")]
    public string Role { get; init; } = string.Empty;

    [JsonPropertyName("usage")]
    public UsageInfo Usage { get; init; } = default!;
}

/// <summary>Fires each time a content block begins (text, tool_use, etc.).</summary>
public sealed class ContentBlockStartEvent : StreamEvent
{
    public override string EventType => "content_block_start";

    [JsonPropertyName("index")]
    public int Index { get; init; }

    [JsonPropertyName("content_block")]
    public ContentBlock ContentBlock { get; init; } = default!;
}

/// <summary>Carries an incremental delta for the current content block.</summary>
public sealed class ContentBlockDeltaEvent : StreamEvent
{
    public override string EventType => "content_block_delta";

    [JsonPropertyName("index")]
    public int Index { get; init; }

    [JsonPropertyName("delta")]
    public ContentDelta Delta { get; init; } = default!;
}

/// <summary>Signals that the current content block is complete.</summary>
public sealed class ContentBlockStopEvent : StreamEvent
{
    public override string EventType => "content_block_stop";

    [JsonPropertyName("index")]
    public int Index { get; init; }
}

/// <summary>Fires once at the end of a streaming response with final usage stats.</summary>
public sealed class MessageDeltaEvent : StreamEvent
{
    public override string EventType => "message_delta";

    [JsonPropertyName("delta")]
    public MessageDelta Delta { get; init; } = default!;

    [JsonPropertyName("usage")]
    public UsageInfo Usage { get; init; } = default!;
}

public sealed class MessageDelta
{
    [JsonPropertyName("stop_reason")]
    public string? StopReason { get; init; }

    [JsonPropertyName("stop_sequence")]
    public string? StopSequence { get; init; }
}

/// <summary>Signals the end of the stream.</summary>
public sealed class MessageStopEvent : StreamEvent
{
    public override string EventType => "message_stop";
}

/// <summary>Incremental content within a content block.</summary>
public abstract class ContentDelta { }

public sealed class TextDelta : ContentDelta
{
    [JsonPropertyName("text")]
    public string Text { get; init; } = string.Empty;
}

public sealed class InputJsonDelta : ContentDelta
{
    [JsonPropertyName("partial_json")]
    public string PartialJson { get; init; } = string.Empty;
}

/// <summary>Aggregates a full text response from a sequence of stream events.</summary>
public sealed class StreamAccumulator
{
    private readonly System.Text.StringBuilder _text = new();
    private string? _stopReason;
    private UsageInfo? _finalUsage;
    private string _model = string.Empty;
    private string _id = string.Empty;

    public void Apply(StreamEvent evt)
    {
        switch (evt)
        {
            case MessageStartEvent start:
                _id = start.Message.Id;
                _model = start.Message.Model;
                break;
            case ContentBlockDeltaEvent delta when delta.Delta is TextDelta td:
                _text.Append(td.Text);
                break;
            case MessageDeltaEvent msgDelta:
                _stopReason = msgDelta.Delta.StopReason;
                _finalUsage = msgDelta.Usage;
                break;
        }
    }

    public string Text => _text.ToString();
    public string? StopReason => _stopReason;
    public UsageInfo? Usage => _finalUsage;
    public string Model => _model;
    public string Id => _id;
}
