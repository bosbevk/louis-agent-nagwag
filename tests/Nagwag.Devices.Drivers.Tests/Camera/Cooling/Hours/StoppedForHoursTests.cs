using Nagwag.Devices.Drivers.Tests.Camera.Feed;

namespace Nagwag.Devices.Drivers.Tests.Camera.Cooling.Hours;

/// <summary>A stop that lasts as long as its cause does, however long that is.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class StoppedForHoursTests
{
    /// <summary>
    /// The Pi's chip stays a degree over what is cool enough for eight hours. The camera takes no photo and says the
    /// same of itself all the while, whichever stopped it.
    /// </summary>
    [Test]
    public async Task APiADegreeTooWarm_KeepsItOffForEightHours([Values] bool wasReadTooHot)
    {
        var bench = wasReadTooHot
            ? await StoppedCamera.StoppedByThePiAsync()
            : await StoppedCamera.WithBothLostAsync();
        var stopped = await bench.ModuleAsync();
        bench.Pi.Say(66);

        for (int hour = 1; hour <= 8; hour++)
        {
            Assert.That(await StoppedCamera.WatchAsync(bench, TimeSpan.FromHours(1)), Is.Empty, $"in hour {hour}");
            Assert.That(await bench.ModuleAsync(), Is.EqualTo(stopped), $"after hour {hour}");
        }
    }
}
