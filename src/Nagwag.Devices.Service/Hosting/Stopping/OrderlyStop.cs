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
/// stop of lights that qualified in this start, which leaves them proved dark and saves the clean off, then the
/// abandoned attempts waited for, all within one deadline and no longer. It logs what failed and never throws, so the
/// host's own failure is what the program hears.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class OrderlyStop(
    LightsInhibit inhibit,
    IInfraredLights? lights,
    StartupQualification qualification,
    PartCalls calls,
    IOptions<OrderlyStopOptions> options,
    TimeProvider time,
    ILogger<OrderlyStop> logger)
{
    /// <summary>The parts the lights' stop is for.</summary>
    private static readonly DevicePart[] LightsParts = [DevicePart.InfraredLights];

    /// <summary>Runs the stop, each step logged if it fails, and the next still taken.</summary>
    public async Task RunAsync()
    {
        using var bound = new CancellationTokenSource(options.Value.Deadline, time);

        // The inhibit waits for no other call, so it holds the lights dark however the rest goes.
        try
        {
            await inhibit.AssertAsync();
        }
        catch (Exception failure)
        {
            var failed = new InhibitFailedHoles(DiagnosticText.From(failure));
            logger.LogError("{Stop}", MessageText.Format(StopMessage.InhibitFailed, failed));
        }

        if (lights is IQualifies driver && qualification.HasQualified(driver))
            await StopLightsAsync(lights, bound.Token);

        try
        {
            await qualification.AbandonedEndedAsync().WaitAsync(bound.Token);
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("{Stop}", MessageText.Template(StopMessage.AbandonedNeverCompleted));
        }
    }

    /// <summary>
    /// The lights' own stop, through the part calls, walked away from at the bound whether or not it honours it; one
    /// that doesn't finish leaves the marker as it was found.
    /// </summary>
    private async Task StopLightsAsync(IInfraredLights stopping, CancellationToken bound)
    {
        try
        {
            await calls.RunAsync(LightsParts, stopping.StopAsync, bound).WaitAsync(bound);
        }
        catch (Exception failure)
        {
            var failed = new LightsStopFailedHoles(DiagnosticText.From(failure));
            logger.LogWarning("{Stop}", MessageText.Format(StopMessage.LightsStopFailed, failed));
        }
    }
}
