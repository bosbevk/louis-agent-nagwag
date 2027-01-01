using Nagwag.Packs.Watch.Movements.Waking.Following.Due;
using Nagwag.Packs.Watch.Movements.Waking.Lines;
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

    /// <summary>The looks by themselves that showed nothing, one after the other.</summary>
    private readonly EmptyLooks _empty = new(limits);
    private int _turns;
    private readonly TroubleBook _troubles = new(limits.NoLookToldAgainAfter, clock);
    private bool _hasAsked;

    /// <summary>Whether the last turn was for nothing that moved.</summary>
    public bool WasByItself { get; private set; }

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

    /// <summary>How many visits were over before this one, which tells one from another.</summary>
    public int Number { get; private set; }

    /// <summary>Whether this visit had no turn yet.</summary>
    public bool IsNew => _turns == 0;

    /// <summary>Whether look after look showed nothing, so the looks by themselves pause.</summary>
    public bool IsPausing => _empty.Pause > TimeSpan.Zero;

    /// <summary>Whether something moved that no turn took yet, beside a look that is due by itself.</summary>
    public bool HasMoved => _moved.Count > 0;

    /// <summary>When the newest of those moved; none when nothing did.</summary>
    public DateTimeOffset? NewestAt => _moved.Count > 0 ? _moved[^1].At : null;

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
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    /// <summary>
    /// Whether the visit goes on with no look due but one that waits by itself, and no failure that has to rest first.
    /// </summary>
    public bool MayLookSooner()
    {
        if (IsOver()) End();
        return !IsNew && _moved.Count == 0 && _rest is null;
    }

    /// <summary>A turn begins now: gives every movement it is told of, none of which the next one hears.</summary>
    public IReadOnlyList<Moved> BeginTurn()
    {
        // With nothing new noticed, the turn is for what the sensors went on noticing.
        IReadOnlyList<Moved> moved = _moved.Count == 0 && _byItself is { } own
            ? [new Moved(own.At, _tookBy)]
            : [.. _moved];
        _turns++;
        WasByItself = _moved.Count == 0;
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

    /// <summary>
    /// The sensors still notice something once a look has ended, so another look is due by itself, and the visit goes
    /// on. After a look that failed, that one and whatever moves wait this long; after any other, the look by itself
    /// waits as long as the settings say, and whatever moves is looked at at once.
    /// </summary>
    /// <param name="at">The time now.</param>
    /// <param name="afterAFailure">How long everything waits; none after a look that went well.</param>
    /// <param name="sawNothing">Whether that look showed nobody and nothing new.</param>
    public void StillNoticed(DateTimeOffset at, TimeSpan? afterAFailure, bool sawNothing = false)
    {
        if (WasByItself && sawNothing && afterAFailure is null) _empty.Note();
        else _empty.Forget();

        var now = clock.GetTimestamp();
        _noticedAt = now;
        // Only the look by itself pauses. Whatever moves goes by the rest alone.
        var pause = _empty.Pause > limits.NextLookAfter ? _empty.Pause : limits.NextLookAfter;
        _byItself = (at, now, afterAFailure ?? pause);
        _rest = afterAFailure is { } rest ? (now, rest) : null;
    }

    /// <summary>Whatever moves next is looked at once this long is over, and nothing is looked at by itself.</summary>
    public void Rest(TimeSpan rest) => _rest = (clock.GetTimestamp(), rest);

    /// <summary>
    /// Quiet is over and the sensors notice something, so a look is due at once, in a new visit when the one before
    /// ended meanwhile. Which of them noticed it nobody kept, so it is every one that can be heard.
    /// </summary>
    public void NoticeAfterQuiet(DateTimeOffset at)
    {
        if (IsOver()) End();
        _tookBy = fitted & ~Lost;
        StillNoticed(at, TimeSpan.Zero);
    }

    /// <summary>The person asked for quiet, so what moved until now is no news any more.</summary>
    public void Hush()
    {
        _moved.Clear();
        _byItself = null;
    }

    /// <summary>The turn's photo shows these people, by its reader's own form.</summary>
    public void NoteSeen(PeopleSeen people)
    {
        // Whoever comes after they left is somebody the person wasn't told of.
        if (people is PeopleSeen.None) _toldOf = PeopleSeen.None;
    }

    /// <summary>
    /// A turn ended well, so the next time nobody can look is news again. Whether the person hears that it sees again.
    /// </summary>
    /// <param name="saw">Whether that turn looked at a photo.</param>
    public bool NoteLooked(bool saw) => _troubles.NoteLooked(saw);

    /// <summary>Whether a photo shows more people than the person was told of, as far as its reader can tell.</summary>
    public bool ShowsMore(PeopleSeen people) => IsAnybody(people) && people > _toldOf;

    /// <summary>The person was told while the photo showed these people.</summary>
    public void NoteTold(PeopleSeen people)
    {
        if (ShowsMore(people)) _toldOf = people;
    }

    /// <summary>A photo came beside a turn, so the camera works.</summary>
    public void NotePhoto() => _troubles.NotePhoto();

    /// <summary>Whether this is one photo that didn't come, of which the person isn't told yet.</summary>
    public bool IsFirstMiss(NoLook why) => _troubles.IsFirstMiss(why);

    /// <summary>What the person is told of why nobody looked, as <see cref="TroubleBook"/> has it.</summary>
    public NoLook? FindTold(NoLook why) => _troubles.FindTold(why);

    /// <summary>
    /// Whether this line, which offers a photo, asks the person if they want to see it: the first of a visit does, and
    /// the next after something that matters.
    /// </summary>
    public bool TryAsk()
    {
        if (_hasAsked) return false;

        _hasAsked = true;
        return true;
    }

    /// <summary>Something happened that matters, so the next offer asks again.</summary>
    public void AskAgain() => _hasAsked = false;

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
        Number++;
        _moved.Clear();
        (_noticedAt, _rest, _byItself, _turns, _takenAt) = (null, null, null, 0, null);
        _troubles.Forget();
        (_toldOf, _hasAsked) = (PeopleSeen.None, false);
    }
}
