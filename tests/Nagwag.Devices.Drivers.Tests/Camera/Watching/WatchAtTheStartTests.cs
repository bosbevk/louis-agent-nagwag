using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Watch;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Watch;

namespace Nagwag.Devices.Drivers.Tests.Camera.Watching;

/// <summary>
/// The watch comes before the driver's first photo, the start's own too. With no watch there is no photo at all, and
/// the start waits for its first round, 2 seconds at most, before it takes one.
/// </summary>
public sealed class WatchAtTheStartTests
{
    /// <summary>
    /// A watch that can't start leaves the camera unproved: no still was taken, nothing was opened, and whoever asks
    /// for a photo hears why.
    /// </summary>
    [Test]
    public async Task AWatchThatCantStart_MeansNoPhotoAtAll()
    {
        // One that was stopped before throws as it is started.
        var camera = new WatchedCamera();
        await camera.Watch.StopAsync();

        var qualification = await CameraBench.OutcomeOfAsync(camera.Driver.QualifyAsync(CancellationToken.None));
        var photo = await CameraBench.OutcomeOfAsync(camera.AskForAPhotoAsync());
        var module = await camera.ModuleAsync();
        camera.Clock.Advance(TimeSpan.FromMinutes(11));
        await camera.Driver.TakeTrialAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(qualification, CameraBench.FailedAsTheModule(PartReason.HeatUnread));
            Assert.That(photo, CameraBench.FailedAsTheModule(PartReason.HeatUnread));
            Assert.That(module, Is.EqualTo(
                new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.HeatUnread)));
            Assert.That((camera.Stills.StillsStarted, camera.Port.Openings), Is.EqualTo((0, 0)),
                "stills taken and openings, eleven minutes later too");
        });
    }

    /// <summary>
    /// The start hangs before its watch goes, and the service gives up on it and tells the camera so. An hour later
    /// there is no watch still, and no trial and no photo. Then the start ends, late and with no photo of its own, and
    /// one trial brings the camera back.
    /// </summary>
    [Test]
    public async Task AStartThatHangsBeforeItsWatch_TakesNoPhoto_AndIsBackByATrialOnceItEnds()
    {
        var camera = new WatchedCamera();
        var held = new HeldTimers(camera.Clock);
        var watch = new HeatWatch(camera.Heat, new PiTemperatureReader(camera.Pi, camera.Clock), camera.Power, held);
        var driver = new CameraDriver(camera.Stills, watch, camera.Journal, camera.Clock);
        using var deadline = new CancellationTokenSource();
        var qualifying = Task.Run(() => driver.QualifyAsync(deadline.Token));
        await WatchBench.AssertBecomesAsync(() => held.IsReached, "the start never came to its watch");

        await deadline.CancelAsync();
        driver.KeepTimeout([DevicePart.CameraModule]);
        camera.Clock.Advance(TimeSpan.FromHours(1));
        bool dueUnwatched = driver.IsTrialDue;
        await driver.TakeTrialAsync(CancellationToken.None);
        int stillsUnwatched = camera.Stills.StillsStarted;

        held.LetGo();
        var start = await CameraBench.OutcomeOfAsync(qualifying);
        int stillsOfTheStart = camera.Stills.StillsStarted;
        await WatchBench.AssertBecomesAsync(() => camera.Heat.LastRoundEndedAt is not null, "no round ended");
        var trial = await CameraBench.OutcomeOfAsync(driver.TakeTrialAsync(CancellationToken.None));
        var after = await driver.CheckHealthAsync(CancellationToken.None);
        await driver.StopAsync(CancellationToken.None);

        Assert.That((dueUnwatched, stillsUnwatched), Is.EqualTo((false, 0)), "with no watch");
        Assert.That(start, Is.InstanceOf<OperationCanceledException>());
        Assert.That(stillsOfTheStart, Is.Zero, "the late start's own");
        Assert.That((trial, camera.Stills.StillsStarted), Is.EqualTo(((Exception?)null, 1)), "the trial");
        Assert.That(after, Is.EqualTo(new[] { PartHealth.Ok(DevicePart.CameraModule) }));
    }

    /// <summary>
    /// The start is given up on while it waits for the first round of its watch, and the camera is told so, as the
    /// service tells it of a start that is late and of one that broke. Until that round has ended there is no trial and
    /// no photo. Then one trial brings the camera back.
    /// </summary>
    [Test]
    public async Task AStartGivenUpDuringTheFirstRound_IsBackByATrialOnceThatRoundHasEnded()
    {
        var camera = new WatchedCamera();
        var driver = new CameraDriver(camera.Stills, camera.Watch, camera.Journal, camera.Clock);
        using var deadline = new CancellationTokenSource();
        var firstRead = camera.Pi.HangRead();
        var qualifying = driver.QualifyAsync(deadline.Token);
        await WatchBench.ReachAsync(firstRead);

        await deadline.CancelAsync();
        driver.KeepTimeout([DevicePart.CameraModule]);
        var start = await CameraBench.OutcomeOfAsync(qualifying);
        var module = await driver.CheckHealthAsync(CancellationToken.None);
        bool dueUnwatched = driver.IsTrialDue;
        await driver.TakeTrialAsync(CancellationToken.None);
        int stillsUnwatched = camera.Stills.StillsStarted;

        firstRead.LetGo();
        await WatchBench.AssertBecomesAsync(() => camera.Heat.LastRoundEndedAt is not null, "no round ended");
        var trial = await CameraBench.OutcomeOfAsync(driver.TakeTrialAsync(CancellationToken.None));
        var after = await driver.CheckHealthAsync(CancellationToken.None);
        await driver.StopAsync(CancellationToken.None);

        Assert.That(start, Is.InstanceOf<OperationCanceledException>());
        Assert.That(module, Is.EqualTo(new[]
        {
            new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.NoResponse)
        }));
        Assert.That((dueUnwatched, stillsUnwatched), Is.EqualTo((false, 0)), "before the first round ended");
        Assert.That((trial, camera.Stills.StillsStarted), Is.EqualTo(((Exception?)null, 1)), "the trial");
        Assert.That(after, Is.EqualTo(new[] { PartHealth.Ok(DevicePart.CameraModule) }));
    }

    /// <summary>
    /// The start was called off before it got to the camera at all, and the camera is told that it was late. Its watch
    /// begins all the same, so one trial brings the camera back, with the only photo of all.
    /// </summary>
    [Test]
    public async Task AStartCalledOffBeforeItBegan_IsBackByATrial()
    {
        var camera = new WatchedCamera();
        var driver = new CameraDriver(camera.Stills, camera.Watch, camera.Journal, camera.Clock);
        var start = await CameraBench.OutcomeOfAsync(driver.QualifyAsync(new CancellationToken(canceled: true)));
        driver.KeepTimeout([DevicePart.CameraModule]);

        await WatchBench.AssertBecomesAsync(() => camera.Heat.LastRoundEndedAt is not null, "no round ended");
        int stillsOfTheStart = camera.Stills.StillsStarted;
        var taking = driver.TakeTrialAsync(CancellationToken.None);
        var trial = await CameraBench.OutcomeOfAsync(taking);
        var after = await driver.CheckHealthAsync(CancellationToken.None);
        await driver.StopAsync(CancellationToken.None);

        Assert.That(start, Is.InstanceOf<OperationCanceledException>());
        Assert.That(stillsOfTheStart, Is.Zero, "the start's own");
        Assert.That((trial, camera.Stills.StillsStarted), Is.EqualTo(((Exception?)null, 1)), "the trial");
        Assert.That(await taking, Is.True, "it says that its photo came back");
        Assert.That(after, Is.EqualTo(new[] { PartHealth.Ok(DevicePart.CameraModule) }));
    }

    /// <summary>
    /// The first read of the Pi hangs. Until its 2 seconds are over nothing is taken and nothing opened. Then the start
    /// takes one single still, and the camera works, slowed, since nobody can tell yet how warm the Pi is.
    /// </summary>
    [Test]
    public async Task AStartBeforeTheFirstRoundIsOver_OpensNothing()
    {
        var camera = new WatchedCamera();
        var firstRead = camera.Pi.HangRead();
        var qualifying = camera.Driver.QualifyAsync(CancellationToken.None);
        await WatchBench.ReachAsync(firstRead);

        camera.Clock.Advance(HeatLimits.FirstRoundDeadline - WatchBench.OneTick);
        bool waits = await CameraBench.IsStillWaitingAsync(qualifying);
        var usedBefore = camera.Used;
        camera.Clock.Advance(WatchBench.OneTick);
        var qualification = await CameraBench.OutcomeOfAsync(qualifying);
        var module = await camera.ModuleAsync();
        firstRead.LetGo();

        Assert.Multiple(() =>
        {
            Assert.That((waits, usedBefore), Is.EqualTo((true, (0, 0))), "stills and openings before the 2 s are over");
            Assert.That(qualification, Is.Null);
            Assert.That(camera.Used, Is.EqualTo((1, 0)), "stills and openings after them");
            Assert.That(module, Is.EqualTo(
                new PartHealth(DevicePart.CameraModule, PartCondition.Degraded, PartReason.HeatUnread)));
        });
    }

    /// <summary>
    /// The first round reads a Pi that is too hot for any photo, and the start takes none. Beside one that is only too
    /// warm it takes a single still, and opens nothing.
    /// </summary>
    [TestCase(75, 0, PartCondition.Unavailable)]
    [TestCase(70, 1, PartCondition.Degraded)]
    public async Task AStartBesideAWarmPi_GoesByWhatTheFirstRoundRead(
        double celsius, int stills, PartCondition condition)
    {
        var camera = new WatchedCamera();
        camera.Pi.Show(celsius);

        await CameraBench.OutcomeOfAsync(camera.Driver.QualifyAsync(CancellationToken.None));

        Assert.That(camera.Used, Is.EqualTo((stills, 0)), "stills and openings");
        Assert.That(await camera.ModuleAsync(),
            Is.EqualTo(new PartHealth(DevicePart.CameraModule, condition, PartReason.Overheated)));
    }

    /// <summary>
    /// A stop comes while the start waits for the first round. The start ends with no time passing, refused for that
    /// stop, and no photo was taken.
    /// </summary>
    [Test]
    public async Task AStopDuringTheFirstRound_EndsTheStartAtOnce()
    {
        var camera = new WatchedCamera();
        var firstRead = camera.Pi.HangRead();
        var qualifying = camera.Driver.QualifyAsync(CancellationToken.None);
        await WatchBench.ReachAsync(firstRead);

        var stopping = camera.Driver.StopAsync(CancellationToken.None);
        var qualification = await CameraBench.OutcomeOfAsync(qualifying);
        firstRead.LetGo();
        var stopped = await CameraBench.OutcomeOfAsync(stopping);

        Assert.Multiple(() =>
        {
            Assert.That(qualification, CameraBench.FailedAsTheModule(PartReason.ProtectionLockout));
            Assert.That(stopped, Is.Null);
            Assert.That(camera.Used, Is.EqualTo((0, 0)), "stills and openings");
        });
    }

    /// <summary>
    /// Whoever asked for the start gives up while it waits for the first round. It ends with no time passing, as called
    /// off, and with no photo. None was taken, so no rest between two photos holds back the next start.
    /// </summary>
    [Test]
    public async Task ACallerWhoGivesUpDuringTheFirstRound_EndsTheStartAtOnce()
    {
        var camera = new WatchedCamera();
        using var giveUp = new CancellationTokenSource();
        var firstRead = camera.Pi.HangRead();
        var qualifying = camera.Driver.QualifyAsync(giveUp.Token);
        await WatchBench.ReachAsync(firstRead);

        await giveUp.CancelAsync();
        var qualification = await CameraBench.OutcomeOfAsync(qualifying);
        var used = camera.Used;
        var again = camera.Driver.QualifyAsync(CancellationToken.None);
        camera.Clock.Advance(HeatLimits.FirstRoundDeadline);
        var secondStart = await CameraBench.OutcomeOfAsync(again);
        firstRead.LetGo();

        Assert.Multiple(() =>
        {
            Assert.That(qualification, Is.InstanceOf<OperationCanceledException>());
            Assert.That(used, Is.EqualTo((0, 0)), "stills and openings");
            Assert.That(secondStart, Is.Null, "the next start");
        });
    }

    /// <summary>
    /// The driver was stopped before it was ever asked to qualify. It says that it was stopped, and not that its heat
    /// can't be watched.
    /// </summary>
    [Test]
    public async Task AStoppedDriver_IsRefusedForItsStop()
    {
        var camera = new WatchedCamera();
        await camera.Driver.StopAsync(CancellationToken.None);

        Assert.That(await CameraBench.OutcomeOfAsync(camera.Driver.QualifyAsync(CancellationToken.None)),
            CameraBench.FailedAsTheModule(PartReason.ProtectionLockout));
        Assert.That(camera.Pi.StartedReads, Is.Zero);
    }

    /// <summary>
    /// A clock that holds whoever asks it for a timer until the test lets go, so a watch over it hangs as it starts.
    /// </summary>
    private sealed class HeldTimers(TimeProvider clock) : TimeProvider
    {
        private readonly TaskCompletionSource _letGo = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private volatile bool _isReached;

        /// <summary>Whether somebody has asked for a timer.</summary>
        public bool IsReached => _isReached;

        /// <inheritdoc />
        public override long TimestampFrequency => clock.TimestampFrequency;

        /// <summary>Gives every timer from now on at once, the held one too.</summary>
        public void LetGo() => _letGo.TrySetResult();

        /// <inheritdoc />
        public override DateTimeOffset GetUtcNow() => clock.GetUtcNow();

        /// <inheritdoc />
        public override long GetTimestamp() => clock.GetTimestamp();

        /// <inheritdoc />
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            _isReached = true;
            _letGo.Task.Wait();
            return clock.CreateTimer(callback, state, dueTime, period);
        }
    }
}
