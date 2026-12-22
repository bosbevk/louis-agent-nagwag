using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Failures;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.Messages.Control.Holes.Lights;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Control.Lights;

/// <summary>
/// The controller's one way to read the scene's light: it takes the camera as its own turns do, once a caller's job
/// has ended, and keeps it until the read ends or misses the capture's deadline, however long whoever asked waits.
/// </summary>
/// <remarks>
/// A watched continuation, as the start's qualification keeps an abandoned attempt: the read itself, never the
/// decision that waits on it, frees the camera and reports how it ended, once. So a camera that hangs past its state
/// never holds back the controller, and a read still running past its deadline keeps the module from every other call
/// with a deadline.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class SceneReads(
    ICamera camera,
    CameraWork work,
    PartCalls calls,
    IOptions<CameraOptions> options,
    ILogger<SceneReads> logger)
{
    /// <summary>The part a read asks, as a need the register can say is met.</summary>
    public static CapabilityRule Needs { get; } = new([DevicePart.CameraModule]);

    /// <summary>The part a read asks, read from its need.</summary>
    private static IReadOnlyList<DevicePart> Module => Needs.AnyOf;

    /// <summary>
    /// Reads how lit the scene is for the state the ticket names, waiting for the answer until the wait's token says
    /// stop. Only the wait is cut short: the read alone, ended or past its deadline, frees the camera and reports how
    /// it ended.
    /// </summary>
    public async Task<SceneLight> ReadAsync(
        StateTicket ticket, CancellationToken waitToken, CancellationToken stoppingToken)
    {
        var joined = await work.TakeWhenFreeAsync(CameraJob.ReadScene, ticket, stoppingToken);
        var deadline = options.Value.CaptureDeadline;
        var reading = calls.RunAsync(Module, camera.ReadSceneLightAsync, deadline, CallerRelease.WhenTheCallEnds,
            joined.Token);

        // The read's own end sees its failure, frees the camera and reports, so a wait cut short leaves all three to
        // it and no faulted task is left with nobody to see it.
        _ = reading.ContinueWith(done => End(done, joined, ticket), CancellationToken.None,
            TaskContinuationOptions.None, TaskScheduler.Default);
        return await reading.WaitAsync(waitToken);
    }

    /// <summary>
    /// Says how the read failed, if it did, and then frees the camera: a module's fault, or a read past its deadline,
    /// was already marked down by its call, and a cancellation is no failure.
    /// </summary>
    private void End(Task<SceneLight> done, CancellationTokenSource joined, StateTicket ticket)
    {
        try
        {
            Report(done.Exception?.InnerException, joined.IsCancellationRequested, ticket.State);
        }
        finally
        {
            // Freed whatever the report does, a logger that throws too, so the camera is never left busy for good.
            joined.Dispose();
            work.Free();
        }
    }

    /// <summary>Writes one warning for a read that failed with no part at fault, and nothing otherwise.</summary>
    private void Report(Exception? failure, bool cancelled, OperatingState state)
    {
        if (failure is null or PartFailedException or DriverTimedOutException ||
            (failure is OperationCanceledException && cancelled))
            return;

        var failed = new LightsWorkFailedHoles(state, DiagnosticText.From(failure));
        logger.LogWarning("{Failed}", MessageText.Format(ControllerMessage.LightsWorkFailed, failed));
    }
}
