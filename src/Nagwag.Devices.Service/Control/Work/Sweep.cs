using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Control.Work;

/// <summary>
/// Watching's work: a head left away from home is first aimed home in one call, then it rests for a dwell and pans a
/// step at tilt 0, across the camera's range and back, until the state ends.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class Sweep(
    HeadTurns head,
    IOptions<CameraOptions> camera,
    IOptions<ControllerOptions> options,
    TimeProvider clock)
{
    /// <summary>Sweeps for the state the ticket names, until the token ends it.</summary>
    public async Task RunAsync(StateTicket ticket, CancellationToken cancellationToken)
    {
        var range = camera.Value.Pan.ToRange();
        var step = options.Value.SweepStepDegrees;
        var direction = 1;

        // A caller, a stopped move or a fault may have left the head anywhere, so the sweep starts from home, both
        // axes in one aim; a retry after a failure comes back here and aims home again before any step.
        if (head.Aim != AimAngles.Home)
            await head.AimAtAsync(AimAngles.Home, ticket, cancellationToken);

        while (!cancellationToken.IsCancellationRequested)
        {
            await Task.Delay(options.Value.SweepDwell, clock, cancellationToken);

            // At an end of the range the next step would go nowhere, so the sweep turns back.
            var pan = head.Aim.PanDegrees;
            var next = NextStop(pan, direction * step, range);
            if (next == pan)
            {
                direction = -direction;
                next = NextStop(pan, direction * step, range);
            }

            var stop = AimAngles.Home with { PanDegrees = next };
            await head.AimAtAsync(stop, ticket, cancellationToken);
        }
    }

    /// <summary>One step on from where the head faces, kept within the range.</summary>
    private static int NextStop(int degrees, int step, AngleRange range) => range.Nearest(degrees + step);
}
