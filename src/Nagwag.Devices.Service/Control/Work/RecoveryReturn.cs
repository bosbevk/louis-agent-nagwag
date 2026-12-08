using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Control.Work;

/// <summary>
/// Recovery's work: the head holds its view for the observe time, in case whoever left comes back, then aims back home,
/// pan and tilt at 0 in one call, where the sweep starts again.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class RecoveryReturn(HeadTurns head, IOptions<ControllerOptions> options, TimeProvider clock)
{
    /// <summary>Holds the view, then turns back, for the state the ticket names, unless the token ends it.</summary>
    public async Task RunAsync(StateTicket ticket, CancellationToken cancellationToken)
    {
        await Task.Delay(options.Value.RecoveryObserveTime, clock, cancellationToken);
        await head.AimAtAsync(AimAngles.Home, ticket, cancellationToken);
    }
}
