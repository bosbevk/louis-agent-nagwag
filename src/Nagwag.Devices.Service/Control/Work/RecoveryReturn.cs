using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Control.Work;

/// <summary>
/// Recovery's work: the head holds its view for the observe time, in case whoever left comes back, then turns back to
/// straight ahead, where the sweep starts again.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class RecoveryReturn(HeadTurns head, IOptions<ControllerOptions> options, TimeProvider clock)
{
    /// <summary>The angle the camera was calibrated to face straight ahead.</summary>
    private const int StraightAhead = 0;

    /// <summary>Holds the view, then turns back, for the state the ticket names, unless the token ends it.</summary>
    public async Task RunAsync(StateTicket ticket, CancellationToken cancellationToken)
    {
        await Task.Delay(options.Value.RecoveryObserveTime, clock, cancellationToken);
        await head.TurnToAsync(StraightAhead, ticket, cancellationToken);
    }
}
