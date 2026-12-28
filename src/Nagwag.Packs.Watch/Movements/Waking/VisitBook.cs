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
internal sealed class VisitBook(WakeLimits limits, NoticingSensors fitted, TimeProvider clock)
{
    /// <summary>How many movements one turn is told of. The newest are kept, and the first of them all.</summary>
    private const int MostMoved = 20;

    private readonly List<Moved> _moved = [];
    private readonly HashSet<NoLook> _told = [];
    private long? _noticedAt;
    private long? _turnAt;
    private (long From, TimeSpan For)? _full;
    private int _turns;
    private bool _isOn;
    private bool _saidNoLook;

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
        if (!_isOn || _moved.Count == 0) return null;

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
    /// Whether the person is told why nobody looked. A full hour, and what stands in the way of every photo of this
    /// visit, is told once in it; something that went wrong is told again only once the AI saw something in between.
    /// </summary>
    public bool TryTell(NoLook why)
    {
        var isFirst = _told.Add(why);
        if (why is NoLook.HourFull) return isFirst;
        if (_saidNoLook || (!isFirst && IsForTheVisit(why))) return false;

        _saidNoLook = true;
        return true;
    }

    /// <summary>Whether this stands in the way for as long as the visit does.</summary>
    private static bool IsForTheVisit(NoLook why) =>
        why is NoLook.RealCamera or NoLook.NoEvent or NoLook.UsedEvent;

    /// <summary>Notes a movement, or the other sensor that joined one.</summary>
    private void Note(DateTimeOffset at, NoticingSensors by)
    {
        if (IsOver()) End();
        _noticedAt = clock.GetTimestamp();
        // Outside a visit one sensor's word waits for the other's, and only the newest movement can still get it.
        if (!_isOn && _moved.Count > 0 && _moved[^1].At != at) _moved.Clear();

        var known = _moved.FindIndex(moved => moved.At == at);
        var whole = known < 0 ? new Moved(at, by) : _moved[known] with { By = _moved[known].By | by };
        if (known < 0) _moved.Add(whole);
        else _moved[known] = whole;
        if (_moved.Count > MostMoved) _moved.RemoveAt(1);

        _isOn |= IsEnough(whole.By);
    }

    /// <summary>
    /// Whether a visit begins with what these noticed: every sensor that can be heard did. So one is enough when the
    /// other is broken, silent or not there, and a visit that goes on takes whatever moves.
    /// </summary>
    private bool IsEnough(NoticingSensors by) => (fitted & ~Lost & ~by) == NoticingSensors.None;

    /// <summary>Whether nothing was noticed for so long that the visit is over.</summary>
    private bool IsOver() => _noticedAt is { } last && clock.GetElapsedTime(last) >= limits.VisitOverAfter;

    /// <summary>Forgets the visit, and what waited of it.</summary>
    private void End()
    {
        _moved.Clear();
        _told.Clear();
        (_noticedAt, _turnAt, _full, _turns) = (null, null, null, 0);
        (_isOn, _saidNoLook) = (false, false);
    }
}
