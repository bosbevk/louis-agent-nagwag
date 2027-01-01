using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Legs;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Ways;

/// <summary>The stretches of one followed way, or none when too little is known to tell.</summary>
internal static class WayLegs
{
    /// <summary>Two photos show no more than that there were two places.</summary>
    private const int LeastPhotos = 3;

    /// <summary>The least a side of a vehicle's box moves when the vehicle does, as a share of the view.</summary>
    private const double LeastSide = 0.03;

    /// <summary>The same as a share of the box itself.</summary>
    private const double LeastOfOwnWidth = 0.25;

    /// <summary>How much larger both its sides get when it comes nearer.</summary>
    private const double LeastGrowth = 1.14;

    /// <summary>The stretches, the oldest first.</summary>
    public static IReadOnlyList<MoveLeg> Find(SpottedKind kind, IReadOnlyList<BoxPoint> points)
    {
        if (points.Count < LeastPhotos) return [];

        var steady = SteadyBoxes.Of(points);
        // Who walks across gets larger or smaller too little with each step for a step to show it, so a whole stretch
        // is asked once more.
        List<MoveLeg> legs =
        [
            .. MoveLegs.FindLegs(steady).Select(leg => leg.Across is not MoveAcross.None && leg.Depth is MoveDepth.None
                ? leg with { Depth = leg.From.FindDepth(leg.To) }
                : leg)
        ];
        MoveLeg still = new(steady[0], steady[^1], MoveAcross.None, MoveDepth.None);
        if (legs.Count == 0) return [still];
        if (kind is not SpottedKind.Vehicle || HasDriven(steady)) return legs;

        // At the view's side a vehicle that drives in or out looks the same as one that is hidden in part.
        return steady.Any(point => point.IsAtLeft || point.IsAtRight) && legs.Any(leg => !leg.IsStill) ? [] : [still];
    }

    /// <summary>
    /// Whether both sides of a vehicle moved the same way, or it grew or shrank both ways. When somebody stands before
    /// a parked car its box loses one side, and the other side stays where it is.
    /// </summary>
    private static bool HasDriven(IReadOnlyList<BoxPoint> points) =>
        points.Any(from => points.Any(to => to.At > from.At && (HasShifted(from, to) || HasGrown(from, to) ||
            HasGrown(to, from))));

    private static bool HasShifted(BoxPoint from, BoxPoint to)
    {
        var least = Math.Max(LeastSide, LeastOfOwnWidth * Math.Max(from.Area.Width, to.Area.Width));
        var left = to.Area.Left - from.Area.Left;
        var right = left + to.Area.Width - from.Area.Width;
        return Math.Sign(left) == Math.Sign(right) && Math.Min(Math.Abs(left), Math.Abs(right)) >= least;
    }

    private static bool HasGrown(BoxPoint small, BoxPoint large) => !small.IsCut && !large.IsCut &&
        large.Area.Width >= small.Area.Width * LeastGrowth && large.Area.Height >= small.Area.Height * LeastGrowth;
}
