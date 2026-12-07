using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Control.Presence;

/// <summary>
/// Reads the radar and the heat sensor every sample period, and queues what their readings say changed, stamped with
/// the state the reading was taken in.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class PresenceSampler(
    IPresenceSensor presence,
    PartCalls calls,
    CameraStates states,
    ControlQueue queue,
    IOptions<ControllerOptions> options,
    TimeProvider clock)
{
    /// <summary>The parts a reading asks.</summary>
    private static readonly DevicePart[] Sensors = [DevicePart.Radar, DevicePart.HeatSensor];

    /// <summary>Samples until it is stopped.</summary>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var edges = new PresenceEdges(options.Value);
        using var timer = new PeriodicTimer(options.Value.PresenceSamplePeriod, clock);
        while (await timer.WaitForNextTickAsync(cancellationToken))
        {
            // The ticket is read before the sensors, so what the reading says is stamped with the state it was taken
            // in.
            var ticket = states.Ticket;
            PresenceReading reading;
            try
            {
                reading = await calls.RunAsync(Sensors, presence.ReadAsync, cancellationToken);
            }
            catch (PartFailedException)
            {
                // The part is marked down already, and its health speaks for it; the next sample asks again.
                continue;
            }

            foreach (var change in edges.Observe(ticket, clock.GetUtcNow(), reading))
                queue.Write(new ControlInput.Sensed(change, ticket));
        }
    }
}
