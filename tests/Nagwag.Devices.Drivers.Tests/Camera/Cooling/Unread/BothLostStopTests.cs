using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Pace;

namespace Nagwag.Devices.Drivers.Tests.Camera.Cooling.Unread;

/// <summary>
/// A camera that was stopped only because neither chip could be read. It takes one photo for itself once it has been
/// off for ten minutes and the Pi's chip has been cool for two, and until then it stays off.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0006-what-nagwag-may-do-alone.md">decision record 0006: what Nagwag may do alone</seealso>
public sealed class BothLostStopTests
{
    private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);

    /// <summary>
    /// The Pi can be read again this long into the camera's rest. The photo comes when both waits are over, the ten
    /// minutes and the two, to the tick, whichever ends last.
    /// </summary>
    [TestCase(0, 10)]
    [TestCase(8, 10)]
    [TestCase(9, 11)]
    [TestCase(30, 32)]
    public async Task ItsPhoto_WaitsForTenMinutesOff_AndTwoOfACoolPi(int backAt, int dueAt)
    {
        var bench = await StoppedCamera.WithBothLostAsync();
        StoppedCamera.LetItRest(bench, backAt * Minute);
        bench.Pi.Say(64);
        StoppedCamera.LetItRest(bench, (dueAt - backAt) * Minute - StoppedCamera.Tick);
        bench.Pi.Say(64);
        await StoppedCamera.AssertNoneIsDueAsync(bench, "a tick too early");

        bench.Clock.Advance(StoppedCamera.Tick);
        bench.Pi.Say(64);

        Assert.That(await bench.ModuleAsync(), Is.EqualTo(StoppedCamera.Unread), "until that photo");
        await StoppedCamera.TakeTheCoolingPhotoAsync(bench);
    }

    /// <summary>
    /// The Pi comes back and isn't cool, or doesn't come back. In the hour after it there is no photo. The reason stays
    /// that nobody could tell, unless the Pi is read too hot.
    /// </summary>
    [TestCase(65, PartReason.HeatUnread)]
    [TestCase(70, PartReason.HeatUnread)]
    [TestCase(null, PartReason.HeatUnread)]
    [TestCase(75, PartReason.Overheated)]
    public async Task BesideAPiThatIsNotCool_NoPhotoComes(double? pi, PartReason reason)
    {
        var bench = await StoppedCamera.WithBothLostAsync();
        if (pi is { } celsius) bench.Pi.Say(celsius);

        var stills = await StoppedCamera.WatchAsync(bench, 60 * Minute);

        Assert.That(stills, Is.Empty);
        Assert.That(await bench.ModuleAsync(),
            Is.EqualTo(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, reason)));
    }

    /// <summary>
    /// A photo came without a number, and the camera rested an hour before the Pi was lost too. The ten minutes begin
    /// there, so a Pi that is soon back and cool brings no photo before they are over.
    /// </summary>
    [Test]
    public async Task ACameraAtRestWhenTheSecondWasLost_RestsTenMinutesFromThere()
    {
        var bench = await FeedBench.RestingAsync();
        bench.Stills.SetSensorCelsius(null);
        Assert.That(await bench.OutcomeOfAPhotoAsync(), Is.Null);
        StoppedCamera.LetItRest(bench, 60 * Minute);
        bench.Pi.StopAnswering();
        StoppedCamera.LetItRest(bench, Minute);
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(StoppedCamera.Unread), "both lost now");
        bench.Pi.Say(40);

        var stills = await StoppedCamera.WatchAsync(bench, 12 * Minute);

        // Somewhere in the minute before now the Pi's last number got too old.
        Assert.That(stills, Has.Count.EqualTo(1));
        Assert.That(stills[0], Is.InRange(9 * Minute, 10 * Minute));
    }

    /// <summary>
    /// Nine minutes into its rest the Pi's chip is read too hot once, and is cool again at once. That is a stop of its
    /// own, so its ten minutes begin there, and only a cool number ends it.
    /// </summary>
    [Test]
    public async Task ReadTooHotMeanwhile_TheTenMinutesBeginAnew_AndOnlyACoolNumberEndsIt()
    {
        var bench = await StoppedCamera.WithBothLostAsync();
        bench.Pi.Say(40);
        StoppedCamera.LetItRest(bench, 9 * Minute);
        await StoppedCamera.StopAsync(bench);

        var stills = await StoppedCamera.WatchAsync(bench, StoppedCamera.Rest);

        Assert.That(stills, Is.EqualTo(new[] { StoppedCamera.Rest }));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(StoppedCamera.Overheated), "that photo had no number");
    }

    /// <summary>
    /// The photo is under way as the Pi gets warm again or falls silent. The camera stays off, though that photo came.
    /// </summary>
    [Test]
    public async Task ThePiIsNotCoolAnyMore_AsThatPhotoEnds_AndItStaysOff([Values(65.0, null)] double? pi)
    {
        var bench = await RestedAsync();
        var held = bench.Stills.Hold();
        var photo = CameraBench.OutcomeOfAsync(bench.Driver.TakeTrialAsync(CancellationToken.None));
        await CameraBench.ReachedAsync(held);

        if (pi is { } celsius) bench.Pi.Say(celsius);
        else bench.Pi.StopAnswering();
        bench.Clock.Advance(TimeSpan.FromSeconds(50));

        // The watch looks on meanwhile, so the camera's switch is no trouble here.
        bench.LookAtThePower(CameraPowerStatus.On);
        held.Release();

        Assert.That(await photo, Is.Null, "the photo itself came");
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(StoppedCamera.Unread));
    }

    /// <summary>
    /// While that photo is taken the Pi is read too hot once and is cool again at once. The photo says 40, but it began
    /// before that stop and ends nothing, whichever reason the camera was off for.
    /// </summary>
    [Test]
    public async Task ThePiIsReadTooHotDuringThatPhoto_AndItStaysStopped([Values] bool wasReadTooHot)
    {
        var bench = await RestedAsync();
        if (wasReadTooHot)
        {
            await StoppedCamera.StopAsync(bench);
            StoppedCamera.LetItRest(bench, StoppedCamera.Rest);
        }

        bench.Stills.SetSensorCelsius(40);
        var held = bench.Stills.Hold();
        var photo = CameraBench.OutcomeOfAsync(bench.Driver.TakeTrialAsync(CancellationToken.None));
        await CameraBench.ReachedAsync(held);

        await StoppedCamera.StopAsync(bench);
        held.Release();

        Assert.That(await photo, Is.Null, "the photo itself came");
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(StoppedCamera.Overheated));
    }

    /// <summary>The photo fails, so nobody has asked the camera anything, and it rests ten minutes more.</summary>
    [Test]
    public async Task OneThatFails_MeansTenMoreMinutes()
    {
        var bench = await RestedAsync();
        bench.Stills.Fail(CameraCause.ExitFailed);
        var failed = await CameraBench.OutcomeOfAsync(bench.Driver.TakeTrialAsync(CancellationToken.None));
        bench.Stills.Mend();
        var after = await bench.ModuleAsync();

        var next = await StoppedCamera.WatchAsync(bench, 2 * StoppedCamera.Rest);

        Assert.That(failed, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
        Assert.That(after, Is.EqualTo(StoppedCamera.Unread));
        Assert.That(next, Is.EqualTo(new[] { StoppedCamera.Round + StoppedCamera.Rest }));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.HeatUnread)));
    }

    /// <summary>
    /// A photo said 51, and its number is gone since. The Pi is cool all along, and still each photo after the ten
    /// minutes leaves the camera stopped, since a camera last read too hot needs a cool number.
    /// </summary>
    [Test]
    public async Task ReadTooHot_ThenNoNumber_StaysStopped()
    {
        var bench = await FeedBench.RestingAsync();
        bench.Stills.SetSensorCelsius(51);
        Assert.That(await bench.OutcomeOfAPhotoAsync(), Is.Null);
        bench.Stills.SetSensorCelsius(null);

        var stills = await StoppedCamera.WatchAsync(bench, 30 * Minute);

        var each = StoppedCamera.Round + StoppedCamera.Rest;
        Assert.That(stills, Is.EqualTo(new[] { each, 2 * each }));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(StoppedCamera.Overheated));
    }

    /// <summary>Stopped as nobody could tell, and off for ten minutes beside a Pi that stayed cool.</summary>
    private static async Task<FeedBench> RestedAsync()
    {
        var bench = await StoppedCamera.WithBothLostAsync();
        bench.Pi.Say(40);
        StoppedCamera.LetItRest(bench, StoppedCamera.Rest);
        return bench;
    }
}
