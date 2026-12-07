using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Control.Work;

/// <summary>
/// The controller's one way to turn the head: it takes the camera as a caller's job does, once that job has ended,
/// under its state's ticket, and a fault the head reports marks the head down.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class HeadTurns(ICamera camera, CameraWork work, PartCalls calls)
{
    /// <summary>The part a turn asks.</summary>
    private static readonly DevicePart[] Head = [DevicePart.HeadPosition];

    /// <summary>Where the head faces now.</summary>
    public int Degrees => camera.Degrees;

    /// <summary>
    /// Turns the head to this angle for the state the ticket names. The state ending, or the service stopping, stops
    /// the turn where it reached.
    /// </summary>
    public async Task TurnToAsync(int degrees, StateTicket ticket, CancellationToken stoppingToken)
    {
        using var joined = await work.TakeWhenFreeAsync(CameraJob.TurnTo(degrees), ticket, stoppingToken);
        try
        {
            await calls.RunAsync(Head, token => camera.PanToAsync(degrees, token), joined.Token);
        }
        finally
        {
            work.Free();
        }
    }
}
