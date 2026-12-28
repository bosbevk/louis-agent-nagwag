using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Watch;

namespace Nagwag.Devices.Drivers.Tests.Camera;

/// <summary>
/// The camera driver's stop over the pretend hardware, its deadline on the fake clock: it calls off a still in flight
/// and waits for its child to be gone, a child it can't see gone is the module's fault, and nothing is taken after.
/// </summary>
public sealed class CameraStopTests
{
    /// <summary>How long the stop is given, on the bench's clock.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    /// <summary>
    /// A stop while a still is taken calls it off, and ends well once its child is reaped, inside its deadline, with
    /// the capture ending as a cancellation.
    /// </summary>
    [Test]
    public async Task AStopMidCapture_ReapsTheChild_WithinItsDeadline()
    {
        var bench = await CameraBench.QualifiedAsync();
        var held = bench.Hardware.Hold();
        var capture = bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        await CameraBench.ReachedAsync(held);
        using var deadline = new CancellationTokenSource(Deadline, bench.Clock);

        var stop = await CameraBench.OutcomeOfAsync(bench.Driver.StopAsync(deadline.Token));

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(stop, Is.Null);
            Assert.That(deadline.IsCancellationRequested, Is.False);
            Assert.That(await CameraBench.OutcomeOfAsync(capture), Is.InstanceOf<OperationCanceledException>());
        });
    }

    /// <summary>
    /// A stop whose child won't end waits until its deadline and no longer, then fails as a module that can't be
    /// closed, and the module's health says so.
    /// </summary>
    [Test]
    public async Task AStopWhoseChildCannotBeReaped_EndsAtItsDeadline_WithTheModuleDown()
    {
        var bench = await CameraBench.QualifiedAsync();
        var held = bench.Hardware.HoldPastItsCallOff();
        var capture = bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        await CameraBench.ReachedAsync(held);
        using var deadline = new CancellationTokenSource(Deadline, bench.Clock);
        var stopping = bench.Driver.StopAsync(deadline.Token);
        var waitedBeforeTheDeadline = await CameraBench.IsStillWaitingAsync(stopping);

        bench.Clock.Advance(Deadline);
        var stop = await CameraBench.OutcomeOfAsync(stopping);

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(waitedBeforeTheDeadline, Is.True);
            Assert.That(stop, CameraBench.FailedAsTheModule(PartReason.CannotClose));
            Assert.That((await bench.HealthOfAsync(DevicePart.CameraModule))?.Reason,
                Is.EqualTo(PartReason.CannotClose));
        });
        held.Fail(CameraCause.Unreapable);
        await CameraBench.OutcomeOfAsync(capture);
    }

    /// <summary>A stop that reaches its deadline with a still's child not seen gone notes it, once.</summary>
    [Test]
    public async Task AStopPastItsDeadline_NotesChildOutlivedStop()
    {
        var bench = await CameraBench.QualifiedAsync();
        var held = bench.Hardware.HoldPastItsCallOff();
        var capture = bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        await CameraBench.ReachedAsync(held);
        using var deadline = new CancellationTokenSource(Deadline, bench.Clock);
        var stopping = bench.Driver.StopAsync(deadline.Token);

        bench.Clock.Advance(Deadline);
        await CameraBench.OutcomeOfAsync(stopping);

        Assert.That(bench.Journal.Notes.Where(note => note.Finding == CameraFinding.ChildOutlivedStop),
            Is.EqualTo(new[] { new CameraNote(DevicePart.CameraModule, CameraFinding.ChildOutlivedStop) }));
        held.Fail(CameraCause.Unreapable);
        await CameraBench.OutcomeOfAsync(capture);
    }

    /// <summary>A stop holds the module locked out even once a failure's hold-off has ended.</summary>
    [Test]
    public async Task TheStop_OutranksTheHoldOffsEnd()
    {
        var bench = await CameraBench.QualifiedAsync();
        bench.Hardware.Fail(CameraCause.ExitFailed);
        await bench.OutcomeOfAPictureAsync();
        await bench.Driver.StopAsync(CancellationToken.None);

        bench.Clock.Advance(CameraModuleState.FailureHoldOff);

        Assert.That((await bench.HealthOfAsync(DevicePart.CameraModule))?.Reason,
            Is.EqualTo(PartReason.ProtectionLockout));
    }

    /// <summary>
    /// A stop whose port says the child couldn't be reaped fails as a module that can't be closed at once, before its
    /// deadline.
    /// </summary>
    [Test]
    public async Task AStopWhosePortSaysUnreapable_FailsAsTheModule_BeforeItsDeadline()
    {
        var bench = await CameraBench.QualifiedAsync();
        var held = bench.Hardware.HoldPastItsCallOff();
        var capture = bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        await CameraBench.ReachedAsync(held);
        using var deadline = new CancellationTokenSource(Deadline, bench.Clock);
        var stopping = bench.Driver.StopAsync(deadline.Token);

        held.Fail(CameraCause.Unreapable);
        var stop = await CameraBench.OutcomeOfAsync(stopping);

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(stop, CameraBench.FailedAsTheModule(PartReason.CannotClose));
            Assert.That(deadline.IsCancellationRequested, Is.False);
            Assert.That(await CameraBench.OutcomeOfAsync(capture),
                CameraBench.FailedAsTheModule(PartReason.CannotClose));
        });
    }

    /// <summary>
    /// A stop after a capture whose child couldn't be reaped fails at once as a module that can't be closed, noting the
    /// child once, since that child may still hold the camera when the stop frees it.
    /// </summary>
    [Test]
    public async Task AStopAfterACaptureLeftItsChildUnreaped_FailsAsTheModule_AtOnce()
    {
        var bench = await CameraBench.QualifiedAsync();
        bench.Hardware.Fail(CameraCause.Unreapable);
        var capture = await bench.OutcomeOfAPictureAsync();
        using var deadline = new CancellationTokenSource(Deadline, bench.Clock);

        var stop = await CameraBench.OutcomeOfAsync(bench.Driver.StopAsync(deadline.Token));

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(capture, CameraBench.FailedAsTheModule(PartReason.CannotClose));
            Assert.That(stop, CameraBench.FailedAsTheModule(PartReason.CannotClose));
            Assert.That(deadline.IsCancellationRequested, Is.False);
            Assert.That(bench.Journal.Notes.Where(note => note.Finding == CameraFinding.ChildOutlivedStop),
                Is.EqualTo(new[] { new CameraNote(DevicePart.CameraModule, CameraFinding.ChildOutlivedStop) }));
            Assert.That((await bench.HealthOfAsync(DevicePart.CameraModule))?.Reason,
                Is.EqualTo(PartReason.CannotClose));
        });
    }

    /// <summary>
    /// The log hangs for good over a photo's line. The stop gives it one second for what is left and no more, then ends
    /// as it would have: well, or as a module that can't be closed when that photo left its child behind.
    /// </summary>
    [Test]
    public async Task AStop_WaitsOneSecondForTheLog_AndNoLonger([Values] bool leavesAChild)
    {
        var second = TimeSpan.FromSeconds(1);
        var almost = second - TimeSpan.FromMilliseconds(1);
        var bench = await CameraBench.QualifiedAsync();
        using var deadline = new CancellationTokenSource(Deadline, bench.Clock);
        if (leavesAChild) bench.Hardware.Fail(CameraCause.Unreapable);
        bench.Journal.Hang();
        try
        {
            await bench.OutcomeOfAPictureAsync();
            var stopping = bench.Driver.StopAsync(deadline.Token);

            // Its wait may begin on another thread, so the clock stands still until the stop waits, or has ended.
            await WatchBench.AssertBecomesAsync(() => bench.Clock.CountSet(second) > 0 || stopping.IsCompleted,
                "the stop never came to a wait of one second");
            bench.Clock.Advance(almost);
            bool waited = await CameraBench.IsStillWaitingAsync(stopping);
            bench.Clock.Advance(second - almost);
            var stop = await CameraBench.OutcomeOfAsync(stopping);

            Assert.That(waited, Is.True, "the stop, just before the second is over");
            Assert.That(stop, leavesAChild ? CameraBench.FailedAsTheModule(PartReason.CannotClose) : Is.Null);
        }
        finally
        {
            bench.Journal.LetGo();
        }
    }

    /// <summary>
    /// A stop after a child that couldn't be reaped has gone by itself ends well, with no later still to prove it.
    /// </summary>
    [Test]
    public async Task AStopOnceThatChildIsGone_EndsClean()
    {
        var bench = await CameraBench.QualifiedAsync();
        bench.Hardware.Fail(CameraCause.Unreapable);
        await bench.OutcomeOfAPictureAsync();
        bench.Hardware.Mend();

        var stop = await CameraBench.OutcomeOfAsync(bench.Driver.StopAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(stop, Is.Null);
            Assert.That(bench.Journal.Findings, Does.Not.Contain(CameraFinding.ChildOutlivedStop));
        });
    }

    /// <summary>
    /// A child that couldn't be reaped is gone at last and the camera is seen off. The trial after that comes back, so
    /// a stop after it ends well.
    /// </summary>
    [Test]
    public async Task AStopAfterALaterStillCameBack_EndsClean()
    {
        var bench = await CameraBench.QualifiedAsync();
        bench.Hardware.Fail(CameraCause.Unreapable);
        await bench.OutcomeOfAPictureAsync();
        bench.Hardware.Mend();
        bench.LookAtThePower(CameraPowerStatus.Off);
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);
        var later = await CameraBench.OutcomeOfAsync(bench.Driver.TakeTrialAsync(CancellationToken.None));
        var afterTheTrial = await bench.HealthOfAsync(DevicePart.CameraModule);

        var stop = await CameraBench.OutcomeOfAsync(bench.Driver.StopAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(later, Is.Null);
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(3), "the trial took no still");
            Assert.That(afterTheTrial, Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(stop, Is.Null);
        });
    }

    /// <summary>
    /// A stop while a trial's still is taken calls it off, ends well once its child is reaped, inside its deadline, and
    /// owes no trial an hour later.
    /// </summary>
    [Test]
    public async Task AStopMidTrial_ReapsTheChild_AndOwesNoTrial()
    {
        var bench = await CameraBench.QualifiedAsync();
        bench.Hardware.Fail(CameraCause.ExitFailed);
        await bench.OutcomeOfAPictureAsync();
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);
        var held = bench.Hardware.Hold();
        var trial = bench.Driver.TakeTrialAsync(CancellationToken.None);
        await CameraBench.ReachedAsync(held);
        using var deadline = new CancellationTokenSource(Deadline, bench.Clock);

        var stop = await CameraBench.OutcomeOfAsync(bench.Driver.StopAsync(deadline.Token));
        bool endedInTime = !deadline.IsCancellationRequested;
        var outcome = await CameraBench.OutcomeOfAsync(trial);

        // An hour on, so the hold-off the called-off trial started is long over.
        bench.Clock.Advance(TimeSpan.FromHours(1));
        bool dueAfter = bench.Driver.IsTrialDue;

        Assert.Multiple(() =>
        {
            Assert.That(stop, Is.Null);
            Assert.That(endedInTime, Is.True);
            Assert.That(outcome, Is.InstanceOf<OperationCanceledException>());
            Assert.That(dueAfter, Is.False);
        });
    }

    /// <summary>
    /// A second stop does nothing more: it neither waits for the child the first couldn't reap nor fails again.
    /// </summary>
    [Test]
    public async Task ASecondStop_DoesNothingMore()
    {
        var bench = await CameraBench.QualifiedAsync();
        var held = bench.Hardware.HoldPastItsCallOff();
        var capture = bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        await CameraBench.ReachedAsync(held);
        using var deadline = new CancellationTokenSource(Deadline, bench.Clock);
        var first = bench.Driver.StopAsync(deadline.Token);
        bench.Clock.Advance(Deadline);
        await CameraBench.OutcomeOfAsync(first);

        var second = await CameraBench.OutcomeOfAsync(bench.Driver.StopAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(second, Is.Null);
            Assert.That(capture.IsCompleted, Is.False);
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(2));
        });
        held.Fail(CameraCause.Unreapable);
        await CameraBench.OutcomeOfAsync(capture);
    }

    /// <summary>
    /// After a stop, a capture and a scene read are refused as the module locked out by the stop, and take no still.
    /// </summary>
    [Test]
    public async Task ACaptureAfterAStop_IsRefused_AndTakesNoStill()
    {
        var bench = await CameraBench.QualifiedAsync();
        await bench.Driver.StopAsync(CancellationToken.None);

        var capture = await bench.OutcomeOfAPictureAsync();
        var scene = await CameraBench.OutcomeOfAsync(bench.Driver.ReadSceneLightAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(capture, CameraBench.FailedAsTheModule(PartReason.ProtectionLockout));
            Assert.That(scene, CameraBench.FailedAsTheModule(PartReason.ProtectionLockout));
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(1));
        });
    }
}
