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
/// The device's own stop, run once the host has stopped, whatever stopped it: the lights held dark first, then the
/// stop of lights that qualified in this start, which leaves them proved dark and saves the clean off, then the stop
/// of every driver with work of its own, then the abandoned attempts waited for, all within one deadline and no
/// longer. It logs what failed, takes every step anyway, and hands its failures back for the run to throw beside the
/// host's own.
/// </summary>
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
    /// Runs the stop, each step logged if it fails and the next still taken, and answers what failed, empty for a
    /// clean stop.
    /// </summary>
    public async Task<IReadOnlyList<Exception>> RunAsync()
    {
        using var bound = new CancellationTokenSource(options.Value.Deadline, time);
        List<Exception> failures = [];

        // The inhibit waits for no other call, so it holds the lights dark however the rest goes.
        try
        {
            await inhibit.AssertAsync();
        }
        catch (Exception failure)
        {
            var failed = new InhibitFailedHoles(DiagnosticText.From(failure));
            logger.LogError("{Stop}", MessageText.Format(StopMessage.InhibitFailed, failed));
            failures.Add(failure);
        }

        if (lights is IQualifies qualifying && qualification.HasQualified(qualifying))
            await StopLightsAsync(lights, failures, bound.Token);

        // A driver with work of its own is stopped whether or not it qualified, since a late or failed start may
        // still have left that work running.
        foreach (var driver in drivers)
            await StopDriverAsync(driver, failures, bound.Token);

        // An attempt still running at the bound is a stop that didn't finish, as the host counts its own stop's.
        try
        {
            await qualification.AbandonedEndedAsync().WaitAsync(bound.Token);
        }
        catch (OperationCanceledException)
        {
            var never = MessageText.Template(StopMessage.AbandonedNeverCompleted);
            logger.LogWarning("{Stop}", never);
            failures.Add(new TimeoutException(never));
        }

        return failures;
    }

    /// <summary>
    /// The lights' own stop, through the part calls, walked away from at the bound whether or not it honours it; one
    /// that doesn't finish leaves the marker as it was found.
    /// </summary>
    private async Task StopLightsAsync(IInfraredLights stopping, List<Exception> failures, CancellationToken bound)
    {
        try
        {
            await calls.RunAsync(LightsParts, stopping.StopAsync, bound).WaitAsync(bound);
        }
        catch (Exception failure)
        {
            var failed = new LightsStopFailedHoles(DiagnosticText.From(failure));
            logger.LogWarning("{Stop}", MessageText.Format(StopMessage.LightsStopFailed, failed));
            failures.Add(failure);
        }
    }

    /// <summary>
    /// A driver's own stop, through the part calls with no deadline of their own, so an overdue read of the same parts
    /// can't refuse it, and walked away from at the bound whether or not it honours it, its parts then marked down as
    /// timed out.
    /// </summary>
    private async Task StopDriverAsync(StoppingDriver stopping, List<Exception> failures, CancellationToken bound)
    {
        try
        {
            await calls.RunAsync(stopping.Parts, stopping.Driver.StopAsync, bound).WaitAsync(bound);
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
            failures.Add(failure);
        }
    }
}
