using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Service.Tests.Camera.Trials;

namespace Nagwag.Devices.Service.Tests.Camera.Cooling;

/// <summary>
/// The whole service started while its camera was too hot. It takes the photo after the rest in Fault, with nobody
/// asking, keeps no picture of it, and goes on by itself.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
[NonParallelizable]
public sealed class StoppedCameraInFaultTests
{
    /// <summary>One sample period of the sensors, the smallest step the device's time makes here.</summary>
    private static readonly TimeSpan OneReading = TimeSpan.FromMilliseconds(500);

    /// <summary>
    /// The device sits in Fault for ten minutes less a moment and takes nothing. Within a few seconds more there is
    /// one still, told once in the log and kept nowhere, and the device has left Fault.
    /// </summary>
    [Test]
    public async Task AfterTenMinutes_ItTakesOnePhotoForItself_AndLeavesFault()
    {
        await using var scenario = await HotStartScenario.StartAsync();

        await scenario.PassTimeAsync(HeatLimits.RestAfterStop - OneReading);
        var before = (scenario.Stills.StillsStarted, scenario.State);
        await scenario.PassTimeAsync(TimeSpan.FromSeconds(3));
        await TrialRig.UntilAsync(() => scenario.State is not OperatingState.Fault, "The device's way out of Fault");
        int photosTold = await scenario.CountCoolingPhotosToldAsync();

        Assert.Multiple(() =>
        {
            Assert.That(before, Is.EqualTo((0, OperatingState.Fault)), "before the ten minutes are over");
            Assert.That(scenario.Stills.StillsStarted, Is.EqualTo(1), "stills");
            Assert.That(scenario.Frames.Count, Is.Zero, "pictures kept");
            Assert.That(photosTold, Is.EqualTo(1), "lines in the log");
        });
    }
}
