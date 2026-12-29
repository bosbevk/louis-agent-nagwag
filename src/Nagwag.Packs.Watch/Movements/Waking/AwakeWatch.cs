using System.Threading.Channels;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Movements.Hearing;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Movements.Waking.Offering;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Looks;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Noticing;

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
    private readonly Channel<Notice> _notices = Channel.CreateUnbounded<Notice>(new() { SingleReader = true });
    private readonly CancellationTokenSource _stop = new();
    private readonly TaskCompletionSource _anotherEye = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Task _watching;
    private readonly AwakeTeller _teller;

    /// <summary>How often quiet was asked for or lifted. Odd while it is quiet.</summary>
    private int _quietChanges;

    /// <summary>What the sensors said last, and whether the last look due was one.</summary>
    private volatile SensorsNow _sensors;
    private bool _looked;

    /// <summary>One that waits for movements already.</summary>
    public AwakeWatch(AwakeParts parts, WakeLimits limits, NoticingSensors fitted, TimeProvider clock)
    {
        _parts = parts;
        _limits = limits;
        _clock = clock;
        _visit = new VisitBook(limits, fitted, clock, parts.Lines.ShowHeld);
        _brake = new DayBrake(limits.DayDollars, limits.DayLooks, clock);
        _teller = new AwakeTeller(parts, _visit, limits, clock, () => IsQuiet(Volatile.Read(ref _quietChanges)));
        if (parts.CanLook) parts.Lines.LookAfter();
        // On a thread of its own, so nothing a model or a tool does keeps the listening waiting.
        _watching = Task.Run(() => WatchAsync(_stop.Token), CancellationToken.None);
    }

    /// <summary>Done once another Eye answers than the one the chat opened with. Nothing is woken after that.</summary>
    public Task AnotherEye => _anotherEye.Task;

    /// <summary>Whether it looks after what moves as things are now.</summary>
    public WatchCondition Condition => (_watching.IsCompleted, IsQuiet(Volatile.Read(ref _quietChanges))) switch
    {
        (true, _) => WatchCondition.Off,
        (_, true) => WatchCondition.Quiet,
        _ => WatchCondition.On
    };

    /// <summary>The photos the person was offered.</summary>
    public OfferedPhotos Offered => _parts.Offered;

    /// <inheritdoc />
    public void Hear(Notice notice)
    {
        // Which sensor can't be heard counts in quiet too. A movement then is one the AI is never told of.
        var isMovement = notice is Notice.Movement or Notice.Joined;
        if (!isMovement || !IsQuiet(Volatile.Read(ref _quietChanges))) _notices.Writer.TryWrite(notice);
    }

    /// <inheritdoc />
    public void Hear(PhotoUse use)
    {
        // A photo that opened by itself is the person's news. The AI goes by what the sensors noticed.
    }

    /// <inheritdoc />
    public void HearTheEnd() => _notices.Writer.TryComplete();

    /// <inheritdoc />
    public void HearAnotherEye() => _notices.Writer.TryComplete();

    /// <summary>
    /// While it is quiet no turn begins. One that runs isn't broken off, but nothing of it is told any more.
    /// </summary>
    public void SetQuiet(bool quiet)
    {
        var changes = Volatile.Read(ref _quietChanges);
        if (IsQuiet(changes) != quiet) Interlocked.CompareExchange(ref _quietChanges, changes + 1, changes);
        _parts.Lines.SetQuiet(quiet);
    }

    /// <summary>Ends it, with a turn that runs. One that hangs is left behind once the end had its time.</summary>
    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        await Task.WhenAny(_watching, Task.Delay(_limits.Photo.End));
    }

    /// <summary>Takes in what is noticed, and has a turn whenever one is due.</summary>
    private async Task WatchAsync(CancellationToken stop)
    {
        try
        {
            while (!stop.IsCancellationRequested && !_anotherEye.Task.IsCompleted)
            {
                TakeInNotices();
                if (_visit.UntilDue() is { } wait && wait <= TimeSpan.Zero)
                {
                    _looked = false;
                    await TryLookAsync(stop);
                    LookOn();
                }
                else if (!await WaitForMoreAsync(_visit.UntilDue(), stop))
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

    /// <summary>Waits until something is noticed or this time is over, and says no once nothing more will be.</summary>
    private async Task<bool> WaitForMoreAsync(TimeSpan? longest, CancellationToken stop)
    {
        using var either = CancellationTokenSource.CreateLinkedTokenSource(stop);
        var noticed = _notices.Reader.WaitToReadAsync(either.Token).AsTask();
        if (longest is not { } wait) return await noticed;

        var first = await Task.WhenAny(noticed, Task.Delay(wait, _clock, either.Token));
        var goesOn = first != noticed || await noticed;
        await either.CancelAsync();
        return goesOn;
    }

    /// <summary>Takes in all that was noticed since. In quiet it is noticed, but the AI isn't woken for it.</summary>
    private void TakeInNotices()
    {
        while (_notices.Reader.TryRead(out var notice)) _visit.Hear(notice);
        if (IsQuiet(Volatile.Read(ref _quietChanges))) _visit.Hush();
    }

    /// <summary>Has a turn for what moved. What goes wrong costs that turn alone, and the person hears it.</summary>
    private async Task TryLookAsync(CancellationToken stop)
    {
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

        if (_teller.MayAfford(movementAt, _brake)) await WakeAsync(movementAt, stop);
    }

    /// <summary>Has the AI take its turn within its time, and tells what came of it.</summary>
    private async Task WakeAsync(DateTimeOffset movementAt, CancellationToken stop)
    {
        var quietChanges = Volatile.Read(ref _quietChanges);
        var isNew = _visit.IsNew;
        _parts.Lines.BeginTurn();
        var call = new WakeCall(_visit.BeginTurn(), _visit.Lost, isNew, _parts.CanLook, _teller.Before,
            _teller.LastFailed);
        using var over = new CancellationTokenSource(_limits.TurnTime, _clock);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(stop, over.Token);
        using var asked = new CancellationTokenSource(_limits.TurnTime - WakeLimits.KeptForTheEnd, _clock);
        TurnEnd end;
        var photo = new PhotoAttempt(_parts.Hold, () => quietChanges != Volatile.Read(ref _quietChanges));
        _parts.Turn.Begin(photo, new AskingRoom(_limits.LooksInATurn, asked.Token));
        var first = _teller.TellFirstAsync(movementAt, isNew, photo, stop);
        ModelRefusal? refused = null;
        try
        {
            // A model that takes no notice of the stop is left behind.
            await _parts.Host.WakeAsync(call, either.Token).WaitAsync(either.Token);
        }
        catch (Exception fault)
        {
            stop.ThrowIfCancellationRequested();
            _parts.Log.WriteFault(movementAt, fault);
            refused = _parts.RefusalOf?.Invoke(fault) ?? ModelRefusal.Other;
        }
        finally
        {
            // Before the end, so nothing of this turn that still runs can write in the next one.
            await either.CancelAsync().ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            end = _parts.Turn.End();
            _brake.Note(_parts.Host.LastTurnCost());
            _looked = true;
        }

        // Before the turn's end is told, so the two lines never come the other way round.
        await first;
        _parts.Log.WriteCutFault(movementAt, end.CutFault);
        if (quietChanges == Volatile.Read(ref _quietChanges))
        {
            _teller.TellEnd(movementAt, end, call.Moved, refused);
            return;
        }

        _parts.Log.Write(movementAt, AwakeLogMessage.Quiet);
    }

    /// <summary>Takes in what the sensors say now, which decides whether a look follows the one before.</summary>
    public void Hear(SensorsNow now) => _sensors = now;

    /// <summary>While the sensors notice something, the next look begins as soon as this one has ended.</summary>
    private void LookOn()
    {
        // In quiet what is noted here is dropped again at once, so nothing is looked at.
        if (!_parts.CanLook || _brake.IsReached || _sensors != SensorsNow.Notices) return;

        var failed = !_looked || _teller.LastFailed;
        _visit.StillNoticed(_clock.GetUtcNow(), failed ? _teller.RestAfterAFailure : null);
    }

    /// <summary>Another Eye's movements aren't this chat's.</summary>
    private void EndForAnotherEye()
    {
        _parts.Log.WriteAnotherEye();
        _anotherEye.TrySetResult();
    }

    /// <summary>Whether it is quiet after this many changes.</summary>
    private static bool IsQuiet(int changes) => changes % 2 != 0;
}
