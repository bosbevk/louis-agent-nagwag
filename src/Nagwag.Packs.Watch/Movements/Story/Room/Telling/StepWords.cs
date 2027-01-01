using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Room;
using Nagwag.Packs.Watch.Messages.Room.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling;

/// <summary>The steps of a visit in the program's own sentences, for when no AI's words come.</summary>
public static class StepWords
{
    /// <summary>These steps, one sentence each, in their order; empty when there are none.</summary>
    public static string Tell(IReadOnlyList<RoomStep> steps) => string.Join(' ', steps.Select(TellOne));

    /// <summary>What happened without whom it is about, as it stands in the story under their name.</summary>
    internal static string TellWithoutName(RoomStep step)
    {
        var words = new WordsHoles(step.Words);
        return step.Kind switch
        {
            StepKind.Came => TellWith(step.IsUnsure ? RoomMessage.IsThereIThink : RoomMessage.IsThere, words),
            StepKind.CameBack => TellWith(step.IsUnsure ? RoomMessage.IsBackIThink : RoomMessage.IsBack, words),
            StepKind.Left => MessageText.Format(RoomMessage.HasLeft),
            StepKind.LostSight => MessageText.Format(RoomMessage.NoLongerSeen),
            StepKind.Unsure => MessageText.Format(RoomMessage.MayBeAnother),
            StepKind.NotPlaced when step.Words.Length == 0 => MessageText.Format(RoomMessage.NotPlacedAtAll),
            StepKind.NotPlaced => MessageText.Format(RoomMessage.NotPlaced, words),
            StepKind.TurnedOutKnown => MessageText.Format(RoomMessage.LooksLikeTheOne, words),
            StepKind.TurnedOutNew => MessageText.Format(RoomMessage.IsTheOne, words),
            StepKind.Posture or StepKind.Moved => MessageText.Format(RoomMessage.IsNow, words),
            StepKind.PickedUp => MessageText.Format(RoomMessage.NowHolds, words),
            StepKind.PutDown => MessageText.Format(RoomMessage.NoLongerHolds, words),
            StepKind.MorePeople => MessageText.Format(RoomMessage.ICount, words),
            StepKind.MayBeSomebody when step.Words.Length == 0 => MessageText.Format(RoomMessage.CouldNotCount),
            StepKind.MayBeSomebody => MessageText.Format(RoomMessage.MaybeSomebody, words),
            StepKind.Crowd => MessageText.Format(RoomMessage.SeesACrowd, words),
            StepKind.AllGone => MessageText.Format(RoomMessage.AllGone),
            StepKind.WritingToYou => MessageText.Format(RoomMessage.Writing),
            // With writing in the picture a warning is told without the model's words.
            StepKind.HasAWeapon when step.Words.Length == 0 => MessageText.Format(RoomMessage.JustLooksLikeAWeapon),
            StepKind.TriesToGetIn when step.Words.Length == 0 => MessageText.Format(RoomMessage.JustSeemsToTry),
            StepKind.Climbs when step.Words.Length == 0 => MessageText.Format(RoomMessage.JustSeemsToClimb),
            StepKind.HasAWeapon => MessageText.Format(RoomMessage.LooksLikeAWeapon, words),
            StepKind.TriesToGetIn => MessageText.Format(RoomMessage.SeemsToTry, words),
            StepKind.Climbs => MessageText.Format(RoomMessage.SeemsToClimb, words),
            StepKind.CoversTheirFace => MessageText.Format(RoomMessage.SeemsToHideTheirFace),
            StepKind.StaysLong => MessageText.Format(RoomMessage.IsHereLongerThan, words),
            _ => step.Words
        };
    }

    /// <summary>One whole sentence.</summary>
    private static string TellOne(RoomStep step)
    {
        var who = new WordsHoles(step.Who);
        var turnedOut = new WithHoles(step.Words, step.Who);
        var sentence = step switch
        {
            { Kind: StepKind.Unsure, Words.Length: > 0 } =>
                MessageText.Format(RoomMessage.ThisMayBeThem, new WithHoles(step.Who, step.Words)),
            { Kind: StepKind.Unsure } => MessageText.Format(RoomMessage.CannotSeeIfStill, who),
            { Kind: StepKind.NotPlaced } => TellWithoutName(step),
            { Kind: StepKind.TurnedOutKnown } => MessageText.Format(RoomMessage.TurnedOutKnown, turnedOut),
            { Kind: StepKind.TurnedOutNew } => MessageText.Format(RoomMessage.TurnedOutNew, turnedOut),
            { Kind: StepKind.Does } => MessageText.Format(RoomMessage.With, new WithHoles(step.Who, step.Words)),
            _ => $"{step.Who} {TellWithoutName(step)}".Trim()
        };
        return $"{char.ToUpperInvariant(sentence[0])}{sentence[1..]}.";
    }

    private static string TellWith(RoomMessage what, WordsHoles words)
    {
        var told = MessageText.Format(what);
        return words.Words.Length == 0
            ? told
            : MessageText.Format(RoomMessage.With, new WithHoles(told, words.Words));
    }
}
