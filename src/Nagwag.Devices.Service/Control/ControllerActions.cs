using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Control;

/// <summary>
/// What the camera's controller does as it enters a state: Boot checks every part, and Recovery starts its clear
/// period. What each finds comes back through the controller's queue, stamped with the state it was made in.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class ControllerActions(
    HealthRegister register,
    ControlQueue queue,
    IOptions<ControllerOptions> options,
    TimeProvider clock)
{
    /// <summary>
    /// The health revision Boot's last check read, so its own announcement of the same readiness isn't heard twice.
    /// </summary>
    public long CheckedRevision { get; private set; }

    /// <summary>Runs the actions of entering this state, under its ticket.</summary>
    public async Task EnterAsync(OperatingState state, StateTicket ticket, CancellationToken cancellationToken)
    {
        if (state == OperatingState.Boot)
            await CheckPartsAsync(ticket, cancellationToken);

        // The clear period runs on its own, so the controller reads its next input at once.
        if (state == OperatingState.Recovery)
            _ = EndClearPeriodAsync(ticket);
    }

    /// <summary>Asks every part how it is, and answers whether the camera may go on to watch.</summary>
    private async Task CheckPartsAsync(StateTicket ticket, CancellationToken cancellationToken)
    {
        var report = await register.RefreshAsync(cancellationToken);
        CheckedRevision = report.Revision;

        // A part that hasn't answered ok isn't ready, so only a camera whose every required part did may watch.
        var input = report.Readiness == Readiness.Ready
            ? StateInput.PartsReady(afterFirstCheck: true)
            : StateInput.RequiredLost(afterFirstCheck: true);
        queue.Write(new ControlInput.Made(input, ticket));
    }

    /// <summary>Says Recovery's clear period has ended, unless Recovery ended first.</summary>
    private async Task EndClearPeriodAsync(StateTicket ticket)
    {
        try
        {
            await Task.Delay(options.Value.ClearPeriod, clock, ticket.Lease);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        queue.Write(new ControlInput.Made(StateInput.ClearPeriodEnded(), ticket));
    }
}
