using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.EventTool;
using Nagwag.Packs.Watch.Messages.EventTool.Holes.Finding;

namespace Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;

/// <summary>
/// The first line of what was found, which has the events in a few words. The program can give it to the person as it
/// is, so that their order never depends on a model.
/// </summary>
public static class InShort
{
    /// <summary>What the line starts with.</summary>
    private static readonly string Start = Write("");

    /// <summary>These words as that line.</summary>
    internal static string Write(string events)
    {
        var holes = new InShortHoles(events);
        return MessageText.Format(EventToolMessage.InShort, holes);
    }

    /// <summary>The words of that line in an answer of <see cref="EventTools.FindEvents"/>; empty without one.</summary>
    public static string ReadFrom(string answer) =>
        // The first one is ours, since all that a model wrote comes after it.
        answer.Split('\n').FirstOrDefault(line => line.StartsWith(Start, StringComparison.Ordinal)) is { } line
            ? line[Start.Length..].Trim()
            : "";
}
