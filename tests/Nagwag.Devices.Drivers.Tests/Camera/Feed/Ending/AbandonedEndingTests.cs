using System.Collections.Concurrent;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Tests.Clocks;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Ending;

/// <summary>
/// An ending that fails when nobody waits for it any more is still seen to fail, so no task is left faulted with
/// nobody to look at it.
/// </summary>
public sealed class AbandonedEndingTests
{
    /// <summary>How long the stop is given, on the bench's clock.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    /// <summary>A stop ran past its deadline and failed, and only then its program turns out not to go.</summary>
    [Test]
    public Task AProgramThatWontGoAfterTheStopHasLeft_LeavesNoFailureUnseen() =>
        AssertSeenAsync(StopThatLeavesAStuckProgramAsync);

    /// <summary>The camera fails in the very moment its caller leaves, who then never looks at the answer.</summary>
    [Test]
    public Task AFailureToldToACallerWhoLeft_IsNotLeftUnseen() => AssertSeenAsync(() =>
    {
        var failure = new CaptureFailedException(CameraCause.ExitFailed);
        var wait = new PictureWait(WaitPurpose.Proof, foundOpen: false, asked: 0, FeedLimits.Provisional,
            new SteppedClock());
        wait.End(failure);
        return Task.FromResult(failure);
    });

    /// <summary>
    /// A stop gives up at its deadline while the program still ends, and that program then turns out to be stuck. It
    /// gives the failure nobody waited for.
    /// </summary>
    private static async Task<CaptureFailedException> StopThatLeavesAStuckProgramAsync()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        feed.RefuseToEnd();
        bench.Port.HoldClosings();
        using var deadline = new CancellationTokenSource(Deadline, bench.Clock);
        var stopping = bench.Driver.StopAsync(deadline.Token);
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the camera was never closed");

        bench.Clock.Advance(Deadline);
        var stop = await CameraBench.OutcomeOfAsync(stopping);
        Assert.That(stop, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
        bench.Port.LetClosingsGo();
        await bench.AssertLostAsync();
        return bench.Hardware.Lost!.Failure;
    }

    /// <summary>
    /// Runs this scene, which gives the failure it left behind, and asserts that no task holding that one is collected
    /// unseen.
    /// </summary>
    private static async Task AssertSeenAsync(Func<Task<CaptureFailedException>> sceneAsync)
    {
        ConcurrentQueue<Exception> unseen = [];
        EventHandler<UnobservedTaskExceptionEventArgs> keep = (_, e) =>
        {
            foreach (var failed in e.Exception.Flatten().InnerExceptions) unseen.Enqueue(failed);
        };
        TaskScheduler.UnobservedTaskException += keep;
        try
        {
            var failure = await sceneAsync();

            // A task tells of an unseen failure only once it is collected, so the scene's own tasks are let go first.
            for (int round = 0; round < 10; round++)
            {
                await Task.Delay(5);
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            Assert.That(unseen, Has.No.Member(failure));
        }
        finally
        {
            TaskScheduler.UnobservedTaskException -= keep;
        }
    }
}
