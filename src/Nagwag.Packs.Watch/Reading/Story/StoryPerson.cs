using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Details;
using Nagwag.Packs.Watch.Reading.People.Postures;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Reading.Story;

/// <summary>Somebody in the newest picture, as the short form has them. The words are text from outside.</summary>
/// <param name="Seen">
/// What to call them, what they look like, how they hold themselves, and whom of the list they are.
/// </param>
/// <param name="Spot">Where across the picture they are.</param>
/// <param name="Area">The place itself; none when the model gave none that can be used.</param>
/// <param name="Does">What they do; empty when it says nothing of that.</param>
/// <param name="Holds">What they hold or carry; empty for nothing, and none when it can't tell.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record StoryPerson(DescribedPerson Seen, StorySpot Spot, ViewArea? Area, string Does, string? Holds)
{
    /// <summary>Whether the place is a box the person finder drew, and no model's guess.</summary>
    public bool IsInABox { get; init; }

    /// <summary>
    /// Whether that box can only be theirs, by where the model has them. Else it may be somebody else's.
    /// </summary>
    public bool HasOwnBox { get; init; }

    /// <summary>How they hold themselves.</summary>
    public PersonPosture Posture => Seen.Posture;

    /// <summary>Their hair, what is on their face and how old they look.</summary>
    public PersonDetails Details { get; init; } = PersonDetails.NotSeen;

    /// <summary>What the whole photo showed them hold, where a close-up of them says otherwise; else empty.</summary>
    public string HoldsAtFirst { get; init; } = "";

    /// <summary>That it is somebody, for a log say, and nothing of them.</summary>
    public override string ToString() => nameof(StoryPerson);
}
