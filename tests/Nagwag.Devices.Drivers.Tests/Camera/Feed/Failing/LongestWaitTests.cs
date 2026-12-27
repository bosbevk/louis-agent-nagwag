using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Bench;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Failing;

/// <summary>
/// Nobody waits longer than one limit for a picture of an open camera. Whoever asked an open one ends it as lost then,
/// and so does a proof or an opening that joined it, counted from when it opened. A picture that joined an opening only
/// leaves, as from a busy camera.
/// </summary>
public sealed class LongestWaitTests
{
    /// <summary>The smallest step of the clock.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>How long a caller waits at most.</summary>
    private static readonly TimeSpan LongestWait = FeedLimits.Provisional.LongestWait;

    /// <summary>
    /// An open camera goes on sending, but only pictures from before the question. A tick before the limit its caller
    /// still waits, and at the limit the camera is ended and lost, as one that gave no answer in time.
    /// </summary>
    [Test]
    public async Task AnOpenCameraWithOnlyOldPictures_IsLostAtTheLongestWait([Values] Question question)
    {
        var (bench, feed) = await FeedBench.OpenAsync();
        long before = bench.Clock.GetTimestamp() - 1;
        var asked = bench.AskAsync(question);

        await bench.RunOnWithOldPicturesAsync(feed, before, LongestWait - Tick);
        bool waited = await CameraBench.IsStillWaitingAsync(asked);
        int programs = bench.Port.Programs;
        bench.Clock.Advance(Tick);

        Assert.That(await FeedBench.CauseOfAsync(asked), Is.EqualTo(CameraCause.TimedOut));
        Assert.Multiple(() =>
        {
            Assert.That((waited, programs), Is.EqualTo((true, 1)), "the camera was given up too soon");
            Assert.That(bench.Hardware.Lost?.Failure.Cause, Is.EqualTo(CameraCause.TimedOut));
            Assert.That(bench.Port.Programs, Is.Zero);
        });
    }

    /// <summary>
    /// The first of three callers has waited too long, and the program takes a while to go. One who leaves meanwhile
    /// goes at once, and all who stay, one who asked only then too, hear of the loss once that program is gone.
    /// </summary>
    [Test]
    public async Task EverybodyWaiting_HearsOfTheLoss_OnceTheProgramIsGone()
    {
        var (bench, feed) = await FeedBench.OpenAsync();
        using var callOff = new CancellationTokenSource();
        long before = bench.Clock.GetTimestamp() - 1;
        var first = bench.AskAsync();
        await bench.RunOnWithOldPicturesAsync(feed, before, LongestWait / 2);
        var second = bench.AskAsync();
        var leaving = bench.AskAsync(callOff.Token);
        bench.Port.HoldClosings();
        await bench.RunOnWithOldPicturesAsync(feed, before, LongestWait / 2 - Tick);
        bench.Clock.Advance(Tick);
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the camera was never ended");

        var late = bench.AskAsync();
        await callOff.CancelAsync();
        var left = await CameraBench.OutcomeOfAsync(leaving);
        bool waited = await CameraBench.IsStillWaitingAsync(Task.WhenAny(first, second, late));
        bench.Port.LetClosingsGo();
        CameraCause?[] heard =
        [
            await FeedBench.CauseOfAsync(first),
            await FeedBench.CauseOfAsync(second),
            await FeedBench.CauseOfAsync(late)
        ];

        Assert.Multiple(() =>
        {
            Assert.That(left, Is.InstanceOf<OperationCanceledException>());
            Assert.That(waited, Is.True, "somebody heard before the program was gone");
            Assert.That(heard, Has.All.EqualTo(CameraCause.TimedOut));
            Assert.That(bench.Port.Openings, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// The program of a camera that is ended for its silence to a caller won't go. That is what the caller hears, since
    /// it says more than that no answer came.
    /// </summary>
    [Test]
    public async Task AProgramThatWontGoAtTheLongestWait_IsToldAsThat()
    {
        var (bench, feed) = await FeedBench.OpenAsync();
        feed.RefuseToEnd();
        var asked = bench.AskAsync();

        await bench.RunOnWithOldPicturesAsync(feed, bench.Clock.GetTimestamp() - 1, LongestWait - Tick);
        bench.Clock.Advance(Tick);

        Assert.That(await FeedBench.CauseOfAsync(asked), Is.EqualTo(CameraCause.Unreapable));
        Assert.That(bench.Hardware.Lost?.Failure.Cause, Is.EqualTo(CameraCause.Unreapable));
    }

    /// <summary>
    /// A caller gives up just before the limit. That is no fault of the camera: it stays open and the module well, also
    /// once the limit has passed.
    /// </summary>
    [Test]
    public async Task ACallerWhoGivesUpJustBeforeTheLimit_LeavesTheCameraOpen_AndTheModuleWell()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        using var callOff = new CancellationTokenSource();
        long before = bench.Clock.GetTimestamp() - 1;
        var asked = bench.Driver.CaptureAsync(PictureRequest.Usual, callOff.Token);
        await bench.RunOnWithOldPicturesAsync(feed, before, TimeSpan.FromSeconds(3.9));

        await callOff.CancelAsync();
        var outcome = await CameraBench.OutcomeOfAsync(asked);
        await bench.RunOnWithOldPicturesAsync(feed, before, TimeSpan.FromSeconds(1));

        Assert.That(outcome, Is.InstanceOf<OperationCanceledException>());
        await AssertOpenAndWellAsync(bench, openings: 1);
    }

    /// <summary>
    /// The camera is being closed on purpose when a caller's limit passes. The caller hears that it is busy, and the
    /// camera is no loss, since it was no longer meant to answer.
    /// </summary>
    [Test]
    public async Task ALimitThatPassesWhileTheCameraIsClosedOnPurpose_IsNoLoss()
    {
        var (bench, feed) = await FeedBench.OpenAsync();
        var asked = bench.AskAsync();
        await bench.RunOnWithOldPicturesAsync(feed, bench.Clock.GetTimestamp() - 1, LongestWait - Tick);
        bench.Port.HoldClosings();
        var closing = bench.Hardware.CloseAsync();
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the camera was never closed");

        bench.Clock.Advance(Tick);
        bool waited = await CameraBench.IsStillWaitingAsync(asked);
        bench.Port.LetClosingsGo();

        Assert.That(waited, Is.True, "it heard before the program was gone");
        Assert.That(await CameraBench.OutcomeOfAsync(asked), Is.TypeOf<CameraBusyException>());
        Assert.That(await CameraBench.OutcomeOfAsync(closing), Is.Null);
        Assert.That(bench.Hardware.Lost, Is.Null);
    }

    /// <summary>
    /// A picture and a look at the light join an opening that takes longer than their limit. A tick before it they
    /// wait, and at it they leave as from a busy camera, with no failure, while the opening goes on and still opens.
    /// </summary>
    [Test]
    public async Task APictureThatJoinedALateOpening_LeavesAsBusy_AndTheOpeningGoesOn([Values] bool looksAtTheLight)
    {
        var bench = await FeedBench.RestingAsync();
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        var feed = await bench.FeedAsync(2);
        feed.GoQuiet();
        Task asked = looksAtTheLight
            ? bench.Driver.ReadSceneLightAsync(CancellationToken.None)
            : bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);

        bench.Clock.Advance(LongestWait - Tick);
        bool waited = await CameraBench.IsStillWaitingAsync(asked);
        bench.Clock.Advance(Tick);
        var outcome = await CameraBench.OutcomeOfAsync(asked);
        bench.Clock.Advance(TimeSpan.FromSeconds(2));
        feed.SendTakenAt(bench.Clock.GetTimestamp());

        Assert.That(waited, Is.True, "it left too soon");
        if (asked is Task<SceneLight> look) Assert.That(await look, Is.EqualTo(SceneLight.Unknown));
        else Assert.That(outcome, Is.TypeOf<CameraBusyException>());
        await FeedBench.StillOfAsync(opening);
        await AssertOpenAndWellAsync(bench, openings: 2);
    }

    /// <summary>
    /// A proof or an opening joins an opening, and the camera opens on a picture too early for it and then sends only
    /// that old one. Its limit begins as the camera opens: a tick before that has passed it still waits, and at it the
    /// camera is ended and lost.
    /// </summary>
    [TestCase(Question.Proof)]
    [TestCase(Question.Opening)]
    public async Task ACameraThatOpensAndGivesAJoinedOpenerNothing_IsLostAtTheLongestWait(Question question)
    {
        var bench = new FeedBench();
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        var feed = await bench.FeedAsync(1);
        feed.GoQuiet();
        bench.Clock.Advance(TimeSpan.FromSeconds(1));
        long tooEarly = bench.After(bench.Clock.GetTimestamp(), FeedLimits.Provisional.LongestExposure) - 1;
        var asked = bench.AskAsync(question);
        bench.Clock.Advance(TimeSpan.FromSeconds(1));
        feed.SendTakenAt(tooEarly);
        await FeedBench.StillOfAsync(opening);

        await bench.RunOnWithOldPicturesAsync(feed, tooEarly, LongestWait - Tick);
        bool waited = await CameraBench.IsStillWaitingAsync(asked);
        int programs = bench.Port.Programs;
        bench.Clock.Advance(Tick);

        Assert.That(await FeedBench.CauseOfAsync(asked), Is.EqualTo(CameraCause.TimedOut));
        Assert.Multiple(() =>
        {
            Assert.That((waited, programs), Is.EqualTo((true, 1)), "the camera was given up too soon");
            Assert.That(bench.Hardware.Lost?.Failure.Cause, Is.EqualTo(CameraCause.TimedOut));
            Assert.That(bench.Port.Programs, Is.Zero);
        });
    }

    /// <summary>
    /// The camera opens just before the limit of one who joined it, on a picture too early for that one. A picture
    /// still leaves as busy, a proof and an opening wait on for the next picture, since their limit has only begun, and
    /// the camera stays open and well.
    /// </summary>
    [Test]
    public async Task OneWhoJoinedAnOpening_DoesNotEndTheCamera_AsSoonAsItOpened([Values] Question question)
    {
        var bench = await FeedBench.RestingAsync();
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        var feed = await bench.FeedAsync(2);
        feed.GoQuiet();
        bench.Clock.Advance(TimeSpan.FromSeconds(1));
        long tooEarly = bench.After(bench.Clock.GetTimestamp(), FeedLimits.Provisional.LongestExposure) - 1;
        var asked = bench.AskAsync(question);

        bench.Clock.Advance(LongestWait - Tick);
        feed.SendTakenAt(tooEarly);
        await FeedBench.StillOfAsync(opening);
        bench.Clock.Advance(Tick);
        bool waited = await CameraBench.IsStillWaitingAsync(asked);
        var early = waited ? null : await CameraBench.OutcomeOfAsync(asked);
        bench.Clock.Advance(FeedBench.Pace);
        feed.SendTakenAt(bench.Clock.GetTimestamp());
        var last = await CameraBench.OutcomeOfAsync(asked);

        Assert.That(waited, Is.EqualTo(question is not Question.Picture));
        Assert.That(early ?? last, question is Question.Picture ? Is.TypeOf<CameraBusyException>() : Is.Null);
        await AssertOpenAndWellAsync(bench, openings: 2);
    }

    /// <summary>Asserts that the last of these openings still runs, nothing was lost and all is well.</summary>
    private static async Task AssertOpenAndWellAsync(FeedBench bench, int openings) =>
        await Assert.MultipleAsync(async () =>
        {
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((openings, 1)));
            Assert.That(bench.Hardware.Lost, Is.Null);
            Assert.That(await bench.ModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        });
}
