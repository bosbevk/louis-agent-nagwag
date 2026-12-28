using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Tests.Control.Presence.Unnoticed;
using Nagwag.Devices.Service.Tests.Hosting;
using Nagwag.Devices.Service.Tests.State;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;
using static Nagwag.Devices.Service.Tests.Control.Presence.Unnoticed.UncountedDrive;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Settings;

/// <summary>
/// How long after somebody was last written down whoever comes is a new visit is a setting: never longer than it always
/// was, and shorter where a person wants more events with the radar out.
/// </summary>
public sealed class NewVisitAfterTests
{
    /// <summary>One reading of the sensors at the default sample period.</summary>
    private static readonly TimeSpan OneReading = new ControllerOptions().PresenceSamplePeriod;

    /// <summary>
    /// Three minutes would make the Eye notice less, so a start with it is refused, saying which setting and what it
    /// may be.
    /// </summary>
    [Test]
    public async Task Start_WithNewVisitAfterThreeMinutes_IsRefused()
    {
        var builder = CompleteCamera.Create(new PretendCamera(), "--Controller:NewVisitAfter=00:03:00");

        var refusal = await InMemoryDeviceHost.RefusalOfAStartAsync(builder);

        Assert.That(refusal,
            Does.Contain("Controller:NewVisitAfter is outside its range: it may be from 00:00:10 to 00:02:00."));
    }

    /// <summary>With no setting at all it is two minutes, as it always was.</summary>
    [Test]
    public void TheDefault_IsTwoMinutes() =>
        Assert.That(new ControllerOptions().NewVisitAfter, Is.EqualTo(TimeSpan.FromMinutes(2)));

    /// <summary>
    /// The whole service with the radar out: whoever comes 31 seconds after somebody was written down has an event of
    /// their own with the time set to thirty seconds, and none with two minutes or when they come two seconds sooner.
    /// </summary>
    [TestCase("00:00:30", 31, true)]
    [TestCase("00:00:30", 29, false)]
    [TestCase("00:02:00", 31, false)]
    public async Task WithTheRadarOut_WhoeverComesThisLongAfterTheLast_HasAnEventOnlyOnceTheTimeIsUp(
        string time, int seconds, bool hasAnEvent)
    {
        var scenario = new CameraScenario(new PretendCamera(), $"--Controller:NewVisitAfter={time}");
        await using var eye = new UncountedDrive(scenario);
        await eye.StartAsync();
        scenario.Presence.Answer(new PartHealth(DevicePart.Radar, PartCondition.Unavailable, PartReason.NoResponse));
        await eye.CheckAsync();

        await eye.ReadForAsync(Moving(), OneReading);
        await eye.ReadForAsync(Nobody(), TimeSpan.FromSeconds(seconds) - OneReading);
        await eye.SettleAsync();
        var first = (await eye.PageAsync()).NewestEvent;

        // One more reading of nobody, so the one before it is known to be heard.
        await eye.ReadForAsync(Moving(), OneReading);
        await eye.ReadForAsync(Nobody(), OneReading);
        await eye.SettleAsync();
        var next = (await eye.PageAsync()).NewestEvent;

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.Not.Null, "The first one was written down.");
            Assert.That(next?.EventId != first?.EventId, Is.EqualTo(hasAnEvent));
        });
    }
}
