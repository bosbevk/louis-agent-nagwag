using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Legs;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Ways;

/// <summary>The way of one person or vehicle over some photos, by the finder's boxes alone.</summary>
/// <param name="Kind">A person or a vehicle.</param>
/// <param name="Newest">Their box in the newest photo that shows them, just as the finder gave it.</param>
/// <param name="NewestAt">When that photo was taken.</param>
/// <param name="Points">Every photo that shows them, the oldest first.</param>
/// <param name="Legs">
/// Their way, the oldest stretch first. Who stayed has one still stretch. None at all means that it can't be told,
/// never that they stood still.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SeenWay(
    SpottedKind Kind,
    SpottedBox Newest,
    DateTimeOffset NewestAt,
    IReadOnlyList<BoxPoint> Points,
    IReadOnlyList<MoveLeg> Legs)
{
    /// <summary>Whether their way is known.</summary>
    public bool CanTell => Legs.Count > 0;

    /// <summary>Whether it is known that they stayed where they were.</summary>
    public bool HasStayed => CanTell && Legs.All(leg => leg.IsStill);
}
