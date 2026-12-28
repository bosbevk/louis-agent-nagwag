using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Reading.Form;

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
    private long? _noticedAt;
    private long? _turnAt;
    private (long From, TimeSpan For)? _full;
    private int _turns;
    private bool _saidNoLook;
    private bool _saidHourFull;

    /// <summary>When the first movement came that no turn took yet, by the steady clock.</summary>
    private long _firstMovedAt;

    /// <summary>Whom the last turn's photo showed; none when it had no photo.</summary>
    private PeopleSeen? _lastPhoto;

    /// <summary>The most people the person was told of since a photo last showed nobody.</summary>
    private PeopleSeen _toldOf = PeopleSeen.None;

    /// <summary>When the newest movement began that a turn took, or that got none.</summary>
    private DateTimeOffset? _takenAt;

    /// <summary>The sensors of the movements the last turn took, or that got none.</summary>
    private NoticingSensors _tookBy;

    /// <summary>The sensors that noticed what the person is told of next.</summary>
    public NoticingSensors WokenBy => _moved.Count > 0 ? SensorsOf(_moved) : _tookBy;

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
                _tookBy |= joined.By;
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

        var untilNext = UntilNext();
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
        if (_moved.Count > 0) (_takenAt, _tookBy) = (_moved[^1].At, SensorsOf(_moved));
        _moved.Clear();
        _turnAt = clock.GetTimestamp();
        _full = null;
        _lastPhoto = null;
    }

    /// <summary>The hour is full, so what moved waits this long until there is room.</summary>
    public void WaitForRoom(TimeSpan time) => _full = (clock.GetTimestamp(), time);

    /// <summary>The person asked for quiet, so what moved until now is no news any more.</summary>
    public void Hush() => _moved.Clear();

    /// <summary>
    /// The turn's photo shows these people, by its reader's own form. The next time nobody can look is news again.
    /// </summary>
    public void NoteSeen(PeopleSeen people)
    {
        _saidNoLook = false;
        _lastPhoto = people;
        // Whoever comes after they left is somebody the person wasn't told of.
        if (people is PeopleSeen.None) _toldOf = PeopleSeen.None;
    }

    /// <summary>Quiet broke in on the turn, so whatever its photo showed was told to nobody.</summary>
    public void NoteUntold() => _lastPhoto = PeopleSeen.CannotTell;

    /// <summary>Whether a photo shows more people than the person was told of, as far as its reader can tell.</summary>
    public bool ShowsMore(PeopleSeen people) => IsAnybody(people) && people > _toldOf;

    /// <summary>The person was told while the photo showed these people.</summary>
    public void NoteTold(PeopleSeen people)
    {
        if (ShowsMore(people)) _toldOf = people;
    }

    /// <summary>
    /// Whether the person is told why nobody looked. A full hour is told once in a visit; something that went wrong is
    /// told again only once the AI saw something in between.
    /// </summary>
    public bool TryTell(NoLook why)
    {
        ref var said = ref _saidNoLook;
        if (why is NoLook.HourFull) said = ref _saidHourFull;
        if (said) return false;

        said = true;
        return true;
    }

    /// <summary>
    /// How long until the next look by the last photo alone. One that showed people is likely to show the same ones
    /// again, so the next look waits, and one that showed nobody says nothing of who moves now, so there is no wait.
    /// </summary>
    private TimeSpan UntilNext()
    {
        if (_turnAt is not { } last) return TimeSpan.Zero;
        // After a turn without a photo nothing is held, so the wait costs the person nothing.
        if (_lastPhoto is { } people && !IsAnybody(people)) return TimeSpan.Zero;

        var untilNext = (_turns > 1 ? limits.ThenEvery : limits.LookAgainAfter) - clock.GetElapsedTime(last);
        // A little early when the turn would otherwise still run as the line's time is over, or whoever sits there
        // would be told of again and again.
        var untilShown = WakeLimits.MostHeld - clock.GetElapsedTime(_firstMovedAt);
        var inTime = untilShown - limits.TurnTime;
        return untilNext <= untilShown && untilNext > inTime ? inTime : untilNext;
    }

    /// <summary>Every sensor that noticed one of these.</summary>
    private static NoticingSensors SensorsOf(IEnumerable<Moved> moved) =>
        moved.Aggregate(NoticingSensors.None, (all, one) => all | one.By);

    /// <summary>Whether a photo shows anybody, as far as its reader can tell.</summary>
    private static bool IsAnybody(PeopleSeen people) => people is PeopleSeen.One or PeopleSeen.MoreThanOne;

    /// <summary>
    /// Notes a movement, or the other sensor that joined one. Either sensor alone begins a visit and keeps it going,
    /// since each can miss somebody the other sees.
    /// </summary>
    private void Note(DateTimeOffset at, NoticingSensors by)
    {
        if (IsOver()) End();
        var now = clock.GetTimestamp();
        _noticedAt = now;
        if (_moved.Count == 0) _firstMovedAt = now;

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
        (_noticedAt, _turnAt, _full, _turns, _takenAt) = (null, null, null, 0, null);
        (_saidNoLook, _saidHourFull, _lastPhoto, _toldOf) = (false, false, null, PeopleSeen.None);
    }
}
