// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

using System.Text.Json;
using Zaiets.ClaudeClient.Models;

namespace Zaiets.ClaudeClient;

/// <summary>
/// Delegate type for tool handlers: receives the tool name and its input,
/// and returns a result string (or throws on error).
/// </summary>
public delegate Task<string> ToolHandler(string toolName, JsonElement input, CancellationToken cancellationToken);

/// <summary>
/// Orchestrates a full agentic loop with automatic tool execution.
/// Keeps sending requests until the model stops asking for tools or a turn limit is reached.
/// </summary>
public sealed class ToolOrchestrator
{
    private readonly ClaudeClient _client;

    public ToolOrchestrator(ClaudeClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <summary>
    /// Runs the agentic loop starting from <paramref name="initialRequest"/>.
    /// Calls <paramref name="toolHandler"/> for each tool use, then sends results back
    /// automatically until the model produces a final text-only response.
    /// </summary>
    /// <param name="initialRequest">The starting request (must include tool definitions).</param>
    /// <param name="toolHandler">Called for each tool invocation with the tool's input JSON.</param>
    /// <param name="maxTurns">Safety cap on the number of model turns (default 10).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The final <see cref="MessageResponse"/> with no pending tool calls.</returns>
    public async Task<MessageResponse> RunAsync(
        MessageRequest initialRequest,
        ToolHandler toolHandler,
        int maxTurns = 10,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(initialRequest);
        ArgumentNullException.ThrowIfNull(toolHandler);

        // Maintain the full conversation so we can append tool results.
        var messages = new List<Message>(initialRequest.Messages);

        for (int turn = 0; turn < maxTurns; turn++)
        {
            var request = initialRequest with { Messages = messages.AsReadOnly() };
            var response = await _client.SendAsync(request, cancellationToken).ConfigureAwait(false);

            if (!response.HasToolUse)
                return response;

            // Build assistant message preserving all content blocks.
            messages.Add(Message.AssistantWithContent(response.Content));

            // Execute each tool and collect results.
            var resultBlocks = new List<ContentBlock>();
            foreach (var toolUse in response.GetToolUses())
            {
                string resultText;
                bool isError = false;

                try
                {
                    var inputElement = toolUse.Input is JsonElement je
                        ? je
                        : JsonSerializer.SerializeToElement(toolUse.Input ?? new { });

                    resultText = await toolHandler(toolUse.Name, inputElement, cancellationToken)
                        .ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    resultText = ex.Message;
                    isError = true;
                }

                resultBlocks.Add(new ToolResultBlock
                {
                    ToolUseId = toolUse.Id,
                    Content = resultText,
                    IsError = isError
                });
            }

            messages.Add(Message.UserWithContent(resultBlocks));
        }

        throw new InvalidOperationException(
            $"Exceeded maximum tool turns ({maxTurns}). Increase maxTurns or check for runaway tool loops.");
    }
}
