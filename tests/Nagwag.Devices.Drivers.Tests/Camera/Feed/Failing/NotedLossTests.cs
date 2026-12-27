using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Fakes;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Failing;

/// <summary>
/// The driver notes each loss of an open camera once, with its cause, the first time it is asked anything after it. A
/// caller who waited and heard of that loss adds no failed still to it.
/// </summary>
public sealed class NotedLossTests
{
    /// <summary>What can be asked of the driver after a loss that must note it.</summary>
    public enum Question
    {
        /// <summary>How its parts are.</summary>
        Health,

        /// <summary>A picture, which is refused.</summary>
        Picture,

        /// <summary>How light the scene is, which is refused.</summary>
        Light,

        /// <summary>To stop.</summary>
        Stop
    }

    /// <summary>
    /// Nobody waited when the camera was lost. The first question after it notes the loss with its cause, whichever
    /// question that is, and asking again notes nothing more.
    /// </summary>
    [Test]
    public async Task ALossNobodyWaitedFor_IsNotedOnce_ByTheFirstQuestion([Values] Question question)
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        await DieAsync(bench, feed);

        await AskAsync(bench, question);
        var byTheFirst = CausesOf(bench);
        await AskAsync(bench, question);
        await bench.ModuleAsync();

        Assert.Multiple(() =>
        {
            // Read before anything else was asked, since the health at the end would note a loss the question forgot.
            Assert.That(byTheFirst, Is.EqualTo(new[] { (CameraFinding.CameraLost, CameraCause.ExitFailed) }));
            Assert.That(CausesOf(bench), Is.EqualTo(byTheFirst));
        });
    }

    /// <summary>Three wait when the camera is lost. The loss is noted once, and nothing as a failed still.</summary>
    [Test]
    public async Task ALossThreeWaitedFor_IsNotedOnce_AndNoStillAsFailed()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        Task[] waiting = [AskAsync(bench, Question.Picture), AskAsync(bench, Question.Picture),
            AskAsync(bench, Question.Picture)];

        feed.Die();
        foreach (var caller in waiting) await CameraBench.OutcomeOfAsync(caller);
        await bench.ModuleAsync();

        Assert.That(FindingsOf(bench), Is.EqualTo(new[] { CameraFinding.CameraLost }));
    }

    /// <summary>
    /// Only a trial comes after the loss. It notes the loss before it mends anything, so the log never says that a
    /// camera came back without saying first that it was gone.
    /// </summary>
    [Test]
    public async Task ALossOnlyATrialFinds_IsNotedBeforeTheCameraIsProvedAgain()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        await DieAsync(bench, feed);
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);

        await bench.FinishOpeningAsync(bench.Driver.TakeTrialAsync(CancellationToken.None), opening: 2);

        Assert.That(FindingsOf(bench),
            Is.EqualTo(new[] { CameraFinding.CameraLost, CameraFinding.ModuleProvedAgain }));
    }

    /// <summary>The trial's own opening fails too. That is noted after the loss, as a failed still.</summary>
    [Test]
    public async Task ATrialThatFailsAfterALoss_IsNotedAsAFailedStill()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        await DieAsync(bench, feed);
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);

        var trial = bench.Driver.TakeTrialAsync(CancellationToken.None);
        (await bench.FeedAsync(2)).SendBroken();
        await CameraBench.OutcomeOfAsync(trial);
        await bench.ModuleAsync();

        Assert.That(CausesOf(bench), Is.EqualTo(new[]
        {
            (CameraFinding.CameraLost, CameraCause.ExitFailed),
            (CameraFinding.StillFailed, CameraCause.JpegInvalid)
        }));
    }

    /// <summary>
    /// The camera is lost, comes back and is lost again within the same moment of the clock. Those are two losses, and
    /// each is noted.
    /// </summary>
    [Test]
    public async Task TwoLossesAtTheSameMoment_AreNotedAsTwo()
    {
        var bench = new FeedBench();
        var camera = new HookedCamera(bench.Hardware);
        var driver = new CameraDriver(camera, QuietWatch.BuildOver(bench.Heat), bench.Journal, bench.Clock);
        long moment = bench.Clock.GetTimestamp();

        camera.LostInstead = new CameraLoss(new CaptureFailedException(CameraCause.TimedOut), moment);
        await driver.CheckHealthAsync(CancellationToken.None);
        camera.LostInstead = null;
        await driver.CheckHealthAsync(CancellationToken.None);
        camera.LostInstead = new CameraLoss(new CaptureFailedException(CameraCause.TimedOut), moment);
        await driver.CheckHealthAsync(CancellationToken.None);

        Assert.That(FindingsOf(bench), Is.EqualTo(new[] { CameraFinding.CameraLost, CameraFinding.CameraLost }));
    }

    /// <summary>Whether a trial is due is asked every second, and asking it notes nothing.</summary>
    [Test]
    public async Task AskingWhetherATrialIsDue_NotesNothing()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        await DieAsync(bench, feed);

        for (var second = 1; second <= 10; second++)
        {
            bench.Clock.Advance(TimeSpan.FromSeconds(1));
            _ = bench.Driver.IsTrialDue;
        }

        Assert.That(FindingsOf(bench), Is.Empty);
    }

    /// <summary>Asks this of the driver, and waits until it has answered, whatever it answered.</summary>
    private static Task<Exception?> AskAsync(FeedBench bench, Question question) =>
        CameraBench.OutcomeOfAsync(question switch
        {
            Question.Picture => bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None),
            Question.Light => bench.Driver.ReadSceneLightAsync(CancellationToken.None),
            Question.Stop => bench.Driver.StopAsync(CancellationToken.None),
            _ => bench.Driver.CheckHealthAsync(CancellationToken.None)
        });

    /// <summary>Lets the camera die, and waits until it is lost.</summary>
    private static async Task DieAsync(FeedBench bench, PretendCameraFeed feed)
    {
        feed.Die();
        await bench.AssertLostAsync();
    }

    /// <summary>What was noted, but for the head with no motor, which every start notes.</summary>
    private static IReadOnlyList<CameraNote> NotesOf(FeedBench bench) =>
        [.. bench.Journal.Notes.Where(note => note.Finding is not CameraFinding.HeadHasNoMotor)];

    /// <summary>The finding of each of those notes.</summary>
    private static IReadOnlyList<CameraFinding> FindingsOf(FeedBench bench) =>
        [.. NotesOf(bench).Select(note => note.Finding)];

    /// <summary>Each of those notes' finding with the cause it brought.</summary>
    private static IReadOnlyList<(CameraFinding Finding, CameraCause? Cause)> CausesOf(FeedBench bench) =>
        [.. NotesOf(bench).Select(note => (note.Finding, note.Failure?.Cause))];
}
