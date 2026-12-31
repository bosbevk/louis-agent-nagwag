using Nagwag.Devices.Contract.Kept;

namespace Nagwag.Devices.Service.Kept.Holding;

/// <summary>
/// The places of one start that have no photo, in order, neighbours with the same reason told as one. Whoever holds it
/// keeps it to one thread at a time.
/// </summary>
internal sealed class KeptGaps(StartName start, KeptLimits limits)
{
    private readonly List<Run> _oldestFirst = [];

    /// <summary>How many places have no photo for want of a strip, whether or not their reason was forgotten.</summary>
    public long LostToStrips { get; private set; }

    /// <summary>Notes that this place, which had no gap yet, has no photo.</summary>
    public void Add(long place, GapReason reason)
    {
        if (reason is GapReason.StripFailed or GapReason.StripsBehind) LostToStrips++;

        // An older photo can go after a newer one was lost, so a place isn't always the last.
        var at = _oldestFirst.FindLastIndex(run => run.Last < place) + 1;
        _oldestFirst.Insert(at, new Run(place, place, reason));
        JoinWithNext(at);
        JoinWithNext(at - 1);

        // More than one may be over, since runs with photos between them can't be joined until those have gone.
        while (_oldestFirst.Count > limits.MostGaps && ForgetsTheOldestReasons())
        {
        }
    }

    /// <summary>The gaps from one place to another, both included, each cut to what lies between them.</summary>
    public IReadOnlyList<KeptGap> FindBetween(long first, long last) =>
    [
        .. _oldestFirst.Where(run => run.Last >= first && run.First <= last).Select(run => new KeptGap(
            new KeptNumber(start, Math.Max(run.First, first)), new KeptNumber(start, Math.Min(run.Last, last)),
            run.Reason))
    ];

    /// <summary>Makes one of the run here and the one after it, when they touch and share their reason.</summary>
    private void JoinWithNext(int at)
    {
        if (at >= 0 && at + 1 < _oldestFirst.Count && _oldestFirst[at].Touches(_oldestFirst[at + 1])
            && _oldestFirst[at].Reason == _oldestFirst[at + 1].Reason)
            Join(at, _oldestFirst[at].Reason);
    }

    /// <summary>
    /// Makes one of the two oldest runs that touch, whose reasons can't be told apart any more, or says that none do.
    /// Then a photo is held between each two, so there are never more of them than photos.
    /// </summary>
    private bool ForgetsTheOldestReasons()
    {
        for (var at = 0; at + 1 < _oldestFirst.Count; at++)
        {
            if (!_oldestFirst[at].Touches(_oldestFirst[at + 1])) continue;

            Join(at, GapReason.ReasonForgotten);
            return true;
        }

        return false;
    }

    /// <summary>Puts one run in the place of the one here and the one after it.</summary>
    private void Join(int at, GapReason reason)
    {
        _oldestFirst[at] = new Run(_oldestFirst[at].First, _oldestFirst[at + 1].Last, reason);
        _oldestFirst.RemoveAt(at + 1);
    }

    /// <summary>Places in a row without a photo, both ends included.</summary>
    private readonly record struct Run(long First, long Last, GapReason Reason)
    {
        /// <summary>Whether the next run begins right after this one.</summary>
        public bool Touches(Run next) => Last + 1 == next.First;
    }
}
