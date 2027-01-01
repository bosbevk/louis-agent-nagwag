using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Waking.Lines.Maybe;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Waking.Following;

/// <summary>One look the program began, once its photo was read and held against the visit.</summary>
/// <param name="InRoom">What is new in it, and all of before that is still untold.</param>
/// <param name="Seen">Its photo, and what the reader made of that.</param>
/// <param name="Untold">
/// What it and each look before it with something untold saw, by when its photo was taken; none when it stands alone.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record FollowedLook(RoomLook InRoom, TurnEnd Seen,
    IReadOnlyDictionary<DateTimeOffset, TurnEnd>? Untold = null)
{
    /// <summary>What the look saw whose photo shows this step, which may be one before this.</summary>
    public TurnEnd FindSeen(RoomStep step) => Untold?.GetValueOrDefault(step.At) ?? Seen;

    /// <summary>How many photos came since the one read before it and were read by nobody.</summary>
    public int Skipped { get; init; }

    /// <summary>What the program made of who is in it; none where no person finder looks.</summary>
    public WatchVerdict? Verdict { get; init; }

    /// <summary>Whether somebody is in it for sure, so an AI's words about people may stand.</summary>
    public bool HoldsPeople => Verdict is null or { Verdict: PersonVerdict.Person };

    /// <summary>Whether the person finder looked at it and saw nobody, and nothing faint either.</summary>
    public bool IsEmptyToTheFinder => Verdict is { Finder: SpotterSaid.None, TooFaint: 0 };

    /// <summary>What of an AI's words this photo bears out.</summary>
    public string BearOut(string answer) => Verdict?.Verdict switch
    {
        null or PersonVerdict.Person when HoldsPeople => answer,
        // One short line says already that nobody is there.
        PersonVerdict.Nobody when !HasNews => "",
        // The AI may still tell of a dog or an open gate, and of no person.
        _ => PeoplesWords.TakeOut(answer)
    };

    /// <summary>Whether its own photo shows something new, whatever is still untold of those before.</summary>
    public bool HasNews =>
        InRoom.Untold.Any(step => step.At == InRoom.At && (step.MustBeTold || !step.IsRepeat));

    /// <summary>
    /// Whether its photo clearly shows nobody and no animal, and nothing else that is new, moved or newly in doubt. A
    /// doubt that may be about a person is never old.
    /// </summary>
    public bool ShowsNothing =>
        InRoom is
        {
            MissesSomebody: false, IsAsBefore: true, MayHoldAPerson: false,
            Reading: { Count: 0, MostPeople: 0, WritingToYou: false, MayBeMore: false, Faults.Count: 0 }
        } && !InRoom.Reading.Others.Any(other => other.IsAnimal);

    /// <summary>
    /// Whether there is something an AI may have to tell. What it once found not worth telling isn't asked again, and
    /// neither is what somebody does over and over.
    /// </summary>
    public bool NeedsWords =>
        InRoom.Untold.Any(step => step.MustBeTold || (step.At == InRoom.At && !step.IsRepeat));
}
