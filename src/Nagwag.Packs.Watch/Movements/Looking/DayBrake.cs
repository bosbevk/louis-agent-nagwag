namespace Nagwag.Packs.Watch.Movements.Looking;

/// <summary>
/// The one brake on looking by itself: what the turns of the last 24 hours cost, or how many there were of a model that
/// has no price. It is counted in memory, and one loop alone uses it.
/// </summary>
/// <remarks>
/// What is known to be spent always counts. A request whose cost nobody knows counts as the most a turn may cost, and
/// so does a turn as long as anything of it still runs, so nothing that hangs or is cut off is ever free.
/// </remarks>
/// <param name="mostDollars">What a day of looking may cost, in US dollars.</param>
/// <param name="mostLooks">How many looks a day has of a model without a price.</param>
/// <param name="mostOfATurn">What one turn may cost at most, which a request of unknown cost counts as.</param>
/// <param name="clock">The time, by its steady clock.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0007-measure-every-request.md">the framework's ADR 0007: an unknown cost is unknown, never zero</seealso>
internal sealed class DayBrake(decimal mostDollars, int mostLooks, decimal mostOfATurn, TimeProvider clock)
{
    /// <summary>How much of the day's most is used when the person is warned.</summary>
    private const decimal WarnAt = 0.8m;

    private static readonly TimeSpan Day = TimeSpan.FromHours(24);

    private readonly Queue<(long At, ITurnCost Cost, Task Ended)> _turns = new();
    private bool _wasWarned;

    /// <summary>Whether the day's most is used up.</summary>
    public bool IsReached => Used() >= 1;

    /// <summary>Whether the day's most is used up once a turn that runs, and isn't counted yet, is over.</summary>
    /// <param name="running">What that turn costs.</param>
    public bool IsReachedWith(ITurnCost running)
    {
        var (dollars, looks) = CountOf(running, isOver: false);
        return Used() + ShareOf(dollars, looks) >= 1;
    }

    /// <summary>Whether the current turn and a separate optional look fit, reserving room for both to finish.</summary>
    public bool CanAddLook(ITurnCost running)
    {
        var spent = running.Read();
        if (spent.HasPrice && (spent.Unknown != 0 || spent.Dollars >= mostOfATurn)) return false;

        var dollars = spent.Dollars + (spent.HasPrice ? 2 * mostOfATurn : 0);
        var looks = spent.HasPrice ? 0 : 2;
        return Used(dollars, looks) <= 1;
    }

    /// <summary>Counts a turn. What it costs is asked anew each time, since it may be known only later.</summary>
    /// <param name="cost">What it costs.</param>
    /// <param name="ended">Done once nothing of the turn runs any more.</param>
    public void Note(ITurnCost cost, Task ended) => _turns.Enqueue((clock.GetTimestamp(), cost, ended));

    /// <summary>
    /// How long until enough of the oldest turns are a day old for another look, by what is known now; none to wait
    /// when there is room already.
    /// </summary>
    public TimeSpan UntilRoom()
    {
        DropOld();
        var left = _turns.Select(turn => (turn.At, Used: CountOf(turn.Cost, turn.Ended.IsCompleted))).ToList();
        var (dollars, looks) = (left.Sum(turn => turn.Used.Dollars), left.Sum(turn => turn.Used.Looks));
        var wait = TimeSpan.Zero;
        foreach (var (at, used) in left)
        {
            if (ShareOf(dollars, looks) < 1) break;

            (dollars, looks) = (dollars - used.Dollars, looks - used.Looks);
            wait = Day - clock.GetElapsedTime(at);
        }

        return wait;
    }

    /// <summary>Whether to warn the person now: once, when most of the day's most is used.</summary>
    public bool TakeWarning()
    {
        var used = Used();
        if (used < WarnAt) _wasWarned = false;
        if (_wasWarned || used < WarnAt || used >= 1) return false;

        _wasWarned = true;
        return true;
    }

    /// <summary>The share of the day's most that is used.</summary>
    private decimal Used(decimal dollars = 0, int looks = 0)
    {
        DropOld();
        var turns = _turns.Select(turn => CountOf(turn.Cost, turn.Ended.IsCompleted)).ToList();
        return ShareOf(dollars + turns.Sum(turn => turn.Dollars), looks + turns.Sum(turn => turn.Looks));
    }

    /// <summary>Forgets the turns that are a day old.</summary>
    private void DropOld()
    {
        while (_turns.TryPeek(out var oldest) && clock.GetElapsedTime(oldest.At) >= Day) _turns.Dequeue();
    }

    /// <summary>The share of the day's most that these are, by cost or by looks, whichever is further.</summary>
    private decimal ShareOf(decimal dollars, int looks) => Math.Max(dollars / mostDollars, (decimal)looks / mostLooks);

    /// <summary>What one turn counts as now: dollars, and a look only where the model has no price.</summary>
    private (decimal Dollars, int Looks) CountOf(ITurnCost cost, bool isOver)
    {
        var spent = cost.Read();
        if (!spent.HasPrice) return (spent.Dollars, 1);

        var unknown = spent.Unknown + (isOver ? 0 : 1);
        return (spent.Dollars + unknown * mostOfATurn, 0);
    }
}
