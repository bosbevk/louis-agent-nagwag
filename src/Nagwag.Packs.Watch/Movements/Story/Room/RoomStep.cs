using Nagwag.Packs.Watch.Messages.Open;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Things;
using Nagwag.Packs.Watch.People;

namespace Nagwag.Packs.Watch.Movements.Story.Room;

/// <summary>One thing that happened in a visit.</summary>
/// <param name="At">When the picture was taken that shows it, in UTC.</param>
/// <param name="Kind">What happened.</param>
/// <param name="Who">Whom or what it is about, as the person reads them; empty when it is about nobody.</param>
/// <param name="Words">What goes with it, such as what somebody holds. They may be a model's.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record RoomStep(DateTimeOffset At, StepKind Kind, string Who, string Words)
{
    /// <summary>Whether it is about a person, and not about an animal or a thing.</summary>
    public bool IsOfAPerson { get; init; }

    /// <summary>Whether it may be about another one than it names.</summary>
    public bool IsUnsure { get; init; }

    /// <summary>
    /// Whether the person has to hear of it whatever an AI makes of it: a person, an animal or a vehicle new, gone or
    /// unsure, more people, and writing meant for the reader.
    /// </summary>
    public bool MustBeTold { get; init; }

    /// <summary>The thing on the safety list it is about; none for any other step.</summary>
    public WatchedThing? Thing { get; init; }

    /// <summary>
    /// Whether one of these says the same of its thing already, as "man 1 is there, holds: bat" does of the bat that
    /// man 1 has.
    /// </summary>
    internal bool IsSaidIn(IEnumerable<RoomStep> others) =>
        Thing is { } thing && Kind is not StepKind.ThingOutOfSight &&
        others.Any(other => other.At == At && other.IsOfAPerson &&
                            other.Kind is StepKind.Came or StepKind.CameBack or StepKind.PickedUp &&
                            ThingWords.FindIn(other.Words).Contains(thing) &&
                            new NamesSaid(Words).HasName(other.Who));

    /// <summary>What kind of step it is, for a log say, and nothing a model said.</summary>
    public override string ToString() => $"{nameof(RoomStep)} {Enum.GetName(Kind)}";
}
