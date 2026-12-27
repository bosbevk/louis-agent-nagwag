using Nagwag.Devices.Contract.Camera.HeldBack;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Emulators.Camera;
using NUnit.Framework.Constraints;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Warmth;

/// <summary>Lets time pass over an open camera, and sees whether and when that camera closes by itself.</summary>
internal static class OpenCameraWatch
{
    /// <summary>
    /// Opens the camera with a first picture that says this of its warmth, and gives its feed, which goes on saying so.
    /// </summary>
    public static async Task<PretendCameraFeed> OpenSayingAsync(FeedBench bench, double? celsius)
    {
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        var feed = await bench.FeedAsync(1);
        feed.SetSensorCelsius(celsius);
        return await bench.FinishOpeningAsync(opening, opening: 1);
    }

    /// <summary>
    /// Sends one picture after another for this long at most, and gives how long it took until the camera's only
    /// program was told to end, or none when it is open still.
    /// </summary>
    public static async Task<TimeSpan?> TimeToItsClosingAsync(FeedBench bench, TimeSpan atMost)
    {
        for (var passed = FeedBench.Pace; passed <= atMost; passed += FeedBench.Pace)
        {
            int read = bench.Port.PicturesRead + 1;
            bench.Clock.Advance(FeedBench.Pace);
            await AssertDealtWithAsync(bench, read);
            if (bench.Port.ClosingReached.IsCompleted) return passed;
        }

        return null;
    }

    /// <summary>
    /// Waits until this picture was dealt with or the camera is told to end. It never sleeps in between, since a visit
    /// of an hour is thousands of pictures.
    /// </summary>
    private static async Task AssertDealtWithAsync(FeedBench bench, int picture)
    {
        long since = TimeProvider.System.GetTimestamp();
        while (!bench.Port.ClosingReached.IsCompleted && !bench.Port.HasDealtWith(picture))
        {
            Assert.That(TimeProvider.System.GetElapsedTime(since), Is.LessThan(TimeSpan.FromSeconds(5)),
                "the picture was never dealt with");
            await Task.Yield();
        }
    }

    /// <summary>Waits until the camera's program is gone and the camera knows it.</summary>
    public static async Task AssertGoneAsync(FeedBench bench)
    {
        Assert.That(await CameraBench.OutcomeOfAsync(bench.Hardware.CloseAsync()), Is.Null, "it wouldn't end");
        Assert.That(bench.Port.Programs, Is.Zero);
    }

    /// <summary>The refusal of a camera that works, and may only not be open now.</summary>
    public static IResolveConstraint KeptClosed() =>
        Is.TypeOf<CameraHeldBackException>()
            .With.Property(nameof(CameraHeldBackException.Why)).EqualTo(HeldBackWhy.KeptClosed);

    /// <summary>What nothing went wrong with: no failure of a program and no still beside another program.</summary>
    public static void AssertNothingWentWrong(FeedBench bench) => Assert.Multiple(() =>
    {
        Assert.That(bench.Hardware.Lost, Is.Null, "a loss was kept");
        Assert.That(bench.Port.MostPrograms, Is.EqualTo(1), "two programs at once");
        Assert.That(bench.WatchedStills.MetTheFeed, Is.False, "a still beside the open camera's program");
        Assert.That(bench.Journal.Notes.Select(note => note.Failure), Is.All.Null, "a failure was noted");
    });
}
