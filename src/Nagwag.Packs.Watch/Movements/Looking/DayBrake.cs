namespace Nagwag.Packs.Watch.Movements.Looking;

/// <summary>
/// The one brake on looking by itself: what the turns of the last 24 hours cost, or how many there were of a model that
/// has no price. It is counted in memory, and one loop alone uses it.
/// </summary>
/// <param name="mostDollars">What a day of looking may cost, in US dollars.</param>
/// <param name="mostLooks">How many looks a day has of a model without a price.</param>
/// <param name="clock">The time, by its steady clock.</param>
internal sealed class DayBrake(decimal mostDollars, int mostLooks, TimeProvider clock)
{
    /// <summary>How much of the day's most is used when the person is warned.</summary>
    private const decimal WarnAt = 0.8m;

    private static readonly TimeSpan Day = TimeSpan.FromHours(24);

    private readonly Queue<(long At, decimal? Cost)> _turns = new();
    private bool _wasWarned;

    /// <summary>Whether the day's most is used up.</summary>
    public bool IsReached => Used() >= 1;

    /// <summary>Counts a turn that ended, with what it cost; none when nobody knows.</summary>
    public void Note(decimal? cost) => _turns.Enqueue((clock.GetTimestamp(), cost));

    /// <summary>Whether to warn the person now: once, when most of the day's most is used.</summary>
    public bool TakeWarning()
    {
        var used = Used();
        if (used < WarnAt) _wasWarned = false;
        if (_wasWarned || used < WarnAt || used >= 1) return false;

        _wasWarned = true;
        return true;
    }

    /// <summary>The share of the day's most that is used, by cost or by looks, whichever is further.</summary>
    private decimal Used()
    {
        while (_turns.TryPeek(out var oldest) && clock.GetElapsedTime(oldest.At) >= Day) _turns.Dequeue();

        var dollars = _turns.Sum(turn => turn.Cost ?? 0);
        var unpriced = _turns.Count(turn => turn.Cost is null);
        return Math.Max(dollars / mostDollars, (decimal)unpriced / mostLooks);
    }
}
