using LouisAgent.Abstractions.Guardrails.Frames;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.AwakeTool;
using Nagwag.Packs.Watch.Messages.Following;
using Nagwag.Packs.Watch.Messages.Marks;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Closer;
using Nagwag.Packs.Watch.People.Telling;

namespace Nagwag.Packs.Watch.Movements.Waking.Following;

/// <summary>
/// What the AI reads of a look the program began: the visit so far, what is new, and what it can point at. All that
/// may be another model's words stands in a frame.
/// </summary>
internal static class LookWords
{
    /// <summary>What a frame says its words came from.</summary>
    private const string Source = "the_look";

    /// <summary>The words for this look.</summary>
    /// <param name="look">The look.</param>
    /// <param name="story">The visit so far.</param>
    /// <param name="wasFirstTold">
    /// Whether the person already read at first sight who came, so that is untold only as far as it says more.
    /// </param>
    /// <param name="told">What the program told of this look just now, in its words; empty when nothing.</param>
    /// <param name="untold">What the person wasn't told of.</param>
    /// <param name="open">What is still open, in the program's own words; empty when nothing is.</param>
    public static string Tell(FollowedLook look, string story, bool wasFirstTold, string told,
        IReadOnlyList<RoomStep> untold, string open)
    {
        var marks = look.Seen.Marks;
        var isAllUntold = told.Length == 0;
        // Before all else and outside every frame, since these are the program's words and no model's.
        List<string> lines = open.Length == 0 ? [] : [open];
        lines.AddRange([MessageText.Format(FollowingMessage.Story), Frame(story)]);
        if (!isAllUntold) lines.AddRange([MessageText.Format(FollowingMessage.ToldNow), Frame(told)]);
        if (untold.Count > 0)
            lines.AddRange(
            [
                MessageText.Format(isAllUntold ? FollowingMessage.Steps : FollowingMessage.AlsoNew),
                Frame(StepWords.Tell(untold))
            ]);
        lines.AddRange(PeopleWords.Tell(look.InRoom.People));
        if (marks is { HasLetters: true })
        {
            lines.Add(MessageText.Format(FollowingMessage.Things));
            lines.Add(Frame(string.Join('\n', marks.TellThings())));
            lines.Add(MessageText.Format(MarkMessage.HowToPoint));
        }

        lines.AddRange(CloserWords.TellPlaces(marks));
        if (wasFirstTold) lines.Add(MessageText.Format(AwakeToolMessage.AlreadyTold));
        return string.Join('\n', lines);
    }

    private static string Frame(string words) =>
        new OutsideText(new OutsideSource(OutsideSourceKind.ToolResult, Source), words).Framed();
}
