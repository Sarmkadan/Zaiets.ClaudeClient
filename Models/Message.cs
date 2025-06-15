// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

using System.Text.Json.Serialization;

namespace Zaiets.ClaudeClient.Models;

/// <summary>Represents a single conversation message.</summary>
public sealed class Message
{
    /// <summary>The role of the message author.</summary>
    [JsonPropertyName("role")]
    public string Role { get; init; } = MessageRole.User;

    /// <summary>The content of the message. Can be a plain string or a list of content blocks.</summary>
    [JsonPropertyName("content")]
    public object Content { get; init; } = string.Empty;

    /// <summary>Creates a user text message.</summary>
    public static Message User(string text) => new() { Role = MessageRole.User, Content = text };

    /// <summary>Creates an assistant text message.</summary>
    public static Message Assistant(string text) => new() { Role = MessageRole.Assistant, Content = text };

    /// <summary>Creates a user message with multiple content blocks (text + images).</summary>
    public static Message UserWithContent(IEnumerable<ContentBlock> blocks) =>
        new() { Role = MessageRole.User, Content = blocks.ToList() };

    /// <summary>Creates an assistant message with content blocks (used when composing tool results).</summary>
    public static Message AssistantWithContent(IEnumerable<ContentBlock> blocks) =>
        new() { Role = MessageRole.Assistant, Content = blocks.ToList() };
}

/// <summary>Well-known role constants.</summary>
public static class MessageRole
{
    public const string User = "user";
    public const string Assistant = "assistant";
}

/// <summary>Builds a conversation history fluently.</summary>
public sealed class ConversationBuilder
{
    private readonly List<Message> _messages = new();

    /// <summary>Appends a user text message.</summary>
    public ConversationBuilder AddUser(string text)
    {
        _messages.Add(Message.User(text));
        return this;
    }

    /// <summary>Appends an assistant text message.</summary>
    public ConversationBuilder AddAssistant(string text)
    {
        _messages.Add(Message.Assistant(text));
        return this;
    }

    /// <summary>Appends a user message with mixed content (text and/or images).</summary>
    public ConversationBuilder AddUserWithContent(Action<ContentBlockBuilder> configure)
    {
        var builder = new ContentBlockBuilder();
        configure(builder);
        _messages.Add(Message.UserWithContent(builder.Build()));
        return this;
    }

    /// <summary>Returns the built message list.</summary>
    public IReadOnlyList<Message> Build() => _messages.AsReadOnly();
}
