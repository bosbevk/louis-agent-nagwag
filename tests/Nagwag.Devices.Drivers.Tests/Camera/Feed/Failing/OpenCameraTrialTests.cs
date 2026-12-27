using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Failing;

/// <summary>
/// A trial mends the module over an open camera as it does over one at rest: it takes the picture of a camera somebody
/// keeps open and leaves it open, and opens a lost one again, closing it after itself unless somebody keeps it.
/// </summary>
public sealed class OpenCameraTrialTests
{
    /// <summary>The smallest step of the clock.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>A camera that is well.</summary>
    private static readonly PartHealth Well = PartHealth.Ok(DevicePart.CameraModule);

    /// <summary>
    /// A trial opens the camera again after a loss, and somebody opens it to stay open while that trial still waits.
    /// Both have the one opening's picture, and the camera stays open.
    /// </summary>
    [Test]
    public async Task ATrialAfterALoss_LeavesTheCameraOpen_WhenSomebodyOpenedItMeanwhile()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        feed.Die();
        await bench.AssertLostAsync();
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);

        var trial = bench.Driver.TakeTrialAsync(CancellationToken.None);
        await bench.FeedAsync(2);
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        await bench.FinishOpeningAsync(opening, opening: 2);
        var outcome = await CameraBench.OutcomeOfAsync(trial);

        Assert.That(outcome, Is.Null);
        await AssertWellAsync(bench, openings: 2, programs: 1);
    }

    /// <summary>
    /// A call over a healthy open camera missed its deadline. The module is down for it and the camera stays open, and
    /// after the rest a trial takes the next picture of that same opening, which mends the module.
    /// </summary>
    [Test]
    public async Task AMissedDeadline_ClosesNothing_AndATrialMendsIt_OverTheSameOpening()
    {
        var (bench, _) = await FeedBench.QualifiedAsync();

        bench.Driver.KeepTimeout([DevicePart.CameraModule]);
        var down = await bench.ModuleAsync();
        await bench.RunOnAsync(CameraModuleState.FailureHoldOff - FeedBench.Pace);
        bool dueTooSoon = bench.Driver.IsTrialDue;
        await bench.RunOnAsync(FeedBench.Pace);
        bool isDue = bench.Driver.IsTrialDue;
        var trial = bench.Driver.TakeTrialAsync(CancellationToken.None);
        await bench.RunOnAsync(FeedBench.Pace);

        Assert.That(await CameraBench.OutcomeOfAsync(trial), Is.Null);
        Assert.That((down.Reason, dueTooSoon, isDue), Is.EqualTo((PartReason.NoResponse, false, true)));
        await AssertWellAsync(bench, openings: 1, programs: 1);
    }

    /// <summary>
    /// A missed deadline is told while a trial is under way, or just after it. The trial's good picture clears the
    /// first. The other holds the module down until the next trial, which mends it.
    /// </summary>
    [Test]
    public async Task AMissedDeadlineToldAroundATrial_IsMendedByIt_OrByTheNext([Values] bool isToldDuringIt)
    {
        var (bench, _) = await FeedBench.QualifiedAsync();
        bench.Driver.KeepTimeout([DevicePart.CameraModule]);
        await bench.RunOnAsync(CameraModuleState.FailureHoldOff);

        var trial = bench.Driver.TakeTrialAsync(CancellationToken.None);
        if (isToldDuringIt) bench.Driver.KeepTimeout([DevicePart.CameraModule]);
        await bench.RunOnAsync(FeedBench.Pace);
        await CameraBench.OutcomeOfAsync(trial);
        if (!isToldDuringIt) bench.Driver.KeepTimeout([DevicePart.CameraModule]);
        var afterIt = await bench.ModuleAsync();

        await bench.RunOnAsync(CameraModuleState.FailureHoldOff);
        var next = bench.Driver.TakeTrialAsync(CancellationToken.None);
        await bench.RunOnAsync(FeedBench.Pace);
        await CameraBench.OutcomeOfAsync(next);

        Assert.That(afterIt.Reason, Is.EqualTo(isToldDuringIt ? null : (PartReason?)PartReason.NoResponse));
        await AssertWellAsync(bench, openings: 1, programs: 1);
    }

    /// <summary>
    /// A trial over an open camera gets only pictures from before it began. At the longest wait it ends that camera and
    /// fails as no response, and the next trial opens a fresh one, mends the module and closes after itself.
    /// </summary>
    [Test]
    public async Task ATrialOverAnOpenCameraWithOnlyOldPictures_EndsIt_AndTheNextOpensAFreshOne()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        bench.Driver.KeepTimeout([DevicePart.CameraModule]);
        await bench.RunOnAsync(CameraModuleState.FailureHoldOff);
        long before = bench.Clock.GetTimestamp() - 1;

        var trial = bench.Driver.TakeTrialAsync(CancellationToken.None);
        await bench.RunOnWithOldPicturesAsync(feed, before, FeedLimits.Provisional.LongestWait - Tick);
        bench.Clock.Advance(Tick);
        var outcome = await CameraBench.OutcomeOfAsync(trial);
        int programs = bench.Port.Programs;
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);
        await bench.FinishOpeningAsync(bench.Driver.TakeTrialAsync(CancellationToken.None), opening: 2);

        Assert.That(outcome, CameraBench.FailedAsTheModule(PartReason.NoResponse));
        Assert.That(programs, Is.Zero);
        await AssertWellAsync(bench, openings: 2, programs: 0);
    }

    /// <summary>Asserts that the module is well after this many openings, with this many programs left.</summary>
    private static async Task AssertWellAsync(FeedBench bench, int openings, int programs) =>
        await Assert.MultipleAsync(async () =>
        {
            Assert.That(await bench.ModuleAsync(), Is.EqualTo(Well));
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((openings, programs)));
            Assert.That(bench.Hardware.Lost, Is.Null);
        });
}
