using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Control.Work.Failures;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Failures;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Control.Work;

/// <summary>
/// The controller's one way to aim the head, both axes in one call, within the camera's ranges: it takes the camera as
/// a caller's job does, once that job has ended, under its state's ticket, and a fault the head reports marks the
/// head down.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class HeadTurns(ICamera camera, CameraWork work, PartCalls calls, IOptions<CameraOptions> options)
{
    /// <summary>The part a turn asks.</summary>
    private static readonly DevicePart[] Head = [DevicePart.HeadPosition];

    /// <summary>Where the head last stopped.</summary>
    public AimAngles Aim => camera.Aim;

    /// <summary>The ranges a turn is held to: the settings' own, kept within what the head can turn.</summary>
    public AimReach Ranges => options.Value.Within(camera.Reach);

    /// <summary>
    /// Aims the head at both angles for the state the ticket names, within the aim's deadline. The state ending, or
    /// the service stopping, stops the move where it reached; a driver that fails without naming a part fails it as
    /// the head's turn, and a turn past its deadline marks the head down, as a fault it reports does.
    /// </summary>
    public async Task AimAtAsync(AimAngles aim, StateTicket ticket, CancellationToken stoppingToken)
    {
        // The device holds its ranges on both axes whoever asks, its own controller too: past either the camera is
        // neither taken nor asked, and the turn fails as the controller's own work.
        if (!Ranges.Allows(aim))
            throw new ArgumentOutOfRangeException(nameof(aim), aim, null);

        // The turn holds the camera until the driver's call ends, its deadline at most, past which the head is marked
        // down, as a caller's move does.
        using var joined = await work.TakeWhenFreeAsync(CameraJob.AimAt(aim), ticket, stoppingToken);
        try
        {
            await calls.RunAsync(Head, token => camera.AimAtAsync(aim, token), options.Value.AimDeadline,
                CallerRelease.WhenTheCallEnds, joined.Token);
        }
        // Only the driver's call is wrapped, so its failure is known as the head's wherever it is read.
        catch (Exception failure) when (IsTheDriversOwn(failure, joined.Token))
        {
            throw new HeadTurnFailedException(failure);
        }
        finally
        {
            work.Free();
        }
    }

    /// <summary>
    /// Whether the driver failed of its own accord: not a part's fault or a missed deadline, which its call has
    /// already marked down, and not a cancellation the state's end or the service's stop asked for.
    /// </summary>
    private static bool IsTheDriversOwn(Exception failure, CancellationToken token) => failure switch
    {
        PartFailedException => false,
        DriverTimedOutException => false,
        OperationCanceledException when token.IsCancellationRequested => false,
        _ => true
    };
}
