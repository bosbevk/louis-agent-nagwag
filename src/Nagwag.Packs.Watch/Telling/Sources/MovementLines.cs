using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Telling.Kinds;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;

namespace Nagwag.Packs.Watch.Telling.Sources;

/// <summary>
/// Stands between the sensors' own news and the person. A visit's first movement is shown at once, and a visit ends
/// once no sensor notices anything. While the AI looks after what moved, each later movement's line is held: dropped
/// once the person was told of it, and shown as soon as nobody can look or its time is over. What is shown together is
/// one line. All else is shown as it comes.
/// </summary>
/// <remarks>Somebody noticed always reaches the person, by this line or by the AI's, never by neither.</remarks>
/// <param name="show">Where a line goes. It never waits.</param>
/// <param name="clock">The time, by its steady clock.</param>
/// <param name="withdraw">
/// Takes the movements of a stretch of time out of what still waits where the lines go; none where nothing waits there.
/// </param>
internal sealed class MovementLines(Action<News> show, TimeProvider clock,
    Action<DateTimeOffset, DateTimeOffset>? withdraw = null) : IHeldLines
{
    private readonly Lock _gate = new();

    /// <summary>What is held and since when, the oldest first.</summary>
    private readonly List<(News News, long At)> _held = [];

    /// <summary>How many of the held ones, from the oldest, the turn that runs looks after.</summary>
    private int _inTurn;

    /// <summary>The movements that were told already, whose other sensor may still join them.</summary>
    private HashSet<DateTimeOffset> _told = [];

    /// <summary>Ends the wait of the oldest that is held; none while nothing is.</summary>
    private ITimer? _wait;

    private bool _looksAfter;
    private bool _quiet;

    /// <summary>The visit's first movement, once it was told; none while the next one opens a visit.</summary>
    private DateTimeOffset? _openedAt;

    /// <summary>The same once the visit is over, whose other sensor may still join it.</summary>
    private DateTimeOffset? _openedBefore;

    /// <summary>Hands on this news, or holds it. The first movement of a visit is never held.</summary>
    public void Tell(News news)
    {
        lock (_gate)
        {
            var isMovement = news.Kind is MotionNoticed or RadarNoticed or BothNoticed;
            if (isMovement && !_quiet)
            {
                if (_told.Contains(news.When)) return;
                // The visit's opening line may name one sensor, and the chat's door says the other one, once.
                if (news.When == _openedAt || news.When == _openedBefore)
                {
                    show(news);
                    return;
                }

                if (_openedAt is null)
                {
                    _openedAt = news.When;
                    show(news with { OpensVisit = true });
                    return;
                }
            }

            // In quiet the chat's own door drops it, and nothing of it may come back later.
            if (!isMovement || !_looksAfter || _quiet)
            {
                show(news);
                return;
            }

            _held.Add((news, clock.GetTimestamp()));
            if (_held.Count == 1) WaitForOldest();
        }
    }

    /// <summary>Takes what the sensors say now, which ends a visit once none of them notices.</summary>
    public void Hear(SensorsNow sensors)
    {
        // Out ends it too: nobody knows what happened meanwhile, and a line too many costs less than a late one.
        lock (_gate)
        {
            if (sensors is not SensorsNow.Notices) EndVisit();
        }
    }

    /// <summary>The next movement opens a visit.</summary>
    private void EndVisit()
    {
        _openedBefore = _openedAt ?? _openedBefore;
        _openedAt = null;
    }

    /// <inheritdoc />
    public void LookAfter()
    {
        lock (_gate) _looksAfter = true;
    }

    /// <inheritdoc />
    public void BeginTurn()
    {
        lock (_gate) _inTurn = _held.Count;
    }

    /// <inheritdoc />
    public void DropSeen(IReadOnlyList<Moved> moved)
    {
        lock (_gate)
        {
            _told = [.. moved.Select(one => one.At), .. Take(_inTurn).Select(news => news.When)];
            _looksAfter = true;
        }

        Withdraw(moved);
    }

    /// <inheritdoc />
    public void ShowSeen(IReadOnlyList<Moved> moved)
    {
        lock (_gate)
        {
            ShowOldest(_inTurn);
            _told.UnionWith(moved.Select(one => one.At));
            _looksAfter = true;
        }
    }

    /// <inheritdoc />
    public void Withdraw(IReadOnlyList<Moved> moved)
    {
        if (moved.Count == 0) return;
        // The whole stretch: a long turn is told of its first movement and its newest ones, and saw those between.
        withdraw?.Invoke(moved.Min(one => one.At), moved.Max(one => one.At));
    }

    /// <inheritdoc />
    public void GiveUp()
    {
        lock (_gate)
        {
            _looksAfter = false;
            ShowOldest(_held.Count);
        }
    }

    /// <inheritdoc />
    public void ShowHeld()
    {
        lock (_gate) ShowOldest(_held.Count);
    }

    /// <inheritdoc />
    public void SetQuiet(bool quiet)
    {
        lock (_gate)
        {
            _quiet = quiet;
            if (!quiet) return;

            Take(_held.Count);
            EndVisit();
        }
    }

    /// <summary>
    /// Shows this many of the oldest in one line: the first one's time and the last one's, whichever sensors noticed
    /// any of them, and how many movements there were.
    /// </summary>
    private void ShowOldest(int count)
    {
        var news = Take(count);
        if (news.Count == 0) return;

        var times = news.Select(one => one.When).ToHashSet();
        var isOneKind = news.All(one => one.Kind == news[0].Kind);
        // A line of its own can still be joined by the other sensor, which the chat's door knows how to tell.
        if (news.Count > 1) _told.UnionWith(times);
        try
        {
            var kind = isOneKind ? news[0].Kind : BothNoticed;
            show(news[0] with
            {
                Kind = kind,
                Times = times.Count,
                LastAt = times.Max(),
                IsFromTheStart = news.All(one => one.IsFromTheStart)
            });
        }
        catch (Exception)
        {
            // This line alone is lost. The log has had the movements.
        }
    }

    /// <summary>Takes this many of the oldest away, and waits for the next one's time instead.</summary>
    private IReadOnlyList<News> Take(int count)
    {
        IReadOnlyList<News> taken = [.. _held.Take(count).Select(one => one.News)];
        _held.RemoveRange(0, count);
        _inTurn = Math.Max(0, _inTurn - count);
        WaitForOldest();
        return taken;
    }

    /// <summary>Waits until the oldest that is held was held for as long as a line may be.</summary>
    private void WaitForOldest()
    {
        _wait?.Dispose();
        _wait = _held.Count == 0
            ? null
            : clock.CreateTimer(_ => ShowOverdue(), null, UntilOldestIsOver(), Timeout.InfiniteTimeSpan);
    }

    /// <summary>The oldest one's time is over, so all that is held is shown.</summary>
    private void ShowOverdue()
    {
        lock (_gate)
        {
            // It may have been taken meanwhile, and then the next one has a wait of its own.
            if (_held.Count > 0 && UntilOldestIsOver() == TimeSpan.Zero) ShowOldest(_held.Count);
        }
    }

    /// <summary>How long the oldest may still be held.</summary>
    private TimeSpan UntilOldestIsOver()
    {
        var left = WakeLimits.MostHeld - clock.GetElapsedTime(_held[0].At);
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }
}
