using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.First;

namespace Nagwag.Packs.Watch.Movements.Waking.Signs;

/// <summary>Somebody a photo shows, and roughly where in it.</summary>
/// <param name="Person">Them, by their number.</param>
/// <param name="Place">The part of the picture their box is in; none when the reader gave no place.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PersonInSight(SeenPerson Person, FirstPlace? Place)
{
    /// <summary>Where the same photo's reading placed them in the room, if it said.</summary>
    public string? Landmark { get; init; }
}
