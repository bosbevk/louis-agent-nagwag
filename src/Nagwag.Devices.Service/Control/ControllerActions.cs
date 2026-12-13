using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control.Lights;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Control;

/// <summary>
/// What the camera's controller does as it enters a state: Boot checks every part, Recovery starts its clear period,
/// and Watching and Verification start their lights' work when lights are fitted, each watched by the controller as one
/// of its own tasks. What each finds comes back through the controller's queue, stamped with the state it was made in.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class ControllerActions(
    HealthRegister register,
    ControlQueue queue,
    IOptions<ControllerOptions> options,
    TimeProvider clock,
    ControllerLights? lights)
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
    }

    /// <summary>
    /// Starts this state's one entry task, Recovery's clear period or the lights' work of Watching and Verification,
    /// and hands it back for the controller to watch; any other state starts none. It ends with no failure.
    /// </summary>
    public Task StartEntryTask(OperatingState state, StateTicket ticket, CancellationToken cancellationToken) =>
        (state, lights) switch
        {
            (OperatingState.Recovery, _) => EndClearPeriodAsync(ticket, cancellationToken),
            (OperatingState.Watching or OperatingState.Verification, { } fitted) =>
                fitted.Enter(state, ticket, cancellationToken),
            _ => Task.CompletedTask
        };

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

    /// <summary>Says Recovery's clear period has ended, unless Recovery or the controller ended first.</summary>
    private async Task EndClearPeriodAsync(StateTicket ticket, CancellationToken cancellationToken)
    {
        // Only the state's end or the controller's stop is no failure; anything else the clock throws fails the
        // controller that watches this task.
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(ticket.Lease, cancellationToken);
        try
        {
            await Task.Delay(options.Value.ClearPeriod, clock, ending.Token);
        }
        catch (OperationCanceledException) when (ending.IsCancellationRequested)
        {
            return;
        }

        queue.Write(new ControlInput.Made(StateInput.ClearPeriodEnded(), ticket));
    }
}
