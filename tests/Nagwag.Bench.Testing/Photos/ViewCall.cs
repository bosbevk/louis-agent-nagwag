using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Packs.Watch.Messages.ViewTool;
using Nagwag.Packs.Watch.Messages.ViewTool.Holes;
using Nagwag.Packs.Watch.Photos.Describing;

namespace Nagwag.Bench.Testing.Photos;

/// <summary>The call with which the model has a new photo shown to the person and read by another model.</summary>
public static class ViewCall
{
    /// <summary>What the model, and so the screen, knows the tool by.</summary>
    public const string Tool = nameof(ViewTools.DescribeView);

    /// <summary>The sentence every reading starts with, and no answer that holds none.</summary>
    private static readonly string Opening = BuildOpeningLine("");

    /// <summary>What it starts with when the reader couldn't tell whether anybody is in the photo.</summary>
    private static readonly string UnsureOpening = BuildOpeningLine(MessageText.Format(ViewToolMessage.PeopleUnknown));

    /// <summary>The call as the model writes it. It has no id: the scripted model gives it one.</summary>
    public static FunctionCallContent Written() => new("", Tool);

    /// <summary>
    /// Whether this is the call and a reading came back to it. A photo that wasn't read comes back as an answer too,
    /// one that says so.
    /// </summary>
    public static bool BroughtReading(MadeCall call) =>
        call.Tool == Tool && call.CameBack() && call.Result!.Contains(Opening, StringComparison.Ordinal);

    /// <summary>
    /// Whether a reading came back whose reader couldn't tell if anybody is in the photo, as the tool itself says it.
    /// What the reader wrote doesn't count, whatever that is.
    /// </summary>
    public static bool LeftPeopleUnknown(MadeCall call)
    {
        if (!BroughtReading(call)) return false;

        // The tool's own line stands above the frame with the reader's words, so the first such line is never theirs.
        var opening = call.Result!.Split('\n')
            .FirstOrDefault(line => line.StartsWith(Opening, StringComparison.Ordinal));
        return opening is not null && opening.StartsWith(UnsureOpening, StringComparison.Ordinal);
    }

    /// <summary>The first line of the tool's own words about a reading, with this said of the people in it.</summary>
    private static string BuildOpeningLine(string people)
    {
        var read = new ReadHoles(people, "");
        return MessageText.Format(ViewToolMessage.Read, read).Split('\n')[0].Trim();
    }
}
