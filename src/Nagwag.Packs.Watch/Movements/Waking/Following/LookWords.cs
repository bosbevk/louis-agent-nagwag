using LouisAgent.Abstractions.Guardrails.Frames;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.AwakeTool;
using Nagwag.Packs.Watch.Messages.Following;
using Nagwag.Packs.Watch.Messages.Marks;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Closer;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Looks;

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
    /// <param name="wasFirstTold">Whether the person already read who the photo shows at first sight.</param>
    public static string Tell(FollowedLook look, string story, bool wasFirstTold)
    {
        var marks = look.Seen.Marks;
        List<string> lines =
        [
            MessageText.Format(FollowingMessage.Story), Frame(story),
            MessageText.Format(FollowingMessage.Steps), Frame(StepWords.Tell(look.InRoom.Untold)),
            .. PeopleWords.Tell(look.InRoom.People)
        ];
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
