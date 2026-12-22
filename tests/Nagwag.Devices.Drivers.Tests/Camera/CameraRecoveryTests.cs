using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;

namespace Nagwag.Devices.Drivers.Tests.Camera;

/// <summary>
/// How the camera's module comes back after a failed still, on the fake clock: it stays down for the failure's reason
/// through its hold-off, refusing without a still, and then the next request is the trial. Each failure and each
/// recovery is noted, whatever the journal does.
/// </summary>
public sealed class CameraRecoveryTests
{
    /// <summary>The smallest step of the fake clock.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>
    /// A failed still holds the module down for its reason a tick before the hold-off ends, not at it.
    /// </summary>
    [Test]
    public async Task AFailedStill_HoldsTheModuleDownForItsReason_UntilTheHoldOffEnds_ThenReadsOk()
    {
        var bench = await FailedOnceAsync(CameraCause.ExitFailed);

        bench.Clock.Advance(CameraModuleState.FailureHoldOff - Tick);
        var justBefore = await bench.HealthOfAsync(DevicePart.CameraModule);
        bench.Clock.Advance(Tick);
        var atTheEnd = await bench.HealthOfAsync(DevicePart.CameraModule);

        Assert.Multiple(() =>
        {
            Assert.That(justBefore?.Reason, Is.EqualTo(PartReason.HardwareFault));
            Assert.That(atTheEnd, Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        });
    }

    /// <summary>
    /// In the hold-off a capture and a scene read are refused for the failure's reason, with no still.
    /// </summary>
    [Test]
    public async Task ACaptureOrSceneReadInTheHoldOff_IsRefusedForTheFailuresReason_AndStartsNoStill()
    {
        var bench = await FailedOnceAsync(CameraCause.JpegInvalid);
        bench.Hardware.Mend();
        var stillsBefore = bench.Hardware.StillsStarted;

        var capture = await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(CancellationToken.None));
        var scene = await CameraBench.OutcomeOfAsync(bench.Driver.ReadSceneLightAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(capture, CameraBench.FailedAsTheModule(PartReason.BadReadings));
            Assert.That(scene, CameraBench.FailedAsTheModule(PartReason.BadReadings));
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(stillsBefore));
        });
    }

    /// <summary>
    /// A child that couldn't be ended keeps the module down long past the hold-off, a capture and a scene read refused
    /// without reaching the port, and the module reads ok once that child is gone, with no still taken to prove it.
    /// </summary>
    [Test]
    public async Task AnUnreapedChild_KeepsTheModuleDown_PastTheHoldOff_UntilItIsGone()
    {
        var bench = await FailedOnceAsync(CameraCause.Unreapable);
        var stillsBefore = bench.Hardware.StillsStarted;
        var notesBefore = bench.Journal.Notes.Count;

        // Health is asked first, so it can't lean on what a refused capture found out.
        bench.Clock.Advance(CameraModuleState.FailureHoldOff + TimeSpan.FromMinutes(1));
        var whileHeld = await bench.HealthOfAsync(DevicePart.CameraModule);
        var capture = await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(CancellationToken.None));
        var scene = await CameraBench.OutcomeOfAsync(bench.Driver.ReadSceneLightAsync(CancellationToken.None));

        bench.Hardware.Mend();
        var onceGone = await bench.HealthOfAsync(DevicePart.CameraModule);

        Assert.Multiple(() =>
        {
            Assert.That(whileHeld?.Reason, Is.EqualTo(PartReason.HardwareFault));
            Assert.That(capture, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
            Assert.That(scene, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
            Assert.That(bench.Journal.Notes, Has.Count.EqualTo(notesBefore), "a refused call reached the port");
            Assert.That(onceGone, Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(stillsBefore));
        });
    }

    /// <summary>After the hold-off a capture reaches the port, and a still that comes back keeps it ok.</summary>
    [Test]
    public async Task ACaptureAfterTheHoldOff_ReachesThePort_AndAStillThatComesBack_KeepsTheModuleOk()
    {
        var bench = await FailedOnceAsync(CameraCause.ExitFailed);
        bench.Hardware.Mend();
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);

        var trial = await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(CancellationToken.None));
        var next = await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(CancellationToken.None));

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(trial, Is.Null);
            Assert.That(next, Is.Null);
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(4));
            Assert.That(await bench.HealthOfAsync(DevicePart.CameraModule),
                Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        });
    }

    /// <summary>A trial that fails starts a new hold-off from its own failure, for its own reason.</summary>
    [Test]
    public async Task ATrialThatFails_StartsANewHoldOff_FromItsOwnFailure()
    {
        var bench = await FailedOnceAsync(CameraCause.ExitFailed);
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);
        bench.Hardware.Fail(CameraCause.TimedOut);

        var trial = await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(CancellationToken.None));
        bench.Clock.Advance(CameraModuleState.FailureHoldOff - Tick);
        var stillDown = await bench.HealthOfAsync(DevicePart.CameraModule);
        bench.Clock.Advance(Tick);
        var atItsEnd = await bench.HealthOfAsync(DevicePart.CameraModule);

        Assert.Multiple(() =>
        {
            Assert.That(trial, CameraBench.FailedAsTheModule(PartReason.NoResponse));
            Assert.That(stillDown?.Reason, Is.EqualTo(PartReason.NoResponse));
            Assert.That(atItsEnd, Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        });
    }

    /// <summary>A capture its caller called off mid-still starts no hold-off: the module stays ok.</summary>
    [Test]
    public async Task ACaptureTheCallerCancelled_StartsNoHoldOff()
    {
        var bench = await CameraBench.QualifiedAsync();
        var held = bench.Hardware.Hold();
        using var callOff = new CancellationTokenSource();
        var capture = bench.Driver.CaptureAsync(callOff.Token);
        await CameraBench.ReachedAsync(held);

        await callOff.CancelAsync();
        var outcome = await CameraBench.OutcomeOfAsync(capture);
        var next = await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(CancellationToken.None));

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(outcome, Is.InstanceOf<OperationCanceledException>());
            Assert.That(next, Is.Null);
            Assert.That(await bench.HealthOfAsync(DevicePart.CameraModule),
                Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        });
    }

    /// <summary>A failed still is noted as still failed, carrying the port's own failure.</summary>
    [Test]
    public async Task AFailedStill_NotesStillFailed_WithThePortsFailure()
    {
        var bench = await FailedOnceAsync(CameraCause.HeldElsewhere);

        var note = bench.Journal.Notes.LastOrDefault();

        Assert.Multiple(() =>
        {
            Assert.That(note?.Part, Is.EqualTo(DevicePart.CameraModule));
            Assert.That(note?.Finding, Is.EqualTo(CameraFinding.StillFailed));
            Assert.That(note?.Failure?.Cause, Is.EqualTo(CameraCause.HeldElsewhere));
        });
    }

    /// <summary>A still that comes back after a failure notes that the module proved itself again.</summary>
    [Test]
    public async Task AStillAfterAFailure_NotesModuleProvedAgain()
    {
        var bench = await FailedOnceAsync(CameraCause.ExitFailed);
        bench.Hardware.Mend();
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);
        bench.Hardware.SetSensorTime(bench.Clock.GetUtcNow());

        await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(CancellationToken.None));

        Assert.That(bench.Journal.Notes.LastOrDefault(),
            Is.EqualTo(new CameraNote(DevicePart.CameraModule, CameraFinding.ModuleProvedAgain)));
    }

    /// <summary>A still with no failure before it, and a good sensor time, notes nothing.</summary>
    [Test]
    public async Task AStillWithNoFailureBefore_NotesNothing()
    {
        var bench = await CameraBench.QualifiedAsync();
        bench.Hardware.SetSensorTime(bench.Clock.GetUtcNow());
        var notesBefore = bench.Journal.Notes.Count;

        await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(CancellationToken.None));

        Assert.That(bench.Journal.Notes, Has.Count.EqualTo(notesBefore));
    }

    /// <summary>A journal that throws never replaces the module's failure, and the module stays down.</summary>
    [Test]
    public async Task AJournalThatThrows_LeavesTheFailureAsThrown_AndTheModuleDown()
    {
        var bench = await CameraBench.QualifiedAsync();
        bench.Journal.Break();
        bench.Hardware.Fail(CameraCause.ExitFailed);

        var capture = await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(CancellationToken.None));

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(capture, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
            Assert.That(bench.Journal.Findings, Does.Contain(CameraFinding.StillFailed));
            Assert.That((await bench.HealthOfAsync(DevicePart.CameraModule))?.Reason,
                Is.EqualTo(PartReason.HardwareFault));
        });
    }

    /// <summary>A qualified driver whose capture just failed for this cause, with the hardware still failing.</summary>
    private static async Task<CameraBench> FailedOnceAsync(CameraCause cause)
    {
        var bench = await CameraBench.QualifiedAsync();
        bench.Hardware.Fail(cause);
        await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(CancellationToken.None));
        return bench;
    }
}
