// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

using System.Runtime.CompilerServices;
using System.Text.Json;
using Zaiets.ClaudeClient.Exceptions;
using Zaiets.ClaudeClient.Models;

namespace Zaiets.ClaudeClient.Streaming;

/// <summary>Parses server-sent events from a response stream and yields typed <see cref="StreamEvent"/> objects.</summary>
internal static class SseParser
{
    private static readonly JsonSerializerOptions _jsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static async IAsyncEnumerable<StreamEvent> ParseAsync(
        Stream stream,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(stream);

        while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);

            if (line is null) break;
            if (line.Length == 0) continue;                   // blank line = field separator
            if (line.StartsWith(':')) continue;               // SSE comment

            if (!line.StartsWith("data: ", StringComparison.Ordinal)) continue;

            var data = line[6..]; // strip "data: "
            if (data == "[DONE]") yield break;

            StreamEvent? evt = null;
            try
            {
                // We need to peek at the "type" field to decide how to deserialize.
                using var doc = JsonDocument.Parse(data);

                if (!doc.RootElement.TryGetProperty("type", out var typeProp)) continue;
                var type = typeProp.GetString();

                evt = type switch
                {
                    "message_start"       => JsonSerializer.Deserialize<MessageStartEvent>(data, _jsonOpts),
                    "content_block_start" => DeserializeContentBlockStart(data),
                    "content_block_delta" => DeserializeContentBlockDelta(data),
                    "content_block_stop"  => JsonSerializer.Deserialize<ContentBlockStopEvent>(data, _jsonOpts),
                    "message_delta"       => JsonSerializer.Deserialize<MessageDeltaEvent>(data, _jsonOpts),
                    "message_stop"        => new MessageStopEvent(),
                    _                     => null
                };
            }
            catch (JsonException ex)
            {
                throw new ClaudeStreamException($"Failed to parse SSE event: {data}", ex);
            }

            if (evt is not null) yield return evt;
        }
    }

    private static ContentBlockStartEvent? DeserializeContentBlockStart(string data)
    {
        using var doc = JsonDocument.Parse(data);
        var root = doc.RootElement;
        var index = root.GetProperty("index").GetInt32();
        var block = root.GetProperty("content_block");
        var blockType = block.GetProperty("type").GetString();

        ContentBlock? contentBlock = blockType switch
        {
            "text" => new Models.TextBlock { Text = block.TryGetProperty("text", out var t) ? t.GetString() ?? "" : "" },
            "tool_use" => new Models.ToolUseBlock
            {
                Id = block.TryGetProperty("id", out var id) ? id.GetString() ?? "" : "",
                Name = block.TryGetProperty("name", out var n) ? n.GetString() ?? "" : ""
            },
            _ => null
        };

        if (contentBlock is null) return null;
        return new ContentBlockStartEvent { Index = index, ContentBlock = contentBlock };
    }

    private static ContentBlockDeltaEvent? DeserializeContentBlockDelta(string data)
    {
        using var doc = JsonDocument.Parse(data);
        var root = doc.RootElement;
        var index = root.GetProperty("index").GetInt32();
        var delta = root.GetProperty("delta");
        var deltaType = delta.GetProperty("type").GetString();

        ContentDelta? contentDelta = deltaType switch
        {
            "text_delta" => new TextDelta
            {
                Text = delta.TryGetProperty("text", out var t) ? t.GetString() ?? "" : ""
            },
            "input_json_delta" => new InputJsonDelta
            {
                PartialJson = delta.TryGetProperty("partial_json", out var pj) ? pj.GetString() ?? "" : ""
            },
            _ => null
        };

        if (contentDelta is null) return null;
        return new ContentBlockDeltaEvent { Index = index, Delta = contentDelta };
    }
}
