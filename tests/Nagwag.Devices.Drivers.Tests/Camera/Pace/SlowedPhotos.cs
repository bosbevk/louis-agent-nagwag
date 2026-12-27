using Nagwag.Devices.Contract.Camera.HeldBack;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Bench;
using NUnit.Framework.Constraints;

namespace Nagwag.Devices.Drivers.Tests.Camera.Pace;

/// <summary>What a camera slowed by its heat says of itself, and what a caller who comes too early hears.</summary>
internal static class SlowedPhotos
{
    /// <summary>How long it rests between two photos.</summary>
    public static readonly TimeSpan Rest = HeatLimits.RestBetweenSlowedPhotos;

    /// <summary>One second.</summary>
    public static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    /// <summary>A camera that is slowed for this reason and works.</summary>
    public static PartHealth Degraded(PartReason reason) =>
        new(DevicePart.CameraModule, PartCondition.Degraded, reason);

    /// <summary>A camera at rest, qualified by its start's own photo just now, that is too warm to be open.</summary>
    public static async Task<FeedBench> TooWarmAsync(DrivenCamera camera = DrivenCamera.ThatCanStayOpen)
    {
        var bench = await FeedBench.RestingAsync(camera);
        bench.Pi.Say(HeatLimits.Highest.Pi.Warm);
        return bench;
    }

    /// <summary>A camera that is too warm to be open and may take its photo now.</summary>
    public static async Task<FeedBench> TooWarmAndRestedAsync(DrivenCamera camera = DrivenCamera.ThatCanStayOpen)
    {
        var bench = await TooWarmAsync(camera);
        bench.Clock.Advance(Rest);
        return bench;
    }

    /// <summary>The refusal of a photo asked for before its time, with this many seconds left.</summary>
    public static IResolveConstraint TooSoon(int secondsLeft) =>
        Is.TypeOf<CameraHeldBackException>()
            .With.Property(nameof(CameraHeldBackException.Why)).EqualTo(HeldBackWhy.TooSoon)
            .And.Property(nameof(CameraHeldBackException.SecondsLeft)).EqualTo(secondsLeft);

    /// <summary>Asks the driver for a photo, and sees it come by one more single still.</summary>
    public static async Task AssertTakenAsync(FeedBench bench, string which)
    {
        int stills = bench.Stills.StillsStarted;

        Assert.That(await bench.OutcomeOfAPhotoAsync(), Is.Null, which);
        Assert.That(bench.Stills.StillsStarted, Is.EqualTo(stills + 1), which);
    }

    /// <summary>
    /// Asks the driver for a photo, and sees it refused with this many seconds left, with nothing started for it.
    /// </summary>
    public static async Task AssertRefusedAsync(FeedBench bench, int secondsLeft)
    {
        var (stills, openings) = (bench.Stills.StillsStarted, bench.Port.Openings);

        Assert.That(await bench.OutcomeOfAPhotoAsync(), TooSoon(secondsLeft));
        Assert.That((bench.Stills.StillsStarted, bench.Port.Openings), Is.EqualTo((stills, openings)));
    }
}
