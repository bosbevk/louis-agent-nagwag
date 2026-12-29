using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Spotting.Changes.Following;

/// <summary>Follows all people, or all animals, from photo to photo, and says what changed among them.</summary>
internal sealed class KindFollower(SpottedKind kind)
{
    /// <summary>A box this sure is believed on one photo.</summary>
    private const double SureScore = 0.5;

    /// <summary>A box this sure is believed on two photos where the place wavers.</summary>
    private const double SureWhereItWavers = 0.6;

    /// <summary>With no more than this of it hidden by another, a box is clear.</summary>
    private const double MostHidden = 0.3;

    /// <summary>Two boxes this much alike are drawn round one.</summary>
    private const double OneTwice = 0.7;

    private readonly List<Followed> _all = [];
    private readonly WaveringPlaces _wavering = new();
    private int _said;

    /// <summary>Everybody who counts as in view, also those nothing was said of yet.</summary>
    public IEnumerable<SeenThing> InView =>
        _all.Select(one => new SeenThing(kind, one.Box.Area, one.Place, one.NeverMoved));

    /// <summary>Those of them the last photo showed and something was said of.</summary>
    private List<Followed> Known => [.. _all.Where(one => one.IsSeen && one.Said is not null)];

    /// <summary>
    /// Takes the boxes of the next photo, and says what changed. A new one here waits for a second photo when one of
    /// the other kind lies over it.
    /// </summary>
    public IReadOnlyList<SceneChange> Note(IReadOnlyList<SpottedBox> boxes, IReadOnlyList<ViewArea> others,
        DateTimeOffset? at)
    {
        // Nothing is said of those a pause took: nobody saw them go.
        if (_all.RemoveAll(one => one.WasLeftAlone(at)) > 0 && _all.Count == 0) _said = 0;
        Follow(TakeOnce(boxes), at);
        LetGo(at);

        List<Followed> came = [.. FindNew(others, at)];
        foreach (var one in came) one.Say();
        return [.. SayCount(came), .. SayMoves()];
    }

    /// <summary>This kind's boxes, the surest first, without a second one round the same person or animal.</summary>
    private List<SpottedBox> TakeOnce(IReadOnlyList<SpottedBox> boxes)
    {
        List<SpottedBox> taken = [];
        foreach (var box in boxes.Where(box => box.Kind == kind).OrderByDescending(box => box.Score))
            if (!taken.Exists(other => new AreaPair(other.Area, box.Area).Alike >= OneTwice))
                taken.Add(box);

        return taken;
    }

    /// <summary>
    /// Gives each box to the one with the least way to it, the shortest ways first. A box that is left is a new one,
    /// and whoever is left was missed.
    /// </summary>
    private void Follow(List<SpottedBox> boxes, DateTimeOffset? at)
    {
        List<Followed> missing = [.. _all];
        List<SpottedBox> left = [.. boxes];
        var pairs =
            from one in _all
            from box in boxes
            where one.MayBe(box)
            orderby new AreaPair(one.Box.Area, box.Area).Way
            select (one, box);
        foreach (var (one, box) in pairs.ToList())
        {
            if (!missing.Contains(one) || !left.Contains(box)) continue;

            missing.Remove(one);
            left.Remove(box);
            one.See(box, at,
                isTouched: boxes.Exists(other => other != box && new AreaPair(other.Area, box.Area).Touch));
        }

        foreach (var one in missing) one.Miss();
        _all.AddRange(left.Select(box => new Followed(box, at)));
    }

    /// <summary>Lets those go who were missed long enough, and keeps where one was that never moved.</summary>
    private void LetGo(DateTimeOffset? at)
    {
        foreach (var one in _all.Where(one => one is { IsGone: true, Said: not null, HasMoved: false }))
            _wavering.Note(one.Box.Area, at);
        _all.RemoveAll(one => one.IsGone);
    }

    /// <summary>
    /// The ones to be said for the first time: a box that is sure and clear of the others on one photo, any other on
    /// two.
    /// </summary>
    private IEnumerable<Followed> FindNew(IReadOnlyList<ViewArea> others, DateTimeOffset? at)
    {
        var isAlone = Known.Count == 0;
        foreach (var one in _all.Where(one => one.IsSeen && one.Said is null).ToList())
        {
            if (!IsBelieved(one, isAlone, others, at)) continue;

            isAlone = false;
            yield return one;
        }
    }

    /// <summary>
    /// Whether a new one is said now. The first of its kind isn't kept waiting by another box of that kind on it.
    /// </summary>
    private bool IsBelieved(Followed one, bool isAlone, IReadOnlyList<ViewArea> others, DateTimeOffset? at)
    {
        if (_wavering.Has(one.Box.Area, at)) return one.WasSeenTwice && one.Box.Score >= SureWhereItWavers;
        if (one.WasSeenTwice) return true;

        return one.Box.Score >= SureScore && others.All(other => IsClear(one, other)) &&
               (isAlone || _all.All(other => other == one || !other.IsSeen || IsClear(one, other.Box.Area)));
    }

    /// <summary>Who came, or how many are seen now when that isn't what was said last.</summary>
    private IEnumerable<SceneChange> SayCount(List<Followed> came)
    {
        var seen = Known.Count;
        // While one is missed on a single photo, fewer isn't sure yet.
        var isSure = _all.Count(one => one.Said is not null) == seen;
        if (came.Count == 0 && (seen == _said || (seen < _said && !isSure))) yield break;

        var before = _said;
        _said = seen;
        yield return came.Count == 1
            ? new SceneChange(SceneChangeKind.Came, kind, seen, came[0].Place)
            : new SceneChange(seen < before && came.Count == 0 ? SceneChangeKind.Went : SceneChangeKind.More, kind,
                seen);
    }

    /// <summary>Who is in another part of the picture than was said.</summary>
    private IEnumerable<SceneChange> SayMoves()
    {
        foreach (var one in Known.Where(one => one.Said != one.Place))
        {
            var from = one.Said;
            one.Say();
            yield return new SceneChange(SceneChangeKind.Moved, kind, Known.Count, one.Said, from);
        }
    }

    /// <summary>Whether another box hides little of this one, and it little of that.</summary>
    private static bool IsClear(Followed one, ViewArea other) =>
        new AreaPair(one.Box.Area, other).Hidden <= MostHidden;
}
