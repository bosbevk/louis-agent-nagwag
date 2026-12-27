using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Tests.Camera.Cooling;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Warmth;
using Nagwag.Devices.Drivers.Tests.Clocks;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Checking;

/// <summary>
/// The camera warms up from the moment its program starts, so it is checked from then on, and every picture that comes
/// says how warm it is, whether or not anybody may have that picture.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class OpeningIsCheckedTests
{
    /// <summary>A temperature at which the camera is stopped.</summary>
    private const double TooHot = 50;

    /// <summary>What keeps a picture from being given to anybody.</summary>
    public enum HeldBack
    {
        /// <summary>It was taken before anybody asked.</summary>
        FromBefore,

        /// <summary>It says it was taken later than now, so it is worth nothing.</summary>
        FromLater
    }

    /// <summary>
    /// The Pi's chip gets too hot while the camera is being opened, before its program has got as far as a feed, or
    /// before the first picture. The camera is told to close within a second, and doesn't wait out the 7 seconds an
    /// opening may take.
    /// </summary>
    [Test]
    public async Task ThePiGetsTooHotBeforeTheFirstPicture_ClosesItWithinASecond([Values] bool isTheFeedThere)
    {
        var bench = new FeedBench();
        if (!isTheFeedThere) bench.Port.HoldOpenings();
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        await FeedBench.AssertComesAsync(bench.Port.OpeningReached, "nothing was opened");
        if (isTheFeedThere) (await bench.FeedAsync(1)).GoQuiet();
        bench.Clock.Advance(CheckedCamera.Second * 1.5);

        bench.Pi.Say(75);
        bench.Clock.Advance(CheckedCamera.Second);
        var heard = await CameraBench.OutcomeOfAsync(opening);
        await FeedBench.AssertBecomesAsync(() => bench.Port.Programs == 0, "its program was never ended");

        Assert.That(heard, CameraBench.FailedAsTheModule(PartReason.Overheated));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(StoppedCamera.Overheated));
        Assert.That(bench.Port.Openings, Is.EqualTo(1));
        OpenCameraWatch.AssertNothingWentWrong(bench);
    }

    /// <summary>
    /// The first picture of an opening is one that nobody may have, and it says 50. The camera is told to close at that
    /// picture, with no time going by, and counts as too hot.
    /// </summary>
    [Test]
    public async Task APictureNobodyMayHave_StillSaysHowWarmItIs([Values] HeldBack heldBack)
    {
        var bench = new FeedBench();
        long before = bench.Clock.GetTimestamp() - 1;
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        var feed = await bench.FeedAsync(1);
        feed.GoQuiet();
        feed.SetSensorCelsius(TooHot);

        feed.SendTakenAt(heldBack is HeldBack.FromBefore ? before : bench.After(before, CheckedCamera.Second));
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "it is open still, and too hot");
        var heard = await CameraBench.OutcomeOfAsync(opening);

        Assert.That(heard, CameraBench.FailedAsTheModule(PartReason.Overheated));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(StoppedCamera.Overheated));
        await OpenCameraWatch.AssertGoneAsync(bench);
        OpenCameraWatch.AssertNothingWentWrong(bench);
    }

    /// <summary>
    /// The check itself breaks, which nothing expects. A camera that nobody checks isn't left open: it is closed, as
    /// one that failed.
    /// </summary>
    [Test]
    public async Task ACheckThatBreaks_ClosesTheCameraAsAFailedOne()
    {
        var clock = new BrokenClock();
        var heat = new CameraHeat(HeatLimits.Highest, clock);
        heat.JudgePi(new PiTemperature(40, clock.GetTimestamp()));
        heat.HearOfARoundsEnd();
        var port = new WatchedFeedPort(clock);
        var camera = new FedCameraHardware(port, new PretendCameraHardware(), heat, FeedLimits.Provisional, clock);
        var opening = camera.OpenAsync(CancellationToken.None);
        await FeedBench.AssertComesAsync(port.OpenedAsync(1), "nothing was opened");
        clock.Advance(FeedBench.Pace);
        await FeedBench.StillOfAsync(opening);
        await FeedBench.AssertBecomesAsync(() => port.HasDealtWith(1), "the reader stopped reading");

        // The check runs on the thread that moves the clock, and its look at the time is the first one there.
        clock.BreakOnThisThread();
        clock.Advance(FeedBench.Pace);
        await FeedBench.AssertBecomesAsync(() => camera.Lost is not null, "it is open still, and nobody checks it");

        Assert.That(camera.Lost?.Failure.Cause, Is.EqualTo(CameraCause.ReadFailed));
        Assert.That(port.Programs, Is.Zero);
    }
}
