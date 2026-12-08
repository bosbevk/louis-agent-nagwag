using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Control.Work;

/// <summary>
/// Watching's work: the head rests for a dwell, then pans a step at tilt 0, across the camera's range and back, until
/// the state ends.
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
        var range = camera.Value.Range;
        var step = options.Value.SweepStepDegrees;
        var direction = 1;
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
    private static int NextStop(int degrees, int step, AngleRange range) =>
        Math.Clamp(degrees + step, range.MinDegrees, range.MaxDegrees);
}
