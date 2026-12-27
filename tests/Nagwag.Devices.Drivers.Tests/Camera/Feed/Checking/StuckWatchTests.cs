using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Warmth;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Rigs;
using Nagwag.Devices.Drivers.Tests.Camera.Pace;
using Nagwag.Devices.Drivers.Tests.Clocks;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Checking;

/// <summary>
/// The watch over the camera's heat can hang itself. An open camera notices, by how long ago the last whole round of
/// that watch was, and closes, however cool its own pictures say it is.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class StuckWatchTests
{
    /// <summary>How long the last whole round of the watch counts.</summary>
    private static readonly TimeSpan LongestUnwatched = TimeSpan.FromSeconds(32);

    /// <summary>
    /// The watch hangs in a round, before it has read the Pi's chip or right after. Pictures come with cool numbers all
    /// the while, and nobody asks for one. The camera is open 32 seconds after the last round that ended, and is told
    /// to close within a second after that. From then on it takes single photos, and says that nobody can tell how warm
    /// it is.
    /// </summary>
    [Test]
    public async Task AWatchThatHangs_ClosesTheCamera_WithinASecondAfter32([Values] StuckRound where,
        [Values] bool jumpsTheTimeOfDay)
    {
        var (bench, _) = await FeedBench.QualifiedAsync();
        await bench.RunOnAsync(SteadyPi.Round);
        long lastRound = bench.Heat.LastRoundEndedAt ?? 0;
        bench.Pi.GetStuck(where);
        await bench.RunOnAsync(SteadyPi.Round);
        if (jumpsTheTimeOfDay) bench.Clock.Jump(TimeSpan.FromHours(-1));

        await CheckedCamera.TimeToItsClosingAsync(bench, LongestUnwatched * 2);
        var closedAfter = bench.Clock.GetElapsedTime(lastRound);
        await OpenCameraWatch.AssertGoneAsync(bench);
        var module = await bench.ModuleAsync();
        bench.Clock.Advance(SlowedPhotos.Rest);

        Assert.That(closedAfter, Is.GreaterThan(LongestUnwatched)
            .And.LessThanOrEqualTo(LongestUnwatched + CheckedCamera.Second));
        Assert.That(module, Is.EqualTo(SlowedPhotos.Degraded(PartReason.HeatUnread)));
        Assert.That(await CameraBench.OutcomeOfAsync(bench.Hardware.OpenAsync(CancellationToken.None)),
            OpenCameraWatch.KeptClosed(), "nobody watches it still");
        await SlowedPhotos.AssertTakenAsync(bench, "the photo at 10 s");
        OpenCameraWatch.AssertNothingWentWrong(bench);
    }

    /// <summary>
    /// The Pi's chip was read, and it is cool, but no round of the watch has ended yet. A missing answer is never a
    /// cool one, so the camera isn't opened. As soon as the round has ended, it is.
    /// </summary>
    [Test]
    public async Task ACameraNobodyHasWatchedYet_IsNotOpened()
    {
        var clock = new SteppedClock();
        var heat = new CameraHeat(HeatLimits.Highest, clock);
        var port = new PretendCameraFeedPort(clock);
        var camera = new FedCameraHardware(port, new PretendCameraHardware(), heat, FeedLimits.Provisional, clock);
        heat.JudgePi(new PiTemperature(40, clock.GetTimestamp()));

        var before = await CameraBench.OutcomeOfAsync(SeeItOpenAsync());
        heat.HearOfARoundsEnd();
        var after = await CameraBench.OutcomeOfAsync(SeeItOpenAsync());

        Assert.That(before, OpenCameraWatch.KeptClosed());
        Assert.That(after, Is.Null);

        async Task SeeItOpenAsync()
        {
            // One that isn't to be opened refuses at once, and the other waits for its first picture.
            var opening = camera.OpenAsync(CancellationToken.None);
            if (!opening.IsCompleted) await port.OpenedAsync(1);
            clock.Advance(FeedBench.Pace);
            await opening;
        }
    }
}
