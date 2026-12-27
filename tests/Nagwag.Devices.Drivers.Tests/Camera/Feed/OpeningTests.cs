using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed;

/// <summary>
/// Only a proof or an opening opens the camera, and it counts as open from its first good picture. Before that picture
/// a call-off leaves no program, after it a call-off ends nothing, and a loss is kept until a new opening gives one.
/// </summary>
public sealed class OpeningTests
{
    /// <summary>
    /// A proof of an open camera opens nothing: it takes the next picture taken after it asked, and called off, it ends
    /// only its own wait.
    /// </summary>
    [Test]
    public async Task AProofOfAnOpenCamera_TakesTheNextPicture_AndOpensNothing()
    {
        var (bench, _) = await FeedBench.QualifiedAsync();
        using var callOff = new CancellationTokenSource();

        var proof = bench.Hardware.ProveAsync(CancellationToken.None);
        var leaving = bench.Hardware.ProveAsync(callOff.Token);
        await callOff.CancelAsync();
        var left = await CameraBench.OutcomeOfAsync(leaving);
        bool waited = !proof.IsCompleted;
        bench.Clock.Advance(FeedBench.Pace);
        var still = await FeedBench.StillOfAsync(proof);

        Assert.Multiple(() =>
        {
            Assert.That(left, Is.InstanceOf<OperationCanceledException>());
            Assert.That(waited, Is.True, "the proof took a picture from before it asked");
            Assert.That(still.SensorTimeUtc, Is.EqualTo(bench.Clock.GetUtcNow()));
            Assert.That(bench.Port.Openings, Is.EqualTo(1));
            Assert.That(bench.Port.Programs, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A picture the sensor took before the opening began proves nothing: it is skipped, and the camera isn't well
    /// until one taken after it comes.
    /// </summary>
    [Test]
    public async Task AnOpeningsFirstPicture_FromBeforeItBegan_IsSkipped()
    {
        var bench = new FeedBench();
        long began = bench.Clock.GetTimestamp();
        var qualifying = bench.Driver.QualifyAsync(CancellationToken.None);
        var feed = await bench.FeedAsync(1);
        feed.GoQuiet();

        feed.SendTakenAt(began - 1);
        await FeedBench.AssertBecomesAsync(() => bench.Port.HasDealtWith(1), "the reader stopped reading");
        bool qualifiedOnIt = qualifying.IsCompleted;
        var moduleThen = await bench.ModuleAsync();
        bench.Clock.Advance(FeedBench.Pace);
        feed.SendTakenAt(bench.Clock.GetTimestamp());
        var outcome = await CameraBench.OutcomeOfAsync(qualifying);

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(qualifiedOnIt, Is.False);
            Assert.That(moduleThen.Reason, Is.EqualTo(PartReason.NoResponse));
            Assert.That(outcome, Is.Null);
            Assert.That(await bench.ModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        });
    }

    /// <summary>
    /// A picture that says it was taken later than now is a broken one, in an opening and in an open camera alike: it
    /// is given to nobody, and the program is ended for a time that can't be right, never for a torn picture.
    /// </summary>
    [Test]
    public async Task APictureFromLaterThanNow_IsABrokenOne([Values] bool isOpenAlready)
    {
        var bench = new FeedBench();
        var waiting = bench.Hardware.OpenAsync(CancellationToken.None);
        var feed = await bench.FeedAsync(1);
        if (isOpenAlready)
        {
            bench.Clock.Advance(FeedBench.Pace);
            await FeedBench.StillOfAsync(waiting);
            waiting = bench.AskAsync();
        }

        bench.Clock.Advance(FeedBench.Pace / 2);
        feed.SendTakenAt(bench.Clock.GetTimestamp() + 1);

        Assert.That(await FeedBench.CauseOfAsync(waiting), Is.EqualTo(CameraCause.TimeInvalid));
        Assert.That(bench.Port.Programs, Is.Zero);
    }

    /// <summary>
    /// A proof called off before the first good picture, while the program starts or once it runs, ends the program
    /// and comes back only when it is gone, as a call-off and no failure.
    /// </summary>
    [Test]
    public async Task AProofCalledOffBeforeItsFirstPicture_LeavesNoProgram([Values] bool hasStarted)
    {
        var bench = new FeedBench();
        if (!hasStarted) bench.Port.HoldOpenings();
        bench.Port.HoldClosings();
        using var callOff = new CancellationTokenSource();
        var proof = bench.Hardware.ProveAsync(callOff.Token);
        if (hasStarted) await bench.FeedAsync(1);
        await FeedBench.AssertComesAsync(bench.Port.OpeningReached, "nothing was opened");

        await callOff.CancelAsync();
        bool waitedForTheEnd = !hasStarted || await CameraBench.IsStillWaitingAsync(proof);
        bench.Port.LetClosingsGo();
        var outcome = await CameraBench.OutcomeOfAsync(proof);

        Assert.Multiple(() =>
        {
            Assert.That(waitedForTheEnd, Is.True, "the proof came back before its program was gone");
            Assert.That(outcome, Is.InstanceOf<OperationCanceledException>());
            Assert.That(bench.Port.Programs, Is.Zero);
            Assert.That(bench.Port.Openings, Is.EqualTo(1));
            Assert.That(bench.Hardware.Lost, Is.Null);
        });
    }

    /// <summary>
    /// Called off after its first picture, an opening leaves the camera open, and a minute later the same program still
    /// serves.
    /// </summary>
    [Test]
    public async Task ACallOffAfterTheFirstPicture_LeavesTheCameraOpen()
    {
        var bench = new FeedBench();
        using var callOff = new CancellationTokenSource();
        await bench.FinishOpeningAsync(bench.Hardware.OpenAsync(callOff.Token), opening: 1);

        await callOff.CancelAsync();
        await bench.RunOnAsync(TimeSpan.FromMinutes(1));
        var asked = bench.AskAsync();
        bench.Clock.Advance(FeedBench.Pace);
        await FeedBench.StillOfAsync(asked);

        Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 1)));
    }

    /// <summary>
    /// While the camera is opening, a proof, an opening and a caller's picture all wait on that one program, and each
    /// gets the picture that opens it.
    /// </summary>
    [Test]
    public async Task WhileTheCameraIsOpening_EveryCallJoins_AndGetsAPicture()
    {
        var bench = new FeedBench();
        Task<CameraStill>[] calls =
        [
            bench.Hardware.ProveAsync(CancellationToken.None),
            bench.Hardware.ProveAsync(CancellationToken.None),
            bench.Hardware.OpenAsync(CancellationToken.None),
            bench.AskAsync()
        ];

        await bench.FinishOpeningAsync(Task.WhenAll(calls), opening: 1);
        var given = await Task.WhenAll(calls);

        Assert.Multiple(() =>
        {
            Assert.That(given, Has.All.SameAs(given[0]));
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 1)));
        });
    }

    /// <summary>
    /// An opening asked for while the camera is being closed waits until that program is gone, and only then opens a
    /// new one, so there are never two.
    /// </summary>
    [Test]
    public async Task AnOpeningWhileTheCameraCloses_WaitsForItsEnd_AndThenOpens()
    {
        var (bench, _) = await FeedBench.OpenAsync();
        bench.Port.HoldClosings();
        var closing = bench.Hardware.CloseAsync();
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the camera was never closed");

        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        bool waited = await CameraBench.IsStillWaitingAsync(opening);
        int openingsThen = bench.Port.Openings;
        bench.Port.LetClosingsGo();
        var closed = await CameraBench.OutcomeOfAsync(closing);
        await bench.FinishOpeningAsync(opening, opening: 2);

        Assert.Multiple(() =>
        {
            Assert.That(waited, Is.True, "the opening took the camera that was being closed");
            Assert.That(openingsThen, Is.EqualTo(1), "a second program was started beside the first");
            Assert.That(closed, Is.Null);
            Assert.That((bench.Port.Programs, bench.Port.MostPrograms), Is.EqualTo((1, 1)));
        });
    }

    /// <summary>
    /// Called off while it waits for a camera that is being closed, whether or not that one ever gave a picture, an
    /// opening leaves at once and opens nothing.
    /// </summary>
    [Test]
    public async Task AnOpeningCalledOffWhileTheCameraCloses_LeavesAtOnce_AndOpensNothing([Values] bool gaveAPicture)
    {
        var bench = new FeedBench();
        using var firstCallOff = new CancellationTokenSource();
        var first = bench.Hardware.OpenAsync(firstCallOff.Token);
        await bench.FeedAsync(1);
        if (gaveAPicture) await bench.FinishOpeningAsync(first, opening: 1);
        bench.Port.HoldClosings();
        Task closing = gaveAPicture ? bench.Hardware.CloseAsync() : first;
        await firstCallOff.CancelAsync();
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the camera was never closed");
        using var callOff = new CancellationTokenSource();
        var opening = bench.Hardware.OpenAsync(callOff.Token);

        await callOff.CancelAsync();
        var left = await CameraBench.OutcomeOfAsync(opening);
        bool stillCloses = !closing.IsCompleted;
        bench.Port.LetClosingsGo();
        await CameraBench.OutcomeOfAsync(closing);

        Assert.Multiple(() =>
        {
            Assert.That(left, Is.InstanceOf<OperationCanceledException>());
            Assert.That(stillCloses, Is.True);
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 0)));
        });
    }

    /// <summary>
    /// After a loss, an opening that fails and one that is called off both leave that loss as it was, and only the
    /// first good picture of a new one clears it.
    /// </summary>
    [Test]
    public async Task ALoss_IsKept_UntilANewOpeningGivesAGoodPicture()
    {
        var (bench, feed) = await FeedBench.OpenAsync();
        feed.Die();
        await FeedBench.AssertBecomesAsync(() => bench.Hardware.Lost is not null, "the loss was never kept");
        var loss = bench.Hardware.Lost;

        bench.Port.FailOpenings(new CaptureFailedException(CameraCause.HeldElsewhere));
        var failed = await FeedBench.CauseOfAsync(bench.Hardware.ProveAsync(CancellationToken.None));
        var afterTheFailure = bench.Hardware.Lost;
        bench.Port.FailOpenings(null);

        using var callOff = new CancellationTokenSource();
        var calledOff = bench.Hardware.ProveAsync(callOff.Token);
        await bench.FeedAsync(2);
        var whileOpening = bench.Hardware.Lost;
        await callOff.CancelAsync();
        await CameraBench.OutcomeOfAsync(calledOff);
        var afterTheCallOff = bench.Hardware.Lost;

        await bench.FinishOpeningAsync(bench.Hardware.ProveAsync(CancellationToken.None), opening: 3);

        Assert.Multiple(() =>
        {
            Assert.That(loss?.Failure.Cause, Is.EqualTo(CameraCause.ExitFailed));
            Assert.That(failed, Is.EqualTo(CameraCause.HeldElsewhere));
            Assert.That(afterTheFailure, Is.SameAs(loss));
            Assert.That(whileOpening, Is.SameAs(loss));
            Assert.That(afterTheCallOff, Is.SameAs(loss));
            Assert.That(bench.Hardware.Lost, Is.Null);
        });
    }

    /// <summary>
    /// An opening that failed keeps its failure even when its caller leaves while its program is being ended, so a
    /// broken camera is never taken for a caller who gave up.
    /// </summary>
    [Test]
    public async Task AnOpeningThatFailed_KeepsItsFailure_WhenItsCallerLeaves()
    {
        var bench = new FeedBench();
        bench.Port.HoldClosings();
        using var callOff = new CancellationTokenSource();
        var proof = bench.Hardware.ProveAsync(callOff.Token);
        (await bench.FeedAsync(1)).Die();
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the program was never ended");

        await callOff.CancelAsync();
        bench.Port.LetClosingsGo();

        Assert.That(await FeedBench.CauseOfAsync(proof), Is.EqualTo(CameraCause.ExitFailed));
    }
}
