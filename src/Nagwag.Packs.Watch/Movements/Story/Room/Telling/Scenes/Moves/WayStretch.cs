using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Legs;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves;

/// <summary>A part of somebody's way in which they were seen all along.</summary>
/// <param name="Points">The photos that show them.</param>
/// <param name="MaybeAnother">Whether it may be somebody else than in the stretch before.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record WayStretch(IReadOnlyList<BoxPoint> Points, bool MaybeAnother)
{
    /// <summary>From how long they weren't seen that is said. A finder misses somebody for a photo or two.</summary>
    private static readonly TimeSpan ShortestGap = TimeSpan.FromSeconds(3);

    /// <summary>
    /// The stretches of a way, the oldest first. What lies between two of them isn't known.
    /// </summary>
    public static IReadOnlyList<WayStretch> Find(IReadOnlyList<SeenPoint> points)
    {
        List<WayStretch> stretches = [];
        List<BoxPoint> seen = [];
        var (isUnseen, maybeAnother) = (false, false);
        foreach (var point in points)
        {
            if (point.Area is not { } area)
            {
                isUnseen = true;
                continue;
            }

            var now = new BoxPoint(point.At, area);
            if (seen.LastOrDefault() is { } last)
            {
                var isAnother = last.IsTooFarFrom(now);
                if (isAnother || (isUnseen && now.At - last.At >= ShortestGap))
                {
                    stretches.Add(new WayStretch(seen, maybeAnother));
                    (seen, maybeAnother) = ([], isAnother);
                }
            }

            isUnseen = false;
            seen.Add(now);
        }

        if (seen.Count > 0) stretches.Add(new WayStretch(seen, maybeAnother));
        return stretches;
    }
}
