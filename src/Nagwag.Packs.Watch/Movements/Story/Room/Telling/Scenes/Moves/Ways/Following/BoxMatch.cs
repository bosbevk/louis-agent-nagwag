using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Legs;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Ways.Following;

/// <summary>Which box of one photo belongs to whom, and who can't be told apart in it.</summary>
/// <param name="followed">Everybody who may still be there.</param>
/// <param name="at">When the photo was taken.</param>
/// <param name="boxes">The boxes on it.</param>
internal sealed class BoxMatch(IReadOnlyList<Followed> followed, DateTimeOffset at, IReadOnlyList<SpottedBox> boxes)
{
    /// <summary>How high a view is for its width.</summary>
    private const double HighAsWide = 9.0 / 16;

    /// <summary>How much better one has to fit than the other, in shares of a box's width.</summary>
    private const double ClearWidth = 0.25;

    /// <summary>From how far past each other two have passed, in shares of a box's width. Less is a shiver.</summary>
    private const double PassedWidth = 0.1;

    private readonly IReadOnlyList<BoxPoint> _points = [.. boxes.Select(box => new BoxPoint(at, box.Area))];

    /// <summary>How far one box is from where somebody was, or from where they are expected.</summary>
    private delegate double Measure(Followed who, int box);

    /// <summary>Gives each box to whom it belongs, and returns those who are seen for the first time.</summary>
    public IReadOnlyList<Followed> Follow()
    {
        var pairs = Improve(PickNearest());
        List<Followed> missed = [.. followed.Where(one => pairs.TrueForAll(pair => pair.Who != one))];
        List<Pair> newcomers =
        [
            .. Enumerable.Range(0, boxes.Count).Where(box => pairs.TrueForAll(pair => pair.Box != box))
                .Select(box => new Pair(new Followed(boxes[box], at), box))
        ];

        // Who is mixed up is found for all of them before any of them moves on to their new box.
        var mixedUp = pairs.SelectMany(pair => FindMixedUp(pair, pairs, missed, newcomers)).ToList();
        mixedUp.ForEach(one => one.MixUp());
        missed.ForEach(one => one.Miss());
        pairs.ForEach(pair => pair.Who.SeeAgain(boxes[pair.Box], at));
        return [.. newcomers.Select(newcomer => newcomer.Who)];
    }

    /// <summary>Everybody who may be mixed up with the one of this pair, and that one too.</summary>
    private IEnumerable<Followed> FindMixedUp(Pair pair, List<Pair> pairs, List<Followed> missed, List<Pair> newcomers)
    {
        var (who, box) = pair;
        var passed = pairs.Where(other => other != pair && !AreApart(pair, other)).Select(other => other.Who);
        var behind = missed.Where(other => CanBe(other, box) &&
            !IsClear(who, other, away => away(who, box), away => away(other, box)));
        var beside = newcomers.Where(other => CanBe(who, other.Box) &&
            !IsClear(who, who, away => away(who, box), away => away(who, other.Box))).Select(other => other.Who);

        List<Followed> others = [.. passed, .. behind, .. beside];
        return others.Count > 0 ? [who, .. others] : [];
    }

    /// <summary>One to one, the nearest first.</summary>
    private List<Pair> PickNearest()
    {
        var possible =
            from one in followed
            from box in Enumerable.Range(0, boxes.Count)
            where CanBe(one, box)
            orderby Away(one, box)
            select new Pair(one, box);
        List<Pair> picked = [];
        foreach (var pair in possible)
        {
            if (picked.TrueForAll(taken => taken.Who != pair.Who && taken.Box != pair.Box)) picked.Add(pair);
        }

        return picked;
    }

    /// <summary>
    /// Lets two change boxes while that makes their steps smaller. In a row of people the nearest box is often the one
    /// of whoever walks behind, and only all of them together show it.
    /// </summary>
    private List<Pair> Improve(List<Pair> pairs)
    {
        // Each change makes the sum smaller, so this ends by itself; the count only bounds it.
        for (var round = 0; round < pairs.Count; round++)
        {
            for (var one = 0; one < pairs.Count; one++)
            {
                for (var two = one + 1; two < pairs.Count; two++)
                {
                    var (a, b) = (pairs[one], pairs[two]);
                    var (asOther, asOne) = (a with { Box = b.Box }, b with { Box = a.Box });
                    if (CanSwap(a, b) && SumSquares(asOther, asOne) < SumSquares(a, b))
                        (pairs[one], pairs[two]) = (asOther, asOne);
                }
            }
        }

        return pairs;
    }

    /// <summary>The two steps together, a long one counting for more than two short ones.</summary>
    private double SumSquares(Pair one, Pair other) =>
        Math.Pow(Away(one.Who, one.Box), 2) + Math.Pow(Away(other.Who, other.Box), 2);

    /// <summary>Whether this box may be theirs at all.</summary>
    private bool CanBe(Followed who, int box) => who.CanBe(boxes[box], _points[box]);

    /// <summary>Whether each of the two could be in the other's box.</summary>
    private bool CanSwap(Pair a, Pair b) => CanBe(a.Who, b.Box) && CanBe(b.Who, a.Box);

    /// <summary>Whether it is clear which of these two is which, and they didn't pass each other.</summary>
    private bool AreApart(Pair a, Pair b)
    {
        if (!CanSwap(a, b)) return true;

        var before = a.Who.Last.Middle - b.Who.Last.Middle;
        var now = _points[a.Box].Middle - _points[b.Box].Middle;
        var shiver = PassedWidth * Math.Max(a.Who.Last.Area.Width, b.Who.Last.Area.Width);
        var havePassed = before * now < 0 && Math.Min(Math.Abs(before), Math.Abs(now)) >= shiver;
        return !havePassed && IsClear(a.Who, b.Who,
            away => Math.Max(away(a.Who, a.Box), away(b.Who, b.Box)),
            away => Math.Max(away(a.Who, b.Box), away(b.Who, a.Box)));
    }

    /// <summary>
    /// Whether what was picked fits clearly better than the other way round: by how they were going, when that is
    /// known, and by where they were. Two who pass between two photos look as if each turned back, and only how they
    /// were going shows that.
    /// </summary>
    /// <param name="one">Who was picked.</param>
    /// <param name="other">Who it may be instead.</param>
    /// <param name="picked">The longest step of what was picked, by a measure.</param>
    /// <param name="swapped">The longest step of the other way round.</param>
    private bool IsClear(Followed one, Followed other, Func<Measure, double> picked, Func<Measure, double> swapped)
    {
        var margin = ClearWidth * Math.Max(one.Last.Area.Width, other.Last.Area.Width);
        if (!one.HasGoing || !other.HasGoing) return swapped(Away) > 2 * picked(Away) + margin;

        return swapped(AwayFromExpected) > 2 * picked(AwayFromExpected) + margin && swapped(Away) >= picked(Away);
    }

    /// <summary>How far this box is from where they were.</summary>
    private double Away(Followed who, int box) => CountAway(who, who.Last.Middle, _points[box]);

    /// <summary>How far it is from where they would be by now.</summary>
    private double AwayFromExpected(Followed who, int box) => CountAway(who, who.ExpectMiddle(at), _points[box]);

    /// <summary>The way between two places, as a share of the view's width. Feet out of view say nothing.</summary>
    private static double CountAway(Followed who, double middle, BoxPoint point)
    {
        var down = who.Last.IsCut || point.IsCut ? 0 : (point.Feet - who.Last.Feet) * HighAsWide;
        return Math.Sqrt(Math.Pow(point.Middle - middle, 2) + Math.Pow(down, 2));
    }

    /// <summary>Somebody and their box.</summary>
    private sealed record Pair(Followed Who, int Box);
}
