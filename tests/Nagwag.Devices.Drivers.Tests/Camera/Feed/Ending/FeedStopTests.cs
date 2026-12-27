using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Fakes;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Bench;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Ending;

/// <summary>
/// The driver's stop over a camera kept open: everyone waiting is let go, it comes back only once the program is gone,
/// and nothing is opened after it.
/// </summary>
public sealed class FeedStopTests
{
    /// <summary>How long the stop is given, on the bench's clock.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    /// <summary>
    /// A stop lets everyone who waits go at once, though the program takes a while to end, and comes back when it is
    /// gone. An hour later nothing has been opened again, whoever asks.
    /// </summary>
    [Test]
    public async Task AStop_LetsEveryoneGo_AndComesBackOnceTheProgramIsGone()
    {
        var (bench, _) = await FeedBench.QualifiedAsync();
        bench.Port.HoldClosings();
        Task[] waiting =
        [
            bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None),
            bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None),
            bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None)
        ];

        var stopping = bench.Driver.StopAsync(CancellationToken.None);
        List<Exception?> heard = [];
        foreach (var call in waiting) heard.Add(await CameraBench.OutcomeOfAsync(call));
        bool waitedForTheEnd = await CameraBench.IsStillWaitingAsync(stopping);
        bench.Port.LetClosingsGo();
        var stop = await CameraBench.OutcomeOfAsync(stopping);
        int programsAfter = bench.Port.Programs;

        bench.Clock.Advance(TimeSpan.FromHours(1));
        bool isTrialDue = bench.Driver.IsTrialDue;
        await CameraBench.OutcomeOfAsync(bench.Driver.TakeTrialAsync(CancellationToken.None));
        var late = await CameraBench.OutcomeOfAsync(
            bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(heard, Has.All.InstanceOf<OperationCanceledException>());
            Assert.That(waitedForTheEnd, Is.True, "the stop came back before the program was gone");
            Assert.That(stop, Is.Null);
            Assert.That(programsAfter, Is.Zero);
            Assert.That(isTrialDue, Is.False);
            Assert.That(late, CameraBench.FailedAsTheModule(PartReason.ProtectionLockout));
            Assert.That(bench.Port.Openings, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A stop whose program won't go fails as a module that can't be closed and notes it once, before its deadline.
    /// </summary>
    [Test]
    public async Task AStopWhoseProgramWontGo_Fails_AndNotesIt()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        feed.RefuseToEnd();

        var stop = await CameraBench.OutcomeOfAsync(bench.Driver.StopAsync(CancellationToken.None));

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(stop, CameraBench.FailedAsTheModule(PartReason.CannotClose));
            Assert.That(bench.Journal.Findings.Count(finding => finding == CameraFinding.ChildOutlivedStop),
                Is.EqualTo(1));
            Assert.That((await bench.ModuleAsync()).Reason, Is.EqualTo(PartReason.CannotClose));
        });
    }

    /// <summary>
    /// A stop whose deadline comes first fails then and waits no longer, but the program it had begun to end is still
    /// ended.
    /// </summary>
    [Test]
    public async Task AStopPastItsDeadline_Fails_AndTheProgramIsStillEnded()
    {
        var (bench, _) = await FeedBench.QualifiedAsync();
        bench.Port.HoldClosings();
        using var deadline = new CancellationTokenSource(Deadline, bench.Clock);
        var stopping = bench.Driver.StopAsync(deadline.Token);
        bool waited = await CameraBench.IsStillWaitingAsync(stopping);

        bench.Clock.Advance(Deadline);
        var stop = await CameraBench.OutcomeOfAsync(stopping);
        bench.Port.LetClosingsGo();

        await FeedBench.AssertBecomesAsync(() => bench.Port.Programs == 0, "the program was left running");
        Assert.Multiple(() =>
        {
            Assert.That(waited, Is.True);
            Assert.That(stop, CameraBench.FailedAsTheModule(PartReason.CannotClose));
        });
    }

    /// <summary>A stop whose deadline is over before it begins still ends the program.</summary>
    [Test]
    public async Task AStopWithNoTimeLeft_StillEndsTheProgram()
    {
        var (bench, _) = await FeedBench.QualifiedAsync();

        await CameraBench.OutcomeOfAsync(bench.Driver.StopAsync(new CancellationToken(canceled: true)));

        await FeedBench.AssertBecomesAsync(() => bench.Port.Programs == 0, "the program was left running");
    }

    /// <summary>
    /// A still that takes no notice of its call-off uses up the stop's whole deadline. The stop fails, but the camera
    /// kept open is closed all the same.
    /// </summary>
    [Test]
    public async Task AStopWhoseStillOutlivesTheDeadline_StillEndsTheProgram()
    {
        var (bench, _) = await FeedBench.OpenAsync();
        var driver = new CameraDriver(new StuckStills(bench.Hardware), QuietWatch.BuildOver(bench.Heat), bench.Journal,
            bench.Clock);
        var qualifying = driver.QualifyAsync(CancellationToken.None);
        bench.Clock.Advance(FeedBench.Pace);
        await CameraBench.OutcomeOfAsync(qualifying);
        var stuck = driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        using var deadline = new CancellationTokenSource(Deadline, bench.Clock);
        var stopping = driver.StopAsync(deadline.Token);

        // The camera goes on sending until the deadline, so it is the stop that ends it and never a quiet.
        await bench.RunOnAsync(Deadline - FeedBench.Pace);
        bench.Clock.Advance(FeedBench.Pace);
        var stop = await CameraBench.OutcomeOfAsync(stopping);

        await FeedBench.AssertBecomesAsync(() => bench.Port.Programs == 0, "the program was left running");
        Assert.Multiple(() =>
        {
            Assert.That(stop, CameraBench.FailedAsTheModule(PartReason.CannotClose));
            Assert.That(stuck.IsCompleted, Is.False, "the still had ended, so it used up nothing");
            Assert.That(bench.Hardware.Lost, Is.Null, "the camera ended by itself, so the stop closed nothing");
        });
    }

    /// <summary>A stop while the start's check still opens the camera ends that program too.</summary>
    [Test]
    public async Task AStopDuringTheOpening_LeavesNoProgram()
    {
        var bench = new FeedBench();
        var qualifying = bench.Driver.QualifyAsync(CancellationToken.None);
        await bench.FeedAsync(1);

        var stop = await CameraBench.OutcomeOfAsync(bench.Driver.StopAsync(CancellationToken.None));
        var qualification = await CameraBench.OutcomeOfAsync(qualifying);

        Assert.Multiple(() =>
        {
            Assert.That(stop, Is.Null);
            Assert.That(qualification, Is.InstanceOf<OperationCanceledException>());
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 0)));
        });
    }

    /// <summary>
    /// The stop comes while the start's check waits for a camera that is being closed. The check leaves at once, and
    /// when that program is gone nothing is opened in its place, so the stop leaves none.
    /// </summary>
    [Test]
    public async Task AStopWhileTheCheckWaitsForAClosing_OpensNothingAfterIt()
    {
        var (bench, _) = await FeedBench.OpenAsync();
        bench.Port.HoldClosings();
        var closing = bench.Hardware.CloseAsync();
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the camera was never closed");
        var qualifying = bench.Driver.QualifyAsync(CancellationToken.None);
        bool waited = await CameraBench.IsStillWaitingAsync(qualifying);

        // The check must have left before the program goes, since the stop's call-off reaches it on another thread.
        var stopping = bench.Driver.StopAsync(CancellationToken.None);
        var qualification = await CameraBench.OutcomeOfAsync(qualifying);
        bool stopWaited = await CameraBench.IsStillWaitingAsync(stopping);
        bench.Port.LetClosingsGo();
        var stop = await CameraBench.OutcomeOfAsync(stopping);
        var closed = await CameraBench.OutcomeOfAsync(closing);

        Assert.Multiple(() =>
        {
            Assert.That(waited, Is.True, "the check didn't wait for the closing");
            Assert.That(stopWaited, Is.True, "the stop came back before the program was gone");
            Assert.That(stop, Is.Null);
            Assert.That(closed, Is.Null);
            Assert.That(qualification, Is.InstanceOf<OperationCanceledException>());
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 0)));
        });
    }

    /// <summary>
    /// An opening the driver never heard of waits for its picture as the stop comes. It is refused, and doesn't open
    /// the camera again as it would after a close that isn't the stop.
    /// </summary>
    [Test]
    public async Task AnOpeningThatWaitsAtTheStop_IsRefused_AndOpensNothing()
    {
        var (bench, _) = await FeedBench.QualifiedAsync();
        var waiting = bench.Hardware.OpenAsync(CancellationToken.None);

        var stop = await CameraBench.OutcomeOfAsync(bench.Driver.StopAsync(CancellationToken.None));

        await AssertRefusedAsync(bench, waiting);
        Assert.That(stop, Is.Null);
    }

    /// <summary>
    /// Whoever asks the camera itself after the stop is refused, whether for a picture, a proof or an opening, and no
    /// program is started for it.
    /// </summary>
    [Test]
    public async Task WhoeverAsksTheCameraAfterTheStop_IsRefused_AndNothingStarts([Values] Question question)
    {
        var bench = await FeedBench.RestingAsync();
        await CameraBench.OutcomeOfAsync(bench.Driver.StopAsync(CancellationToken.None));

        var asked = bench.AskAsync(question);

        await AssertRefusedAsync(bench, asked);
        Assert.That(bench.Stills.StillsStarted, Is.Zero);
    }

    /// <summary>
    /// A failed camera's trial opens it again, the module is well on its first good picture, and the trial leaves no
    /// program behind.
    /// </summary>
    [Test]
    public async Task ATrial_OpensALostCameraAgain()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        var asked = bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        feed.Die();
        await CameraBench.OutcomeOfAsync(asked);
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);

        await bench.FinishOpeningAsync(bench.Driver.TakeTrialAsync(CancellationToken.None), opening: 2);

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(await bench.ModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That((bench.Port.MostPrograms, bench.Port.Programs), Is.EqualTo((1, 0)));
        });
    }

    /// <summary>
    /// Asserts that this call is refused and the camera was opened only that once. Pictures come until the call has
    /// ended, so one that did open the camera again shows it.
    /// </summary>
    private static async Task AssertRefusedAsync(FeedBench bench, Task asked)
    {
        await bench.SendPicturesUntilAsync(asked);
        var outcome = await CameraBench.OutcomeOfAsync(asked);

        Assert.Multiple(() =>
        {
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 0)));
            Assert.That(outcome, Is.InstanceOf<InvalidOperationException>());
        });
    }

    /// <summary>This camera, but for its stills, which never end.</summary>
    private sealed class StuckStills(ICameraHardware camera) : ICameraHardware
    {
        /// <inheritdoc />
        public bool CanStayOpen => camera.CanStayOpen;

        /// <inheritdoc />
        public CameraHeat? OwnHeat => camera.OwnHeat;

        /// <inheritdoc />
        public bool HoldsAChild => camera.HoldsAChild;

        /// <inheritdoc />
        public CameraLoss? Lost => camera.Lost;

        /// <inheritdoc />
        public CaptureFailedException? FindAnotherProgram() => camera.FindAnotherProgram();

        /// <inheritdoc />
        public Task<CameraStill> ProveAsync(CancellationToken cancellationToken) =>
            camera.ProveAsync(cancellationToken);

        /// <inheritdoc />
        public Task<CameraStill> CaptureStillAsync(PictureRequest request, CancellationToken cancellationToken) =>
            new TaskCompletionSource<CameraStill>().Task;

        /// <inheritdoc />
        public Task StopAsync() => camera.StopAsync();
    }
}
