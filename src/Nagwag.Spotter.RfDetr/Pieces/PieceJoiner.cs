using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Spotter.RfDetr.Numbers;

namespace Nagwag.Spotter.RfDetr.Pieces;

/// <summary>
/// Makes one of what the runs of one photo found twice: one person, one box. It never averages two boxes; the one that
/// stays keeps its own place and score. Where a find might be another person, it is kept.
/// </summary>
internal static class PieceJoiner
{
    /// <summary>The share that makes two of one kind one, when two runs saw them.</summary>
    private const double SameAcrossRuns = 0.5;

    /// <summary>The share it takes within one run, since two people may stand behind each other.</summary>
    private const double SameInOneRun = 0.8;

    /// <summary>The share at which an animal in a person's place is that person.</summary>
    private const double SameAsPerson = 0.8;

    /// <summary>Shares of pixels don't come out exact, so a hair under still counts.</summary>
    private const double Hair = 1e-9;

    /// <summary>The boxes that stay, of those the runs found.</summary>
    public static IReadOnlyList<RawFind> Join(IReadOnlyList<RawFind> boxes)
    {
        var kept = new List<RawFind>();
        // People go first, so that an animal in a person's place finds the person there.
        var ordered = DropCut(boxes)
            .OrderByDescending(find => find.Box.Kind == SpottedKind.Person)
            .ThenByDescending(find => find.Box.Score);
        foreach (var find in ordered)
        {
            if (!kept.Any(stays => IsOne(stays, find)))
                kept.Add(find);
        }

        return kept;
    }

    /// <summary>Whether a box that stays already stands for this faint find.</summary>
    public static bool IsTaken(RawFind faint, IReadOnlyList<RawFind> kept) =>
        kept.Any(box => (faint.IsCut && IsMostlySeenBy(box, faint)) || IsOne(box, faint));

    /// <summary>How much of what two places cover together both of them cover, from 0 to 1.</summary>
    public static double ShareOfBoth(ViewArea one, ViewArea other)
    {
        var shared = SharedBy(one, other);
        return shared / (AreaOf(one) + AreaOf(other) - shared);
    }

    /// <summary>
    /// The boxes less the cut ones that another run's box stands for. The surest cut one is looked at first and only
    /// what stays already can drop one, so none is dropped for a box that goes itself.
    /// </summary>
    private static List<RawFind> DropCut(IReadOnlyList<RawFind> boxes)
    {
        var stay = boxes.Where(find => !find.IsCut).ToList();
        foreach (var cut in boxes.Where(find => find.IsCut).OrderByDescending(find => find.Box.Score))
        {
            if (!stay.Any(other => IsMostlySeenBy(other, cut)))
                stay.Add(cut);
        }

        return stay;
    }

    /// <summary>
    /// Whether another run's box covers more than half of this one's place. Only a person's box does so for a person.
    /// </summary>
    private static bool IsMostlySeenBy(RawFind other, RawFind find) =>
        other.Run != find.Run &&
        (find.Box.Kind != SpottedKind.Person || other.Box.Kind == SpottedKind.Person) &&
        SharedBy(other.Box.Area, find.Box.Area) > AreaOf(find.Box.Area) / 2;

    /// <summary>How much of the view a place covers.</summary>
    private static double AreaOf(ViewArea place) => place.Width * place.Height;

    /// <summary>How much of the view both places cover; nothing when they lie apart.</summary>
    private static double SharedBy(ViewArea one, ViewArea other)
    {
        var across = Math.Min(one.Left + one.Width, other.Left + other.Width) - Math.Max(one.Left, other.Left);
        var down = Math.Min(one.Top + one.Height, other.Top + other.Height) - Math.Max(one.Top, other.Top);
        return across <= 0 || down <= 0 ? 0 : across * down;
    }

    /// <summary>Whether a find is one that already stays, seen twice. A person is never an animal's second.</summary>
    private static bool IsOne(RawFind stays, RawFind find)
    {
        var share = ShareOfBoth(stays.Box.Area, find.Box.Area) + Hair;
        if (stays.Box.Kind == find.Box.Kind)
            return share >= (stays.Run == find.Run ? SameInOneRun : SameAcrossRuns);

        return stays.Box.Kind == SpottedKind.Person && share >= SameAsPerson;
    }
}
