using Nagwag.Packs.Watch.Movements.Story.Room.Members;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Maybe;

/// <summary>People who may be in a photo beside those who are sure.</summary>
/// <param name="Most">The most that anybody counted, the sure ones too.</param>
/// <param name="Others">What a model said of those who aren't sure, as far as it said anything.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record MoreSeen(int Most, IReadOnlyList<Sighting> Others);
