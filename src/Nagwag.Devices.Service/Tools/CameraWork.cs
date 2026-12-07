using System.Diagnostics.CodeAnalysis;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Tools;

/// <summary>
/// Knows what one camera is busy with, a turn or a picture, so it does one job at a time. A job takes the camera
/// before it starts and frees it once it has ended.
/// </summary>
/// <remarks>
/// Balking: a job goes ahead only when the camera is free, and is refused at once otherwise, never queued. A motor
/// must never be told two things at once, a picture taken mid-turn shows neither angle, and a caller that waited in
/// a queue would act on a moment that has passed. Refused, it hears what the camera is doing and asks again. The
/// controller's own job instead waits, Guarded Suspension: its move must happen once the caller's ends, and it takes
/// the camera only while its ticket is current. A short job can win the camera between a free and the controller's
/// next try, so the controller isn't served first.
/// </remarks>
public sealed class CameraWork(CameraStates states)
{
    private CameraJob? _underWay;
    private TaskCompletionSource? _freed;

    /// <summary>Takes the camera for this job with no ticket to check, or says what it is already busy with.</summary>
    public bool TryTake(CameraJob job, [MaybeNullWhen(true)] out CameraBusy busy)
    {
        using var held = states.Hold();
        return TryTakeFree(job, out busy);
    }

    /// <summary>
    /// Takes the camera for this job under the ticket it was let in with, and hands back the call's token joined to
    /// the ticket's lease; or says why not, a state that changed since or the job under way.
    /// </summary>
    public bool TryTake(
        CameraJob job,
        StateTicket ticket,
        CancellationToken callToken,
        [NotNullWhen(true)] out CancellationTokenSource? joined,
        [NotNullWhen(false)] out string? refusal)
    {
        if (!TryTakeUnder(ticket, job, out refusal))
        {
            joined = null;
            return false;
        }

        // Joined once the gate is let go: a state that ended in between has cancelled its lease, so the job then
        // stops as it starts.
        joined = CancellationTokenSource.CreateLinkedTokenSource(callToken, ticket.Lease);
        return true;
    }

    /// <summary>
    /// Takes the camera for the controller's own job under its ticket, waiting while a caller's job runs, and hands
    /// back the token joined to the ticket's lease. A state that changes, or a service that stops, ends the wait as
    /// cancelled, and the camera is then never taken.
    /// </summary>
    public async Task<CancellationTokenSource> TakeWhenFreeAsync(
        CameraJob job, StateTicket ticket, CancellationToken callToken)
    {
        // The wait watches the service's stop as well as the lease, since a lease the service lets go at its end is
        // never cancelled.
        using var waiting = CancellationTokenSource.CreateLinkedTokenSource(callToken, ticket.Lease);
        while (true)
        {
            waiting.Token.ThrowIfCancellationRequested();
            if (TakeOrFindWait(job, ticket) is not { } freed)
                return CancellationTokenSource.CreateLinkedTokenSource(callToken, ticket.Lease);

            await freed.WaitAsync(waiting.Token);
        }
    }

    /// <summary>Frees the camera once its job has ended, however it ended, and wakes whoever waits for it.</summary>
    public void Free()
    {
        TaskCompletionSource? freed;
        using (states.Hold())
        {
            _underWay = null;
            freed = _freed;
            _freed = null;
        }

        // Woken once the gate is let go, so the one who waited takes the gate afresh to try again.
        freed?.TrySetResult();
    }

    /// <summary>
    /// Takes the camera if the ticket is of the state now and the camera is free; else hands back what frees it.
    /// The wait is found under the same gate that frees, so a free can't slip by unseen.
    /// </summary>
    private Task? TakeOrFindWait(CameraJob job, StateTicket ticket)
    {
        using var held = states.Hold();
        if (!held.IsCurrent(ticket))
            throw new OperationCanceledException(ticket.Lease);

        if (_underWay is null)
        {
            _underWay = job;
            return null;
        }

        _freed ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        return _freed.Task;
    }

    /// <summary>
    /// Takes the camera if the ticket is of the state now and the camera is free, both asked with the gate held, so
    /// no change of state can come between them.
    /// </summary>
    private bool TryTakeUnder(StateTicket ticket, CameraJob job, [NotNullWhen(false)] out string? refusal)
    {
        using var held = states.Hold();
        if (!held.IsCurrent(ticket))
        {
            refusal = MessageText.Template(CameraToolMessage.StateChanged);
            return false;
        }

        if (!TryTakeFree(job, out var busy))
        {
            refusal = busy.Refusal();
            return false;
        }

        refusal = null;
        return true;
    }

    /// <summary>Takes the camera if it is free; the gate is already held.</summary>
    private bool TryTakeFree(CameraJob job, [MaybeNullWhen(true)] out CameraBusy busy)
    {
        if (_underWay is { } underWay)
        {
            busy = new CameraBusy(underWay);
            return false;
        }

        _underWay = job;
        busy = null;
        return true;
    }
}
