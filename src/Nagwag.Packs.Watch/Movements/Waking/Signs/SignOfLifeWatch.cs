using Nagwag.Packs.Watch.Movements.Waking.Missing;
using Nagwag.Packs.Watch.Messages.AwakeLog;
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
    private SensorsNow _sensors;

    /// <summary>What the last look saw, and what the last one saw clearly.</summary>
    private Sight? _latest;
    private Sight? _clear;

    /// <summary>When the newest look failed, and why; none when it didn't.</summary>
    private (DateTimeOffset At, NoLook Why)? _failure;

    /// <summary>When the person got the last line of the watchman's.</summary>
    private long? _saidAt;

    private bool _isLooking;
    private bool _sawInThisLook;
    private bool _failedInThisLook;
    private bool _saidInThisLook;
    private bool _owesQuiet;

    /// <summary>What the sensors say now.</summary>
    public SensorsNow Sensors
    {
        get
        {
            lock (_gate) return _sensors;
        }
    }

    /// <summary>How the looks went until now.</summary>
    /// <param name="waits">Whether a movement nobody could look at still gets its look.</param>
    public LookingState TellState(bool waits)
    {
        lock (_gate)
        {
            var goesOn = waits || _sensors is SensorsNow.Notices;
            return new LookingState(_latest?.PhotoAt, _failure?.At, _failure?.Why,
                TriesAgain: goesOn && _failure is { } failure && Troubles.IsTriedAgain(failure.Why));
        }
    }

    /// <summary>Runs one look, and then says what is due.</summary>
    /// <param name="look">The look.</param>
    /// <param name="goesOn">Whether another look may follow it now, asked once it has ended.</param>
    public async Task LookAsync(Func<Task> look, Func<bool> goesOn)
    {
        BeginLook();
        await look();
        EndLook(goesOn());
    }

    /// <summary>Takes in what the sensors say now.</summary>
    public void Hear(SensorsNow now)
    {
        lock (_gate)
        {
            _sensors = now;
            _silence.Hear(now is SensorsNow.Notices && !isQuiet());
            if (!_isLooking) TellQuiet();
        }
    }

    /// <summary>The person got a line of the watchman's, so none of these is due for a while.</summary>
    public void NoteLine()
    {
        lock (_gate) (_saidAt, _saidInThisLook) = (clock.GetTimestamp(), true);
        _silence.NoteLine();
    }

    /// <summary>The chat ends, and with it the visit.</summary>
    public void EndVisit() => _silence.End();

    /// <summary>A look ended well.</summary>
    public void NoteLooked(TurnEnd end)
    {
        if (end is not { Seen: { } photo, Reading: not null }) return;

        // A photo that doesn't say when it was taken is as old as its look.
        var photoAt = photo.TakenAt ?? clock.GetUtcNow();
        var seen = new Sight(photoAt, clock.GetTimestamp(), end.MostPeople, Place(end));
        lock (_gate)
        {
            (_latest, _sawInThisLook, _owesQuiet, _failedInThisLook) = (seen, true, true, false);
            _failure = null;
            // An unclear photo keeps an earlier somebody, and never an earlier nobody: they may have come since.
            if (seen.People is not PeopleSeen.CannotTell) _clear = seen;
            else if (_clear is { People: PeopleSeen.None }) _clear = null;
        }
    }

    /// <summary>Nobody could say what moved, and the words for that stand alone.</summary>
    /// <param name="why">Why, which says whether it goes on trying.</param>
    public void NoteFailed(NoLook why)
    {
        lock (_gate)
        {
            (_clear, _owesQuiet, _sawInThisLook, _failedInThisLook) =
                (null, false, false, Troubles.IsTriedAgain(why));
            _failure = (clock.GetUtcNow(), why);
        }
    }

    /// <summary>A look begins, which has seen and said nothing yet.</summary>
    private void BeginLook()
    {
        lock (_gate) (_isLooking, _sawInThisLook, _failedInThisLook, _saidInThisLook) = (true, false, false, false);
    }

    /// <summary>Says what a look that has ended leaves due, and never that it goes on when it doesn't.</summary>
    private void EndLook(bool goesOn)
    {
        lock (_gate)
        {
            _isLooking = false;
            TellQuiet();
            if (!goesOn) return;
            if (_sensors is not SensorsNow.Notices || _saidInThisLook || isQuiet()) return;

            if (_sawInThisLook && IsDue(limits.StillLookingEvery))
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
        if (!_owesQuiet || _sensors is not SensorsNow.Nothing) return;

        _owesQuiet = false;
        // Hours later, as after a sensor was out, an old photo says nothing of now.
        if (_clear is { } seen && clock.GetElapsedTime(seen.At) < limits.VisitOverAfter)
            Tell(SignKind.SensorsQuiet, seen, clock.GetUtcNow());
    }

    /// <summary>Shows one line, and writes down that it was.</summary>
    private void Tell(SignKind kind, Sight seen, DateTimeOffset at)
    {
        _saidAt = clock.GetTimestamp();
        _silence.NoteLine();
        host.TellSign(new SignOfLife(kind, at, seen.PhotoAt, seen.People, seen.Who));
        log.Write(at, kind);
    }

    /// <summary>
    /// Everybody in the photo with the part of it they are in, only when all of them have a number, or the line would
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
                    : null))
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
