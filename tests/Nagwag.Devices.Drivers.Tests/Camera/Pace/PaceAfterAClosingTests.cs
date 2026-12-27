using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Warmth;

namespace Nagwag.Devices.Drivers.Tests.Camera.Pace;

/// <summary>
/// An open camera that the heat closes was in use until then, so the slower pace counts from that moment, whether or
/// not somebody waited for a picture.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class PaceAfterAClosingTests
{
    /// <summary>
    /// A caller waits for a picture as the camera turns warm, in the middle of its pictures or before its first one.
    /// They hear at once that ten seconds are left, no still is started for them, and ten seconds later one is.
    /// </summary>
    [Test]
    public async Task ACallerWhoWaitedAsItTurnedWarm_HearsTheTenSeconds([Values] bool isBeforeTheFirstPicture)
    {
        var (bench, opening) = isBeforeTheFirstPicture ? await OpeningAsync() : await OpenForAMinuteAsync();
        bench.Port.HoldClosings();
        var photo = bench.OutcomeOfAPhotoAsync();

        bench.Pi.Say(70);
        bench.Clock.Advance(FeedBench.Pace);
        var heard = await photo;
        var health = await bench.ModuleAsync();
        bench.Port.LetClosingsGo();
        await OpenCameraWatch.AssertGoneAsync(bench);

        Assert.That(heard, SlowedPhotos.TooSoon(10));
        Assert.That(await CameraBench.OutcomeOfAsync(opening),
            isBeforeTheFirstPicture ? OpenCameraWatch.KeptClosed() : Is.Null, "whoever opened it");
        Assert.That(health, Is.EqualTo(SlowedPhotos.Degraded(PartReason.Overheated)));
        Assert.That(bench.Stills.StillsStarted, Is.Zero);
        bench.Clock.Advance(SlowedPhotos.Rest);
        await SlowedPhotos.AssertTakenAsync(bench, "the photo at 10 s");
        OpenCameraWatch.AssertNothingWentWrong(bench);
    }

    /// <summary>
    /// The heat closes a camera that nobody waited on. The next caller waits out what is left of ten seconds after
    /// that, though the last photo anybody was given is a minute old.
    /// </summary>
    [Test]
    public async Task ACameraThatClosedWithNobodyWaiting_WasInUseUntilThen()
    {
        var (bench, _) = await OpenForAMinuteAsync();
        bench.Pi.Say(70);
        bench.Clock.Advance(FeedBench.Pace);

        // By the heat, so before the test closes it to see it gone.
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the warm camera was never closed");
        await OpenCameraWatch.AssertGoneAsync(bench);

        bench.Clock.Advance(TimeSpan.FromSeconds(3));
        await SlowedPhotos.AssertRefusedAsync(bench, secondsLeft: 7);

        bench.Clock.Advance(TimeSpan.FromSeconds(7));
        await SlowedPhotos.AssertTakenAsync(bench, "the photo at 10 s");
    }

    /// <summary>
    /// A caller asks every second from the moment the camera took its last photo. Each hears one second less, and the
    /// photo comes at the tenth: asking begins nothing anew.
    /// </summary>
    [Test]
    public async Task WhoeverAsksEverySecond_HearsFewerEachTime_AndGetsThePhotoAtTen()
    {
        var bench = await SlowedPhotos.TooWarmAndRestedAsync();
        await SlowedPhotos.AssertTakenAsync(bench, "the first photo");

        for (int left = 10; left > 0; left--)
        {
            await SlowedPhotos.AssertRefusedAsync(bench, left);
            bench.Clock.Advance(SlowedPhotos.Second);
        }

        await SlowedPhotos.AssertTakenAsync(bench, "the photo at 10 s");
    }

    /// <summary>
    /// Each visit begins half a degree warmer than the last and warms the Pi by half a degree more. The camera slows
    /// down in the very visit that reaches 70, and the visit after it begins slow.
    /// </summary>
    [Test]
    public async Task VisitsThatWarmItUp_SlowItInTheVisitThatReachesTheLimit()
    {
        var bench = await FeedBench.RestingAsync();
        List<(double BeganAt, bool Opened, bool RanOn)> visits = [];

        for (double pi = 68.5; pi <= 70; pi += 0.5)
        {
            bench.Pi.Say(pi);
            int openings = bench.Port.Openings;
            var visit = bench.Hardware.OpenAsync(CancellationToken.None);

            // A camera that may not open refuses at once.
            bool isRefused = visit.IsFaulted;
            if (!isRefused) await bench.FinishOpeningAsync(visit, openings + 1);
            bench.Pi.Say(pi + 0.5);
            bool ranOn = !isRefused && await GivesItsNextPictureAsync(bench);
            await OpenCameraWatch.AssertGoneAsync(bench);
            visits.Add((pi, !isRefused, ranOn));
        }

        Assert.That(visits, Is.EqualTo(new[]
        {
            (68.5, true, true), (69, true, true), (69.5, true, false), (70, false, false)
        }));
        await SlowedPhotos.AssertRefusedAsync(bench, secondsLeft: 10);
        bench.Clock.Advance(SlowedPhotos.Rest);
        await SlowedPhotos.AssertTakenAsync(bench, "the slow visit's photo");
        await SlowedPhotos.AssertRefusedAsync(bench, secondsLeft: 10);
    }

    /// <summary>A camera kept open and qualified, whose last photo for anybody is a minute old.</summary>
    private static async Task<(FeedBench Bench, Task Opening)> OpenForAMinuteAsync()
    {
        var (bench, _) = await FeedBench.QualifiedAsync();
        await bench.RunOnAsync(TimeSpan.FromMinutes(1));
        return (bench, Task.CompletedTask);
    }

    /// <summary>A camera that somebody is opening, a minute after its start's photo, with no picture yet.</summary>
    private static async Task<(FeedBench Bench, Task Opening)> OpeningAsync()
    {
        var bench = await FeedBench.RestingAsync();
        bench.Clock.Advance(TimeSpan.FromMinutes(1));
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        await bench.FeedAsync(2);
        return (bench, opening);
    }

    /// <summary>Whether the open camera gives whoever asks now its next picture, or closes on it.</summary>
    private static async Task<bool> GivesItsNextPictureAsync(FeedBench bench)
    {
        var photo = bench.AskAsync();
        bench.Clock.Advance(FeedBench.Pace);
        return await CameraBench.OutcomeOfAsync(photo) is null;
    }
}
