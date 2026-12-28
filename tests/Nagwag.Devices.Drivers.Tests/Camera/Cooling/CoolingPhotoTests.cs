using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Bench;
using Nagwag.Devices.Drivers.Tests.Camera.Pace;

namespace Nagwag.Devices.Drivers.Tests.Camera.Cooling;

/// <summary>
/// The one photo a stopped camera takes for itself once it has rested. Only a number that says it is cool enough ends
/// the stop, and the camera is then still slowed. Anything else means ten more minutes of rest.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0006-what-nagwag-may-do-alone.md">decision record 0006: what Nagwag may do alone</seealso>
[TestFixture(DrivenCamera.ThatCanStayOpen)]
[TestFixture(DrivenCamera.OfSingleStills)]
public sealed class CoolingPhotoTests(DrivenCamera camera)
{
    /// <summary>When a photo is under way that must not end the stop.</summary>
    public enum UnderWay
    {
        /// <summary>It began while the camera was well, before the stop.</summary>
        SinceBeforeTheStop,

        /// <summary>It is the one photo after the rest, and the Pi's chip gets warm again meanwhile.</summary>
        AsThePiGetsWarm,

        /// <summary>The same, and the Pi's chip can't be read for a minute.</summary>
        AsThePiFallsSilent
    }

    /// <summary>How long both chips must be cool before a slowed camera is well again.</summary>
    private static readonly TimeSpan TwoMinutes = TimeSpan.FromMinutes(2);

    /// <summary>
    /// The photo is one single still and opens nothing. It is noted once, and it counts for the pace: whoever asks 9
    /// seconds after it hears one second, and gets their photo at ten.
    /// </summary>
    [Test]
    public async Task ItIsOneSingleStill_NotedOnce_AndCountsForThePace()
    {
        var bench = await RestedAsync();
        int notes = bench.Journal.Notes.Count;

        await StoppedCamera.TakeTheCoolingPhotoAsync(bench);

        Assert.That(bench.Journal.Findings.Skip(notes), Is.EqualTo(new[] { CameraFinding.CoolingPhotoTaken }));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.Overheated)));
        bench.Clock.Advance(SlowedPhotos.Rest - SlowedPhotos.Second);
        await SlowedPhotos.AssertRefusedAsync(bench, secondsLeft: 1);
        bench.Clock.Advance(SlowedPhotos.Second);
        await SlowedPhotos.AssertTakenAsync(bench, "the caller's photo at 10 s");
    }

    /// <summary>
    /// Only a possible number under 45 ends the stop. At 45, too hot again, with no number or with one no camera can
    /// have, it stays stopped and takes its next photo after ten more minutes, counted from the first look after this
    /// one, for as long as that goes on.
    /// </summary>
    [TestCase(44, false)]
    [TestCase(45, true)]
    [TestCase(50, true)]
    [TestCase(null, true)]
    [TestCase(0, true)]
    [TestCase(-20, true)]
    public async Task ItsNumber_DecidesWhetherTheStopIsOver(double? celsius, bool isStillStopped)
    {
        var bench = await RestedAsync();
        bench.Stills.SetSensorCelsius(celsius);

        await StoppedCamera.TakeTheCoolingPhotoAsync(bench);
        var after = await bench.ModuleAsync();
        var next = await StoppedCamera.WatchAsync(bench, 2 * (StoppedCamera.Rest + StoppedCamera.Round));

        Assert.That(after, Is.EqualTo(isStillStopped
            ? StoppedCamera.Overheated
            : SlowedPhotos.Degraded(PartReason.Overheated)));
        var again = StoppedCamera.Round + StoppedCamera.Rest;
        Assert.That(next, Is.EqualTo(isStillStopped ? new[] { again, 2 * again } : []));
    }

    /// <summary>
    /// The photo fails, though it had said a cool 44, and no look saw the camera on meanwhile. The camera stays stopped
    /// for its heat, and the next photo comes ten minutes after the first look that follows the failed one.
    /// </summary>
    [Test]
    public async Task OneThatFails_MeansTenMoreMinutes_FromTheFirstLookAfterIt()
    {
        var bench = await RestedAsync();
        bench.Stills.Fail(CameraCause.ExitFailed, celsius: 44);
        var failed = await CameraBench.OutcomeOfAsync(bench.Driver.TakeTrialAsync(CancellationToken.None));
        bench.Stills.Mend();
        var after = await bench.ModuleAsync();

        var next = await StoppedCamera.WatchAsync(bench, 2 * StoppedCamera.Rest);

        Assert.That(failed, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
        Assert.That(after, Is.EqualTo(StoppedCamera.Overheated));
        Assert.That(next, Is.EqualTo(new[] { StoppedCamera.Round + StoppedCamera.Rest }));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.Overheated)));
    }

    /// <summary>
    /// One such photo comes without a number, and then the Pi can't be read for a minute either. Once both have given a
    /// cool number again the stop is over all the same, as for a camera that lost neither.
    /// </summary>
    [Test]
    public async Task BothWereLostDuringTheStop_AndTwoCoolNumbersStillEndIt()
    {
        var bench = await RestedAsync();
        bench.Stills.SetSensorCelsius(null);
        await StoppedCamera.TakeTheCoolingPhotoAsync(bench);
        bench.Pi.StopAnswering();
        await StoppedCamera.WatchAsync(bench, TimeSpan.FromMinutes(1));
        bench.Pi.Say(40);
        bench.Stills.SetSensorCelsius(44);

        var next = await StoppedCamera.WatchAsync(bench, StoppedCamera.Rest);

        Assert.That(next, Has.Count.EqualTo(1));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.Overheated)));
    }

    /// <summary>
    /// Both chips are cool from that photo on, and the camera was cool long before the stop too. It is slowed all the
    /// same for the next 2 minutes, and well only after them.
    /// </summary>
    [Test]
    public async Task CoolAgain_ItIsSlowedFirst_AndWellTwoMinutesLater()
    {
        var bench = await RestedAsync();
        await StoppedCamera.TakeTheCoolingPhotoAsync(bench);

        for (var passed = SlowedPhotos.Rest; passed < TwoMinutes; passed += SlowedPhotos.Rest)
        {
            bench.Clock.Advance(SlowedPhotos.Rest);
            await SlowedPhotos.AssertTakenAsync(bench, $"the photo after {passed}");
            Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.Overheated)),
                $"after {passed}");
        }

        bench.Clock.Advance(SlowedPhotos.Rest);
        await SlowedPhotos.AssertTakenAsync(bench, "the photo after 2 minutes");
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
    }

    /// <summary>
    /// A cool number ends the stop only when it comes with the photo the camera rested for, beside a Pi that is still
    /// known to be cool as that photo ends.
    /// </summary>
    [Test]
    public async Task ACoolNumber_ThatCameAnotherWay_EndsNothing([Values] UnderWay underWay)
    {
        var bench = await RestedUnlessAsync(underWay is UnderWay.SinceBeforeTheStop);
        var held = bench.Stills.Hold();
        var photo = underWay is UnderWay.SinceBeforeTheStop
            ? bench.OutcomeOfAPhotoAsync()
            : CameraBench.OutcomeOfAsync(bench.Driver.TakeTrialAsync(CancellationToken.None));
        await CameraBench.ReachedAsync(held);

        if (underWay is UnderWay.SinceBeforeTheStop) await StoppedCamera.StopAsync(bench);
        if (underWay is UnderWay.AsThePiGetsWarm) bench.Pi.Say(65);
        if (underWay is UnderWay.AsThePiFallsSilent)
        {
            bench.Pi.StopAnswering();
            bench.Clock.Advance(TimeSpan.FromSeconds(50));

            // The watch looks on meanwhile, so the camera's switch is no trouble here.
            bench.LookAtThePower(CameraPowerStatus.On);
        }

        held.Release();

        Assert.That(await photo, Is.Null, "the photo itself came");
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(StoppedCamera.Overheated));
    }

    /// <summary>
    /// Somebody else's program is there as the photo is due. Nothing is started beside it, and the photo comes once it
    /// has gone.
    /// </summary>
    [Test]
    public async Task WhileAnotherProgramIsThere_ItWaits()
    {
        var bench = await RestedAsync();
        bench.Stills.SetAnotherProgram(new CaptureFailedException(CameraCause.HeldElsewhere));

        var beside = await StoppedCamera.WatchAsync(bench, TimeSpan.FromMinutes(1));
        var during = await bench.ModuleAsync();
        bench.Stills.SetAnotherProgram(null);
        var after = await StoppedCamera.WatchAsync(bench, TimeSpan.FromMinutes(1));

        Assert.That((beside.Count, after.Count), Is.EqualTo((0, 1)));
        Assert.That(during.Reason, Is.EqualTo(PartReason.InUse));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.Overheated)));
    }

    /// <summary>A stopped camera that has rested its ten minutes beside a cool Pi.</summary>
    private async Task<FeedBench> RestedAsync()
    {
        var bench = await StoppedCamera.StoppedByThePiAsync(camera);
        StoppedCamera.LetItRest(bench, StoppedCamera.Rest);
        return bench;
    }

    /// <summary>A stopped camera that has rested, or one that is well.</summary>
    private Task<FeedBench> RestedUnlessAsync(bool isWell) =>
        isWell ? FeedBench.RestingAsync(camera) : RestedAsync();
}
