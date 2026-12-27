using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Fakes;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Failing;

/// <summary>
/// The camera's driver knows of a loss as soon as there is one, whether or not anybody asked for a picture: the module
/// is down for it until a trial's good picture, and that trial is due once the camera has rested since its program
/// went.
/// </summary>
public sealed class LossInTheHealthTests
{
    /// <summary>The smallest step of the clock.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>A camera that is well.</summary>
    private static readonly PartHealth Well = PartHealth.Ok(DevicePart.CameraModule);

    /// <summary>Each way an open camera can fail, with the reason the module is then down for.</summary>
    private static IEnumerable<TestCaseData> WaysToFail()
    {
        Action<PretendCameraFeed> oversized = feed => feed.SendOversized();
        Action<PretendCameraFeed> broken = feed => feed.SendBroken();
        Action<PretendCameraFeed> timeless = feed => feed.SendWithoutTime();
        Action<PretendCameraFeed> dead = feed => feed.Die();

        yield return new TestCaseData(oversized, PartReason.BadReadings).SetArgDisplayNames("too big");
        yield return new TestCaseData(broken, PartReason.BadReadings).SetArgDisplayNames("broken");
        yield return new TestCaseData(timeless, PartReason.BadReadings).SetArgDisplayNames("without its time");
        yield return new TestCaseData(dead, PartReason.HardwareFault).SetArgDisplayNames("dead");
        yield return new TestCaseData((Action<PretendCameraFeed>)DieStuck, PartReason.CannotClose)
            .SetArgDisplayNames("stuck");
    }

    /// <summary>
    /// The camera fails while nobody asks for a picture. The very next health check says so, and a picture or a look at
    /// the light is refused for it with nothing started.
    /// </summary>
    [TestCaseSource(nameof(WaysToFail))]
    public async Task ALossNobodyAskedAfter_IsInTheNextHealthCheck(Action<PretendCameraFeed> fail, PartReason reason)
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();

        fail(feed);
        await bench.AssertLostAsync();
        var module = await bench.ModuleAsync();
        var picture = await PictureOutcomeAsync(bench);
        var look = await CameraBench.OutcomeOfAsync(bench.Driver.ReadSceneLightAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(module.Reason, Is.EqualTo(reason));
            Assert.That(picture, CameraBench.FailedAsTheModule(reason));
            Assert.That(look, CameraBench.FailedAsTheModule(reason));
            Assert.That((bench.Port.Openings, bench.Stills.StillsStarted), Is.EqualTo((1, 0)));
        });
    }

    /// <summary>
    /// The camera dies long after it was last used, and its program takes a while to end. The trial is due when the
    /// rest since that program went is over, and not a tick before.
    /// </summary>
    [Test]
    public async Task ATrialAfterALoss_IsDueOnceTheCameraRested_SinceItsProgramWent()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        await bench.RunOnAsync(CameraModuleState.FailureHoldOff * 2);
        bench.Port.HoldClosings();
        feed.Die();
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the program was never ended");
        bench.Clock.Advance(TimeSpan.FromSeconds(4));
        bench.Port.LetClosingsGo();
        await bench.AssertLostAsync();

        bench.Clock.Advance(CameraModuleState.FailureHoldOff - Tick);
        bool dueTooSoon = bench.Driver.IsTrialDue;
        bench.Clock.Advance(Tick);

        Assert.That(dueTooSoon, Is.False);
        Assert.That(bench.Driver.IsTrialDue, Is.True);
    }

    /// <summary>
    /// The camera dies and its program won't go for an hour. Nothing else is opened in all that time, and the module
    /// stays down when the program goes at last. The trial comes once the camera was seen off and has rested since, and
    /// mends it.
    /// </summary>
    [Test]
    public async Task AProgramThatGoesMuchLater_LeavesTheModuleDown_UntilATrial()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        DieStuck(feed);
        await bench.AssertLostAsync();

        List<bool> dueWhileStuck = [];
        for (var minute = 1; minute <= 60; minute++)
        {
            bench.Clock.Advance(TimeSpan.FromMinutes(1));
            dueWhileStuck.Add(bench.Driver.IsTrialDue);
        }

        int openingsWhileStuck = bench.Port.Openings;
        bench.Port.LetStuckProgramGo(feed);
        var onceItWent = await bench.ModuleAsync();
        bench.LookAtThePower(CameraPowerStatus.Off);
        bench.Clock.Advance(CameraModuleState.FailureHoldOff - Tick);
        bool dueTooSoon = bench.Driver.IsTrialDue;
        bench.Clock.Advance(Tick);
        bool isDue = bench.Driver.IsTrialDue;
        await bench.FinishOpeningAsync(bench.Driver.TakeTrialAsync(CancellationToken.None), opening: 2);

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(dueWhileStuck, Has.All.False);
            Assert.That(openingsWhileStuck, Is.EqualTo(1));
            Assert.That(onceItWent.Reason, Is.EqualTo(PartReason.CannotClose));
            Assert.That(dueTooSoon, Is.False);
            Assert.That(isDue, Is.True);
            Assert.That(await bench.ModuleAsync(), Is.EqualTo(Well));
        });
    }

    /// <summary>
    /// Nobody asked after the loss, so only a trial finds the camera well again, and it is noted. A trial that has its
    /// good picture but is called off while its program still ends proves nothing, and the module stays down.
    /// </summary>
    [Test]
    public async Task ATrialAfterALossNobodyAskedAfter_MendsTheModule_OnlyOnceItCameBack([Values] bool isCalledOff)
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        await DieAsync(bench, feed);
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);
        bench.Port.HoldClosings();
        using var deadline = new CancellationTokenSource();
        var trial = bench.Driver.TakeTrialAsync(deadline.Token);
        await bench.FeedAsync(2);
        bench.Clock.Advance(FeedBench.Pace);
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the trial left the camera open");

        var meanwhile = await bench.ModuleAsync();
        if (isCalledOff) await deadline.CancelAsync();
        bench.Port.LetClosingsGo();
        await CameraBench.OutcomeOfAsync(trial);

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(meanwhile.Reason, Is.EqualTo(PartReason.HardwareFault), "it was well too soon");
            Assert.That((await bench.ModuleAsync()).Reason,
                Is.EqualTo(isCalledOff ? PartReason.HardwareFault : (PartReason?)null));
            Assert.That(bench.Journal.Findings.Count(finding => finding is CameraFinding.ModuleProvedAgain),
                Is.EqualTo(isCalledOff ? 0 : 1));
        });
    }

    /// <summary>
    /// The camera is lost over a broken picture, and the trial after it dies. The newest reason is the one told, also
    /// while the next trial is under way.
    /// </summary>
    [Test]
    public async Task ATrialThatFailsInAnotherWay_IsTheReasonFromThenOn()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        feed.SendBroken();
        await bench.AssertLostAsync();
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);
        var firstTrial = bench.Driver.TakeTrialAsync(CancellationToken.None);
        (await bench.FeedAsync(2)).Die();
        await CameraBench.OutcomeOfAsync(firstTrial);

        var afterTheTrial = await bench.ModuleAsync();
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);
        var secondTrial = bench.Driver.TakeTrialAsync(CancellationToken.None);
        var next = await bench.FeedAsync(3);
        var duringTheNext = await bench.ModuleAsync();
        next.Die();
        await CameraBench.OutcomeOfAsync(secondTrial);

        Assert.That(afterTheTrial.Reason, Is.EqualTo(PartReason.HardwareFault));
        Assert.That(duringTheNext.Reason, Is.EqualTo(PartReason.HardwareFault));
    }

    /// <summary>
    /// A caller has its picture, and the camera dies before the driver kept that good still. The still doesn't hide the
    /// loss: the module is down, and a trial is owed.
    /// </summary>
    [Test]
    public async Task ALossJustAfterAGoodPicture_IsNotHiddenByIt()
    {
        var (bench, feed) = await FeedBench.OpenAsync();
        var camera = new HookedCamera(bench.Hardware) { AfterAStill = () => DieAsync(bench, feed) };
        var driver = new CameraDriver(camera, QuietWatch.BuildOver(bench.Heat), bench.Journal, bench.Clock);
        await FinishAsync(bench, driver.QualifyAsync(CancellationToken.None));

        await FinishAsync(bench, driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None));
        var health = await driver.CheckHealthAsync(CancellationToken.None);
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);

        Assert.That(health.Single(answer => answer.Part is DevicePart.CameraModule).Reason,
            Is.EqualTo(PartReason.HardwareFault));
        Assert.That(driver.IsTrialDue, Is.True);
    }

    /// <summary>
    /// After a loss, a trial's opening is called off and its program takes a while to go. A picture or a look at the
    /// light asked for just then hears of the loss, and never that the camera is only busy.
    /// </summary>
    [Test]
    public async Task ACallAfterALoss_HearsOfTheLoss_NotThatTheCameraIsBusy()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        await DieAsync(bench, feed);
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);
        bench.Port.HoldClosings();
        using var callOff = new CancellationTokenSource();
        var trial = bench.Driver.TakeTrialAsync(callOff.Token);
        await bench.FeedAsync(2);
        await callOff.CancelAsync();
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the trial's program was never ended");

        var picture = await PictureOutcomeAsync(bench);
        var look = await CameraBench.OutcomeOfAsync(bench.Driver.ReadSceneLightAsync(CancellationToken.None));
        bench.Port.LetClosingsGo();
        await CameraBench.OutcomeOfAsync(trial);

        Assert.That(picture, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
        Assert.That(look, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
    }

    /// <summary>
    /// Somebody goes on asking after a loss. Each is refused before it reaches the camera, so nobody puts the trial off
    /// and no failed still is noted.
    /// </summary>
    [Test]
    public async Task CallsAfterALoss_NeverPutTheTrialOff([Values] bool looksAtTheLight)
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        await DieAsync(bench, feed);

        bench.Clock.Advance(CameraModuleState.FailureHoldOff - Tick);
        var refused = looksAtTheLight
            ? await CameraBench.OutcomeOfAsync(bench.Driver.ReadSceneLightAsync(CancellationToken.None))
            : await PictureOutcomeAsync(bench);
        bench.Clock.Advance(Tick);

        Assert.Multiple(() =>
        {
            Assert.That(refused, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
            Assert.That(bench.Driver.IsTrialDue, Is.True);
            Assert.That(bench.Journal.Findings, Has.No.Member(CameraFinding.StillFailed));
        });
    }

    /// <summary>A stopped driver says that it was stopped, whatever was lost before, and owes no trial.</summary>
    [Test]
    public async Task AStopAfterALoss_IsStopped_AndOwesNoTrial()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        await DieAsync(bench, feed);

        await CameraBench.OutcomeOfAsync(bench.Driver.StopAsync(CancellationToken.None));
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);

        Assert.That((await bench.ModuleAsync()).Reason, Is.EqualTo(PartReason.ProtectionLockout));
        Assert.That(bench.Driver.IsTrialDue, Is.False);
    }

    /// <summary>
    /// The camera is lost twenty times, each time in another way, and each time a trial finds it well and it is opened
    /// again. At the end there is one program with one reader, as there was all along, and nobody is left waiting.
    /// </summary>
    [Test]
    public async Task TwentyLosses_AndTwentyTrials_LeaveOneProgram_AndOneReader()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        Action<PretendCameraFeed>[] ways =
            [quiet => quiet.GoQuiet(), dead => dead.Die(), broken => broken.SendBroken(), big => big.SendOversized()];
        List<Exception?> heard = [];

        for (var loss = 1; loss <= 20; loss++)
        {
            await bench.RunOnAsync(FeedBench.Pace);
            var asked = PictureOutcomeAsync(bench);
            ways[loss % ways.Length](feed);
            bench.Clock.Advance(FeedLimits.Provisional.LongestQuiet);

            // The camera's rest starts when its caller has left, so the clock waits for that.
            heard.Add(await asked);
            bench.Clock.Advance(CameraModuleState.FailureHoldOff);
            await bench.FinishOpeningAsync(bench.Driver.TakeTrialAsync(CancellationToken.None), opening: 2 * loss);
            Assert.That(await bench.ModuleAsync(), Is.EqualTo(Well), $"after loss {loss}");
            feed = await bench.FinishOpeningAsync(bench.Hardware.OpenAsync(CancellationToken.None), 2 * loss + 1);
        }

        await bench.RunOnAsync(FeedBench.Pace);
        Assert.Multiple(() =>
        {
            Assert.That(heard, Has.All.TypeOf<PartFailedException>());
            Assert.That((bench.Port.Openings, bench.Port.Programs, bench.Port.MostPrograms), Is.EqualTo((41, 1, 1)));
            Assert.That(bench.Port.MostReads, Is.EqualTo(1));
        });
    }

    /// <summary>Lets the camera die with a program that won't go.</summary>
    private static void DieStuck(PretendCameraFeed feed)
    {
        feed.RefuseToEnd();
        feed.Die();
    }

    /// <summary>Lets the camera die, and waits until it is lost.</summary>
    private static async Task DieAsync(FeedBench bench, PretendCameraFeed feed)
    {
        feed.Die();
        await bench.AssertLostAsync();
    }

    /// <summary>Lets the next picture come for this call, and sees it end well.</summary>
    private static async Task FinishAsync(FeedBench bench, Task call)
    {
        bench.Clock.Advance(FeedBench.Pace);
        Assert.That(await CameraBench.OutcomeOfAsync(call), Is.Null, "the call got no picture");
    }

    /// <summary>What asking the driver for a usual picture threw, or none when one came.</summary>
    private static Task<Exception?> PictureOutcomeAsync(FeedBench bench) =>
        CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None));
}
