using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Pace;

namespace Nagwag.Devices.Drivers.Tests.Camera.Cooling.Hours;

/// <summary>
/// A camera that gets warm and cools down again and again, for hours. Each time is like the first, and a reading that
/// is missing now and then changes none of it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class HeatCirclesTests
{
    /// <summary>Whose readings are missing, one in twenty of them.</summary>
    public enum MissingNowAndThen
    {
        /// <summary>None is.</summary>
        Neither,

        /// <summary>The Pi's chip can't be read then.</summary>
        ThePi,

        /// <summary>The open camera's picture comes without a number then.</summary>
        TheOpenCamera
    }

    private const int WarmCircles = 10;
    private const int StopCircles = 5;

    private static readonly PartHealth Well = PartHealth.Ok(DevicePart.CameraModule);
    private static readonly PartHealth Slowed = SlowedPhotos.Degraded(PartReason.Overheated);

    /// <summary>
    /// Ten times the open camera gets too warm, and then five times too hot. Each time it closes once, its program is
    /// gone, and it is well again only after its own 2 cool minutes, with the ten minutes and the photo before them
    /// when it was too hot.
    /// </summary>
    [Test]
    public async Task EachCircle_IsLikeTheFirst([Values] MissingNowAndThen missing)
    {
        var bench = await FeedBench.RestingAsync();
        bench.Pi.MissesOneInTwenty = missing is MissingNowAndThen.ThePi;
        bool isTheCameras = missing is MissingNowAndThen.TheOpenCamera;

        for (int circle = 1; circle <= WarmCircles + StopCircles; circle++)
        {
            bool isTooHot = circle > WarmCircles;
            string which = $"in circle {circle}";
            await OpenUntilItIsAsync(bench, isTooHot ? 50 : 48, circle, isTheCameras);

            if (isTooHot)
                await RestUntilItsPhotoAsync(bench, which);
            else
                await TakeAfterAsync(bench, TimeSpan.FromMinutes(1), Slowed, $"the first photo {which}");

            await TakeAfterAsync(bench, TimeSpan.FromSeconds(110), Slowed, $"the photo at 1:50 {which}");
            await TakeAfterAsync(bench, TimeSpan.FromSeconds(10), Well, $"the photo at 2:00 {which}");
        }

        Assert.Multiple(() =>
        {
            Assert.That(bench.Port.Openings, Is.EqualTo(1 + WarmCircles + StopCircles), "the start's and one a circle");
            Assert.That(bench.Port.MostPrograms, Is.EqualTo(1), "two programs at once");
            Assert.That(bench.Stills.StillsStarted, Is.EqualTo(3 * (WarmCircles + StopCircles)), "single stills");
            Assert.That(bench.Journal.Findings.Count(finding => finding is CameraFinding.CoolingPhotoTaken),
                Is.EqualTo(StopCircles), "cooling photos");
            Assert.That(bench.Journal.Notes.Select(note => note.Failure), Is.All.Null, "a failure was noted");
        });
    }

    /// <summary>
    /// Opens the camera and keeps it open for twenty seconds of cool pictures, two of which lack their number when they
    /// are to. Then one picture says this, and the camera closes at once with its program seen gone.
    /// </summary>
    private static async Task OpenUntilItIsAsync(FeedBench bench, double celsius, int circle, bool missesSome)
    {
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        var feed = await bench.FinishOpeningAsync(opening, opening: 1 + circle);
        for (int picture = 1; picture <= 40; picture++)
        {
            feed.SetSensorCelsius(missesSome && picture % 20 == 10 ? null : 40);
            await SendOneAsync(bench);
        }

        Assert.That(await bench.ModuleAsync(), Is.EqualTo(Well), $"open in circle {circle}");
        Assert.That(bench.Port.Programs, Is.EqualTo(1), $"open in circle {circle}");

        feed.SetSensorCelsius(celsius);
        bench.Clock.Advance(FeedBench.Pace);
        await FeedBench.AssertBecomesAsync(() => bench.Port.Programs == 0, $"it never closed in circle {circle}");
        Assert.That(await CameraBench.OutcomeOfAsync(bench.Hardware.CloseAsync()), Is.Null, "its ending");
    }

    /// <summary>
    /// Sends the open camera's next picture and waits until it was dealt with, without sleeping, since these circles
    /// are hundreds of pictures.
    /// </summary>
    private static async Task SendOneAsync(FeedBench bench)
    {
        int read = bench.Port.PicturesRead + 1;
        long since = TimeProvider.System.GetTimestamp();
        bench.Clock.Advance(FeedBench.Pace);
        while (!bench.Port.HasDealtWith(read))
        {
            Assert.That(TimeProvider.System.GetElapsedTime(since), Is.LessThan(TimeSpan.FromSeconds(5)),
                "the picture was never dealt with");
            await Task.Yield();
        }
    }

    /// <summary>Sees the camera stopped, and off until the photo it takes for itself after ten minutes.</summary>
    private static async Task RestUntilItsPhotoAsync(FeedBench bench, string which)
    {
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(StoppedCamera.Overheated), which);

        var firstPhoto = StoppedCamera.Round + StoppedCamera.Rest;
        Assert.That(await StoppedCamera.WatchAsync(bench, firstPhoto), Is.EqualTo(new[] { firstPhoto }), which);

        Assert.That(await bench.ModuleAsync(), Is.EqualTo(Slowed), which);
    }

    /// <summary>Lets the camera rest this long, takes a cool photo and sees how the camera is after it.</summary>
    private static async Task TakeAfterAsync(FeedBench bench, TimeSpan rest, PartHealth then, string which)
    {
        StoppedCamera.LetItRest(bench, rest);
        await SlowedPhotos.AssertTakenAsync(bench, which);
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(then), which);
    }
}
