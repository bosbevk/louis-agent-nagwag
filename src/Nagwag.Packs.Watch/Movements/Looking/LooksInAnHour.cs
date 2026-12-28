namespace Nagwag.Packs.Watch.Movements.Looking;

/// <summary>
/// Counts the looks of the last 60 minutes, and says whether there is room for one more. One that was taken is never
/// given back, since a look that fails may still be paid for.
/// </summary>
/// <remarks>
/// A sliding window that keeps the time of each look, so no 60 minutes, wherever they start, hold more than their most.
/// </remarks>
internal sealed class LooksInAnHour(LookLimits limits, TimeProvider clock)
{
    /// <summary>How long a look counts.</summary>
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(60);

    private readonly Lock _gate = new();

    /// <summary>When each look that may still count was taken, by the steady clock, the oldest first.</summary>
    private readonly Queue<long> _taken = new();

    /// <summary>Takes one look if there is room for it. Ask before anything is sent.</summary>
    public bool TryTake()
    {
        lock (_gate)
        {
            // The steady clock, so setting the computer's time frees nothing.
            var now = clock.GetTimestamp();
            while (_taken.TryPeek(out var oldest) && clock.GetElapsedTime(oldest, now) >= Window) _taken.Dequeue();
            if (_taken.Count >= limits.MostAnHour) return false;

            _taken.Enqueue(now);
            return true;
        }
    }
}
