// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

using System.Text.Json.Serialization;

namespace Zaiets.ClaudeClient.Models;

/// <summary>Full response from the Claude Messages API.</summary>
public sealed class MessageResponse
{
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    [JsonPropertyName("role")]
    public string Role { get; init; } = string.Empty;

    [JsonPropertyName("content")]
    public IReadOnlyList<ContentBlock> Content { get; init; } = Array.Empty<ContentBlock>();

    [JsonPropertyName("model")]
    public string Model { get; init; } = string.Empty;

    [JsonPropertyName("stop_reason")]
    public string? StopReason { get; init; }

    [JsonPropertyName("stop_sequence")]
    public string? StopSequence { get; init; }

    [JsonPropertyName("usage")]
    public UsageInfo Usage { get; init; } = default!;

    // ---- Convenience helpers ----

    /// <summary>Returns the concatenated text from all TextBlocks in the response.</summary>
    public string GetText()
    {
        return string.Concat(Content.OfType<TextBlock>().Select(b => b.Text));
    }

    /// <summary>Returns all ToolUseBlocks in the response (model wants to call tools).</summary>
    public IEnumerable<ToolUseBlock> GetToolUses() => Content.OfType<ToolUseBlock>();

    /// <summary>True when the model stopped because it wants to call a tool.</summary>
    public bool HasToolUse => StopReason == StopReasons.ToolUse;

    /// <summary>True when the model finished its turn naturally.</summary>
    public bool IsEndTurn => StopReason == StopReasons.EndTurn;
}

/// <summary>Token usage information for billing and monitoring.</summary>
public sealed class UsageInfo
{
    [JsonPropertyName("input_tokens")]
    public int InputTokens { get; init; }

    [JsonPropertyName("output_tokens")]
    public int OutputTokens { get; init; }

    [JsonPropertyName("cache_creation_input_tokens")]
    public int CacheCreationInputTokens { get; init; }

    [JsonPropertyName("cache_read_input_tokens")]
    public int CacheReadInputTokens { get; init; }

    public int TotalTokens => InputTokens + OutputTokens;
}

/// <summary>Well-known stop reason strings.</summary>
public static class StopReasons
{
    public const string EndTurn = "end_turn";
    public const string MaxTokens = "max_tokens";
    public const string StopSequence = "stop_sequence";
    public const string ToolUse = "tool_use";
}

/// <summary>Error response body returned by the API.</summary>
public sealed class ErrorResponse
{
    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    [JsonPropertyName("error")]
    public ErrorDetail Error { get; init; } = default!;
}

public sealed class ErrorDetail
{
    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;
}
