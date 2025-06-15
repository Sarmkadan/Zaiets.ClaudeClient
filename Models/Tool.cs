// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Zaiets.ClaudeClient.Models;

/// <summary>Defines a tool that Claude can invoke during a conversation.</summary>
public sealed class Tool
{
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("description")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    [JsonPropertyName("input_schema")]
    public JsonElement InputSchema { get; init; }

    /// <summary>Creates a tool from an explicit JSON schema string.</summary>
    public static Tool Create(string name, string description, string jsonSchema)
    {
        var schema = JsonSerializer.Deserialize<JsonElement>(jsonSchema);
        return new Tool { Name = name, Description = description, InputSchema = schema };
    }

    /// <summary>Creates a simple tool with named string parameters.</summary>
    public static Tool CreateSimple(string name, string description, params (string param, string paramDesc, bool required)[] parameters)
    {
        var props = new Dictionary<string, object>();
        var required = new List<string>();

        foreach (var (param, paramDesc, isRequired) in parameters)
        {
            props[param] = new { type = "string", description = paramDesc };
            if (isRequired) required.Add(param);
        }

        var schema = new
        {
            type = "object",
            properties = props,
            required = required.Count > 0 ? required.ToArray() : null
        };

        var json = JsonSerializer.Serialize(schema, new JsonSerializerOptions
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        });

        return Create(name, description, json);
    }
}

/// <summary>Controls how Claude uses tools during a request.</summary>
[JsonConverter(typeof(ToolChoiceConverter))]
public abstract class ToolChoice
{
    /// <summary>Claude decides whether to use a tool (default).</summary>
    public static ToolChoice Auto { get; } = new AutoToolChoice();

    /// <summary>Claude must use at least one tool.</summary>
    public static ToolChoice Any { get; } = new AnyToolChoice();

    /// <summary>Claude must use the specific named tool.</summary>
    public static ToolChoice Specific(string toolName) => new SpecificToolChoice(toolName);

    /// <summary>Claude must not use any tools.</summary>
    public static ToolChoice None { get; } = new NoneToolChoice();
}

public sealed class AutoToolChoice : ToolChoice { }
public sealed class AnyToolChoice : ToolChoice { }
public sealed class NoneToolChoice : ToolChoice { }
public sealed class SpecificToolChoice(string name) : ToolChoice
{
    public string Name { get; } = name;
}

internal sealed class ToolChoiceConverter : JsonConverter<ToolChoice>
{
    public override ToolChoice? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => throw new NotSupportedException("Deserialization of ToolChoice is not supported.");

    public override void Write(Utf8JsonWriter writer, ToolChoice value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        switch (value)
        {
            case AutoToolChoice:
                writer.WriteString("type", "auto");
                break;
            case AnyToolChoice:
                writer.WriteString("type", "any");
                break;
            case NoneToolChoice:
                writer.WriteString("type", "none");
                break;
            case SpecificToolChoice specific:
                writer.WriteString("type", "tool");
                writer.WriteString("name", specific.Name);
                break;
        }
        writer.WriteEndObject();
    }
}
