using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Bench.Cli.Photos.Keeping.Passing;

/// <summary>
/// Counts how often somebody passed in an event, by the person finder's boxes alone. It never says who, so the same
/// one may have passed each time.
/// </summary>
internal static class Passes
{
    /// <summary>With nobody found for longer than this, whoever comes next is a new pass.</summary>
    public static readonly TimeSpan LongestUnseen = TimeSpan.FromSeconds(5);

    /// <summary>How sure the finder has to be of somebody beside another one, since it often sees one as two.</summary>
    private const double SureBesideAnother = 0.5;

    /// <summary>How far across the picture somebody has to go before they went anywhere, as a share of it.</summary>
    private const double LeastStep = 0.1;

    /// <summary>The passes, the oldest first; none at all when nothing looked for people on any photo.</summary>
    public static IReadOnlyList<Pass>? Count(IReadOnlyList<KeptPhoto> photos)
    {
        if (photos.All(photo => photo.Found is null)) return null;

        List<List<Sight>> passes = [];
        foreach (var sight in photos.Select(SightOf).OfType<Sight>().DistinctBy(one => one.At).OrderBy(one => one.At))
        {
            if (passes.Count == 0 || sight.At - passes[^1][^1].At > LongestUnseen) passes.Add([]);
            passes[^1].Add(sight);
        }

        return [.. passes.Select(PassOf)];
    }

    /// <summary>Who was on a photo; none when nobody was found.</summary>
    private static Sight? SightOf(KeptPhoto photo)
    {
        var people = (photo.Found ?? []).Where(find => !find.IsAnimal()).OrderByDescending(find => find.Sure).ToList();
        return people.Count == 0
            ? null
            : new Sight(photo.TakenAt, MiddleOf(people[0].Box),
                1 + people.Skip(1).Count(find => find.Sure >= SureBesideAnother));
    }

    private static double MiddleOf(KeptBox box) => box.Left + (box.Width / 2);

    private static Pass PassOf(List<Sight> seen)
    {
        var most = seen.Max(one => one.People);
        // With two there, the surest box may be the one and then the other.
        var way = most > 1 || seen.Count == 1 ? PassWay.NotKnown : WayOf([.. seen.Select(one => one.Middle)]);
        return new Pass(seen[0].At, seen[^1].At, SpotOf(seen[0].Middle), SpotOf(seen[^1].Middle), way, most);
    }

    private static PassWay WayOf(IReadOnlyList<double> middles)
    {
        var (first, last) = (middles[0], middles[^1]);
        var (left, right) = (first - middles.Min(), middles.Max() - first);
        // Whoever came back went there first, and then at least half of it the other way.
        return (left >= right, last - first) switch
        {
            (true, _) when left >= LeastStep && last - middles.Min() >= Math.Max(left / 2, LeastStep) =>
                PassWay.LeftAndBack,
            (false, _) when right >= LeastStep && middles.Max() - last >= Math.Max(right / 2, LeastStep) =>
                PassWay.RightAndBack,
            (_, <= -LeastStep) => PassWay.ToTheLeft,
            (_, >= LeastStep) => PassWay.ToTheRight,
            _ => PassWay.Neither
        };
    }

    private static StorySpot SpotOf(double middle) => middle switch
    {
        < 1.0 / 3 => StorySpot.Left,
        > 2.0 / 3 => StorySpot.Right,
        _ => StorySpot.Middle
    };

    /// <summary>Who was found on one photo: where the surest was, and how many there were.</summary>
    private sealed record Sight(DateTimeOffset At, double Middle, int People);
}
