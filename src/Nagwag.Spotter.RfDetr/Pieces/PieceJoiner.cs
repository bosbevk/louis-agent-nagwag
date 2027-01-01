using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Spotter.RfDetr.Numbers;

namespace Nagwag.Spotter.RfDetr.Pieces;

/// <summary>
/// Makes one of what the runs of one photo found twice: one person, one box. It never averages two boxes; the one that
/// stays keeps its own place and score. Where a find might be another person, it is kept.
/// </summary>
/// <param name="limits">When two boxes are one.</param>
internal sealed class PieceJoiner(JoinLimits limits)
{
    /// <summary>Shares of pixels don't come out exact, so a hair under still counts.</summary>
    private const double Hair = 1e-9;

    /// <summary>The boxes that stay, of those the runs found.</summary>
    public IReadOnlyList<RawFind> Join(IReadOnlyList<RawFind> boxes)
    {
        var kept = new List<RawFind>();
        // People go first, so that an animal in a person's place finds the person there.
        var ordered = DropCut(boxes)
            .OrderByDescending(find => find.Box.Kind == SpottedKind.Person)
            .ThenByDescending(find => find.Box.Score);
        foreach (var find in ordered)
        {
            var same = kept.FindIndex(stays => IsOne(stays, find));
            if (same < 0)
                kept.Add(find);
            else if (HaveOtherNames(kept[same], find))
                kept[same] = kept[same] with { Box = kept[same].Box with { IsUnsure = true } };
        }

        return kept;
    }

    /// <summary>Whether a box that stays already stands for this faint find.</summary>
    public bool IsTaken(RawFind faint, IReadOnlyList<RawFind> kept) =>
        kept.Any(box => (faint.IsCut && IsMostlySeenBy(box, faint)) || IsOne(box, faint));

    /// <summary>
    /// Whether a person cut by a piece's side went, who isn't clearly one of those that stay seen twice or in part.
    /// Somebody half behind another goes like that.
    /// </summary>
    public bool HasLostACutPerson(IReadOnlyList<RawFind> boxes, IReadOnlyList<RawFind> kept) =>
        boxes.Any(find =>
            find.IsCut && find.Box.Kind == SpottedKind.Person &&
            !kept.Contains(find) && !kept.Any(stays =>
                IsOne(stays, find) || IsPartOf(stays, find) || IsTheOtherPartOf(stays, find)));

    /// <summary>How much of what two places cover together both of them cover, from 0 to 1.</summary>
    public static double ShareOfBoth(ViewArea one, ViewArea other)
    {
        var shared = SharedBy(one, other);
        return shared / (AreaOf(one) + AreaOf(other) - shared);
    }

    /// <summary>How much of a place lies inside another, from 0 to 1.</summary>
    public static double ShareInside(ViewArea place, ViewArea other) => SharedBy(place, other) / AreaOf(place);

    /// <summary>
    /// The boxes less the cut ones that another run's box stands for. The surest cut one is looked at first and only
    /// what stays already can drop one, so none is dropped for a box that goes itself.
    /// </summary>
    private List<RawFind> DropCut(IReadOnlyList<RawFind> boxes)
    {
        var stay = boxes.Where(find => !find.IsCut).ToList();
        foreach (var cut in boxes.Where(find => find.IsCut).OrderByDescending(find => find.Box.Score))
        {
            if (!stay.Any(other => IsMostlySeenBy(other, cut) || IsTheOtherPartOf(other, cut)))
                stay.Add(cut);
        }

        return stay;
    }

    /// <summary>
    /// Whether another run's box covers most of this one's place. Only a person's box does so for a person.
    /// </summary>
    private bool IsMostlySeenBy(RawFind other, RawFind find) =>
        other.Run != find.Run &&
        (find.Box.Kind != SpottedKind.Person || other.Box.Kind == SpottedKind.Person) &&
        SharedBy(other.Box.Area, find.Box.Area) > AreaOf(find.Box.Area) * limits.CutCovered;

    /// <summary>
    /// Whether a cut find is just what its piece shows of one that stays. That is asked as strictly as of two finds in
    /// one run, since two people can stand behind each other.
    /// </summary>
    private bool IsPartOf(RawFind stays, RawFind cut)
    {
        var (whole, piece) = (stays.Box.Area, LookPieces.All[cut.Run]);
        var left = Math.Max(whole.Left, piece.Left);
        var right = Math.Min(whole.Left + whole.Width, piece.Left + piece.Width);
        return stays.Box.Kind == SpottedKind.Person && right > left &&
            ShareOfBoth(new ViewArea(left, whole.Top, right - left, whole.Height), cut.Box.Area) + Hair >=
            limits.SameInOneRun;
    }

    /// <summary>
    /// Whether two pieces each cut off a part of the same one, who stands across the middle. What both pieces show is
    /// then the same in either, asked as strictly as within one run.
    /// </summary>
    private bool IsTheOtherPartOf(RawFind one, RawFind other)
    {
        if (!one.IsCut || !other.IsCut || one.Run == other.Run || one.Box.Kind != other.Box.Kind) return false;

        var (place, next) = (LookPieces.All[one.Run], LookPieces.All[other.Run]);
        var left = Math.Max(place.Left, next.Left);
        var right = Math.Min(place.Left + place.Width, next.Left + next.Width);
        return Within(one.Box.Area) is { } part && Within(other.Box.Area) is { } rest &&
            ShareOfBoth(part, rest) + Hair >= limits.SameInOneRun;

        ViewArea? Within(ViewArea area)
        {
            var (from, to) = (Math.Max(area.Left, left), Math.Min(area.Left + area.Width, right));
            return to > from ? new ViewArea(from, area.Top, to - from, area.Height) : null;
        }
    }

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
    private bool IsOne(RawFind stays, RawFind find)
    {
        var share = ShareOfBoth(stays.Box.Area, find.Box.Area) + Hair;
        // One animal under two names is far likelier than two animals in one place, in one run too.
        if (HaveOtherNames(stays, find))
            return share >= limits.SameAcrossRuns;
        if (stays.Box.Kind == find.Box.Kind)
            return share >= (stays.Run == find.Run ? limits.SameInOneRun : limits.SameAcrossRuns);

        return stays.Box.Kind == SpottedKind.Person && share >= limits.SameAsPerson;
    }

    /// <summary>Whether both are animals and the model calls them by different names.</summary>
    private static bool HaveOtherNames(RawFind one, RawFind other) =>
        one.Box.Animal is { } name && other.Box.Animal is { } another && name != another;
}
