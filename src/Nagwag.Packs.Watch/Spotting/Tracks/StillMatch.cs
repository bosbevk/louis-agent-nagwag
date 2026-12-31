using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Spotting.Tracks;

/// <summary>
/// Which box of one still belongs to which track, one to one: the ones that overlap most first, then the nearest.
/// </summary>
internal sealed class StillMatch
{
    /// <summary>Shares of pixels don't come out exact, so a hair past the reach is still within it.</summary>
    private const double Hair = 1e-9;

    private readonly IReadOnlyList<Pairing> _possible;
    private readonly TrackLimits _limits;

    /// <summary>Matches the boxes of a still taken at this steady time against the tracks.</summary>
    public StillMatch(IReadOnlyList<HeldTrack> tracks, IReadOnlyList<SpottedBox> boxes, long takenAt,
        TrackLimits limits, TimeProvider clock)
    {
        _limits = limits;
        _possible = FindPossible(tracks, boxes, takenAt, limits, clock);
        Pairs = PickOneToOne(_possible);
    }

    /// <summary>The matches, each track and each box in one at most.</summary>
    public IReadOnlyList<Pairing> Pairs { get; }

    /// <summary>
    /// Doubts every track where a match had a rival that was nearly as good: another track for its box, or another box
    /// for its track, and then the track that box went to as well.
    /// </summary>
    /// <param name="trackOfBox">The track each box of the still ended in, or none where there was no room.</param>
    /// <param name="takenAt">The steady time of the still, which each doubt is dated by.</param>
    public void DoubtCloseOnes(IReadOnlyList<HeldTrack?> trackOfBox, long takenAt)
    {
        foreach (var pair in Pairs)
        {
            foreach (var rival in _possible.Where(other => other != pair && IsNearlyAsGood(other, pair)))
            {
                var isForItsBox = rival.Box == pair.Box;
                if (!isForItsBox && rival.Track != pair.Track)
                    continue;

                pair.Track.Doubt(takenAt);
                (isForItsBox ? rival.Track : trackOfBox[rival.Box])?.Doubt(takenAt);
            }
        }
    }

    /// <summary>
    /// Every track and box of one kind that are within reach of each other, the most overlapping and then the nearest
    /// first.
    /// </summary>
    private static List<Pairing> FindPossible(IReadOnlyList<HeldTrack> tracks, IReadOnlyList<SpottedBox> boxes,
        long takenAt, TrackLimits limits, TimeProvider clock) =>
    [
        .. from track in tracks
           let reach = ReachAfter(clock.GetElapsedTime(track.SeenAt, takenAt), limits)
           from box in Enumerable.Range(0, boxes.Count)
           where boxes[box].Kind == track.Kind
           let away = CountHeightsApart(track.Area, boxes[box].Area, limits.ViewShape)
           where away <= reach + Hair
           let shared = Overlap.CountShare(track.Area, boxes[box].Area)
           orderby shared descending, away, track.Id, box
           select new Pairing(track, box, shared, away)
    ];

    /// <summary>How far a track may have gone in this long, in body heights.</summary>
    private static double ReachAfter(TimeSpan unseen, TrackLimits limits) =>
        Math.Min(limits.ReachAtOnce + limits.ReachPerSecond * unseen.TotalSeconds, limits.LongestReach);

    /// <summary>How many body heights lie between the middles of two places, by the lower one's height.</summary>
    private static double CountHeightsApart(ViewArea one, ViewArea other, double viewShape)
    {
        var across = (one.Left + one.Width / 2 - other.Left - other.Width / 2) * viewShape;
        var down = one.Top + one.Height / 2 - other.Top - other.Height / 2;
        return Math.Sqrt(across * across + down * down) / Math.Min(one.Height, other.Height);
    }

    /// <summary>Takes the pairs as they stand in order, passing over any whose track or box is taken.</summary>
    private static List<Pairing> PickOneToOne(IReadOnlyList<Pairing> possible)
    {
        var picked = new List<Pairing>();
        foreach (var pair in possible)
        {
            if (!picked.Any(taken => taken.Track == pair.Track || taken.Box == pair.Box))
                picked.Add(pair);
        }

        return picked;
    }

    /// <summary>Whether the other pair is clearly worse neither by how much it shares nor by how near it is.</summary>
    private bool IsNearlyAsGood(Pairing other, Pairing picked) =>
        other.Shared > picked.Shared - _limits.ClearlyMoreShared && other.Away < picked.Away + _limits.ClearlyNearer;

    /// <summary>A track and a box that could be one.</summary>
    /// <param name="Track">The track.</param>
    /// <param name="Box">The box's place in the still's list.</param>
    /// <param name="Shared">How much of what the two places cover together both cover.</param>
    /// <param name="Away">How many body heights lie between their middles.</param>
    public sealed record Pairing(HeldTrack Track, int Box, double Shared, double Away);
}
