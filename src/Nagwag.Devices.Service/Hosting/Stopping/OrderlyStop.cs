using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Messages.Stop;
using Nagwag.Devices.Service.Messages.Stop.Holes;

namespace Nagwag.Devices.Service.Hosting.Stopping;

/// <summary>
/// The device's own stop, run once the host has stopped, whatever stopped it: the lights held dark first, then every
/// part's own stop side by side, then the abandoned attempts waited for, all within one deadline and no longer. It logs
/// what failed, takes every step anyway, and hands its failures back for the run to throw beside the host's own.
/// </summary>
/// <remarks>
/// Bulkhead: each part's stop has a thread of its own and the whole of the time that is left, so a photo that runs on
/// or a driver that hangs takes nothing from the others. One after another, the last would get only what the first
/// left.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class OrderlyStop(
    LightsInhibit inhibit,
    IInfraredLights? lights,
    IReadOnlyList<StoppingDriver> drivers,
    StartupQualification qualification,
    PartCalls calls,
    HealthRegister register,
    IOptions<OrderlyStopOptions> options,
    TimeProvider time,
    ILogger<OrderlyStop> logger)
{
    /// <summary>The parts the lights' stop is for.</summary>
    private static readonly DevicePart[] LightsParts = [DevicePart.InfraredLights];

    /// <summary>
    /// Runs the stop, each failure logged as it comes, and answers what failed, the lights' first whatever failed
    /// first, empty for a clean stop.
    /// </summary>
    public async Task<IReadOnlyList<Exception>> RunAsync()
    {
        using var bound = new CancellationTokenSource(options.Value.Deadline, time);

        // Nothing else begins until the lights are held dark, or have had their time to be.
        var inhibitFailure = await HoldDarkAsync();

        // Lights that qualified are proved dark by their own stop, which also saves the clean off.
        List<Task<Exception?>> stops = [];
        if (lights is IQualifies qualifying && qualification.HasQualified(qualifying))
            stops.Add(StopLightsAsync(lights, bound.Token));

        // A driver with work of its own is stopped whether or not it qualified, since a late or failed start may
        // still have left that work running.
        stops.AddRange(drivers.Select(driver => StopDriverAsync(driver, bound.Token)));
        var stopFailures = await Task.WhenAll(stops);

        var abandonedFailure = await AwaitAbandonedAsync(bound.Token);
        Exception?[] failures = [inhibitFailure, .. stopFailures, abandonedFailure];
        return [.. failures.OfType<Exception>()];
    }

    /// <summary>Holds the lights dark, and answers why it couldn't, if it couldn't.</summary>
    private async Task<Exception?> HoldDarkAsync()
    {
        try
        {
            await inhibit.AssertAsync();
            return null;
        }
        catch (Exception failure)
        {
            var failed = new InhibitFailedHoles(DiagnosticText.From(failure));
            logger.LogError("{Stop}", MessageText.Format(StopMessage.InhibitFailed, failed));
            return failure;
        }
    }

    /// <summary>
    /// The lights' own stop, and why it failed, if it did; one that doesn't finish leaves the marker as it was found.
    /// </summary>
    private async Task<Exception?> StopLightsAsync(IInfraredLights stopping, CancellationToken bound)
    {
        try
        {
            await StopApartAsync(LightsParts, stopping.StopAsync, bound);
            return null;
        }
        catch (Exception failure)
        {
            var failed = new LightsStopFailedHoles(DiagnosticText.From(failure));
            logger.LogWarning("{Stop}", MessageText.Format(StopMessage.LightsStopFailed, failed));
            return failure;
        }
    }

    /// <summary>
    /// A driver's own stop, and why it failed, if it did; one cut off at the bound has its parts marked down as timed
    /// out.
    /// </summary>
    private async Task<Exception?> StopDriverAsync(StoppingDriver stopping, CancellationToken bound)
    {
        try
        {
            await StopApartAsync(stopping.Parts, stopping.Driver.StopAsync, bound);
            return null;
        }
        catch (Exception failure)
        {
            // A stop cut off at the bound, or one that gave up as its token ended there, missed its deadline as any
            // other call can; a failure of the driver's own before it marks nothing down.
            if (failure is OperationCanceledException && bound.IsCancellationRequested)
                foreach (var part in stopping.Parts)
                    register.MarkDown(part, PartReason.DriverTimedOut);

            var failed = new DriverStopFailedHoles(HealthLines.Named(stopping.Parts), DiagnosticText.From(failure));
            logger.LogWarning("{Stop}", MessageText.Format(StopMessage.DriverStopFailed, failed));
            return failure;
        }
    }

    /// <summary>
    /// Waits for the start's abandoned attempts; one still running at the bound is a stop that didn't finish, as the
    /// host counts its own stop's.
    /// </summary>
    private async Task<Exception?> AwaitAbandonedAsync(CancellationToken bound)
    {
        try
        {
            await qualification.AbandonedEndedAsync().WaitAsync(bound);
            return null;
        }
        catch (OperationCanceledException)
        {
            var never = MessageText.Template(StopMessage.AbandonedNeverCompleted);
            logger.LogWarning("{Stop}", never);
            return new TimeoutException(never);
        }
    }

    /// <summary>
    /// One part's stop, begun on a thread of its own and walked away from at the bound whether or not it honours it.
    /// </summary>
    private Task StopApartAsync(IReadOnlyList<DevicePart> parts, Func<CancellationToken, Task> stop,
        CancellationToken bound)
    {
        // The part call has no deadline of its own, so an overdue read of the same parts can't refuse the stop. The
        // thread is asked for with no token, so a stop is begun even when the time is already up.
        var stopping = Task.Run(() => calls.RunAsync(parts, stop, bound), CancellationToken.None);
        return stopping.WaitAsync(bound);
    }
}
