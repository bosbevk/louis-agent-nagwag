using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Bench;
using Nagwag.Devices.Drivers.Tests.Camera.Pace;

namespace Nagwag.Devices.Drivers.Tests.Camera.Cooling;

/// <summary>
/// A camera that was too hot at its start proves itself by the photo after its rest, with nobody starting it again. One
/// whose first photo failed stays down until the next start, hot or not.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
[TestFixture(DrivenCamera.ThatCanStayOpen)]
[TestFixture(DrivenCamera.OfSingleStills)]
public sealed class HotStartTests(DrivenCamera camera)
{
    /// <summary>The first photo there can be: the first look comes a round after the start.</summary>
    private static readonly TimeSpan FirstPhoto = StoppedCamera.Round + StoppedCamera.Rest;

    /// <summary>
    /// The Pi is too hot at the start and cool a minute later. The start takes nothing. The photo ten minutes on is the
    /// camera's first proof, and callers get theirs from then on, slowed.
    /// </summary>
    [Test]
    public async Task StartedTooHot_ItComesBackByItself()
    {
        var bench = await StartedTooHotAsync();

        var stills = await StoppedCamera.WatchAsync(bench, FirstPhoto);

        Assert.That(stills, Is.EqualTo(new[] { FirstPhoto }));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.Overheated)));
        bench.Clock.Advance(SlowedPhotos.Rest);
        await SlowedPhotos.AssertTakenAsync(bench, "a caller's photo");
        Assert.That(bench.Port.Openings, Is.Zero);
    }

    /// <summary>
    /// After such a start that photo fails. That is no failed start: ten more minutes of rest bring the next one.
    /// </summary>
    [Test]
    public async Task ItsPhotoFails_AndTheNextOneStillComes()
    {
        var bench = await StartedTooHotAsync();
        bench.Stills.Fail(CameraCause.ExitFailed);
        var failed = await StoppedCamera.WatchAsync(bench, FirstPhoto);
        bench.Stills.Mend();

        var next = await StoppedCamera.WatchAsync(bench, FirstPhoto);

        Assert.That((failed, next), Is.EqualTo((new[] { FirstPhoto }, new[] { FirstPhoto })));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.Overheated)));
    }

    /// <summary>
    /// After such a start that photo's caller leaves, and it comes whole and cool all the same. That ends the stop, but
    /// proves nothing to anybody. So one more photo comes 30 seconds later, and by that the camera is back.
    /// </summary>
    [Test]
    public async Task ItsPhotoWasCalledOff_ButCameWholeAndCool_AndTheNextOneProvesIt()
    {
        var bench = await StartedTooHotAsync();
        StoppedCamera.LetItRest(bench, StoppedCamera.Rest);
        using var callOff = new CancellationTokenSource();
        var held = bench.Stills.HoldPastItsCallOff();
        var trial = bench.Driver.TakeTrialAsync(callOff.Token);
        await CameraBench.ReachedAsync(held);
        await callOff.CancelAsync();
        held.Release();
        Assert.That(await CameraBench.OutcomeOfAsync(trial), Is.InstanceOf<OperationCanceledException>());

        var next = await StoppedCamera.WatchAsync(bench, TimeSpan.FromMinutes(2));

        Assert.That(next, Is.EqualTo(new[] { CameraModuleState.FailureHoldOff }));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.Overheated)));
    }

    /// <summary>
    /// The start was cool and its photo failed. In the hour after it nothing is tried, and nothing is after the camera
    /// got too hot and cooled down either.
    /// </summary>
    [Test]
    public async Task AStartWhosePhotoFailed_IsOwedNothing([Values] bool getsTooHotLater)
    {
        // The two cameras prove themselves each in its own way, and both ways fail here.
        var bench = new FeedBench(camera);
        bench.Port.FailOpenings(new CaptureFailedException(CameraCause.ExitFailed));
        bench.Stills.Fail(CameraCause.ExitFailed);
        var start = await CameraBench.OutcomeOfAsync(bench.Driver.QualifyAsync(CancellationToken.None));
        bench.Port.FailOpenings(null);
        bench.Stills.Mend();
        var (stills, openings) = bench.Started;
        if (getsTooHotLater) await StoppedCamera.StopAsync(bench);

        await StoppedCamera.WatchAsync(bench, TimeSpan.FromHours(1));

        Assert.That(start, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
        Assert.That(stills + openings, Is.EqualTo(1), "the start's own proof");
        Assert.That(bench.Started, Is.EqualTo((stills, openings)), "in the hour after it");
    }

    /// <summary>
    /// The Pi's chip can't be read at the start, and the start's one photo has no number. That photo proved the camera,
    /// but nobody can tell how warm it is, so it is off. Once the Pi is back it comes back by itself, slowed.
    /// </summary>
    [Test]
    public async Task StartedWithNeitherRead_ItComesBackByItself()
    {
        var bench = new FeedBench(camera);
        bench.Pi.StopAnswering();
        bench.Clock.Advance(TimeSpan.FromSeconds(50));
        bench.Stills.SetSensorCelsius(null);
        var start = await CameraBench.OutcomeOfAsync(bench.Driver.QualifyAsync(CancellationToken.None));
        var after = await bench.ModuleAsync();
        bench.Pi.Say(40);

        var stills = await StoppedCamera.WatchAsync(bench, FirstPhoto);

        Assert.That((start, after), Is.EqualTo(((Exception?)null, StoppedCamera.Unread)));
        Assert.That(stills, Is.EqualTo(new[] { FirstPhoto }));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.HeatUnread)));
        Assert.That(bench.Port.Openings, Is.Zero);
    }

    /// <summary>A camera whose start came to nothing beside a Pi that was too hot, and is cool from now on.</summary>
    private async Task<FeedBench> StartedTooHotAsync()
    {
        var bench = new FeedBench(camera);
        bench.Pi.Say(HeatLimits.Highest.Pi.Stop);
        var start = await CameraBench.OutcomeOfAsync(bench.Driver.QualifyAsync(CancellationToken.None));
        bench.Pi.Say(64);

        Assert.That(start, CameraBench.FailedAsTheModule(PartReason.Overheated));
        Assert.That(bench.Started, Is.EqualTo((0, 0)), "nothing at the start");
        return bench;
    }
}
