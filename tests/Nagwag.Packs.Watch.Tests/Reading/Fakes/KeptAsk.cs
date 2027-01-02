using Microsoft.Extensions.AI;

namespace Nagwag.Packs.Watch.Tests.Reading.Fakes;

/// <summary>One request as the pretend model got it: what it was told, the settings, and what would stop it.</summary>
internal sealed record KeptAsk(IReadOnlyList<ChatMessage> Messages, ChatOptions? Options, CancellationToken Stop)
{
    /// <summary>All its words, ours and nothing else, with a space between two texts.</summary>
    public string Words() => string.Join(' ', Contents().OfType<TextContent>().Select(text => text.Text));

    /// <summary>Whether it asks only who is in one photo.</summary>
    public bool IsACount => Words().EndsWith("people is how many people are in the whole photo.",
        StringComparison.Ordinal);

    /// <summary>What the person's message holds, in order, a picture as its type and its bytes.</summary>
    public IReadOnlyList<string> Shown() =>
    [
        .. Messages.Where(message => message.Role == ChatRole.User).SelectMany(message => message.Contents).Select(Tell)
    ];

    /// <summary>Everything in every message.</summary>
    private IEnumerable<AIContent> Contents() => Messages.SelectMany(message => message.Contents);

    /// <summary>One piece as a test reads it.</summary>
    private static string Tell(AIContent content) => content switch
    {
        TextContent text => text.Text,
        DataContent data => $"{data.MediaType} {Convert.ToHexString(data.Data.Span)}",
        _ => content.GetType().Name
    };
}
