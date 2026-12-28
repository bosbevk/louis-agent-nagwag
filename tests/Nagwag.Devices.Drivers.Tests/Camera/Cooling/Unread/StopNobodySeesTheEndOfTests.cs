using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Bench;

namespace Nagwag.Devices.Drivers.Tests.Camera.Cooling.Unread;

/// <summary>
/// The refusal of a still says what the camera's health does: a stop that nobody can see the end of has a second
/// reason, and a broken camera that only waits for its next try keeps its one.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class StopNobodySeesTheEndOfTests
{
    /// <summary>
    /// The Pi is too hot as the camera starts, and its switch can't be read. The start is refused with both reasons, so
    /// the health check after it changes nothing.
    /// </summary>
    [Test]
    public async Task AStartTooHot_WithTheSwitchUnread_IsRefusedAsItsHealthSays(
        [Values(DrivenCamera.ThatCanStayOpen, DrivenCamera.OfSingleStills)] DrivenCamera camera)
    {
        var bench = new FeedBench(camera);
        bench.Pi.Say(HeatLimits.Highest.Pi.Stop);
        bench.LookAtThePower(CameraPowerStatus.NotKnown);

        var start = await CameraBench.OutcomeOfAsync(bench.Driver.QualifyAsync(CancellationToken.None));

        Assert.That(start, CameraBench.FailedAsTheModule(PartReason.Overheated));
        Assert.That(((PartFailedException)start!).Beside, Is.EqualTo(PartReason.CameraOffUnseen));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(new PartHealth(DevicePart.CameraModule,
            PartCondition.Unavailable, PartReason.Overheated, PartReason.CameraOffUnseen)));
    }

    /// <summary>
    /// A camera whose photos all fail, beside a Pi and a switch that can't be read. Its tries are held back, but its
    /// heat never stopped it, so its health and the refusal have one reason each.
    /// </summary>
    [Test]
    public async Task ABrokenCameraHeldBack_WithTheSwitchUnread_KeepsOneReason()
    {
        var bench = new FeedBench(DrivenCamera.OfSingleStills);
        bench.Stills.Fail(CameraCause.ExitFailed);
        await CameraBench.OutcomeOfAsync(bench.Driver.QualifyAsync(CancellationToken.None));
        bench.Pi.StopAnswering();

        await StoppedCamera.WatchAsync(bench, TimeSpan.FromMinutes(2), CameraPowerStatus.NotKnown);

        Assert.That(bench.Heat.HoldsBackATry, Is.True, "its next try waits");
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(new PartHealth(DevicePart.CameraModule,
            PartCondition.Unavailable, PartReason.HardwareFault)));
        Assert.That(CameraStanding.ReadFrom(bench.Stills, bench.Heat).ThrowIfItMayTakeNoStill,
            Throws.TypeOf<PartFailedException>()
                .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.HeatUnread)
                .And.Property(nameof(PartFailedException.Beside)).Null);
    }
}
