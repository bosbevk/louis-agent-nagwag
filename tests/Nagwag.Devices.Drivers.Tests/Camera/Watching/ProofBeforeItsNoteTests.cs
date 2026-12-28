using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Cooling;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Bench;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Watch;
using Nagwag.Devices.Drivers.Tests.Camera.Pace;

namespace Nagwag.Devices.Drivers.Tests.Camera.Watching;

/// <summary>
/// A trial's photo that came back counts before the log hears of it. So a log that hangs until the trial's time is up
/// costs the camera nothing it is owed, and holds up no stop past its deadline.
/// </summary>
public sealed class ProofBeforeItsNoteTests
{
    private readonly List<FeedBench> _benches = [];

    /// <summary>What kept the start from taking its photo.</summary>
    public enum KeptBack
    {
        /// <summary>The Pi was too hot, so the camera proves itself by its cooling photo.</summary>
        TooHot,

        /// <summary>Somebody else's program had the camera.</summary>
        AnotherProgram
    }

    /// <summary>Lets every log go that still hangs.</summary>
    [TearDown]
    public void LetTheLogsGo()
    {
        foreach (var bench in _benches) bench.Journal.LetGo();
    }

    /// <summary>
    /// The start took no photo, and its trial's photo comes back. As the log is told so, the trial's time runs out and
    /// the service keeps that as a missed deadline. The camera counted as proved before that. So it is down for no
    /// more than the 30 seconds until its next trial, and back by that one photo.
    /// </summary>
    [Test]
    public async Task AProofWhoseTokenEndsOverItsNote_StillCounts([Values] KeptBack by)
    {
        var bench = NewBench();
        await KeepTheStartBackAsync(bench, by);
        using var time = new CancellationTokenSource();
        var (last, well) = by is KeptBack.TooHot
            ? (CameraFinding.CoolingPhotoTaken, SlowedPhotos.Degraded(PartReason.Overheated))
            : (CameraFinding.ModuleProvedAgain, PartHealth.Ok(DevicePart.CameraModule));
        PartHealth? asItWasTold = null;
        bench.Journal.WhenTold = note =>
        {
            if (note.Finding != last || time.IsCancellationRequested) return;
            asItWasTold = bench.ModuleAsync().GetAwaiter().GetResult();
            time.Cancel();
            bench.Driver.KeepTimeout([DevicePart.CameraModule]);
        };

        await CameraBench.OutcomeOfAsync(bench.Driver.TakeTrialAsync(time.Token));
        await CameraBench.OutcomeOfAsync(bench.Driver.NotesWritten);
        var missed = await bench.ModuleAsync();
        var stills = await StoppedCamera.WatchAsync(bench, TimeSpan.FromMinutes(2));

        Assert.That(missed, Is.EqualTo(
            new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.NoResponse)));
        Assert.That(stills, Is.EqualTo(new[] { CameraModuleState.FailureHoldOff }));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(well));
        Assert.That(asItWasTold, Is.EqualTo(well), "as the log was told");
    }

    /// <summary>
    /// A trial's photo has come back after a failure, and the log hangs over the line that says so. The trial is over
    /// all the same, and a stop with one second to spare ends well at the end of that second.
    /// </summary>
    [Test]
    public async Task AStop_IsntHeldUpByTheProofsNote()
    {
        var bench = NewBench();
        Assert.That(await CameraBench.OutcomeOfAsync(bench.Driver.QualifyAsync(CancellationToken.None)), Is.Null);
        bench.Stills.Fail(CameraCause.ExitFailed);
        await bench.OutcomeOfAPhotoAsync();
        bench.Stills.Mend();
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);
        bench.Journal.Hang();
        var trial = Task.Run(() => bench.Driver.TakeTrialAsync(CancellationToken.None));
        await WatchBench.AssertBecomesAsync(
            () => bench.Journal.Findings.Contains(CameraFinding.ModuleProvedAgain), "the proof was never told");
        Assert.That(await CameraBench.OutcomeOfAsync(trial), Is.Null, "the trial, while the log hangs");

        // The clock the stop's own short wait is on stands still, so only this deadline can end it.
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        var stop = await CameraBench.OutcomeOfAsync(Task.Run(() => bench.Driver.StopAsync(deadline.Token)));

        Assert.That(stop, Is.Null);
    }

    /// <summary>A camera of single stills that nobody has started yet.</summary>
    private FeedBench NewBench()
    {
        var bench = new FeedBench(DrivenCamera.OfSingleStills);
        _benches.Add(bench);
        return bench;
    }

    /// <summary>
    /// Starts this camera with that in its way, sees that no photo was taken, and lets time pass until its trial is
    /// due.
    /// </summary>
    private static async Task KeepTheStartBackAsync(FeedBench bench, KeptBack by)
    {
        bool isTooHot = by is KeptBack.TooHot;
        if (isTooHot) bench.Pi.Say(HeatLimits.Highest.Pi.Stop);
        else bench.Stills.SetAnotherProgram(new CaptureFailedException(CameraCause.HeldElsewhere));
        var start = await CameraBench.OutcomeOfAsync(bench.Driver.QualifyAsync(CancellationToken.None));
        Assert.That(start, CameraBench.FailedAsTheModule(isTooHot ? PartReason.Overheated : PartReason.InUse));

        bench.Pi.Say(40);
        bench.Stills.SetAnotherProgram(null);
        if (isTooHot) StoppedCamera.LetItRest(bench, StoppedCamera.Rest);
        else bench.Clock.Advance(CameraModuleState.FailureHoldOff);
        Assert.That((bench.Started, bench.Driver.IsTrialDue), Is.EqualTo(((0, 0), true)), "its trial is due");
    }
}
