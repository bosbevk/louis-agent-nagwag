using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Bench;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Rigs;

namespace Nagwag.Devices.Drivers.Tests.Camera.Cooling;

/// <summary>
/// A camera that got too hot takes no photo for anybody. Once it has rested ten minutes beside a cool Pi it owes one
/// for itself, and not a moment before. A camera that can stay open and one of single stills alone are the same here.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0006-what-nagwag-may-do-alone.md">decision record 0006: what Nagwag may do alone</seealso>
[TestFixture(DrivenCamera.ThatCanStayOpen)]
[TestFixture(DrivenCamera.OfSingleStills)]
public sealed class StoppedForHeatTests(DrivenCamera camera)
{
    /// <summary>What the Pi's chip says at the end of the rest.</summary>
    public enum PiThen
    {
        /// <summary>A little less than what is cool enough.</summary>
        JustUnder,

        /// <summary>The very number that isn't cool enough any more.</summary>
        AtTheLimit,

        /// <summary>Nothing, for a minute already.</summary>
        CantBeRead
    }

    /// <summary>
    /// A still failed, and then the camera got too hot. A minute later its rest after that failure is long over, but
    /// not the one the heat asks for, so no trial is owed.
    /// </summary>
    [Test]
    public async Task AFailureHeld_AndTheHeatStopOn_OwesNoTrial_OnceTheThirtySecondRestIsOver()
    {
        var bench = await FeedBench.RestingAsync(camera);
        bench.Stills.Fail(CameraCause.ExitFailed);
        Assert.That(await bench.OutcomeOfAPhotoAsync(), CameraBench.FailedAsTheModule(PartReason.HardwareFault));
        bench.Stills.Mend();
        await StoppedCamera.StopAsync(bench);

        StoppedCamera.LetItRest(bench, CameraModuleState.FailureHoldOff * 2);

        await StoppedCamera.AssertNoneIsDueAsync(bench, "a minute on");
    }

    /// <summary>
    /// Somebody asks for a photo or how light it is, a minute into the stop and just as the camera may take its own.
    /// Each is refused as too hot, and no still is started.
    /// </summary>
    [Test]
    public async Task WhoeverAsks_IsRefused_AlsoOnceItMayTakeItsOwn([Values(1, 10)] int minutes)
    {
        var bench = await StoppedCamera.StoppedByThePiAsync(camera);
        var before = bench.Started;
        StoppedCamera.LetItRest(bench, TimeSpan.FromMinutes(minutes));

        var photo = await bench.OutcomeOfAPhotoAsync();
        var scene = await CameraBench.OutcomeOfAsync(bench.Driver.ReadSceneLightAsync(CancellationToken.None));

        Assert.That(photo, CameraBench.FailedAsTheModule(PartReason.Overheated), "a photo");
        Assert.That(scene, CameraBench.FailedAsTheModule(PartReason.Overheated), "a scene read");
        Assert.That(bench.Started, Is.EqualTo(before));
    }

    /// <summary>
    /// The ten minutes are ten to the tick, from the first look that saw the camera off, though the board's time of day
    /// jumps an hour in the middle.
    /// </summary>
    [Test]
    public async Task TheTenMinutes_AreCountedToTheTick_WhateverTheTimeOfDayDoes([Values(-1, 0, 1)] int hours)
    {
        var bench = await StoppedCamera.StoppedByThePiAsync(camera);
        bench.Clock.Advance(TimeSpan.FromSeconds(7));
        StoppedCamera.LetItRest(bench, StoppedCamera.Rest / 2);
        bench.Clock.Jump(TimeSpan.FromHours(hours));

        StoppedCamera.LetItRest(bench, StoppedCamera.Rest / 2 - StoppedCamera.Tick);
        await StoppedCamera.AssertNoneIsDueAsync(bench, "a tick too early");

        bench.Clock.Advance(StoppedCamera.Tick);
        await StoppedCamera.TakeTheCoolingPhotoAsync(bench);
    }

    /// <summary>
    /// The camera has rested its ten minutes. It takes its photo only beside a Pi whose chip is known to be cool
    /// enough, never at the limit itself and never blind.
    /// </summary>
    [Test]
    public async Task AfterTheRest_ThePiDecides([Values] PiThen pi)
    {
        var bench = await StoppedCamera.StoppedByThePiAsync(camera);
        StoppedCamera.LetItRest(bench, StoppedCamera.Rest - TimeSpan.FromMinutes(1));
        if (pi is PiThen.CantBeRead) bench.Pi.StopAnswering();
        else bench.Pi.Say(HeatLimits.Highest.Pi.Back - (pi is PiThen.JustUnder ? 0.001 : 0));

        StoppedCamera.LetItRest(bench, TimeSpan.FromMinutes(1));

        if (pi is PiThen.JustUnder) await StoppedCamera.TakeTheCoolingPhotoAsync(bench);
        else await StoppedCamera.AssertNoneIsDueAsync(bench, "after ten minutes of rest");
    }

    /// <summary>
    /// The camera has rested its ten minutes beside a cool Pi, and then the watch over its heat hangs in its look for
    /// somebody else's program. The photo may still come 32 seconds after the last round that ended. A tick more and
    /// none does, until a round ends again.
    /// </summary>
    [Test]
    public async Task WhileTheWatchHangs_NoneComes_UntilARoundEndsAgain([Values] bool isATickMore)
    {
        var bench = await StoppedCamera.StoppedByThePiAsync(camera);
        StoppedCamera.LetItRest(bench, StoppedCamera.Rest);
        long lastRound = bench.Heat.LastRoundEndedAt ?? 0;

        // The hung round has read the Pi already, so its cool number is still young and only the watch is old.
        bench.Pi.GetStuck(StuckRound.AfterItsReading);
        bench.Clock.Advance(TimeSpan.FromSeconds(32) - bench.Clock.GetElapsedTime(lastRound));
        if (isATickMore)
        {
            bench.Clock.Advance(StoppedCamera.Tick);
            await StoppedCamera.AssertNoneIsDueAsync(bench, "nobody watches it any more");
            bench.Pi.ComeLoose();
        }

        await StoppedCamera.TakeTheCoolingPhotoAsync(bench);
    }

    /// <summary>
    /// A camera that had rested for an hour when the Pi stopped it rests ten minutes more, so one cool reading of the
    /// Pi right after a hot one brings no photo.
    /// </summary>
    [Test]
    public async Task ACameraAtRestWhenItIsStopped_RestsTenMinutesFromThere()
    {
        var bench = await FeedBench.RestingAsync(camera);
        StoppedCamera.LetItRest(bench, TimeSpan.FromHours(1));
        await StoppedCamera.StopAsync(bench);

        await StoppedCamera.AssertNoneIsDueAsync(bench, "at the first cool reading");
        StoppedCamera.LetItRest(bench, StoppedCamera.Rest - StoppedCamera.Tick);
        await StoppedCamera.AssertNoneIsDueAsync(bench, "a tick too early");

        bench.Clock.Advance(StoppedCamera.Tick);
        await StoppedCamera.TakeTheCoolingPhotoAsync(bench);
    }

    /// <summary>
    /// While the camera is seen on, or nobody can tell, it doesn't rest. In the hour after that it takes no photo.
    /// </summary>
    [Test]
    public async Task ACameraNobodySawOff_TakesNoPhoto(
        [Values(CameraPowerStatus.NotKnown, CameraPowerStatus.On)] CameraPowerStatus power)
    {
        var bench = await StoppedCamera.StoppedByThePiAsync(camera);
        var before = bench.Started;

        await StoppedCamera.WatchAsync(bench, TimeSpan.FromHours(1), power);

        Assert.That(bench.Started, Is.EqualTo(before));
    }

    /// <summary>
    /// The service ends while the camera takes that photo. The photo is called off and the stop comes back at once, and
    /// nothing is due or taken in the hour after it.
    /// </summary>
    [Test]
    public async Task TheServiceEndsDuringThatPhoto_AndNoneComesAfter()
    {
        var bench = await StoppedCamera.StoppedByThePiAsync(camera);
        StoppedCamera.LetItRest(bench, StoppedCamera.Rest);
        var (stills, openings) = bench.Started;
        var held = bench.Stills.Hold();
        var photo = bench.Driver.TakeTrialAsync(CancellationToken.None);
        await CameraBench.ReachedAsync(held);

        var stopping = await CameraBench.OutcomeOfAsync(bench.Driver.StopAsync(CancellationToken.None));
        var calledOff = await CameraBench.OutcomeOfAsync(photo);
        StoppedCamera.LetItRest(bench, TimeSpan.FromHours(1));

        Assert.That(stopping, Is.Null, "the stop");
        Assert.That(calledOff, Is.InstanceOf<OperationCanceledException>(), "the photo");
        await StoppedCamera.AssertNoneIsDueAsync(bench, "an hour after the stop");
        Assert.That(bench.Started, Is.EqualTo((stills + 1, openings)), "that photo alone");
    }
}
