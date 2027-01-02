using Nagwag.Devices.Contract.Camera.HeldBack;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Testing.Camera.Opening;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Cooling;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;

namespace Nagwag.Devices.Drivers.Tests.Camera.Opening;

/// <summary>
/// Heat ends every hold, however much its owner wants it: warm there is one photo in ten seconds and no open camera,
/// and too hot there is none at all until it has rested ten minutes.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class HeldTooWarmTests
{
    /// <summary>What gets warm.</summary>
    public enum Part
    {
        /// <summary>The camera's own chip, which each picture tells of.</summary>
        Camera,

        /// <summary>The Pi's chip beside it.</summary>
        Pi
    }

    /// <summary>
    /// Warm, the hold ends within that picture, or a second after the Pi got warm. Ten seconds later one photo is
    /// taken, the next one at once is refused, and nothing opens the camera.
    /// </summary>
    [TestCase(Part.Camera, 48)]
    [TestCase(Part.Pi, 70)]
    public async Task Warm_ItCloses_AndTakesOnePhotoInTenSeconds(Part part, double celsius)
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var held = await OpenAsync(rig);

        await WarmUntilItEndsAsync(rig, held, part, celsius);
        var end = await held.Ended.WaitAsync(TimeSpan.FromSeconds(5));
        var atOnce = await rig.Bench.OutcomeOfAPhotoAsync();
        rig.Bench.Stills.SetSensorCelsius(part is Part.Camera ? celsius : 40);
        rig.Rest(TimeSpan.FromSeconds(10));
        var first = await rig.Bench.OutcomeOfAPhotoAsync();
        var second = await rig.Bench.OutcomeOfAPhotoAsync();
        rig.Rest(TimeSpan.FromSeconds(10));
        var third = await rig.Bench.OutcomeOfAPhotoAsync();
        rig.Rest(OpenCameraLimits.RestAfterAHold);
        var opening = await CameraBench.OutcomeOfAsync(rig.Opener.OpenAsync(rig.FarOff, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(end, Is.EqualTo(new OpenCameraEnd(OpenCameraEndedBy.Heat, PartReason.Overheated)));
            Assert.That(held.HoldOn(rig.FarOff), Is.False, "its owner can't hold it on");
            Assert.That(new[] { HeldBack(atOnce), HeldBack(first), HeldBack(second), HeldBack(third) },
                Is.EqualTo(new HeldBackWhy?[] { HeldBackWhy.TooSoon, null, HeldBackWhy.TooSoon, null }));
            Assert.That(HeldBack(opening), Is.EqualTo(HeldBackWhy.KeptClosed));
            Assert.That((rig.Openings, rig.Bench.Port.MostPrograms), Is.EqualTo((1, 1)));
        });
    }

    /// <summary>
    /// Too hot, the hold ends and nothing at all is taken or opened for ten minutes, though it is cool again at once.
    /// </summary>
    [TestCase(Part.Camera, 50)]
    [TestCase(Part.Pi, 75)]
    public async Task TooHot_ItCloses_AndRestsTenMinutes(Part part, double celsius)
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var held = await OpenAsync(rig);

        await WarmUntilItEndsAsync(rig, held, part, celsius);
        var end = await held.Ended.WaitAsync(TimeSpan.FromSeconds(5));
        rig.Bench.Pi.Say(40);
        var before = rig.Bench.Started;
        StoppedCamera.LetItRest(rig.Bench, TimeSpan.FromMinutes(10) - StoppedCamera.Tick);
        var photo = await rig.Bench.OutcomeOfAPhotoAsync();
        var opening = await CameraBench.OutcomeOfAsync(rig.Opener.OpenAsync(rig.FarOff, CancellationToken.None));
        await StoppedCamera.AssertNoneIsDueAsync(rig.Bench, "a moment before its ten minutes are over");
        var meanwhile = rig.Bench.Started;
        rig.Rest(StoppedCamera.Tick);

        Assert.That(end, Is.EqualTo(new OpenCameraEnd(OpenCameraEndedBy.Heat, PartReason.Overheated)));
        Assert.That(photo, CameraBench.FailedAsTheModule(PartReason.Overheated));
        Assert.That(opening, CameraBench.FailedAsTheModule(PartReason.Overheated));
        Assert.That(meanwhile, Is.EqualTo(before));
        await StoppedCamera.TakeTheCoolingPhotoAsync(rig.Bench);
    }

    /// <summary>
    /// It was held open for fifteen seconds and let go, and only then gets warm. The ten seconds of a slowed camera
    /// count from the end of that hold, and not from the picture that opened it.
    /// </summary>
    [Test]
    public async Task WarmJustAfterAHold_APhotoWaitsTenSecondsFromItsEnd()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var held = await OpenAsync(rig);
        for (int sent = 0; sent < 30; sent++)
        {
            held.HoldOn(rig.FarOff);
            await rig.SendNextAsync();
        }

        await held.LetGoAsync(LetGoWhy.Asked).WaitAsync(TimeSpan.FromSeconds(5));
        rig.WarmUp();
        var photo = await rig.Bench.OutcomeOfAPhotoAsync();

        Assert.That(photo, Is.TypeOf<CameraHeldBackException>()
            .With.Property(nameof(CameraHeldBackException.Left)).EqualTo(TimeSpan.FromSeconds(10)));
    }

    /// <summary>
    /// It gets warm between the start of its program and the first picture. Whoever opens it hears that it is kept
    /// closed, never the ten seconds a photo has to wait, and no program is left.
    /// </summary>
    [Test]
    public async Task WarmWhileItOpens_ItIsKeptClosed()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var opening = rig.Opener.OpenAsync(rig.FarOff, CancellationToken.None);
        await rig.Bench.FeedAsync(2);

        rig.WarmUp();
        await rig.SendNextAsync();
        var refused = await CameraBench.OutcomeOfAsync(opening);

        Assert.That(HeldBack(refused), Is.EqualTo(HeldBackWhy.KeptClosed));
        Assert.That(rig.IsProgramThere, Is.False);
    }

    /// <summary>
    /// An opening refused for the heat was never a hold, so it begins no rest. Asked every ten seconds while it cools
    /// down, the camera opens as soon as it is well.
    /// </summary>
    [Test]
    public async Task RefusedForItsHeat_ItOpensOnceItIsCool()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        rig.WarmUp();
        rig.Bench.Pi.Say(40);

        for (int round = 0; round < 20 && (await rig.Bench.ModuleAsync()).Condition != PartCondition.Ok; round++)
        {
            var refused = await CameraBench.OutcomeOfAsync(rig.Opener.OpenAsync(rig.FarOff, CancellationToken.None));
            Assert.That(HeldBack(refused), Is.EqualTo(HeldBackWhy.KeptClosed));

            // Only its photos can say that the camera's own chip is cool.
            rig.Rest(StoppedCamera.Round);
            await rig.Bench.OutcomeOfAPhotoAsync();
        }

        var held = await OpenAsync(rig);
        Assert.That((held.Ended.IsCompleted, rig.Openings), Is.EqualTo((false, 1)));
    }

    /// <summary>
    /// Its owner lets go of a camera whose heat has just closed it. The end says the heat, not the owner.
    /// </summary>
    [Test]
    public async Task LetGoAfterItsHeatClosedIt_ItSaysTheHeat()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var held = await OpenAsync(rig);
        rig.Bench.Port.HoldClosings();
        rig.WarmUp();
        rig.Rest(ICameraOpeningRig.Pace);
        await FeedBench.AssertComesAsync(rig.Bench.Port.ClosingReached, "its heat never closed it");

        var lettingGo = held.LetGoAsync(LetGoWhy.Asked);
        rig.Bench.Port.LetClosingsGo();

        Assert.That((await lettingGo.WaitAsync(TimeSpan.FromSeconds(5))).By, Is.EqualTo(OpenCameraEndedBy.Heat));
    }

    /// <summary>
    /// Its program says it is at 60 and hangs. The hold ends as lost, and the camera counts as too hot.
    /// </summary>
    [Test]
    public async Task ItSaysItIsHot_AndHangs_ItIsLostAndTooHot()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var held = await OpenAsync(rig);

        (await rig.NewestFeedAsync()).HangAfterSaying(60);
        rig.Rest(FeedLimits.Provisional.LongestQuiet);
        var end = await held.Ended.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(end, Is.EqualTo(new OpenCameraEnd(OpenCameraEndedBy.Lost, TookTooLong)));
        Assert.That(await rig.Bench.ModuleAsync(), Is.EqualTo(StoppedCamera.Overheated));
    }


    /// <summary>What a camera that took too long is told as.</summary>
    private static PartReason TookTooLong => new CaptureFailedException(CameraCause.TimedOut).Reason;

    /// <summary>Opens the camera and lets its first picture come.</summary>
    private static async Task<IOpenCamera> OpenAsync(OpeningDriverRig rig)
    {
        var opening = rig.Opener.OpenAsync(rig.FarOff, CancellationToken.None);
        await rig.SendNextAsync();
        return await opening.WaitAsync(TimeSpan.FromSeconds(5));
    }

    /// <summary>
    /// Makes this part so warm, and lets pictures come with an owner who holds on each time until the hold has ended,
    /// two seconds of them at most.
    /// </summary>
    private static async Task WarmUntilItEndsAsync(OpeningDriverRig rig, IOpenCamera held, Part part, double celsius)
    {
        if (part is Part.Pi) rig.Bench.Pi.Say(celsius);
        else (await rig.NewestFeedAsync()).SetSensorCelsius(celsius);

        for (int sent = 0; sent < 4 && rig.IsProgramThere; sent++)
        {
            held.HoldOn(rig.FarOff);
            await rig.SendNextAsync();
        }
    }

    /// <summary>Why this was held back, or none when it wasn't.</summary>
    private static HeldBackWhy? HeldBack(Exception? outcome) => (outcome as CameraHeldBackException)?.Why;
}
