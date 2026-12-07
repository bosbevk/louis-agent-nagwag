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
/// a queue would act on a moment that has passed. Refused, it hears what the camera is doing and asks again.
/// </remarks>
public sealed class CameraWork(CameraStates states)
{
    private CameraJob? _underWay;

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

    /// <summary>Frees the camera once its job has ended, however it ended.</summary>
    public void Free()
    {
        using var held = states.Hold();
        _underWay = null;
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
