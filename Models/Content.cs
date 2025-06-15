// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

using System.Text.Json.Serialization;

namespace Zaiets.ClaudeClient.Models;

/// <summary>Discriminated union for message content blocks.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(TextBlock), "text")]
[JsonDerivedType(typeof(ImageBlock), "image")]
[JsonDerivedType(typeof(ToolUseBlock), "tool_use")]
[JsonDerivedType(typeof(ToolResultBlock), "tool_result")]
public abstract class ContentBlock
{
    [JsonPropertyName("type")]
    public abstract string Type { get; }
}

/// <summary>A plain text content block.</summary>
public sealed class TextBlock : ContentBlock
{
    [JsonPropertyName("type")]
    public override string Type => "text";

    [JsonPropertyName("text")]
    public string Text { get; init; } = string.Empty;

    public static implicit operator TextBlock(string text) => new() { Text = text };
}

/// <summary>An image content block, supporting both URL and base64 sources.</summary>
public sealed class ImageBlock : ContentBlock
{
    [JsonPropertyName("type")]
    public override string Type => "image";

    [JsonPropertyName("source")]
    public ImageSource Source { get; init; } = default!;

    /// <summary>Creates an image block from a publicly accessible URL.</summary>
    public static ImageBlock FromUrl(string url, string mediaType = "image/jpeg") =>
        new() { Source = new ImageSource { SourceType = "url", Url = url, MediaType = mediaType } };

    /// <summary>Creates an image block from raw bytes, encoding them as base64.</summary>
    public static ImageBlock FromBytes(byte[] data, string mediaType = "image/jpeg") =>
        new()
        {
            Source = new ImageSource
            {
                SourceType = "base64",
                Data = Convert.ToBase64String(data),
                MediaType = mediaType
            }
        };
}

/// <summary>The source definition for an image block.</summary>
public sealed class ImageSource
{
    [JsonPropertyName("type")]
    public string SourceType { get; init; } = "url";

    [JsonPropertyName("url")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Url { get; init; }

    [JsonPropertyName("data")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Data { get; init; }

    [JsonPropertyName("media_type")]
    public string MediaType { get; init; } = "image/jpeg";
}

/// <summary>A tool invocation block returned by the model.</summary>
public sealed class ToolUseBlock : ContentBlock
{
    [JsonPropertyName("type")]
    public override string Type => "tool_use";

    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("input")]
    public object? Input { get; init; }
}

/// <summary>A tool result block sent back by the caller after executing a tool.</summary>
public sealed class ToolResultBlock : ContentBlock
{
    [JsonPropertyName("type")]
    public override string Type => "tool_result";

    [JsonPropertyName("tool_use_id")]
    public string ToolUseId { get; init; } = string.Empty;

    [JsonPropertyName("content")]
    public object Content { get; init; } = string.Empty;

    [JsonPropertyName("is_error")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool IsError { get; init; }
}

/// <summary>Fluent builder for mixed content blocks.</summary>
public sealed class ContentBlockBuilder
{
    private readonly List<ContentBlock> _blocks = new();

    public ContentBlockBuilder AddText(string text)
    {
        _blocks.Add(new TextBlock { Text = text });
        return this;
    }

    public ContentBlockBuilder AddImageUrl(string url, string mediaType = "image/jpeg")
    {
        _blocks.Add(ImageBlock.FromUrl(url, mediaType));
        return this;
    }

    public ContentBlockBuilder AddImageBytes(byte[] data, string mediaType = "image/jpeg")
    {
        _blocks.Add(ImageBlock.FromBytes(data, mediaType));
        return this;
    }

    public ContentBlockBuilder AddToolResult(string toolUseId, string content, bool isError = false)
    {
        _blocks.Add(new ToolResultBlock { ToolUseId = toolUseId, Content = content, IsError = isError });
        return this;
    }

    public IReadOnlyList<ContentBlock> Build() => _blocks.AsReadOnly();
}
