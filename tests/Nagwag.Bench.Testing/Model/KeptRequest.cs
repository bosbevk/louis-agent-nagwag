using System.Text.Encodings.Web;
using System.Text.Json;
using LouisAgent.Core.Llm.Replay;
using Microsoft.Extensions.AI;

namespace Nagwag.Bench.Testing.Model;

/// <summary>
/// One request as the model got it: the framework's own key for the whole of it, and its parts by name, to read.
/// </summary>
/// <param name="Key">
/// What two requests are the same by. It leaves out a message's random id and the time it was made.
/// </param>
/// <param name="Parts">The system prompt, the settings, each tool and each message, written out.</param>
public sealed record KeptRequest(string Key, IReadOnlyDictionary<string, string> Parts)
{
    /// <summary>How many letters a difference shows, and how many of those come before the texts part.</summary>
    private const int Shown = 160, Before = 40;

    /// <summary>One line, an apostrophe left as it is, since a person reads it and no page ever shows it.</summary>
    private static readonly JsonSerializerOptions OneLine = new(AIJsonUtilities.DefaultOptions)
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>The request with these messages and options, written out as it is now.</summary>
    public static KeptRequest Of(IReadOnlyList<ChatMessage> messages, ChatOptions? options)
    {
        IList<AITool> tools = options?.Tools ?? [];
        var system = messages.TakeWhile(message => message.Role == ChatRole.System).ToList();
        var parts = new Dictionary<string, string>
        {
            ["system prompt"] = string.Join('\n', system.Select(message => message.Text).Append(options?.Instructions)),
            ["settings"] = Written(SettingsOf(options)),
            ["tools"] = string.Join(", ", tools.Select(tool => tool.Name))
        };

        // The prompt above is its text alone, so whatever else stands in one is kept beside it.
        var besides = system.SelectMany(message => message.Contents)
            .Where(content => content is not TextContent).ToList();
        if (besides.Count > 0) parts["message 0 (system)"] = Written(besides);
        foreach (var tool in tools)
            parts[$"tool {tool.Name}"] = $"{tool.Description} {(tool as AIFunctionDeclaration)?.JsonSchema}";
        foreach (var (at, message) in messages.Skip(system.Count).Index())
            parts[$"message {at + 1} ({message.Role})"] = Written(message.Contents);

        return new KeptRequest(ModelAsk.Of(messages, options, null).ToAsk().Key, parts);
    }

    /// <summary>
    /// Each part that isn't the same in the other request, with both texts from where they part; empty only when their
    /// keys are the same too.
    /// </summary>
    public IReadOnlyList<string> FindDifferences(KeptRequest other)
    {
        if (Key == other.Key) return [];

        List<string> found =
        [
            .. Parts.Keys.Union(other.Parts.Keys)
                .Where(name => Parts.GetValueOrDefault(name) != other.Parts.GetValueOrDefault(name))
                .Select(name => $"{name}: {Told(Parts.GetValueOrDefault(name), other.Parts.GetValueOrDefault(name))}")
        ];
        return found.Count > 0 ? found : ["a part that isn't written out here: the keys differ"];
    }

    /// <summary>Two texts, each from a little before the place they part, so a long one stays readable.</summary>
    private static string Told(string? one, string? another)
    {
        if (one is null || another is null) return one is null ? "only in the other" : "missing in the other";

        var parting = one.Zip(another).TakeWhile(pair => pair.First == pair.Second).Count();
        return $"\"{Excerpt(one, parting)}\", against \"{Excerpt(another, parting)}\"";
    }

    /// <summary>A piece of a text around this letter.</summary>
    private static string Excerpt(string text, int around)
    {
        var from = Math.Max(0, around - Before);
        return text.Substring(from, Math.Min(Shown, text.Length - from));
    }

    /// <summary>The options that are neither a tool nor a text: the thinking and the output limit among them.</summary>
    private static ChatOptions SettingsOf(ChatOptions? options)
    {
        var settings = options?.Clone() ?? new ChatOptions();
        (settings.Tools, settings.Instructions) = (null, null);
        return settings;
    }

    /// <summary>A part as Microsoft.Extensions.AI writes it, on one line.</summary>
    private static string Written<T>(T part) => JsonSerializer.Serialize(part, OneLine);
}
