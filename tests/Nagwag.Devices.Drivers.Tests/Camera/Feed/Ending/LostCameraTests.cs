using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Ending;

/// <summary>
/// What a caller hears when the open camera ends under it, or was gone already: why it ended, once its program is
/// gone, and never by opening another for a picture.
/// </summary>
public sealed class LostCameraTests
{
    /// <summary>
    /// The program dies with three waiting, and a proof asks while it is being ended. All four hear why, only once it
    /// is gone, and the loss is kept with the moment that was.
    /// </summary>
    [Test]
    public async Task EveryoneWaiting_HearsWhy_OnceTheProgramIsGone()
    {
        var (bench, feed) = await FeedBench.OpenAsync();
        bench.Port.HoldClosings();
        List<Task> waiting = [bench.AskAsync(), bench.AskAsync(), bench.AskAsync()];
        feed.Die();
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the program was never ended");
        waiting.Add(bench.Hardware.ProveAsync(CancellationToken.None));

        bool allWaited = await CameraBench.IsStillWaitingAsync(Task.WhenAny(waiting));
        var lostTooSoon = bench.Hardware.Lost;
        bench.Clock.Advance(TimeSpan.FromSeconds(1));
        long gone = bench.Clock.GetTimestamp();
        bench.Port.LetClosingsGo();
        List<CameraCause?> heard = [];
        foreach (var call in waiting) heard.Add(await FeedBench.CauseOfAsync(call));

        Assert.Multiple(() =>
        {
            Assert.That(allWaited, Is.True, "somebody heard it before the program was gone");
            Assert.That(lostTooSoon, Is.Null);
            Assert.That(heard, Has.All.EqualTo(CameraCause.ExitFailed));
            Assert.That(bench.Hardware.Lost?.Failure.Cause, Is.EqualTo(CameraCause.ExitFailed));
            Assert.That(bench.Hardware.Lost?.GoneAt, Is.EqualTo(gone));
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 0)));
        });
    }

    /// <summary>Each way the open camera can say it broke, with the cause it gives.</summary>
    private static IEnumerable<TestCaseData> WaysToBreak()
    {
        Action<PretendCameraFeed> oversized = feed => feed.SendOversized();
        Action<PretendCameraFeed> broken = feed => feed.SendBroken();
        Action<PretendCameraFeed> dead = feed => feed.Die();

        yield return new TestCaseData(oversized, CameraCause.JpegOversized).SetArgDisplayNames("too big");
        yield return new TestCaseData(broken, CameraCause.JpegInvalid).SetArgDisplayNames("broken");
        yield return new TestCaseData(dead, CameraCause.ExitFailed).SetArgDisplayNames("dead");
    }

    /// <summary>
    /// However the open camera breaks, its program is ended, whoever waits hears that very cause, and it is lost for
    /// it. That holds as well when nobody waits.
    /// </summary>
    [TestCaseSource(nameof(WaysToBreak))]
    public async Task EachWayItBreaks_EndsTheProgram_AndIsTheLoss(Action<PretendCameraFeed> breakIt, CameraCause cause)
    {
        var (waited, waitedFeed) = await FeedBench.OpenAsync();
        var (quiet, quietFeed) = await FeedBench.OpenAsync();
        var asked = waited.AskAsync();

        breakIt(waitedFeed);
        breakIt(quietFeed);
        var heard = await FeedBench.CauseOfAsync(asked);
        await FeedBench.AssertBecomesAsync(() => quiet.Hardware.Lost is not null, "the loss was never kept");

        Assert.Multiple(() =>
        {
            Assert.That(heard, Is.EqualTo(cause));
            Assert.That(waited.Hardware.Lost?.Failure.Cause, Is.EqualTo(cause));
            Assert.That(quiet.Hardware.Lost?.Failure.Cause, Is.EqualTo(cause));
            Assert.That((waited.Port.Programs, quiet.Port.Programs), Is.EqualTo((0, 0)));
        });
    }

    /// <summary>
    /// A caller asks while a called-off opening is still being ended. It hears why there is no camera, the loss if
    /// there was one, and never a cancellation, since it called nothing off.
    /// </summary>
    [Test]
    public async Task ACallDuringACalledOffOpening_HearsWhyThereIsNoCamera([Values] bool afterALoss)
    {
        var bench = afterALoss ? await LostAsync() : new FeedBench();
        bench.Port.HoldClosings();
        using var callOff = new CancellationTokenSource();
        var proof = bench.Hardware.ProveAsync(callOff.Token);
        await bench.FeedAsync(afterALoss ? 2 : 1);
        await callOff.CancelAsync();
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the opening was never ended");

        var asked = bench.AskAsync();
        bool waited = await CameraBench.IsStillWaitingAsync(asked);
        bench.Port.LetClosingsGo();
        var heard = await CameraBench.OutcomeOfAsync(asked);
        var proofHeard = await CameraBench.OutcomeOfAsync(proof);

        Assert.Multiple(() =>
        {
            Assert.That(waited, Is.True, "the caller heard it before the program was gone");
            Assert.That(heard?.GetType(),
                Is.EqualTo(afterALoss ? typeof(CaptureFailedException) : typeof(InvalidOperationException)));
            Assert.That((heard as CaptureFailedException)?.Cause,
                Is.EqualTo(afterALoss ? CameraCause.ExitFailed : (CameraCause?)null));
            Assert.That(proofHeard, Is.InstanceOf<OperationCanceledException>());
            Assert.That(bench.Port.Programs, Is.Zero);
        });
    }

    /// <summary>
    /// The camera is closed just after a caller, or a look at the scene's light, was let in by the driver. It hears
    /// why as the module's fault, the module is down for it, and nothing is opened.
    /// </summary>
    [Test]
    public async Task ACallLetInJustBeforeTheLoss_HearsWhy_AndOpensNothing([Values] bool looksAtTheLight)
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        feed.Die();
        await FeedBench.AssertBecomesAsync(() => bench.Hardware.Lost is not null, "the loss was never kept");

        // Nobody has told the driver of the loss yet, so it lets this call in, as it would one from just before.
        Task call = looksAtTheLight
            ? bench.Driver.ReadSceneLightAsync(CancellationToken.None)
            : bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        var outcome = await CameraBench.OutcomeOfAsync(call);

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(outcome, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
            Assert.That((await bench.ModuleAsync()).Reason, Is.EqualTo(PartReason.HardwareFault));
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 0)));
        });
    }

    /// <summary>A camera that was never open gives nobody a picture, and is not opened by the asking.</summary>
    [Test]
    public async Task ACameraNeverOpened_RefusesAPicture_AndStaysClosed()
    {
        var bench = new FeedBench();

        var outcome = await CameraBench.OutcomeOfAsync(bench.AskAsync());

        Assert.That(outcome, Is.TypeOf<InvalidOperationException>());
        Assert.That(bench.Port.Openings, Is.Zero);
    }

    /// <summary>
    /// A camera that died and whose program won't go is lost as one that couldn't be ended, whatever it died of, so
    /// the module stays held even if that program goes later. No proof starts another beside it.
    /// </summary>
    [Test]
    public async Task ADeadCameraWhoseProgramWontGo_IsLostAsUnreapable_AndNoOtherStarts()
    {
        var (bench, feed) = await FeedBench.OpenAsync();
        feed.RefuseToEnd();
        var asked = bench.AskAsync();
        feed.Die();

        var heard = await FeedBench.CauseOfAsync(asked);
        var proof = await FeedBench.CauseOfAsync(bench.Hardware.ProveAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(heard, Is.EqualTo(CameraCause.Unreapable));
            Assert.That(bench.Hardware.Lost?.Failure.Cause, Is.EqualTo(CameraCause.Unreapable));
            Assert.That(proof, Is.EqualTo(CameraCause.Unreapable));
            Assert.That(bench.Hardware.HoldsAChild, Is.True);
            Assert.That(bench.Port.OpenedAsync(2).IsCompleted, Is.False);
        });
    }

    /// <summary>
    /// A camera closed on purpose is no loss: no failure is kept, and a proof that still waited opens it again by
    /// itself, since nobody called that proof off.
    /// </summary>
    [Test]
    public async Task ACameraClosedOnPurpose_IsNoLoss_AndAWaitingProofOpensItAgain()
    {
        var (bench, _) = await FeedBench.OpenAsync();
        var proof = bench.Hardware.ProveAsync(CancellationToken.None);

        var closing = await CameraBench.OutcomeOfAsync(bench.Hardware.CloseAsync());
        var lost = bench.Hardware.Lost;
        await bench.FinishOpeningAsync(proof, opening: 2);

        Assert.Multiple(() =>
        {
            Assert.That(closing, Is.Null);
            Assert.That(lost, Is.Null);
            Assert.That((bench.Port.MostPrograms, bench.Port.Programs), Is.EqualTo((1, 0)));
        });
    }

    /// <summary>
    /// A picture that still waits when the camera is closed on purpose hears that there is no camera, never a
    /// cancellation, since its caller called nothing off, and it opens nothing.
    /// </summary>
    [Test]
    public async Task APictureThatWaitsWhenTheCameraIsClosed_HearsThereIsNone()
    {
        var (bench, _) = await FeedBench.OpenAsync();
        var asked = bench.AskAsync();

        await CameraBench.OutcomeOfAsync(bench.Hardware.CloseAsync());
        int programsAfter = bench.Port.Programs;
        var heard = await CameraBench.OutcomeOfAsync(asked);

        Assert.Multiple(() =>
        {
            Assert.That(programsAfter, Is.Zero, "the close came back before the program was gone");
            Assert.That(heard, Is.TypeOf<InvalidOperationException>());
            Assert.That(bench.Hardware.Lost, Is.Null);
            Assert.That(bench.Port.Openings, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// An opening whose camera is closed on purpose before its first picture opens it anew. An older loss is no answer
    /// to it, since this is the call that may mend it.
    /// </summary>
    [Test]
    public async Task AnOpeningClosedOnPurpose_OpensTheCameraAnew([Values] bool afterALoss)
    {
        var bench = afterALoss ? await LostAsync() : new FeedBench();
        int first = afterALoss ? 2 : 1;
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        await bench.FeedAsync(first);

        await CameraBench.OutcomeOfAsync(bench.Hardware.CloseAsync());
        await bench.FinishOpeningAsync(opening, first + 1);

        Assert.Multiple(() =>
        {
            Assert.That(bench.Hardware.Lost, Is.Null);
            Assert.That((bench.Port.MostPrograms, bench.Port.Programs), Is.EqualTo((1, 1)));
        });
    }

    /// <summary>
    /// A close that can't see the program gone says so, and says it again as long as that program is there. One with
    /// nothing open does nothing.
    /// </summary>
    [Test]
    public async Task AClose_FailsOnlyWhenTheProgramWontGo()
    {
        var untouched = new FeedBench();
        var withNothingOpen = await CameraBench.OutcomeOfAsync(untouched.Hardware.CloseAsync());
        var (bench, feed) = await FeedBench.OpenAsync();
        feed.RefuseToEnd();

        var closing = await FeedBench.CauseOfAsync(bench.Hardware.CloseAsync());
        var closingAgain = await FeedBench.CauseOfAsync(bench.Hardware.CloseAsync());

        Assert.Multiple(() =>
        {
            Assert.That(withNothingOpen, Is.Null);
            Assert.That(untouched.Port.Openings, Is.Zero);
            Assert.That(closing, Is.EqualTo(CameraCause.Unreapable));
            Assert.That(closingAgain, Is.EqualTo(CameraCause.Unreapable));
        });
    }

    /// <summary>
    /// A close that meets a camera already dying waits for its program and comes back well, since the program is gone.
    /// Why it died is still kept as the loss.
    /// </summary>
    [Test]
    public async Task ACloseOfACameraThatIsDying_ComesBackOnceItsProgramIsGone()
    {
        var (bench, feed) = await FeedBench.OpenAsync();
        bench.Port.HoldClosings();
        feed.Die();
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the program was never ended");

        var closing = bench.Hardware.CloseAsync();
        bool waited = await CameraBench.IsStillWaitingAsync(closing);
        bench.Port.LetClosingsGo();
        var closed = await CameraBench.OutcomeOfAsync(closing);

        Assert.Multiple(() =>
        {
            Assert.That(waited, Is.True, "the close came back before the program was gone");
            Assert.That(closed, Is.Null);
            Assert.That(bench.Hardware.Lost?.Failure.Cause, Is.EqualTo(CameraCause.ExitFailed));
        });
    }

    /// <summary>A camera that was open, died and is gone.</summary>
    private static async Task<FeedBench> LostAsync()
    {
        var (bench, feed) = await FeedBench.OpenAsync();
        feed.Die();
        await FeedBench.AssertBecomesAsync(() => bench.Hardware.Lost is not null, "the loss was never kept");
        return bench;
    }
}
