using LouisAgent.Abstractions.Guardrails.Frames;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Messages.AwakeTool;
using Nagwag.Packs.Watch.Messages.Following;
using Nagwag.Packs.Watch.Messages.Following.Holes;
using Nagwag.Packs.Watch.Messages.Marks;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Closer;
using Nagwag.Packs.Watch.People.Telling;
using Nagwag.Packs.Watch.Reading.Doing;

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
    /// <param name="action">What the optional reading of the earlier photos said was happening, if known.</param>
    public static string Tell(FollowedLook look, string story, bool wasFirstTold, string told,
        IReadOnlyList<RoomStep> untold, DoingReading? action = null)
    {
        var marks = look.Seen.Marks;
        var isAllUntold = told.Length == 0;
        List<string> lines = [MessageText.Format(FollowingMessage.Story), Frame(story)];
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
        if (action is not null)
            lines.AddRange([MessageText.Format(FollowingMessage.Action), Frame(TellAction(action))]);
        return string.Join('\n', lines);
    }

    /// <summary>One observation from the action reading, preferring what was happening most recently.</summary>
    internal static string TellAction(DoingReading action)
    {
        if (action.Now.Length > 0) return action.Now;

        var step = action.Steps[0];
        return MessageText.Format(FollowingMessage.ActionStep,
            new ActionStepHoles(step.From, step.To, step.Who.Wire(), step.Kind.Wire(), step.What));
    }

    private static string Frame(string words) =>
        new OutsideText(new OutsideSource(OutsideSourceKind.ToolResult, Source), words).Framed();
}
