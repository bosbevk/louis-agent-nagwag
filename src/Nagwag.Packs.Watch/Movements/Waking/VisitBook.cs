using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Packs.Watch.Movements.Waking;

/// <summary>
/// Keeps the visit that goes on: what moved since the AI was last told, when the next turn is due, and what the person
/// was told of it already. It asks nobody anything, and one loop alone uses it.
/// </summary>
/// <param name="limits">How long between two turns, and how long until a visit is over.</param>
/// <param name="fitted">The sensors the Eye has.</param>
/// <param name="clock">The time, by its steady clock.</param>
/// <param name="missed">Is told when a visit is over with a movement that no turn took.</param>
internal sealed class VisitBook(WakeLimits limits, NoticingSensors fitted, TimeProvider clock, Action missed)
{
    /// <summary>How many movements one turn is told of. The newest are kept, and the first of them all.</summary>
    private const int MostMoved = 20;

    private readonly List<Moved> _moved = [];
    private readonly HashSet<NoLook> _told = [];
    private long? _noticedAt;
    private long? _turnAt;
    private (long From, TimeSpan For)? _full;
    private int _turns;
    private bool _saidNoLook;

    /// <summary>When the newest movement began that a turn took, or that got none.</summary>
    private DateTimeOffset? _takenAt;

    /// <summary>The sensors that can't be heard now.</summary>
    public NoticingSensors Lost { get; private set; }

    /// <summary>Whether this visit had no turn yet.</summary>
    public bool IsNew => _turns == 0;

    /// <summary>When the first movement began that nobody was told of; asked only while something is due.</summary>
    public DateTimeOffset FirstAt => _moved[0].At;

    /// <summary>Takes in what the listening noticed.</summary>
    public void Hear(Notice notice)
    {
        switch (notice)
        {
            case Notice.CantHear lost:
                Lost |= lost.By & fitted;
                break;
            case Notice.HeardAgain heard:
                Lost &= ~heard.By;
                break;
            case Notice.Movement movement:
                Note(movement.At, movement.By);
                break;
            // The other sensor on a movement a turn took already keeps the visit going, and asks no turn of its own.
            case Notice.Joined joined when joined.MovementAt == _takenAt:
                _noticedAt = clock.GetTimestamp();
                break;
            case Notice.Joined joined:
                Note(joined.MovementAt, joined.By);
                break;
        }
    }

    /// <summary>How long until the next turn is due, or none while nothing moved that it would be for.</summary>
    public TimeSpan? UntilDue()
    {
        // Whoever moved is long gone, as when the hour was full for all that time.
        if (IsOver()) End();
        if (_moved.Count == 0) return null;

        var between = _turns switch
        {
            0 => TimeSpan.Zero,
            1 => limits.LookAgainAfter,
            _ => limits.ThenEvery
        };
        var untilNext = _turnAt is { } last ? between - clock.GetElapsedTime(last) : TimeSpan.Zero;
        var untilFree = _full is { } full ? full.For - clock.GetElapsedTime(full.From) : TimeSpan.Zero;
        var longest = untilNext > untilFree ? untilNext : untilFree;
        return longest > TimeSpan.Zero ? longest : TimeSpan.Zero;
    }

    /// <summary>A turn begins now: gives every movement it is told of, none of which the next one hears.</summary>
    public IReadOnlyList<Moved> BeginTurn()
    {
        IReadOnlyList<Moved> moved = [.. _moved];
        _turns++;
        Skip();
        return moved;
    }

    /// <summary>
    /// What moved gets no turn. The next one waits as long as if it had, but a new visit stays new.
    /// </summary>
    public void Skip()
    {
        if (_moved.Count > 0) _takenAt = _moved[^1].At;
        _moved.Clear();
        _turnAt = clock.GetTimestamp();
        _full = null;
    }

    /// <summary>The hour is full, so what moved waits this long until there is room.</summary>
    public void WaitForRoom(TimeSpan time) => _full = (clock.GetTimestamp(), time);

    /// <summary>The person asked for quiet, so what moved until now is no news any more.</summary>
    public void Hush() => _moved.Clear();

    /// <summary>The AI saw what is there, so the next time it can't is news.</summary>
    public void NoteSeen() => _saidNoLook = false;

    /// <summary>
    /// Whether the person is told why nobody looked. A full hour, and a real camera, which stands in the way of every
    /// photo of this visit, is told once in it; something that went wrong is told again only once the AI saw something
    /// in between.
    /// </summary>
    public bool TryTell(NoLook why)
    {
        var isFirst = _told.Add(why);
        if (why is NoLook.HourFull) return isFirst;
        if (_saidNoLook || (!isFirst && why is NoLook.RealCamera)) return false;

        _saidNoLook = true;
        return true;
    }

    /// <summary>
    /// Notes a movement, or the other sensor that joined one. Either sensor alone begins a visit and keeps it going,
    /// since each can miss somebody the other sees.
    /// </summary>
    private void Note(DateTimeOffset at, NoticingSensors by)
    {
        if (IsOver()) End();
        _noticedAt = clock.GetTimestamp();

        var known = _moved.FindIndex(moved => moved.At == at);
        if (known >= 0) _moved[known] = _moved[known] with { By = _moved[known].By | by };
        else _moved.Add(new Moved(at, by));
        if (_moved.Count > MostMoved) _moved.RemoveAt(1);
    }

    /// <summary>Whether nothing was noticed for so long that the visit is over.</summary>
    private bool IsOver() => _noticedAt is { } last && clock.GetElapsedTime(last) >= limits.VisitOverAfter;

    /// <summary>Forgets the visit, and what waited of it.</summary>
    private void End()
    {
        if (_moved.Count > 0) missed();
        _moved.Clear();
        _told.Clear();
        (_noticedAt, _turnAt, _full, _turns, _takenAt) = (null, null, null, 0, null);
        _saidNoLook = false;
    }
}
