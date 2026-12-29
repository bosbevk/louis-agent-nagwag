using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Movements.Hearing;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Story;
using Nagwag.Packs.Watch.Movements.Waking.Following;
using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Movements.Waking.Missing;
using Nagwag.Packs.Watch.Movements.Waking.Offering;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Looks;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.State;

namespace Nagwag.Packs.Watch.Movements.Waking;

/// <summary>
/// Wakes the AI for what the sensors notice, one turn at a time, and tells the person what it says or why nobody could
/// look. When a turn may come, and what it may use, is decided here in code; what it does in one, the AI decides.
/// </summary>
/// <remarks>
/// Producer and consumer, as the photos by themselves are: whoever hears a movement only leaves word here, so the
/// person has the sensor's own line before any of this begins.
/// </remarks>
internal sealed class AwakeWatch : IEventHearer, IAsyncDisposable
{
    private readonly AwakeParts _parts;
    private readonly WakeLimits _limits;
    private readonly TimeProvider _clock;
    private readonly VisitBook _visit;
    private readonly DayBrake _brake;
    private readonly HeardNotices _notices;
    private readonly CancellationTokenSource _stop = new();
    private readonly TaskCompletionSource _anotherEye = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Task _watching;
    private readonly AwakeTeller _teller;
    private readonly VisitFollower _follower;

    private readonly Quietness _quiet = new();

    /// <summary>Whether the last look due was one.</summary>
    private bool _looked;

    /// <summary>One that waits for movements already.</summary>
    public AwakeWatch(AwakeParts parts, WakeLimits limits, NoticingSensors fitted, TimeProvider clock)
    {
        _parts = parts;
        _limits = limits;
        _clock = clock;
        _notices = new HeardNotices(clock);
        _visit = new VisitBook(limits, fitted, clock, parts.Lines.ShowHeld);
        _brake = new DayBrake(limits.DayDollars, limits.DayLooks, limits.TurnDollars, clock);
        _teller = new AwakeTeller(parts, _visit, limits, clock, () => _quiet.IsNow);
        _follower = new VisitFollower(parts, _teller, _visit, limits, clock);
        if (parts.CanLook) parts.Lines.LookAfter();
        // On a thread of its own, so nothing a model or a tool does keeps the listening waiting.
        _watching = Task.Run(() => WatchAsync(_stop.Token), CancellationToken.None);
    }

    /// <summary>Done once another Eye answers than the one the chat opened with. Nothing is woken after that.</summary>
    public Task AnotherEye => _anotherEye.Task;

    /// <summary>Whether it looks after what moves as things are now.</summary>
    public WatchCondition Condition => (_watching.IsCompleted, _quiet.IsNow) switch
    {
        (true, _) => WatchCondition.Off,
        (_, true) => WatchCondition.Quiet,
        _ => WatchCondition.On
    };

    /// <summary>How the looks went until now. The chat reads it while the loop goes on.</summary>
    public LookingState Looking => _teller.Signs.TellState(_visit.Missed.IsWaiting);

    /// <summary>The photos the person was offered.</summary>
    public OfferedPhotos Offered => _parts.Offered;

    /// <inheritdoc />
    public void Hear(Notice notice)
    {
        // Which sensor can't be heard counts in quiet too. A movement then is one the AI is never told of.
        if (notice is not (Notice.Movement or Notice.Joined) || !_quiet.IsNow) _notices.Add(notice);
    }

    /// <inheritdoc />
    /// <remarks>A photo that opened by itself is the person's news. The AI goes by the sensors.</remarks>
    public void Hear(PhotoUse use) { }

    /// <inheritdoc />
    public void HearTheEnd() => _notices.Complete();

    /// <inheritdoc />
    public void HearAnotherEye() => _notices.Complete();

    /// <summary>
    /// While it is quiet no turn begins. One that runs is broken off, and nothing of it is told any more. Once quiet
    /// ends, whoever stays is looked at.
    /// </summary>
    public void SetQuiet(bool quiet)
    {
        var ends = _quiet.IsNow && !quiet;
        _quiet.Set(quiet);
        _parts.Lines.SetQuiet(quiet);
        if (ends) _notices.AddQuietOver();
    }

    /// <summary>Ends it, with a turn that runs. One that hangs is left behind once the end had its time.</summary>
    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        await Task.WhenAny(_watching, Task.Delay(_limits.Photo.End));
        _teller.Signs.EndVisit();
    }

    /// <summary>Takes in what is noticed, and has a turn whenever one is due.</summary>
    private async Task WatchAsync(CancellationToken stop)
    {
        try
        {
            while (!stop.IsCancellationRequested && !_anotherEye.Task.IsCompleted)
            {
                TakeInNotices();
                await UnheardMovement.FindAsync(_parts, _visit, _clock, stop);
                if (_visit.UntilDue() is { } wait && wait <= TimeSpan.Zero)
                {
                    _looked = false;
                    await _teller.Signs.LookAsync(() => TryLookAsync(stop), () => !_brake.IsReached);
                    LookOn();
                }
                else if (!await _notices.WaitForMoreAsync(_visit.UntilDue(), stop))
                    return;
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            // It was let go, which is how it ends.
        }
        finally
        {
            // Whatever ended it, nobody looks from now on.
            _parts.Lines.GiveUp();
        }
    }

    /// <summary>Takes in all that was noticed since. In quiet it is noticed, but the AI isn't woken for it.</summary>
    private void TakeInNotices()
    {
        _notices.TakeAll(_visit.Hear, () => _visit.EndQuiet(_clock.GetUtcNow(), SeesSomebodyStay));
        if (_quiet.IsNow) _visit.Hush();
    }

    /// <summary>Has a turn for what moved. What goes wrong costs that turn alone, and the person hears it.</summary>
    private async Task TryLookAsync(CancellationToken stop)
    {
        if (_teller.Money.StillWaitsForRoom(_brake)) return;

        var movementAt = _visit.FirstAt;
        try
        {
            await LookAsync(movementAt, stop);
        }
        catch (Exception fault)
        {
            stop.ThrowIfCancellationRequested();
            _parts.Log.WriteFault(movementAt, fault);
            _teller.TellSkipped(movementAt, NoLook.AiFailed);
        }
    }

    /// <summary>Has a turn once nothing stands in its way, or tells the person what does.</summary>
    private async Task LookAsync(DateTimeOffset movementAt, CancellationToken stop)
    {
        // Known before anything is paid for: a photo that can't come is told by code, and wakes nobody.
        if (_parts.CanLook && (await _parts.Hold.LookAsync(stop)).Hold is { } hold)
        {
            if (hold is PhotoHold.AnotherEye) EndForAnotherEye();
            else _teller.TellSkipped(movementAt, Troubles.NoLookFor(hold));
            return;
        }

        if (!await _parts.WaitForRoomAsync(_limits.WaitForPerson, stop))
        {
            _teller.TellSkipped(movementAt, NoLook.PersonBusy);
            return;
        }

        // What moved during the waits belongs to this turn too, and quiet may have come in them.
        TakeInNotices();
        if (_visit.UntilDue() is not { } due || due > TimeSpan.Zero) return;
        // With nothing to look with, one turn a visit says so, and another would say no more.
        if (!_parts.CanLook && !_visit.IsNew)
        {
            _visit.Skip();
            return;
        }

        if (_teller.Money.MayAfford(movementAt, _brake)) await WakeAsync(movementAt, stop);
    }

    /// <summary>Has the AI take its turn within its time, and tells what came of it.</summary>
    private async Task WakeAsync(DateTimeOffset movementAt, CancellationToken stop)
    {
        var (quietChanges, isNew) = (_quiet.Changes, _visit.IsNew);
        _parts.BeginTurn(isNew);
        var call = new WakeCall(_visit.BeginTurn(), _visit.Lost, isNew, _parts.CanLook, _teller.Before,
            _teller.LastFailed);
        using var over = new CancellationTokenSource(_limits.TurnTime, _clock);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(stop, over.Token);
        using var asked = new CancellationTokenSource(_limits.TurnTime - WakeLimits.KeptForTheEnd, _clock);
        using var hush = _quiet.Hushed.Register(() => { asked.Cancel(); either.Cancel(); });
        TurnEnd end;
        var photo = new PhotoAttempt(_parts.Hold, () => quietChanges != _quiet.Changes);
        var marks = new LateMarks(_parts, movementAt, _quiet.Hushed, stop);
        _parts.Turn.Begin(photo, new AskingRoom(_limits.LooksInATurn, asked.Token), marks.NoteRead);
        using var word = new FirstWord(_quiet.Hushed, stop);
        // Before the first word, whose request counts for the turn as well.
        var cost = _parts.Host.BeginTurn();
        var first = _teller.TellFirstAsync(movementAt, isNew, photo, marks, word);
        ModelRefusal? refused = null;
        try
        {
            await _follower.FollowAsync(movementAt, call, word, either.Token);
        }
        catch (Exception fault)
        {
            stop.ThrowIfCancellationRequested();
            // A turn that quiet broke off is no fault of anybody's.
            if (quietChanges == _quiet.Changes) _parts.Log.WriteFault(movementAt, fault);
            refused = _parts.FindRefusal(fault);
        }
        finally
        {
            // Before the end, so nothing of this turn that still runs can write in the next one.
            await either.CancelAsync().ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            end = _parts.Turn.End();
            _brake.Note(cost, Task.WhenAll(_follower.Running, first));
            _looked = true;
        }

        // Before the turn's end is told, so the two lines never come the other way round.
        await word.EndAsync(first, end.TellsOfItsPhoto || _follower.HasDue);
        stop.ThrowIfCancellationRequested();
        _parts.Log.WritePhoto(movementAt, end);
        if (quietChanges == _quiet.Changes) _follower.TellEnd(movementAt, end, call.Moved, refused);
        else _parts.Log.Write(movementAt, AwakeLogMessage.Quiet);
    }

    /// <summary>Takes in what the sensors say now, which decides whether a look follows the one before.</summary>
    public void Hear(SensorsNow now) => _teller.Signs.Hear(now);

    /// <summary>Whether the sensors notice something now that it can look at.</summary>
    private bool SeesSomebodyStay => _parts.CanLook && _teller.Signs.Sensors == SensorsNow.Notices;

    /// <summary>
    /// While the sensors notice something, the next look begins as soon as this one has ended, or once the day has
    /// room for it. A movement the Eye was away for keeps its look, whatever the sensors say by now.
    /// </summary>
    private void LookOn()
    {
        var failed = !_looked || _teller.LastFailed;
        _visit.NoteLast(failed);
        // In quiet what is noted here is dropped again at once, so nothing is looked at.
        if (SeesSomebodyStay) _teller.Money.LookOn(_clock.GetUtcNow(), _brake, failed);
        else if (_visit.Missed.IsWaiting)
            _teller.Money.LookForMissed(_clock.GetUtcNow(), _brake, _teller.Signs.Sensors is SensorsNow.Out);
    }

    /// <summary>Another Eye's movements aren't this chat's.</summary>
    private void EndForAnotherEye()
    {
        _parts.Log.WriteAnotherEye();
        _anotherEye.TrySetResult();
    }
}
