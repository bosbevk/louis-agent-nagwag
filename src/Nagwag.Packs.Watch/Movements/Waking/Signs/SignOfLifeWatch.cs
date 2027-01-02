using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Waking.Signs.Ending;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Movements.Waking.Signs;

/// <summary>
/// Says when the person gets a short line that the watching goes on: now and then while the looks find nothing new,
/// and once when the sensors go quiet after a look. It only ever adds a line, and changes nothing of what else is told.
/// </summary>
/// <remarks>
/// The waking's loop runs the looks, and the listening says what the sensors do on a thread of its own, so every change
/// is made under one lock.
/// </remarks>
/// <param name="host">Where a line goes. It never waits.</param>
/// <param name="log">Where each line is written down, by its kind and time.</param>
/// <param name="limits">How far apart the lines are, and how long a visit lasts.</param>
/// <param name="clock">The time.</param>
/// <param name="isQuiet">Whether the person asked for quiet.</param>
internal sealed class SignOfLifeWatch(IAwakeHost host, AwakeLog log, WakeLimits limits, TimeProvider clock,
    Func<bool> isQuiet)
{
    private readonly Lock _gate = new();
    private readonly SilenceWatch _silence = new(log, limits.VisitOverAfter, clock);
    private readonly LastLook _last = new();
    private SensorsNow _sensors;

    /// <summary>What the last look saw, and what the last one saw clearly.</summary>
    private Sight? _latest;
    private Sight? _clear;

    /// <summary>When the person got the last line of the watchman's.</summary>
    private long? _saidAt;

    /// <summary>When the newest photo was taken that the person was told of; none before the first.</summary>
    private DateTimeOffset? _toldOfPhotoAt;

    private bool _isLooking;
    private bool _sawInThisLook;
    private bool _failedInThisLook;
    private bool _saidInThisLook;
    private bool _owesQuiet;

    /// <summary>
    /// Whether the last photo is no news though it doesn't say how it is now: the finder and the reader both saw nobody
    /// while somebody is still missed, or only the reader couldn't tell, right after a photo with nobody.
    /// </summary>
    private bool _isNoNews;

    /// <summary>The visit as code knows it; none where the AI alone looks.</summary>
    private Func<VisitRoom?> FindRoom { get; init; } = () => null;

    /// <summary>Whether somebody may be there whom nobody is sure of.</summary>
    private Func<bool> MayHoldMore { get; init; } = () => false;

    /// <summary>Is told when it is quiet again, which ends the kept event. It may not wait.</summary>
    private Action WhenQuietAgain { get; init; } = () => { };

    /// <summary>The one for a waking with these parts.</summary>
    public static SignOfLifeWatch Of(AwakeParts parts, WakeLimits limits, TimeProvider clock, Func<bool> isQuiet) =>
        new(parts.Host, parts.Log, limits, clock, isQuiet)
        {
            FindRoom = () => parts.Story?.Room,
            WhenQuietAgain = parts.Passed.EndEvent,
            MayHoldMore = () => parts.Story?.Judge?.Maybes.HasOpen is true
        };

    /// <summary>When it may be said that it is quiet again.</summary>
    private QuietWatch QuietAgain => field ??= new QuietWatch(limits.QuietAgainAfter, clock, () =>
    {
        lock (_gate) TellQuietAgain();
    });

    /// <summary>What the sensors say now.</summary>
    public SensorsNow Sensors
    {
        get
        {
            lock (_gate) return _sensors;
        }
    }

    /// <summary>
    /// Whether every sensor is quiet while somebody was there in the last photo, or may have been, and nobody looked
    /// since. One more look then says whether they stayed or went.
    /// </summary>
    public bool OwesALook
    {
        get
        {
            lock (_gate) return _last.MayTry && ((IsSomebodyHeld && !_last.IsDone) || MayHoldMore());
        }
    }

    private bool IsSomebodyHeld => FindRoom() is { } room && room.HoldsSomebody();

    /// <summary>Runs one look, and then says what is due.</summary>
    /// <param name="look">The look.</param>
    public async Task LookAsync(Func<Task> look)
    {
        BeginLook();
        await look();
        EndLook();
    }

    /// <summary>Takes in what the sensors say now.</summary>
    public void Hear(SensorsNow now)
    {
        lock (_gate)
        {
            _sensors = now;
            _last.Hear(now is SensorsNow.Nothing);
            _silence.Hear(now is SensorsNow.Notices && !isQuiet());
            if (!_isLooking) TellQuiet();
            TellQuietAgain();
        }
    }

    /// <summary>The person got a line of the watchman's, so none of these is due for a while.</summary>
    /// <param name="photoAt">When the photo it was about was taken; none when it was about none.</param>
    public void NoteLine(DateTimeOffset? photoAt = null)
    {
        lock (_gate)
        {
            (_saidAt, _saidInThisLook) = (clock.GetTimestamp(), true);
            if (photoAt is { } at && !(at <= _toldOfPhotoAt)) _toldOfPhotoAt = at;
        }

        _silence.NoteLine();
        log.FirstLine.NoteLine(photoAt, clock.GetUtcNow());
    }

    /// <summary>The chat ends, and with it the visit.</summary>
    public void EndVisit() => _silence.End();

    /// <summary>A look ended well.</summary>
    public void NoteLooked(TurnEnd end)
    {
        if (end is not { Seen: { } photo, Reading: not null }) return;

        // A photo that doesn't say when it was taken is as old as its look.
        var photoAt = photo.TakenAt ?? clock.GetUtcNow();
        var seen = new Sight(photoAt, clock.GetTimestamp(), CountIn(end), end.MissesSomebody ? [] : Place(end));
        lock (_gate)
        {
            _isNoNews = seen.People is PeopleSeen.CannotTell && end.IsEmptyToTheFinder && (end.MissesSomebody
                ? end.MostPeople is PeopleSeen.None
                : _latest is { People: PeopleSeen.None });
            (_latest, _sawInThisLook, _owesQuiet, _failedInThisLook) = (seen, true, true, false);
            // Somebody missed for now is in the clear photo before, when that shows more people than this one.
            if (end.MissesSomebody && seen.People is PeopleSeen.One && _clear is { People: PeopleSeen.MoreThanOne })
                return;

            // An unclear photo keeps an earlier somebody, and never an earlier nobody: they may have come since.
            if (seen.People is not PeopleSeen.CannotTell) _clear = seen;
            else if (_clear is { People: PeopleSeen.None }) _clear = null;
        }
    }

    /// <summary>Nobody could say what moved, and the words for that stand alone.</summary>
    /// <param name="why">Why, which says whether it goes on trying.</param>
    /// <param name="isKnown">
    /// Whether the person may hear that it still can't see, which means nothing to them before they heard why.
    /// </param>
    public void NoteFailed(NoLook why, bool isKnown = true)
    {
        lock (_gate)
            (_clear, _owesQuiet, _sawInThisLook, _failedInThisLook) =
                (null, false, false, isKnown && Troubles.IsTriedAgain(why));
    }

    /// <summary>A look begins, which has seen and said nothing yet.</summary>
    private void BeginLook()
    {
        lock (_gate)
        {
            (_isLooking, _sawInThisLook, _failedInThisLook, _saidInThisLook) = (true, false, false, false);
            _last.Begin();
        }
    }

    /// <summary>Says what a look that has ended leaves due.</summary>
    private void EndLook()
    {
        lock (_gate)
        {
            _isLooking = false;
            var isClear = _sawInThisLook && _latest is { People: not PeopleSeen.CannotTell };
            _last.End(isClear);
            if (FindRoom() is { } room)
            {
                QuietAgain.Take(room.HoldsSomebody(), isClear && !MayHoldMore());
                TellQuietAgain();
            }

            TellQuiet();
            if (_sensors is not SensorsNow.Notices || _saidInThisLook || isQuiet()) return;

            // While code follows the visit, that somebody is still there is no news until the sensors go quiet.
            var isNews = !_isNoNews && !(isClear && FindRoom() is not null);
            if (_sawInThisLook && isNews && IsDue(limits.StillLookingEvery))
                Tell(SignKind.StillLooking, _latest!, _latest!.PhotoAt);
            if (_failedInThisLook && IsDue(limits.StillTryingEvery)) TellCannotSee();
        }
    }

    /// <summary>Whether the last line of the watchman's is at least this old.</summary>
    private bool IsDue(TimeSpan every) => _saidAt is not { } said || clock.GetElapsedTime(said) >= every;

    /// <summary>A look that failed has no photo to go by.</summary>
    private void TellCannotSee()
    {
        var now = clock.GetUtcNow();
        Tell(SignKind.StillCannotSee, new Sight(now, clock.GetTimestamp(), PeopleSeen.CannotTell, []), now);
    }

    /// <summary>Says once after a look that every sensor went quiet; in quiet it is dropped for good.</summary>
    private void TellQuiet()
    {
        if (isQuiet()) _owesQuiet = false;
        // Whoever was there is looked for once more, and no older photo says that they still are.
        if (!_owesQuiet || _sensors is not SensorsNow.Nothing || (IsSomebodyHeld && !_last.IsDone)) return;

        _owesQuiet = false;
        // Hours later, as after a sensor was out, an old photo says nothing of now.
        if (_clear is { } seen && clock.GetElapsedTime(seen.At) < limits.VisitOverAfter)
            Tell(SignKind.SensorsQuiet, seen, clock.GetUtcNow());
    }

    /// <summary>
    /// Says once that nobody came back, when that is so for long enough and every sensor is quiet. When the person
    /// asked for quiet it is dropped for good.
    /// </summary>
    private void TellQuietAgain()
    {
        if (!QuietAgain.IsDue || _isLooking || _sensors is not SensorsNow.Nothing) return;

        QuietAgain.End();
        WhenQuietAgain();
        var now = clock.GetUtcNow();
        if (!isQuiet()) Show(SignKind.QuietAgain, new Sight(now, clock.GetTimestamp(), PeopleSeen.None, []), now);
    }

    /// <summary>
    /// Shows one line, and writes down that it was. Where code knows the visit it is only that whoever was told of is
    /// still there, once.
    /// </summary>
    private void Tell(SignKind kind, Sight seen, DateTimeOffset at)
    {
        if (FindRoom() is not { } room || seen.People is PeopleSeen.CannotTell) Show(kind, seen, at);
        // Only a newer photo than the one they were told of says that anybody is still there.
        else if (!(seen.PhotoAt <= _toldOfPhotoAt) && room.TakeStillThere() is { Length: > 0 } words)
        {
            _toldOfPhotoAt = seen.PhotoAt;
            Show(SignKind.StillThere, seen, at, words);
        }
    }

    private void Show(SignKind kind, Sight seen, DateTimeOffset at, string words = "")
    {
        _saidAt = clock.GetTimestamp();
        _silence.NoteLine();
        host.TellSign(new SignOfLife(kind, at, seen.PhotoAt, seen.People, seen.Who) { Words = words });
        log.Write(at, kind);
    }

    /// <summary>
    /// The people in the photo. One that shows nobody, while somebody still counts as there, can't tell.
    /// </summary>
    private static PeopleSeen CountIn(TurnEnd end) =>
        end is { MissesSomebody: true, MostPeople: PeopleSeen.None } ? PeopleSeen.CannotTell : end.MostPeople;

    /// <summary>
    /// Everybody in the photo with their place, only when all of them have a number, or the line would
    /// sound as if there is nobody else.
    /// </summary>
    private static IReadOnlyList<PersonInSight> Place(TurnEnd end)
    {
        var named = new AwakeNews(default, Said: null, Why: null, Sees: end.MostPeople, Names: end.Names);
        if (!named.TellsNames) return [];

        return
        [
            .. end.Names!.Select((person, at) => new PersonInSight(person,
                end.Marks?.All.FirstOrDefault(mark => mark.Mark.PersonAt == at) is { Mark.Area: var area }
                    ? SideOf(area.Left + area.Width / 2)
                    : null) { Landmark = end.Landmarks.ElementAtOrDefault(at) })
        ];
    }

    /// <summary>Which third of the picture this share from its left edge is in.</summary>
    private static FirstPlace SideOf(double middle) => middle switch
    {
        < 1.0 / 3 => FirstPlace.Left,
        > 2.0 / 3 => FirstPlace.Right,
        _ => FirstPlace.Middle
    };

    /// <summary>What one photo showed, when it was taken and when its look ended.</summary>
    private sealed record Sight(DateTimeOffset PhotoAt, long At, PeopleSeen People, IReadOnlyList<PersonInSight> Who);
}
