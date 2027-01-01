using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;

namespace Nagwag.Bench.Cli.Photos.Keeping.Saving;

/// <summary>
/// Tells the photos on which a vehicle comes, drives or goes from those on which every vehicle only stands there, by
/// where the person finder has it on the photos just before and after.
/// </summary>
/// <param name="photos">The photos of one event. Those it didn't look at say nothing.</param>
/// <param name="least">How sure it has to be of a vehicle. On the photos beside it a fainter box will do.</param>
internal sealed class VehicleWays(IReadOnlyList<KeptPhoto> photos, double least)
{
    /// <summary>How far before and after a vehicle has to stand still, which a slow one doesn't.</summary>
    private static readonly TimeSpan Nearby = TimeSpan.FromSeconds(2);

    private readonly List<(int At, KeptPhoto Photo)> _looked =
        [.. photos.Index().Where(one => one.Item.FoundVehicles is not null).OrderBy(one => one.Item.TakenAt)];

    /// <summary>The places in the event of the photos on which one moves, or may: one photo alone can't tell.</summary>
    public IReadOnlySet<int> ListMoving() =>
        Enumerable.Range(0, _looked.Count).Where(HasMoving).Select(at => _looked[at].At).ToHashSet();

    private bool HasMoving(int at)
    {
        List<KeptBox> sure = [.. ListBoxes(at, least)];
        if (sure.Count == 0) return false;

        List<int> beside = [.. ListBeside(at, step: -1), .. ListBeside(at, step: 1)];
        return beside.Count == 0 || sure.Exists(box =>
            beside.Exists(other => !ListBoxes(other, atLeast: 0).Any(there => there.IsAt(box))));
    }

    private IEnumerable<KeptBox> ListBoxes(int at, double atLeast) =>
        _looked[at].Photo.FoundVehicles!.Where(find => find.Sure >= atLeast).Select(find => find.Box);

    /// <summary>The next photo on one side, however far it is, and the others there that are near.</summary>
    private IEnumerable<int> ListBeside(int at, int step)
    {
        var next = at + step;
        for (var other = next; other >= 0 && other < _looked.Count; other += step)
        {
            var apart = (_looked[other].Photo.TakenAt - _looked[at].Photo.TakenAt).Duration();
            if (other != next && apart > Nearby) yield break;

            yield return other;
        }
    }
}
