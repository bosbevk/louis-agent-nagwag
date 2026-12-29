using Nagwag.Packs.Watch.Messages.Open;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Open;

/// <summary>A thing on the list as one look showed it.</summary>
/// <param name="Thing">Which it is.</param>
/// <param name="Who">Who had it, as the person reads them; empty when nobody did.</param>
/// <param name="Spot">Where across the picture.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record ThingSighting(WatchedThing Thing, string Who, StorySpot Spot);
