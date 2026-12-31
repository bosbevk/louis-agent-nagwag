using LouisAgent.Abstractions.Guardrails.Frames;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Messages.AwakeTool;
using Nagwag.Packs.Watch.Messages.Following;
using Nagwag.Packs.Watch.Messages.Following.Holes;
using Nagwag.Packs.Watch.Messages.Marks;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Naming;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Closer;
using Nagwag.Packs.Watch.Reading.Doing;

namespace Nagwag.Packs.Watch.Movements.Waking.Following;

/// <summary>
/// What the AI reads of a look the program began: what it can point at, and last the scene of the visit. All that may
/// be another model's words stands in a frame, and everybody has the id of the scene.
/// </summary>
internal static class LookWords
{
    /// <summary>What a frame says its words came from.</summary>
    private const string Source = "the_look";

    /// <summary>The words for this look.</summary>
    /// <param name="look">The look.</param>
    /// <param name="scene">The scene of the visit so far, in the forms the AI gets.</param>
    /// <param name="names">What everybody in it is called.</param>
    /// <param name="wasFirstTold">
    /// Whether the person already read at first sight who came, so that is untold only as far as it says more.
    /// </param>
    /// <param name="told">What the program told of this look just now, in its words; empty when nothing.</param>
    /// <param name="action">What the optional reading of the earlier photos said was happening, if known.</param>
    public static string Tell(FollowedLook look, string scene, SceneNames names, bool wasFirstTold, string told,
        DoingReading? action = null)
    {
        var marks = look.Seen.Marks;
        List<string> lines = [MessageText.Format(FollowingMessage.Looked)];
        if (told.Length > 0)
            lines.AddRange([MessageText.Format(FollowingMessage.ToldNow), Frame(names.WriteIds(told))]);
        if (marks is { HasLetters: true })
        {
            lines.Add(MessageText.Format(FollowingMessage.Things));
            lines.Add(Frame(string.Join('\n', marks.TellThings())));
            lines.Add(MessageText.Format(MarkMessage.HowToPoint));
        }

        lines.AddRange(CloserWords.TellPlaces(marks).Select(names.WriteIds));
        if (wasFirstTold) lines.Add(MessageText.Format(AwakeToolMessage.AlreadyTold));
        if (action is not null)
            lines.AddRange([MessageText.Format(FollowingMessage.Action), Frame(TellAction(action))]);
        // The newest facts come last, where a model goes by them best.
        lines.AddRange([MessageText.Format(FollowingMessage.Scene), Frame(scene)]);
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
