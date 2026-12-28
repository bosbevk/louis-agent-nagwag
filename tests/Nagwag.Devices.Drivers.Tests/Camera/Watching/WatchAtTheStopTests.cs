using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Watch;
using Nagwag.Devices.Emulators.Camera;
using NUnit.Framework.Constraints;

namespace Nagwag.Devices.Drivers.Tests.Camera.Watching;

/// <summary>
/// The driver's stop ends the watch last. As long as a program of the camera is there its heat is watched, and once the
/// stop is over nothing is read any more, however that stop ended.
/// </summary>
public sealed class WatchAtTheStopTests
{
    private WatchedCamera _camera = new();
    private PretendCameraFeed _feed = null!;

    /// <summary>How a stop ends whose camera takes a while to close.</summary>
    public enum Ending
    {
        /// <summary>The program goes.</summary>
        Gone,

        /// <summary>The program won't go.</summary>
        WontGo,

        /// <summary>The stop's own time runs out first.</summary>
        OutOfTime,

        /// <summary>The stop breaks on a fault nobody expects of a camera's hardware.</summary>
        Broken
    }

    /// <summary>An open camera whose program is slow to end, and whose watch has gone round once.</summary>
    [SetUp]
    public async Task OpenTheCameraAsync()
    {
        (_camera, _feed) = await WatchedCamera.OpenAsync();
        _camera.Port.HoldClosings();
    }

    /// <summary>Lets go of whatever a test still holds.</summary>
    [TearDown]
    public void LetEverythingGo()
    {
        _camera.Port.LetClosingsGo();
        _camera.Journal.LetGo();
    }

    /// <summary>
    /// While the stop waits for the camera's program the next round begins, and reads the Pi. After the stop no round
    /// comes any more, whether the program went, wouldn't go or outlasted the stop, or the stop itself broke.
    /// </summary>
    [Test]
    public async Task TheWatchGoesOn_UntilTheStopIsOver([Values] Ending ending)
    {
        using var timeUp = new CancellationTokenSource();
        if (ending is Ending.WontGo) _feed.RefuseToEnd();
        if (ending is Ending.Broken) _camera.Looked.LookFault = new IOException();
        int before = _camera.Pi.StartedReads;
        var stopping = _camera.Driver.StopAsync(timeUp.Token);
        await FeedBench.AssertComesAsync(_camera.Port.ClosingReached, "the camera was never told to close");

        _camera.MoveToTheNextRound();
        await WatchBench.AssertBecomesAsync(() => _camera.Pi.StartedReads > before, "no round came during the stop");
        if (ending is Ending.OutOfTime) await timeUp.CancelAsync();
        else _camera.Port.LetClosingsGo();
        var stopped = await CameraBench.OutcomeOfAsync(stopping);
        int atItsEnd = _camera.Pi.StartedReads;
        await MoveOverThreeRoundsAsync();

        Assert.That(stopped, HowItEnds(ending));
        Assert.That((atItsEnd - before, _camera.Pi.StartedReads - atItsEnd), Is.EqualTo((1, 0)),
            "reads of the Pi during the stop, and after it");
    }

    /// <summary>
    /// The camera was lost and the log hangs for good as the stop tells that. The program that is still there is told
    /// to end all the same, the watch ends too, and so does the stop.
    /// </summary>
    [Test]
    public async Task ALogThatHangs_HoldsUpNeitherTheClosingNorTheWatchsEnd()
    {
        var stopping = await StopWhileTheLogHangsAsync();
        int before = _camera.Pi.StartedReads;
        await MoveOverThreeRoundsAsync();

        // On a busy machine the stop may begin its own short wait after those moves, so the clock goes on for it.
        await WatchBench.AssertBecomesAsync(() => HasEndedASecondLater(stopping), "the stop still waits for the log");
        Assert.That(await CameraBench.OutcomeOfAsync(stopping), Is.Null, "the stop, while the log hangs still");
        Assert.That(_camera.Pi.StartedReads, Is.EqualTo(before));
    }

    /// <summary>Lets a second of the clock pass, and says whether this has ended.</summary>
    private bool HasEndedASecondLater(Task task)
    {
        _camera.Clock.Advance(TimeSpan.FromSeconds(1));
        return task.IsCompleted;
    }

    /// <summary>
    /// The log is slow over the line the stop makes. The stop waits for it, so the program's end can't cut it off.
    /// </summary>
    [Test]
    public async Task TheStopsOwnLine_IsWrittenBeforeTheStopEnds()
    {
        var stopping = await StopWhileTheLogHangsAsync();
        Assert.That(await CameraBench.IsStillWaitingAsync(stopping), Is.True, "the stop, before its line is written");

        _camera.Journal.LetGo();
        Assert.That(await CameraBench.OutcomeOfAsync(stopping), Is.Null);
    }

    /// <summary>
    /// Stops a camera that was lost, whose program goes when it is told to, and waits until the log hangs over that
    /// loss.
    /// </summary>
    private async Task<Task> StopWhileTheLogHangsAsync()
    {
        _camera.Looked.LostInstead =
            new CameraLoss(new CaptureFailedException(CameraCause.TimedOut), _camera.Clock.GetTimestamp());
        _camera.Journal.Hang();

        // On a thread of its own, so a stop that waits for the log on its caller's thread is seen to.
        var stopping = Task.Run(() => _camera.Driver.StopAsync(CancellationToken.None));
        await FeedBench.AssertComesAsync(_camera.Port.ClosingReached, "the camera was never told to close");
        _camera.Port.LetClosingsGo();
        await WatchBench.AssertBecomesAsync(() => _camera.Journal.Findings.Contains(CameraFinding.CameraLost),
            "the loss was never told");
        return stopping;
    }

    /// <summary>What such a stop gives whoever asked for it.</summary>
    private static IResolveConstraint HowItEnds(Ending ending) => ending switch
    {
        Ending.Gone => Is.Null,
        Ending.WontGo or Ending.OutOfTime => CameraBench.FailedAsTheModule(PartReason.CannotClose),
        Ending.Broken => Is.InstanceOf<IOException>(),
        _ => throw new ArgumentOutOfRangeException(nameof(ending))
    };

    /// <summary>
    /// Moves the clock over three beats of the watch, and gives each a moment of real time, in which one that still
    /// goes round would read the Pi.
    /// </summary>
    private async Task MoveOverThreeRoundsAsync()
    {
        for (var round = 0; round < 3; round++)
        {
            _camera.MoveToTheNextRound();
            await Task.Delay(TimeSpan.FromMilliseconds(30));
        }
    }
}
