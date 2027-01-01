using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room;

/// <summary>One thing that happened in a visit.</summary>
/// <param name="At">When the picture was taken that shows it, in UTC.</param>
/// <param name="Kind">What happened.</param>
/// <param name="Who">Whom or what it is about, as the person reads them; empty when it is about nobody.</param>
/// <param name="Words">What goes with it, such as what somebody holds. They may be a model's.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record RoomStep(DateTimeOffset At, StepKind Kind, string Who, string Words)
{
    /// <summary>Whom or what it is about, for the sentences of the chat; none when it is about nobody.</summary>
    internal RoomMember? Of { get; init; }

    /// <summary>How they were then, as far as is known; none when it is about nobody.</summary>
    internal Sighting? How { get; init; }

    /// <summary>Whether it is about a person, and not about an animal or a thing.</summary>
    public bool IsOfAPerson { get; init; }

    /// <summary>How many people it counts, when that is what it says.</summary>
    public int? People { get; init; }

    /// <summary>Whether it may be about another one than it names.</summary>
    public bool IsUnsure { get; init; }

    /// <summary>
    /// Whether the person has to hear of it whatever an AI makes of it: a person, an animal or a vehicle new, gone or
    /// unsure, more people, what may be a person, a warning, and writing meant for the reader.
    /// </summary>
    public bool MustBeTold { get; init; }

    /// <summary>
    /// Whether it only says that a vehicle came to be seen as it stands there. That wakes nobody, and it is told beside
    /// other news of the same photo.
    /// </summary>
    public bool GoesAlong { get; init; }

    /// <summary>
    /// Whether the same one did just this a moment ago, as whoever walks up and down does, or a vehicle only stands
    /// parked. It stays in the story, and by itself it is no news.
    /// </summary>
    public bool IsRepeat { get; init; }

    /// <summary>
    /// Whether it matters enough to ask the person once more if they want to see: a person came, more people are
    /// counted, or it is a warning. A listed thing seen or seen again belongs here too once the program knows it.
    /// </summary>
    public bool AsksAgain =>
        IsWarning || Kind is StepKind.MorePeople or StepKind.Crowd ||
        (IsOfAPerson && Kind is StepKind.Came or StepKind.TurnedOutNew);

    /// <summary>Whether the program warns of it by itself, and waits for no AI's words.</summary>
    public bool IsWarning => Kind is StepKind.HasAWeapon or StepKind.TriesToGetIn or StepKind.Climbs
        or StepKind.CoversTheirFace or StepKind.StaysLong;

    /// <summary>
    /// When the photo was taken that shows it best, in UTC; none when that is the one it was seen in.
    /// </summary>
    internal DateTimeOffset? ShownAt { get; init; }

    /// <summary>Whether it is which way somebody went who is gone by now, or a car that no look showed.</summary>
    internal bool IsAWayOut =>
        Kind is StepKind.Went && Of is { Presence: not Presence.Here } or { IsOfNoLook: true };

    /// <summary>Whether it is which way a vehicle went.</summary>
    internal bool IsACarsWay => this is { Kind: StepKind.Went, Of.Other.Kind: OtherKind.Vehicle };

    /// <summary>Whether these words may hold it. Which way somebody went counts only when they say it.</summary>
    internal bool IsReadIn(string said) =>
        Kind is not StepKind.Went || said.Contains(Words, StringComparison.Ordinal);

    /// <summary>Whether the person still has to hear this of somebody.</summary>
    internal bool IsOwedOfAPerson => MustBeTold && (IsOfAPerson || IsOfACrowd);

    /// <summary>Whether it is about a crowd as a whole, which the program always tells by itself.</summary>
    internal bool IsOfACrowd => Kind is StepKind.Crowd or StepKind.AllGone;

    /// <summary>Whether it is about one of many, or about how many, which nobody is told of a crowd.</summary>
    internal bool IsOfOneInACrowd =>
        (IsOfAPerson && !IsWarning) || Kind is StepKind.MorePeople or StepKind.MayBeSomebody;

    /// <summary>Whether a doubt about this one goes with it, so it needs no step of its own.</summary>
    internal bool HasDoubtOf(RoomMember member) => Who == member.Name.Tell() && Kind is StepKind.Came
        or StepKind.CameBack or StepKind.Unsure or StepKind.TurnedOutKnown;

    /// <summary>What kind of step it is, for a log say, and nothing a model said.</summary>
    public override string ToString() => $"{nameof(RoomStep)} {Enum.GetName(Kind)}";
}
