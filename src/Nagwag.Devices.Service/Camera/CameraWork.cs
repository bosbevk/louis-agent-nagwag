using System.Diagnostics.CodeAnalysis;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Camera.Borrowing;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Camera;

/// <summary>
/// Knows what one camera is busy with, a turn, a picture or the scene read, so it does one job at a time. A job
/// takes the camera before it starts and frees it once it has ended.
/// </summary>
/// <remarks>
/// Balking: a caller's job goes ahead only when the camera is free, and is refused at once otherwise, since one that
/// waited in a queue would act on a moment that has passed. The controller's own job and a failed camera's trial wait
/// instead, Guarded Suspension: each must happen once the caller's ends. A photo with settings of its own only borrows
/// the camera, Preemption: any of those, and an ordinary picture, calls it off and waits for its end. A short job can
/// win the camera between a free and their next try, so none is served first.
/// </remarks>
public sealed class CameraWork(CameraStates states, TimeProvider clock)
{
    // Whoever waits for the camera now, each by an object of its own.
    private readonly HashSet<object> _waiting = [];
    private CameraJob? _underWay;
    private BorrowedCamera? _borrowed;
    private TaskCompletionSource? _freed;

    // Since when, and for how long, nobody borrows the camera, on the steady clock, which no change of the time moves.
    private (long Since, TimeSpan Time)? _kept;

    /// <summary>The longest an ordinary picture waits for a borrowed camera to come back.</summary>
    public static TimeSpan LongestWaitForABorrowed { get; } = TimeSpan.FromSeconds(3);

    /// <summary>
    /// How long nobody borrows the camera, past the moment an ordinary picture was told to come back at. A program asks
    /// a busy camera again after a second, and the rest is for its way here.
    /// </summary>
    public static TimeSpan TimeToComeBack { get; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Takes the camera for this job under the ticket it was let in with, and hands back the call's token joined to
    /// the ticket's lease; or says why not, a state that changed since or the job under way.
    /// </summary>
    public bool TryTake(
        CameraJob job,
        StateTicket ticket,
        CancellationToken callToken,
        [NotNullWhen(true)] out CancellationTokenSource? joined,
        [NotNullWhen(false)] out Refusal? refusal)
    {
        refusal = TakeOrFindWhyNot(ticket, job);

        // Joined once the gate is let go: a state that ended in between has cancelled its lease, so the job then
        // stops as it starts.
        joined = refusal is null ? CancellationTokenSource.CreateLinkedTokenSource(callToken, ticket.Lease) : null;
        return refusal is null;
    }

    /// <summary>
    /// Takes the camera for an ordinary picture and answers nothing, or says why not. A borrowed camera is called back
    /// and waited for, 3 seconds at most; a call or a state that ends meanwhile ends the wait as cancelled.
    /// </summary>
    public async Task<Refusal?> TakeForPictureAsync(StateTicket ticket, CancellationToken callToken)
    {
        if (IsStale(ticket)) return Stale();

        using var waiting = CancellationTokenSource.CreateLinkedTokenSource(callToken, ticket.Lease);
        var since = clock.GetTimestamp();
        var me = new object();
        try
        {
            while (TakeOrFindWhatIsInTheWay(me, CameraJob.Capture, ticket) is { } inTheWay)
            {
                // Anything but a borrowed photo is never waited for, one that won the camera just now neither.
                var left = LongestWaitForABorrowed - clock.GetElapsedTime(since);
                if (inTheWay.Borrowed is null || left <= TimeSpan.Zero) return TurnAway(inTheWay.Job);

                inTheWay.Borrowed.CallOff();

                // Looked at again however the wait ended, since the camera may come free just as the time is up.
                await inTheWay.Freed.WaitAsync(left, clock, waiting.Token)
                    .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                waiting.Token.ThrowIfCancellationRequested();
            }

            return null;
        }
        finally
        {
            StopWaiting(me);
        }
    }

    /// <summary>
    /// Takes the camera for the controller's own job or a failed camera's trial, under its ticket, waiting while
    /// another job runs, a borrowed photo called off, and hands back the token joined to the ticket's lease. A state
    /// that changes, or a service that stops, ends the wait as cancelled, and the camera is then never taken.
    /// </summary>
    public async Task<CancellationTokenSource> TakeWhenFreeAsync(
        CameraJob job, StateTicket ticket, CancellationToken callToken)
    {
        // The wait watches the service's stop as well as the lease, since a lease the service lets go at its end is
        // never cancelled.
        using var waiting = CancellationTokenSource.CreateLinkedTokenSource(callToken, ticket.Lease);
        var me = new object();
        try
        {
            while (true)
            {
                waiting.Token.ThrowIfCancellationRequested();
                if (TakeOrFindWhatIsInTheWay(me, job, ticket) is not { } inTheWay)
                    return CancellationTokenSource.CreateLinkedTokenSource(callToken, ticket.Lease);

                inTheWay.Borrowed?.CallOff();
                await inTheWay.Freed.WaitAsync(waiting.Token);
            }
        }
        finally
        {
            StopWaiting(me);
        }
    }

    /// <summary>
    /// Lends the free camera for one photo with settings of its own, or says why not: a state that changed since,
    /// somebody who waits for the camera or was told to come back, or the job under way. It is given back with
    /// <see cref="Free"/>.
    /// </summary>
    public bool TryBorrow(
        StateTicket ticket,
        CancellationToken callToken,
        [NotNullWhen(true)] out BorrowedCamera? borrowed,
        [NotNullWhen(false)] out Refusal? refusal)
    {
        borrowed = null;
        using var held = states.Hold();

        // Whoever waits, or was told to come back, is asked for before the job under way, and in the moment the camera
        // is free too.
        var isSomebodyFirst = _waiting.Count > 0 || FindKeptLeft() > TimeSpan.Zero;
        refusal = (held.IsCurrent(ticket), isSomebodyFirst, _underWay) switch
        {
            (false, _, _) => Stale(),
            (_, true, _) => new Refusal(MessageText.Template(CameraToolMessage.JobWaiting), ToolRefusal.CameraBusy),
            (_, _, { } underWay) => BusyWith(underWay),
            _ => null
        };
        if (refusal is not null) return false;

        borrowed = new BorrowedCamera(callToken, ticket.Lease);
        (_underWay, _borrowed) = (CameraJob.Capture, borrowed);
        return true;
    }

    /// <summary>
    /// Has nobody borrow the camera until the ordinary picture that has it now, and was told to come back after this
    /// long, had time to. It does nothing for a borrowed one, and ends by itself.
    /// </summary>
    public void KeepForReturnAfter(TimeSpan told)
    {
        using var held = states.Hold();
        if (_borrowed is null) KeepUntilAfter(told);
    }

    /// <summary>Frees the camera once its job has ended, however it ended, and wakes whoever waits for it.</summary>
    public void Free()
    {
        TaskCompletionSource? freed;
        using (states.Hold())
        {
            freed = _freed;
            (_underWay, _borrowed, _freed) = (null, null, null);
        }

        // Woken once the gate is let go, so the one who waited takes the gate afresh to try again.
        freed?.TrySetResult();
    }

    /// <summary>
    /// Takes the camera if the ticket is of the state now and the camera is free; else hands back what is in the way,
    /// and counts this one as waiting until it takes the camera or stops. A free can't slip by unseen, since the wait
    /// is found under the same gate that frees.
    /// </summary>
    private InTheWay? TakeOrFindWhatIsInTheWay(object waiter, CameraJob job, StateTicket ticket)
    {
        using var held = states.Hold();
        if (!held.IsCurrent(ticket))
            throw new OperationCanceledException(ticket.Lease);

        if (_underWay is { } underWay)
        {
            _waiting.Add(waiter);
            _freed ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            return new InTheWay(underWay, _borrowed, _freed.Task);
        }

        _waiting.Remove(waiter);
        _underWay = job;
        return null;
    }

    /// <summary>
    /// The refusal of an ordinary picture behind the job under way. Whatever that job is, nobody borrows the camera
    /// until the picture could come back, which is said before it stops counting as waiting.
    /// </summary>
    private Refusal TurnAway(CameraJob underWay)
    {
        using var held = states.Hold();
        KeepUntilAfter(TimeSpan.Zero);
        return BusyWith(underWay);
    }

    /// <summary>
    /// Keeps the camera from borrowers until somebody told to come back after this long had time to, and never for
    /// shorter than somebody before was promised. The gate is already held.
    /// </summary>
    private void KeepUntilAfter(TimeSpan told)
    {
        var time = told + TimeToComeBack;
        if (time > FindKeptLeft()) _kept = (clock.GetTimestamp(), time);
    }

    /// <summary>
    /// How long the camera is still kept from borrowers, and zero or less when it isn't. The gate is already held.
    /// </summary>
    private TimeSpan FindKeptLeft() =>
        _kept is { } kept ? kept.Time - clock.GetElapsedTime(kept.Since) : TimeSpan.Zero;

    /// <summary>Counts this one as waiting no more, whether it took the camera, gave up or left.</summary>
    private void StopWaiting(object waiter)
    {
        using var held = states.Hold();
        _waiting.Remove(waiter);
    }

    /// <summary>
    /// Takes the camera if the ticket is of the state now and the camera is free, both asked with the gate held, so
    /// no change of state can come between them; else says why not.
    /// </summary>
    private Refusal? TakeOrFindWhyNot(StateTicket ticket, CameraJob job)
    {
        using var held = states.Hold();
        if (!held.IsCurrent(ticket)) return Stale();
        if (_underWay is { } underWay) return BusyWith(underWay);

        _underWay = job;
        return null;
    }

    /// <summary>Whether the state has changed since this ticket was given.</summary>
    private bool IsStale(StateTicket ticket)
    {
        using var held = states.Hold();
        return !held.IsCurrent(ticket);
    }

    /// <summary>The refusal of a ticket from a state that has ended.</summary>
    private static Refusal Stale() =>
        new(MessageText.Template(CameraToolMessage.StateChanged), ToolRefusal.StateChanged);

    /// <summary>The refusal behind the job under way.</summary>
    private static Refusal BusyWith(CameraJob underWay) =>
        new(new CameraBusy(underWay).Refusal(), ToolRefusal.CameraBusy);

    /// <summary>
    /// Why the camera wasn't taken, in the words the caller reads, with its code when a program may act on it.
    /// </summary>
    public sealed record Refusal(string Words, ToolRefusal? Code);

    /// <summary>The job that has the camera, who borrowed it if anybody did, and what ends once it is free.</summary>
    private sealed record InTheWay(CameraJob Job, BorrowedCamera? Borrowed, Task Freed);
}
