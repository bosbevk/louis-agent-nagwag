using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;

namespace Nagwag.Devices.Drivers.Tests.Camera.Cooling;

/// <summary>
/// A camera that its heat has stopped, as the device goes on beside it: a look at its power every 10 seconds, and
/// every second somebody asks whether a trial is due and takes it.
/// </summary>
internal static class StoppedCamera
{
    /// <summary>How far apart the looks at its power are.</summary>
    public static readonly TimeSpan Round = TimeSpan.FromSeconds(10);

    /// <summary>The smallest step of the clock.</summary>
    public static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>How long it rests before the photo that may end the stop.</summary>
    public static readonly TimeSpan Rest = HeatLimits.RestAfterStop;

    /// <summary>What it says of itself.</summary>
    public static readonly PartHealth Overheated =
        new(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.Overheated);

    /// <summary>What it says of itself when nobody could tell how warm it is.</summary>
    public static readonly PartHealth Unread =
        new(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.HeatUnread);

    /// <summary>
    /// A camera at rest whose photos said this of its warmth, until the Pi's chip fell silent and the photo taken just
    /// now came without a number. That stopped it, its photos go on without one, and the Pi is silent still.
    /// </summary>
    public static async Task<FeedBench> WithBothLostAsync(double before = 40)
    {
        var bench = await FeedBench.RestingAsync();
        bench.Stills.SetSensorCelsius(before);
        bench.Clock.Advance(Round);
        Assert.That(await bench.OutcomeOfAPhotoAsync(), Is.Null, "the photo with a number");

        bench.Pi.StopAnswering();
        bench.Clock.Advance(TimeSpan.FromSeconds(50));
        bench.Stills.SetSensorCelsius(null);
        Assert.That(await bench.OutcomeOfAPhotoAsync(), Is.Null, "the photo without one");
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(Unread), "it was stopped first");
        return bench;
    }

    /// <summary>
    /// A camera at rest that was well, and was stopped just now by one reading of the Pi's chip, which is cool again
    /// at once. Nobody has looked at its power yet.
    /// </summary>
    public static async Task<FeedBench> StoppedByThePiAsync()
    {
        var bench = await FeedBench.RestingAsync();
        await StopAsync(bench);
        return bench;
    }

    /// <summary>One reading of the Pi's chip stops this camera, and the next one is cool again.</summary>
    public static async Task StopAsync(FeedBench bench)
    {
        bench.Pi.Say(HeatLimits.Highest.Pi.Stop);
        bench.Pi.Say(40);
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(Overheated), "it was stopped first");
    }

    /// <summary>
    /// Looks at its power now and once a round for this long, and finds it off each time. Nobody asks for a trial
    /// meanwhile, and at the end the clock stands exactly this much later.
    /// </summary>
    public static void LetItRest(FeedBench bench, TimeSpan time)
    {
        bench.LookAtThePower(CameraPowerStatus.Off);
        for (var left = time; left > TimeSpan.Zero; left -= Round)
        {
            bench.Clock.Advance(left < Round ? left : Round);
            if (left >= Round) bench.LookAtThePower(CameraPowerStatus.Off);
        }
    }

    /// <summary>
    /// Lets this much time pass as the device does, its first look a round from now, and gives how long after now each
    /// single still was started. None of them may hang.
    /// </summary>
    public static async Task<IReadOnlyList<TimeSpan>> WatchAsync(FeedBench bench, TimeSpan time,
        CameraPowerStatus power = CameraPowerStatus.Off)
    {
        List<TimeSpan> stills = [];
        var second = TimeSpan.FromSeconds(1);
        for (var passed = second; passed <= time; passed += second)
        {
            bench.Clock.Advance(second);
            if (passed.Ticks % Round.Ticks == 0) bench.LookAtThePower(power);
            if (!bench.Driver.IsTrialDue) continue;

            int before = bench.Stills.StillsStarted;
            await CameraBench.OutcomeOfAsync(bench.Driver.TakeTrialAsync(CancellationToken.None));
            if (bench.Stills.StillsStarted > before) stills.Add(passed);
        }

        return stills;
    }

    /// <summary>Takes the trial that is due now, and sees it come back by one single still and no opening.</summary>
    public static async Task TakeTheCoolingPhotoAsync(FeedBench bench)
    {
        var (stills, openings) = (bench.Stills.StillsStarted, bench.Port.Openings);
        Assert.That(bench.Driver.IsTrialDue, Is.True, "the cooling photo is due");

        Assert.That(await CameraBench.OutcomeOfAsync(bench.Driver.TakeTrialAsync(CancellationToken.None)), Is.Null);

        Assert.That((bench.Stills.StillsStarted, bench.Port.Openings), Is.EqualTo((stills + 1, openings)));
    }

    /// <summary>
    /// Asks the device's way for the photo now, and sees that none is due and none is taken.
    /// </summary>
    public static async Task AssertNoneIsDueAsync(FeedBench bench, string when)
    {
        var (stills, openings) = (bench.Stills.StillsStarted, bench.Port.Openings);

        Assert.That(bench.Driver.IsTrialDue, Is.False, when);
        await CameraBench.OutcomeOfAsync(bench.Driver.TakeTrialAsync(CancellationToken.None));

        Assert.That((bench.Stills.StillsStarted, bench.Port.Openings), Is.EqualTo((stills, openings)), when);
    }
}
