namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Legs;

/// <summary>Cuts somebody's way into stretches. Sums alone, no model.</summary>
internal static class MoveLegs
{
    /// <summary>How long they have to be in one place for that to be said.</summary>
    private static readonly TimeSpan ShortestStay = TimeSpan.FromSeconds(5);

    /// <summary>
    /// How many photos have to show them there, since two far apart say nothing of the time between them.
    /// </summary>
    private const int LeastPhotos = 3;

    /// <summary>The stretches of these places, which follow each other without a gap.</summary>
    public static IReadOnlyList<MoveLeg> FindLegs(IReadOnlyList<BoxPoint> points)
    {
        var legs = new List<MoveLeg>();

        // Each place is held against the last one they really left. So a box that shivers never adds up to a walk, and
        // a slow walk that a single half second doesn't show still does.
        var (anchor, last, photos) = (points[0], points[0], 1);
        foreach (var point in points.Skip(1))
        {
            var leg = new MoveLeg(anchor, point, anchor.FindAcross(point), anchor.FindDepth(point));
            if (!leg.IsStill)
            {
                if (HasStayed())
                {
                    AddStay(anchor, last);
                    leg = leg with { From = last };
                }

                Add(leg);
                (anchor, photos) = (point, 0);
            }

            last = point;
            photos++;
        }

        // The last bit of a walk is too short to be a leg of its own, so it goes with the one it ends.
        if (HasStayed()) AddStay(anchor, last);
        else if (legs.Count > 0 && last.At - anchor.At < ShortestStay) legs[^1] = legs[^1] with { To = last };
        return legs;

        bool HasStayed() => photos >= LeastPhotos && last.At - anchor.At >= ShortestStay;

        void AddStay(BoxPoint from, BoxPoint to) => legs.Add(new MoveLeg(from, to, MoveAcross.None, MoveDepth.None));

        void Add(MoveLeg leg)
        {
            if (legs.Count > 0 && legs[^1].JoinWith(leg) is { } joined) legs[^1] = joined;
            else legs.Add(leg);
        }
    }
}
