using Nagwag.Packs.Watch.Reading.People.Details;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Reading.Doing;

/// <summary>How one person looks in the newest of a few photos. Nobody is known again by it.</summary>
/// <param name="Spot">Where across that photo they are.</param>
/// <param name="Details">Their hair, face and age.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record DoingLooks(StorySpot Spot, PersonDetails Details);
