using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Ending;

/// <summary>
/// A proof closes the camera again once it has its picture, unless somebody else keeps it open, and it comes back only
/// when that program is gone.
/// </summary>
public sealed class ProofClosingTests
{
    /// <summary>Longer than one exposure, so whoever asks this much later needs a picture of its own.</summary>
    private static readonly TimeSpan AWhile = TimeSpan.FromMilliseconds(200);

    /// <summary>
    /// A proof of a closed camera gives its picture once its program is gone. That is no loss, and the start's check
    /// can open the camera again after it and find the module well.
    /// </summary>
    [Test]
    public async Task AProofOfAClosedCamera_GivesItsPicture_OnceTheProgramIsGone()
    {
        var bench = new FeedBench();
        bench.Port.HoldClosings();
        var proof = bench.Hardware.ProveAsync(CancellationToken.None);
        await bench.FeedAsync(1);
        bench.Clock.Advance(FeedBench.Pace);
        var taken = bench.Clock.GetUtcNow();
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the proof left the camera open");

        bool waited = await CameraBench.IsStillWaitingAsync(proof);
        bench.Port.LetClosingsGo();
        var still = await FeedBench.StillOfAsync(proof);
        int programsAfter = bench.Port.Programs;
        await bench.FinishOpeningAsync(bench.Driver.QualifyAsync(CancellationToken.None), opening: 2);

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(waited, Is.True, "the proof came back before the program was gone");
            Assert.That(still.SensorTimeUtc, Is.EqualTo(taken));
            Assert.That(programsAfter, Is.Zero);
            Assert.That(bench.Hardware.Lost, Is.Null);
            Assert.That(await bench.ModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(bench.Port.Programs, Is.Zero);
        });
    }

    /// <summary>
    /// Somebody opens the camera while the start's check is opening it, and the check gets its picture first. The check
    /// ends well and leaves the camera open, and the opening gets its own picture from the same program.
    /// </summary>
    [Test]
    public async Task AnOpeningThatJoinsTheStartsCheck_KeepsTheCameraOpen()
    {
        var bench = new FeedBench();
        var check = bench.Driver.QualifyAsync(CancellationToken.None);
        var feed = await bench.FeedAsync(1);
        feed.GoQuiet();
        bench.Clock.Advance(AWhile);
        long forTheCheck = bench.Clock.GetTimestamp();
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        bench.Clock.Advance(AWhile);

        feed.SendTakenAt(forTheCheck);
        var checkedAs = await CameraBench.OutcomeOfAsync(check);
        bool openingWaits = !opening.IsCompleted;
        feed.SendTakenAt(bench.Clock.GetTimestamp());
        var still = await FeedBench.StillOfAsync(opening);

        Assert.Multiple(() =>
        {
            Assert.That(checkedAs, Is.Null);
            Assert.That(openingWaits, Is.True, "the opening was given a picture from before it asked");
            Assert.That(still.SensorTimeUtc, Is.EqualTo(bench.Clock.GetUtcNow()));
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 1)));
        });
    }

    /// <summary>
    /// The start's check is called off before any picture, with somebody's opening waiting on the same program. The
    /// check leaves at once, and the opening goes on and gets its picture.
    /// </summary>
    [Test]
    public async Task ACheckCalledOff_LeavesTheOpeningThatJoinedIt()
    {
        var bench = new FeedBench();
        using var callOff = new CancellationTokenSource();
        var check = bench.Driver.QualifyAsync(callOff.Token);
        await bench.FeedAsync(1);
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);

        await callOff.CancelAsync();
        var left = await CameraBench.OutcomeOfAsync(check);
        await bench.FinishOpeningAsync(opening, opening: 1);

        Assert.Multiple(() =>
        {
            Assert.That(left, Is.InstanceOf<OperationCanceledException>());
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 1)));
        });
    }

    /// <summary>
    /// An opening that joined the start's check leaves before any picture. Nobody keeps the camera open any more, so
    /// the check closes it after its own picture.
    /// </summary>
    [Test]
    public async Task AnOpeningThatLeavesBeforeAnyPicture_KeepsNothingOpen()
    {
        var bench = new FeedBench();
        using var callOff = new CancellationTokenSource();
        var check = bench.Driver.QualifyAsync(CancellationToken.None);
        await bench.FeedAsync(1);
        var opening = bench.Hardware.OpenAsync(callOff.Token);

        await callOff.CancelAsync();
        var left = await CameraBench.OutcomeOfAsync(opening);
        await bench.FinishOpeningAsync(check, opening: 1);

        Assert.Multiple(() =>
        {
            Assert.That(left, Is.InstanceOf<OperationCanceledException>());
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 0)));
        });
    }

    /// <summary>
    /// A proof had its picture and left the camera open for an opening that waits for one of its own. That one leaves
    /// too, so nobody keeps the camera open any more, and it is closed before the opening hears that it was called off.
    /// </summary>
    [Test]
    public async Task AnOpeningThatLeavesAfterTheProofsPicture_ClosesTheCamera()
    {
        using var callOff = new CancellationTokenSource();
        var (bench, _, openings) = await ProvedUnderOpeningsAsync(callOff.Token);
        int programsBefore = bench.Port.Programs;

        await callOff.CancelAsync();
        var left = await CameraBench.OutcomeOfAsync(openings.Single());

        Assert.Multiple(() =>
        {
            Assert.That(programsBefore, Is.EqualTo(1), "the proof closed it under the opening");
            Assert.That(bench.Port.Programs, Is.Zero, "the camera is open and nobody keeps it so");
            Assert.That(left, Is.InstanceOf<OperationCanceledException>());
            Assert.That(bench.Hardware.Lost, Is.Null);
        });
    }

    /// <summary>
    /// Two openings wait after the proof had its picture, and one leaves. The camera stays open for the other, which
    /// gets its picture.
    /// </summary>
    [Test]
    public async Task OneOfTwoOpeningsThatLeaves_KeepsTheCameraOpenForTheOther()
    {
        using var callOff = new CancellationTokenSource();
        var (bench, feed, openings) = await ProvedUnderOpeningsAsync(callOff.Token, CancellationToken.None);

        await callOff.CancelAsync();
        var left = await CameraBench.OutcomeOfAsync(openings[0]);
        feed.SendTakenAt(bench.Clock.GetTimestamp());
        var stayed = await CameraBench.OutcomeOfAsync(openings[1]);

        Assert.Multiple(() =>
        {
            Assert.That(left, Is.InstanceOf<OperationCanceledException>());
            Assert.That(stayed, Is.Null);
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 1)));
        });
    }

    /// <summary>A proof of a camera kept open is called off before its picture, and the camera stays open.</summary>
    [Test]
    public async Task AProofCalledOffOverACameraKeptOpen_LeavesItOpen()
    {
        var (bench, _) = await FeedBench.OpenAsync();
        using var callOff = new CancellationTokenSource();
        var proof = bench.Hardware.ProveAsync(callOff.Token);

        await callOff.CancelAsync();
        var left = await CameraBench.OutcomeOfAsync(proof);

        Assert.Multiple(() =>
        {
            Assert.That(left, Is.InstanceOf<OperationCanceledException>());
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 1)));
        });
    }

    /// <summary>
    /// A proof of a camera somebody keeps open leaves it open, and the same program gives the next picture.
    /// </summary>
    [Test]
    public async Task AProofOfACameraKeptOpen_LeavesItOpen()
    {
        var (bench, _) = await FeedBench.OpenAsync();
        var proof = bench.Hardware.ProveAsync(CancellationToken.None);
        bench.Clock.Advance(FeedBench.Pace);
        await FeedBench.StillOfAsync(proof);
        int programsAfter = bench.Port.Programs;

        var asked = bench.AskAsync();
        bench.Clock.Advance(FeedBench.Pace);
        var next = await CameraBench.OutcomeOfAsync(asked);

        Assert.Multiple(() =>
        {
            Assert.That(programsAfter, Is.EqualTo(1));
            Assert.That(next, Is.Null);
            Assert.That(bench.Port.Openings, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A trial has its picture, but its program is still being ended when the trial's deadline comes. It hears of the
    /// call-off once that program is gone, and its picture proves nothing: the module stays down as no response.
    /// </summary>
    [Test]
    public async Task ATrialCalledOffWhileItsProgramEnds_ProvesNothing()
    {
        var bench = new FeedBench();
        await bench.FinishOpeningAsync(bench.Driver.QualifyAsync(CancellationToken.None), opening: 1);
        bench.Driver.KeepTimeout([DevicePart.CameraModule]);
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);
        bench.Port.HoldClosings();
        using var deadline = new CancellationTokenSource();
        var trial = bench.Driver.TakeTrialAsync(deadline.Token);
        await bench.FeedAsync(2);
        bench.Clock.Advance(FeedBench.Pace);
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the trial left the camera open");

        await deadline.CancelAsync();
        bool waited = await CameraBench.IsStillWaitingAsync(trial);
        bench.Port.LetClosingsGo();
        var outcome = await CameraBench.OutcomeOfAsync(trial);

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(waited, Is.True, "the trial came back before its program was gone");
            Assert.That(outcome, Is.InstanceOf<OperationCanceledException>());
            Assert.That((await bench.ModuleAsync()).Reason, Is.EqualTo(PartReason.NoResponse));
            Assert.That(bench.Journal.Findings, Does.Not.Contain(CameraFinding.ModuleProvedAgain));
            Assert.That(bench.Port.Programs, Is.Zero);
        });
    }

    /// <summary>
    /// The start's check got its picture, but its program won't go. A program that may still hold the camera is no
    /// proof, so the check fails, the module is down for it, and the open camera's loss is noted.
    /// </summary>
    [Test]
    public async Task AProofWhoseProgramWontGo_Fails_AndTheModuleIsDown()
    {
        var bench = new FeedBench();
        var check = bench.Driver.QualifyAsync(CancellationToken.None);
        var feed = await bench.FeedAsync(1);
        feed.RefuseToEnd();
        bench.Clock.Advance(FeedBench.Pace);

        var outcome = await CameraBench.OutcomeOfAsync(check);

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(outcome, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
            Assert.That((await bench.ModuleAsync()).Reason, Is.EqualTo(PartReason.HardwareFault));
            Assert.That(bench.Hardware.Lost?.Failure.Cause, Is.EqualTo(CameraCause.Unreapable));
            Assert.That(bench.Journal.Findings,
                Is.EqualTo(new[] { CameraFinding.HeadHasNoMotor, CameraFinding.CameraLost }));
        });
    }

    /// <summary>
    /// A camera that a proof opened and has had its picture of, while one opening for each of these callers came too
    /// late for that picture and waits for the next.
    /// </summary>
    private static async Task<(FeedBench Bench, PretendCameraFeed Feed, List<Task> Openings)>
        ProvedUnderOpeningsAsync(params CancellationToken[] callers)
    {
        var bench = new FeedBench();
        var proof = bench.Hardware.ProveAsync(CancellationToken.None);
        var feed = await bench.FeedAsync(1);
        feed.GoQuiet();
        bench.Clock.Advance(AWhile);
        long forTheProof = bench.Clock.GetTimestamp();
        List<Task> openings = [.. callers.Select(caller => bench.Hardware.OpenAsync(caller))];
        bench.Clock.Advance(AWhile);

        feed.SendTakenAt(forTheProof);
        await FeedBench.StillOfAsync(proof);
        return (bench, feed, openings);
    }
}
