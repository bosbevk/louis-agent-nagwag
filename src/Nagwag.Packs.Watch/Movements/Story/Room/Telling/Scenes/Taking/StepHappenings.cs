using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Messages.Scene.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Taking;

/// <summary>What a step of a visit is in its scene: what the program knows, and what the Looking agent said.</summary>
internal static class StepHappenings
{
    /// <summary>
    /// The program's fact first, and then the Looking agent's words, which never stand as one. There is always at
    /// least one of the two.
    /// </summary>
    public static IReadOnlyList<SceneHappening> HappeningsOf(RoomStep step, SceneId? who)
    {
        if (step is { Kind: StepKind.LostSight, MustBeTold: true, Of.WayOut: { Length: > 0 } way })
        {
            var gone = MessageText.Format(SceneMessage.IsGoneThatWay, new SceneWordsHoles(way));
            return [new SceneHappening(step.At, who, gone, SceneSource.Program)];
        }

        // How long somebody is there, which way they went and how many there are, the program worked out itself.
        var source = step.Kind is StepKind.StaysLong or StepKind.Went or StepKind.Crowd or StepKind.AllGone
            ? SceneSource.Program
            : SceneSource.LookingAgent;
        if (FindFact(step) is not { } message)
            return [new SceneHappening(step.At, who, StepWords.TellWithoutName(step), source)];

        var fact = new SceneHappening(step.At, who, MessageText.Format(message), SceneSource.Program);
        // What goes with any other of these steps is a name, or how somebody differs.
        return step.Kind is StepKind.Came or StepKind.CameBack && step.Words.Length > 0
            ? [fact, new SceneHappening(step.At, who, step.Words, SceneSource.LookingAgent)]
            : [fact];
    }

    /// <summary>What the program itself knows of such a step; none when it has only the Looking agent's word.</summary>
    private static SceneMessage? FindFact(RoomStep step) => step.Kind switch
    {
        StepKind.Came => SceneMessage.WasFirstSeen,
        StepKind.CameBack => SceneMessage.WasSeenAgain,
        StepKind.Left => SceneMessage.WasSeenLeaving,
        StepKind.LostSight when step.MustBeTold => SceneMessage.IsGone,
        StepKind.LostSight => SceneMessage.IsNotSeenNow,
        StepKind.Unsure => SceneMessage.MayBeAnother,
        StepKind.NotPlaced => SceneMessage.MayBeOneOfBefore,
        StepKind.TurnedOutKnown => SceneMessage.LooksLikeOneOfBefore,
        StepKind.TurnedOutNew => SceneMessage.IsNobodyOfBefore,
        StepKind.MorePeople => SceneMessage.MorePeopleCounted,
        StepKind.WritingToYou => SceneMessage.WritingSeen,
        _ => null
    };
}
