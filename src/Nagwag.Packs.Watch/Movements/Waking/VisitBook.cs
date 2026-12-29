using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Movements.Waking;

/// <summary>
/// Keeps the visit that goes on: what moved since the AI was last told, when the next turn is due, and what the person
/// was told of it already. It asks nobody anything, and one loop alone uses it.
/// </summary>
/// <param name="limits">How long until a visit is over.</param>
/// <param name="fitted">The sensors the Eye has.</param>
/// <param name="clock">The time, by its steady clock.</param>
/// <param name="missed">Is told when a visit is over with a movement that no turn took.</param>
internal sealed class VisitBook(WakeLimits limits, NoticingSensors fitted, TimeProvider clock, Action missed)
{
    /// <summary>How many movements one turn is told of. The newest are kept, and the first of them all.</summary>
    private const int MostMoved = 20;

    private readonly List<Moved> _moved = [];
    private long? _noticedAt;
    private (long From, TimeSpan For)? _rest;

    /// <summary>The look that is due with nothing new noticed: its time, and how long it waits from when.</summary>
    private (DateTimeOffset At, long From, TimeSpan After)? _byItself;

    /// <summary>When the last look came to nothing; none when it came to something.</summary>
    private long? _failedAt;
    private int _turns;
    private readonly TroubleBook _troubles = new(limits.NoLookToldAgainAfter, clock);
    private bool _saidDayFull;

    /// <summary>The most people the person was told of since a photo last showed nobody.</summary>
    private PeopleSeen _toldOf = PeopleSeen.None;

    /// <summary>When the newest movement began that a turn took, or that got none.</summary>
    private DateTimeOffset? _takenAt;

    /// <summary>The sensors of the movements the last turn took, or that got none.</summary>
    private NoticingSensors _tookBy;

    /// <summary>The sensors that noticed what the person is told of next.</summary>
    public NoticingSensors WokenBy => _moved.Count > 0 ? SensorsOf(_moved) : _tookBy;

    /// <summary>The movement that waits for the Eye to be back, longer than its visit lasts if need be.</summary>
    public MissedLook Missed { get; } = new(clock);

    /// <summary>Whether the Eye was silent since it was last asked what it noticed meanwhile.</summary>
    public bool MayHaveMissed { get; set; }

    /// <summary>The sensors that can't be heard now.</summary>
    public NoticingSensors Lost { get; private set; }

    /// <summary>Whether this visit had no turn yet.</summary>
    public bool IsNew => _turns == 0;

    /// <summary>Whether something moved that no turn took yet, beside a look that is due by itself.</summary>
    public bool HasMoved => _moved.Count > 0;

    /// <summary>Whether the person was told in this visit that the day's most is used up.</summary>
    public bool SaidDayFull => _saidDayFull;

    /// <summary>When the first movement began that nobody was told of; asked only while something is due.</summary>
    public DateTimeOffset FirstAt => _moved.Count > 0 ? _moved[0].At : _byItself!.Value.At;

    /// <summary>Takes in what the listening noticed.</summary>
    public void Hear(Notice notice)
    {
        switch (notice)
        {
            case Notice.CantHear lost:
                Lost |= lost.By & fitted;
                break;
            case Notice.AnswersAgain:
                if (Missed.IsWaiting) LookByItself(clock.GetUtcNow(), TimeSpan.Zero);
                else MayHaveMissed = true;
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
        // Whoever moved is long gone, as when nobody could look for all that time.
        if (IsOver()) End();
        var due = _moved.Count > 0 ? _rest : _byItself is { } own ? (own.From, own.After) : null;
        if (_moved.Count == 0 && _byItself is null) return null;

        var left = due is { } set ? set.For - clock.GetElapsedTime(set.From) : TimeSpan.Zero;
        // Whatever is due, also something that moved just now, a look that failed is never followed by one at once.
        if (_failedAt is { } failed && WakeLimits.BetweenFailures - clock.GetElapsedTime(failed) is var rest &&
            rest > left) left = rest;
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    /// <summary>The last look came to nothing, or to something.</summary>
    public void NoteLast(bool failed) => _failedAt = failed ? clock.GetTimestamp() : null;

    /// <summary>A turn begins now: gives every movement it is told of, none of which the next one hears.</summary>
    public IReadOnlyList<Moved> BeginTurn()
    {
        // With nothing new noticed, the turn is for what the sensors went on noticing.
        IReadOnlyList<Moved> moved = _moved.Count == 0 && _byItself is { } own
            ? [new Moved(own.At, _tookBy)]
            : [.. _moved];
        if (Missed.Moved is { } missed)
            moved = [missed, .. _moved.Where(one => one.At != missed.At)];
        Missed.NoteTurn();
        // A look long after its visit begins one, which has to end as any other does.
        _noticedAt ??= clock.GetTimestamp();
        _turns++;
        Skip();
        return moved;
    }

    /// <summary>What moved gets no turn, but a new visit stays new.</summary>
    public void Skip()
    {
        if (_moved.Count > 0) (_takenAt, _tookBy) = (_moved[^1].At, SensorsOf(_moved));
        _moved.Clear();
        (_rest, _byItself) = (null, null);
    }

    /// <summary>A look is due by itself this long from now, though the sensors notice nothing.</summary>
    public void LookByItself(DateTimeOffset at, TimeSpan after) => _byItself = (at, clock.GetTimestamp(), after);

    /// <summary>
    /// The sensors still notice something once a look has ended, so another look is due by itself, and the visit goes
    /// on. After a look that failed, that one and whatever moves wait this long; after any other, the look by itself
    /// waits as long as the settings say, and whatever moves is looked at at once.
    /// </summary>
    public void StillNoticed(DateTimeOffset at, TimeSpan? afterAFailure)
    {
        var now = clock.GetTimestamp();
        _noticedAt = now;
        _byItself = (at, now, afterAFailure ?? limits.NextLookAfter);
        _rest = afterAFailure is { } rest ? (now, rest) : null;
    }

    /// <summary>
    /// The sensors still notice something, but looking has to wait until there is room in the day. The look by itself
    /// is due then, or earlier when the visit would be over before it, and whatever moves is taken as it comes.
    /// </summary>
    public void WaitForRoom(DateTimeOffset at, TimeSpan untilRoom)
    {
        StillNoticed(at, afterAFailure: null);
        var beforeItsEnd = limits.VisitOverAfter / 2;
        _byItself = (at, clock.GetTimestamp(), untilRoom < beforeItsEnd ? untilRoom : beforeItsEnd);
    }

    /// <summary>
    /// Quiet is over, and what waited in it is no news, however short it was. While the sensors notice something a look
    /// is due at once, in a new visit when the one before ended meanwhile. Which of them noticed it nobody kept, so it
    /// is every one that can be heard.
    /// </summary>
    public void EndQuiet(DateTimeOffset at, bool isNoticed)
    {
        Hush();
        if (!isNoticed) return;

        if (IsOver()) End();
        _tookBy = fitted & ~Lost;
        StillNoticed(at, TimeSpan.Zero);
    }

    /// <summary>The person asked for quiet, so what moved until now is no news any more.</summary>
    public void Hush()
    {
        _moved.Clear();
        _byItself = null;
        MayHaveMissed = false;
        Missed.Drop();
    }

    /// <summary>The turn's photo shows these people, by its reader's own form.</summary>
    public void NoteSeen(PeopleSeen people)
    {
        // Whoever comes after they left is somebody the person wasn't told of.
        if (people is PeopleSeen.None) _toldOf = PeopleSeen.None;
    }

    /// <summary>
    /// A turn ended well, so the next time nobody can look is news again. Gives what the person hears of that before
    /// the look's own words.
    /// </summary>
    /// <param name="lookAt">When that look began.</param>
    /// <param name="end">What it left.</param>
    public IReadOnlyList<AwakeNews> NoteLooked(DateTimeOffset lookAt, TurnEnd end) =>
        Missed.TellLooked(lookAt, end, _troubles.NoteLooked(end.Seen is not null));

    /// <summary>Whether a photo shows more people than the person was told of, as far as its reader can tell.</summary>
    public bool ShowsMore(PeopleSeen people) => IsAnybody(people) && people > _toldOf;

    /// <summary>The person was told while the photo showed these people.</summary>
    public void NoteTold(PeopleSeen people)
    {
        if (ShowsMore(people)) _toldOf = people;
    }

    /// <summary>
    /// Whether the person is told why nobody looked. The day's brake is told once in a visit; something that went wrong
    /// as <see cref="TroubleBook"/> has it.
    /// </summary>
    public bool TryTell(NoLook why)
    {
        if (why is NoLook.EyeAway && !Missed.MaySayEyeIsAway()) return false;
        if (why is not NoLook.DayFull) return _troubles.TryTell(why);
        if (_saidDayFull) return false;

        _saidDayFull = true;
        return true;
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
        // The look at a missed movement outlives its visit, however long the Eye is away.
        if (!Missed.IsWaiting) _byItself = null;
        (_noticedAt, _rest, _turns, _takenAt) = (null, null, 0, null);
        _troubles.Forget();
        (_saidDayFull, _toldOf) = (false, PeopleSeen.None);
    }
}
