using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Warmth;
using Nagwag.Devices.Drivers.Tests.Camera.Pace;

namespace Nagwag.Devices.Drivers.Tests.Camera.Cooling.Unread;

/// <summary>
/// What a camera does after the photo it took for itself, when it was stopped only because neither chip could be read.
/// That the photo came is enough to go on slowed, with or without a number, and never enough to be open again.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class AfterBothLostTests
{
    private static readonly TimeSpan TwoMinutes = TimeSpan.FromMinutes(2);

    /// <summary>
    /// That photo has no number and neither have the ten after it. The camera is slowed for the reading that is still
    /// lost: one photo in ten seconds for whoever asks, and never open.
    /// </summary>
    [Test]
    public async Task NoPhotoHasANumber_AndItGoesOnSlowed_NeverOpen()
    {
        var bench = await AfterItsPhotoAsync(null);

        for (int photo = 1; photo <= 10; photo++)
        {
            Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.HeatUnread)));
            Assert.That(await CameraBench.OutcomeOfAsync(bench.Hardware.OpenAsync(CancellationToken.None)),
                OpenCameraWatch.KeptClosed());
            bench.Clock.Advance(SlowedPhotos.Rest - SlowedPhotos.Second);
            await SlowedPhotos.AssertRefusedAsync(bench, secondsLeft: 1);
            bench.Clock.Advance(SlowedPhotos.Second);
            await SlowedPhotos.AssertTakenAsync(bench, $"photo {photo}");
        }

        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.HeatUnread)));
        Assert.That(bench.Port.Openings, Is.EqualTo(1), "only the start's own");
    }

    /// <summary>
    /// What that photo says decides. A number under 50 leaves the camera slowed as after any stop, a cool one too. From
    /// 50 on it was read too hot. None, or one no camera can have, is still a lost reading.
    /// </summary>
    [TestCase(44, PartCondition.Degraded, PartReason.Overheated)]
    [TestCase(47, PartCondition.Degraded, PartReason.Overheated)]
    [TestCase(49, PartCondition.Degraded, PartReason.Overheated)]
    [TestCase(50, PartCondition.Unavailable, PartReason.Overheated)]
    [TestCase(0, PartCondition.Degraded, PartReason.HeatUnread)]
    [TestCase(-20, PartCondition.Degraded, PartReason.HeatUnread)]
    public async Task ItsNumber_DecidesWhatFollows(double celsius, PartCondition condition, PartReason reason)
    {
        var bench = await AfterItsPhotoAsync(celsius);

        Assert.That(await bench.ModuleAsync(),
            Is.EqualTo(new PartHealth(DevicePart.CameraModule, condition, reason)));
    }

    /// <summary>
    /// The camera says it is cool, with that photo or with the next one. Though it was cool long before the stop too,
    /// it is well only when its numbers have been cool for 2 minutes since.
    /// </summary>
    [TestCase(40, PartReason.Overheated)]
    [TestCase(null, PartReason.HeatUnread)]
    public async Task CoolNumbersAgain_MakeItWellAfterTwoMinutes(double? first, PartReason meanwhile)
    {
        var bench = await AfterItsPhotoAsync(first);
        if (first is null) await TakeTheNextAsync(bench);

        for (var passed = SlowedPhotos.Rest; passed < TwoMinutes; passed += SlowedPhotos.Rest)
        {
            await TakeTheNextAsync(bench);
            Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(meanwhile)), $"after {passed}");
        }

        await TakeTheNextAsync(bench);
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
    }

    /// <summary>One photo of the slowed camera says 50, and it is stopped at once, as read too hot.</summary>
    [Test]
    public async Task APhotoThatSaysFifty_StopsItAtOnce()
    {
        var bench = await AfterItsPhotoAsync(null);

        await TakeTheNextAsync(bench, celsius: 50);

        Assert.That(await bench.ModuleAsync(), Is.EqualTo(StoppedCamera.Overheated));
    }

    /// <summary>
    /// The Pi falls silent again while the photos still have no number, so both are lost anew. The camera is off again,
    /// for ten more minutes.
    /// </summary>
    [Test]
    public async Task ThePiIsLostAgain_AndItIsOffForTenMoreMinutes()
    {
        var bench = await AfterItsPhotoAsync(null);
        bench.Pi.StopAnswering();
        StoppedCamera.LetItRest(bench, TimeSpan.FromSeconds(40));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(StoppedCamera.Unread), "both lost again");
        bench.Pi.Say(40);

        var stills = await StoppedCamera.WatchAsync(bench, StoppedCamera.Rest);

        Assert.That(stills, Has.Count.EqualTo(1));
        Assert.That(stills[0], Is.GreaterThan(StoppedCamera.Rest - TimeSpan.FromSeconds(10)));
    }

    /// <summary>
    /// The camera was too warm before both were lost. A photo without a number doesn't end that, so it is too warm
    /// again, and slowed.
    /// </summary>
    [Test]
    public async Task ItWasTooWarmBefore_AndIsSoAgain()
    {
        var bench = await AfterItsPhotoAsync(null, before: 48);

        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.Overheated)));
    }

    /// <summary>
    /// The Pi's chip can't be read and the camera has rested an hour. A camera at rest has no number, and that isn't a
    /// lost one: a single photo still comes, never an opening, and what it says decides.
    /// </summary>
    [TestCase(40, PartCondition.Degraded, PartReason.HeatUnread)]
    [TestCase(48, PartCondition.Degraded, PartReason.Overheated)]
    [TestCase(50, PartCondition.Unavailable, PartReason.Overheated)]
    [TestCase(null, PartCondition.Unavailable, PartReason.HeatUnread)]
    public async Task AtRestBesideASilentPi_APhotoStillComes_AndDecides(double? celsius, PartCondition condition,
        PartReason reason)
    {
        var bench = await FeedBench.RestingAsync();
        bench.Pi.StopAnswering();
        StoppedCamera.LetItRest(bench, TimeSpan.FromHours(1));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.HeatUnread)), "at rest");

        bench.Stills.SetSensorCelsius(celsius);
        await SlowedPhotos.AssertTakenAsync(bench, "the photo after an hour");

        Assert.That(await bench.ModuleAsync(),
            Is.EqualTo(new PartHealth(DevicePart.CameraModule, condition, reason)));
        Assert.That(bench.Port.Openings, Is.EqualTo(1), "only the start's own");
    }

    /// <summary>
    /// A camera stopped as neither could be read, right after its own photo, which said this. The Pi is cool, and the
    /// photos before the stop said this other number.
    /// </summary>
    private static async Task<FeedBench> AfterItsPhotoAsync(double? celsius, double before = 40)
    {
        var bench = await StoppedCamera.WithBothLostAsync(before);
        bench.Pi.Say(40);
        StoppedCamera.LetItRest(bench, StoppedCamera.Rest);
        bench.Stills.SetSensorCelsius(celsius);
        await StoppedCamera.TakeTheCoolingPhotoAsync(bench);
        return bench;
    }

    /// <summary>Lets the slowed camera rest its ten seconds and takes the next photo, which says this.</summary>
    private static async Task TakeTheNextAsync(FeedBench bench, double celsius = 40)
    {
        bench.Stills.SetSensorCelsius(celsius);
        bench.Clock.Advance(SlowedPhotos.Rest);
        await SlowedPhotos.AssertTakenAsync(bench, $"the photo that says {celsius}");
    }
}
