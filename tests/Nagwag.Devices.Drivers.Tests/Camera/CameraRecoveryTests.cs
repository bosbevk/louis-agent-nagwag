using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;

namespace Nagwag.Devices.Drivers.Tests.Camera;

/// <summary>
/// How the camera's module comes back after a failed still, on the fake clock: it stays down for the failure's reason
/// until a trial comes back, and a trial is due only once the hold-off since the camera's last use is over. Each
/// failure and each recovery is noted, whatever the journal does.
/// </summary>
public sealed class CameraRecoveryTests
{
    /// <summary>The smallest step of the fake clock.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>What can leave the driver owing nobody a trial.</summary>
    public enum UnowedTrial
    {
        /// <summary>The module is ok, with no failure held.</summary>
        ModuleOk,

        /// <summary>A still failed, and its hold-off isn't over.</summary>
        HoldOffNotOver,

        /// <summary>The driver never qualified.</summary>
        NeverQualified,

        /// <summary>A still failed, and then the driver was stopped.</summary>
        StoppedAfterAFailure
    }

    /// <summary>
    /// A failed still holds the module down for its reason an hour later, refusing without a still, though the camera
    /// has worked again all along.
    /// </summary>
    [Test]
    public async Task AFailedStill_HoldsTheModuleDown_UntilAStillComesBack()
    {
        var bench = await FailedOnceAsync(CameraCause.JpegInvalid);
        bench.Hardware.Mend();
        var stillsBefore = bench.Hardware.StillsStarted;

        bench.Clock.Advance(TimeSpan.FromHours(1));
        var anHourOn = await bench.HealthOfAsync(DevicePart.CameraModule);
        var capture = await bench.OutcomeOfAPictureAsync();
        var scene = await CameraBench.OutcomeOfAsync(bench.Driver.ReadSceneLightAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(anHourOn?.Reason, Is.EqualTo(PartReason.BadReadings));
            Assert.That(capture, CameraBench.FailedAsTheModule(PartReason.BadReadings));
            Assert.That(scene, CameraBench.FailedAsTheModule(PartReason.BadReadings));
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(stillsBefore));
        });
    }

    /// <summary>After a failed still no trial is due a tick before the hold-off ends, and one is at its end.</summary>
    [Test]
    public async Task ATrial_IsDueWhenTheHoldOffEnds_NotATickBefore()
    {
        var bench = await FailedOnceAsync(CameraCause.ExitFailed);

        Assert.That(DueAroundTheHoldOffsEnd(bench), Is.EqualTo((false, true)));
    }

    /// <summary>
    /// A start whose own photo failed owes its trial like any other failure: none a tick before the 30 seconds are
    /// over, and one at their end.
    /// </summary>
    [Test]
    public async Task AStartWhosePhotoFailed_IsTriedAfterThirtySeconds()
    {
        var bench = await FailedAtTheStartAsync();

        Assert.That(DueAroundTheHoldOffsEnd(bench), Is.EqualTo((false, true)));
    }

    /// <summary>
    /// The hold-off lasts well past the 5 seconds the sensor takes to power down after its last use, since a trial
    /// before that could pass on a sensor that lost its settings.
    /// </summary>
    [Test]
    public void TheHoldOff_OutlastsTheSensorsPowerDown() =>
        Assert.That(CameraModuleState.FailureHoldOff, Is.GreaterThanOrEqualTo(TimeSpan.FromSeconds(10)));

    /// <summary>
    /// A trial that comes back takes one still, makes the module ok, is noted once and lets the next capture in.
    /// </summary>
    [Test]
    public async Task ATrialThatComesBack_MakesTheModuleOk_AndIsNotedOnce()
    {
        var bench = await FailedOnceAsync(CameraCause.ExitFailed);
        bench.Hardware.Mend();
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);
        var stillsBefore = bench.Hardware.StillsStarted;

        var trial = await CameraBench.OutcomeOfAsync(bench.Driver.TakeTrialAsync(CancellationToken.None));
        var stillsOfTheTrial = bench.Hardware.StillsStarted - stillsBefore;
        var after = await bench.HealthOfAsync(DevicePart.CameraModule);
        var next = await bench.OutcomeOfAPictureAsync();

        Assert.Multiple(() =>
        {
            Assert.That(trial, Is.Null);
            Assert.That(stillsOfTheTrial, Is.EqualTo(1));
            Assert.That(after, Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(next, Is.Null);
            Assert.That(bench.Journal.Notes.Where(note => note.Finding == CameraFinding.ModuleProvedAgain),
                Is.EqualTo(new[] { new CameraNote(DevicePart.CameraModule, CameraFinding.ModuleProvedAgain) }));
        });
    }

    /// <summary>
    /// Five trials that fail in a row each take one still, leave the module down for their own reason and are followed
    /// by the same hold-off.
    /// </summary>
    [Test]
    public async Task EveryFailedTrial_WaitsTheSameThirtySeconds()
    {
        var bench = await FailedOnceAsync(CameraCause.ExitFailed);
        bench.Hardware.Fail(CameraCause.TimedOut);
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);

        for (int round = 1; round <= 5; round++)
        {
            var stillsBefore = bench.Hardware.StillsStarted;
            var trial = await CameraBench.OutcomeOfAsync(bench.Driver.TakeTrialAsync(CancellationToken.None));
            var after = await bench.HealthOfAsync(DevicePart.CameraModule);

            Assert.Multiple(() =>
            {
                Assert.That(trial, CameraBench.FailedAsTheModule(PartReason.NoResponse), $"trial {round}");
                Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(stillsBefore + 1), $"trial {round}");
                Assert.That(after?.Reason, Is.EqualTo(PartReason.NoResponse), $"trial {round}");
                Assert.That(DueAroundTheHoldOffsEnd(bench), Is.EqualTo((false, true)), $"after trial {round}");
            });
        }
    }

    /// <summary>
    /// A trial called off is no failure: the module stays down for its old reason with nothing noted, and the hold-off
    /// starts again at the call-off.
    /// </summary>
    [Test]
    public async Task ATrialCalledOff_WaitsTheSameAgain()
    {
        var bench = await FailedOnceAsync(CameraCause.JpegInvalid);
        bench.Hardware.Mend();
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);
        var notesBefore = bench.Journal.Notes.Count;
        var held = bench.Hardware.Hold();
        using var callOff = new CancellationTokenSource();
        var trial = bench.Driver.TakeTrialAsync(callOff.Token);
        await CameraBench.ReachedAsync(held);

        bench.Clock.Advance(TimeSpan.FromSeconds(10));
        await callOff.CancelAsync();
        var outcome = await CameraBench.OutcomeOfAsync(trial);
        var after = await bench.HealthOfAsync(DevicePart.CameraModule);
        var dueAtOnce = bench.Driver.IsTrialDue;

        Assert.Multiple(() =>
        {
            Assert.That(outcome, Is.InstanceOf<OperationCanceledException>());
            Assert.That(after?.Reason, Is.EqualTo(PartReason.BadReadings));
            Assert.That(bench.Journal.Notes, Has.Count.EqualTo(notesBefore));
            Assert.That(dueAtOnce, Is.False);
            Assert.That(DueAroundTheHoldOffsEnd(bench), Is.EqualTo((false, true)));
        });
    }

    /// <summary>
    /// A trial nobody owes isn't due, and asked for anyway it ends well and starts no still, though the camera works.
    /// Every case but the hold-off's is asked an hour later, so none leans on the hold-off.
    /// </summary>
    [TestCase(UnowedTrial.ModuleOk)]
    [TestCase(UnowedTrial.HoldOffNotOver)]
    [TestCase(UnowedTrial.NeverQualified)]
    [TestCase(UnowedTrial.StoppedAfterAFailure)]
    public async Task ATrialNobodyOwes_TakesNoStill(UnowedTrial why)
    {
        var bench = await OwingNoTrialAsync(why);
        bench.Hardware.Mend();
        bench.Clock.Advance(why == UnowedTrial.HoldOffNotOver ? Tick : TimeSpan.FromHours(1));
        var stillsBefore = bench.Hardware.StillsStarted;

        var isDue = bench.Driver.IsTrialDue;
        var trial = await CameraBench.OutcomeOfAsync(bench.Driver.TakeTrialAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(isDue, Is.False);
            Assert.That(trial, Is.Null);
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(stillsBefore));
        });
    }

    /// <summary>
    /// While a child that couldn't be ended is held no trial is due, though the camera looks off, and its end alone
    /// isn't enough. The hold-off counts from the last time the driver heard that the camera couldn't be closed, before
    /// it was seen off, and the module stays down until the trial after that comes back.
    /// </summary>
    [Test]
    public async Task AHeldChild_OwesNoTrial_UntilThirtySecondsAfterItWasSeenOff()
    {
        var bench = await FailedOnceAsync(CameraCause.Unreapable);
        bench.Clock.Advance(TimeSpan.FromHours(1));
        bench.LookAtThePower(CameraPowerStatus.Off);
        var anHourOn = bench.Driver.IsTrialDue;

        // Asked once more a while later, straight before the camera is seen off, so only this last answer sets the
        // wait.
        bench.Hardware.Mend();
        bench.Clock.Advance(TimeSpan.FromSeconds(40));
        var justBeforeItIsOff = bench.Driver.IsTrialDue;
        bench.LookAtThePower(CameraPowerStatus.Off);
        var onceGone = await bench.HealthOfAsync(DevicePart.CameraModule);
        var due = DueAroundTheHoldOffsEnd(bench);
        var stillDown = await bench.HealthOfAsync(DevicePart.CameraModule);
        var trial = await CameraBench.OutcomeOfAsync(bench.Driver.TakeTrialAsync(CancellationToken.None));

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(anHourOn, Is.False);
            Assert.That(justBeforeItIsOff, Is.False);
            Assert.That(onceGone?.Reason, Is.EqualTo(PartReason.CannotClose));
            Assert.That(due, Is.EqualTo((false, true)));
            Assert.That(stillDown?.Reason, Is.EqualTo(PartReason.CannotClose));
            Assert.That(trial, Is.Null);
            Assert.That(await bench.HealthOfAsync(DevicePart.CameraModule),
                Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        });
    }

    /// <summary>
    /// While a trial's still is in flight no other is due, however long it takes, and the hold-off starts at its end.
    /// </summary>
    [Test]
    public async Task AStillInFlight_OwesNoTrial_UntilItEnds()
    {
        var bench = await FailedOnceAsync(CameraCause.ExitFailed);
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);
        var held = bench.Hardware.Hold();
        var trial = bench.Driver.TakeTrialAsync(CancellationToken.None);
        await CameraBench.ReachedAsync(held);

        bench.Clock.Advance(TimeSpan.FromMinutes(1));
        var whileInFlight = bench.Driver.IsTrialDue;

        // It ends as a failure, since a good still would clear everything and leave nothing to wait for.
        held.Fail(CameraCause.ExitFailed);
        var outcome = await CameraBench.OutcomeOfAsync(trial);

        Assert.Multiple(() =>
        {
            Assert.That(whileInFlight, Is.False);
            Assert.That(outcome, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
            Assert.That(DueAroundTheHoldOffsEnd(bench), Is.EqualTo((false, true)));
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

        var capture = await bench.OutcomeOfAPictureAsync();
        var scene = await CameraBench.OutcomeOfAsync(bench.Driver.ReadSceneLightAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(capture, CameraBench.FailedAsTheModule(PartReason.BadReadings));
            Assert.That(scene, CameraBench.FailedAsTheModule(PartReason.BadReadings));
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(stillsBefore));
        });
    }

    /// <summary>
    /// A child that couldn't be ended keeps the module down long past the hold-off, though the camera looks off, a
    /// capture and a scene read refused without reaching the port.
    /// </summary>
    [Test]
    public async Task AnUnreapedChild_KeepsTheModuleDown_PastTheHoldOff_WithNoCallReachingThePort()
    {
        var bench = await FailedOnceAsync(CameraCause.Unreapable);
        var stillsBefore = bench.Hardware.StillsStarted;
        var notesBefore = bench.Journal.Notes.Count;

        // Health is asked first, so it can't lean on what a refused capture found out.
        bench.Clock.Advance(CameraModuleState.FailureHoldOff + TimeSpan.FromMinutes(1));
        bench.LookAtThePower(CameraPowerStatus.Off);
        var whileHeld = await bench.HealthOfAsync(DevicePart.CameraModule);
        var capture = await bench.OutcomeOfAPictureAsync();
        var scene = await CameraBench.OutcomeOfAsync(bench.Driver.ReadSceneLightAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(whileHeld?.Reason, Is.EqualTo(PartReason.CannotClose));
            Assert.That(capture, CameraBench.FailedAsTheModule(PartReason.CannotClose));
            Assert.That(scene, CameraBench.FailedAsTheModule(PartReason.CannotClose));
            Assert.That(bench.Journal.Notes, Has.Count.EqualTo(notesBefore), "a refused call reached the port");
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(stillsBefore));
        });
    }

    /// <summary>A capture its caller called off mid-still starts no hold-off: the module stays ok.</summary>
    [Test]
    public async Task ACaptureTheCallerCancelled_StartsNoHoldOff()
    {
        var bench = await CameraBench.QualifiedAsync();
        var held = bench.Hardware.Hold();
        using var callOff = new CancellationTokenSource();
        var capture = bench.Driver.CaptureAsync(PictureRequest.Usual, callOff.Token);
        await CameraBench.ReachedAsync(held);

        await callOff.CancelAsync();
        var outcome = await CameraBench.OutcomeOfAsync(capture);
        var next = await bench.OutcomeOfAPictureAsync();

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

    /// <summary>
    /// A missed deadline takes a working module down as no response, leaves a failure held already with its own reason,
    /// and changes nothing when it was a call for the head alone.
    /// </summary>
    [Test]
    public async Task ATimeout_KeepsTheFirstReason_AndOnlyForTheModule()
    {
        var working = await CameraBench.QualifiedAsync();
        working.Driver.KeepTimeout([DevicePart.HeadPosition]);
        var afterTheHeads = await working.HealthOfAsync(DevicePart.CameraModule);
        working.Driver.KeepTimeout([DevicePart.CameraModule]);
        var afterItsOwn = await working.HealthOfAsync(DevicePart.CameraModule);

        var failed = await FailedOnceAsync(CameraCause.JpegInvalid);
        failed.Driver.KeepTimeout([DevicePart.CameraModule]);
        var afterAFailure = await failed.HealthOfAsync(DevicePart.CameraModule);

        Assert.Multiple(() =>
        {
            Assert.That(afterTheHeads, Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(afterItsOwn?.Reason, Is.EqualTo(PartReason.NoResponse));
            Assert.That(afterAFailure?.Reason, Is.EqualTo(PartReason.BadReadings));
        });
    }

    /// <summary>A still with no failure before it, and a good sensor time, notes nothing.</summary>
    [Test]
    public async Task AStillWithNoFailureBefore_NotesNothing()
    {
        var bench = await CameraBench.QualifiedAsync();
        bench.Hardware.SetSensorTime(bench.Clock.GetUtcNow());
        var notesBefore = bench.Journal.Notes.Count;

        await bench.OutcomeOfAPictureAsync();

        Assert.That(bench.Journal.Notes, Has.Count.EqualTo(notesBefore));
    }

    /// <summary>A journal that throws never replaces the module's failure, and the module stays down.</summary>
    [Test]
    public async Task AJournalThatThrows_LeavesTheFailureAsThrown_AndTheModuleDown()
    {
        var bench = await CameraBench.QualifiedAsync();
        bench.Journal.Break();
        bench.Hardware.Fail(CameraCause.ExitFailed);

        var capture = await bench.OutcomeOfAPictureAsync();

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
        await bench.OutcomeOfAPictureAsync();
        return bench;
    }

    /// <summary>
    /// Moves the clock to a tick before a hold-off starting now would end, then onto its end, and says at each whether
    /// a trial is due.
    /// </summary>
    private static (bool JustBefore, bool AtTheEnd) DueAroundTheHoldOffsEnd(CameraBench bench)
    {
        bench.Clock.Advance(CameraModuleState.FailureHoldOff - Tick);
        bool justBefore = bench.Driver.IsTrialDue;
        bench.Clock.Advance(Tick);
        return (justBefore, bench.Driver.IsTrialDue);
    }

    /// <summary>A driver that owes no trial, for this reason.</summary>
    private static async Task<CameraBench> OwingNoTrialAsync(UnowedTrial why) => why switch
    {
        UnowedTrial.ModuleOk => await CameraBench.QualifiedAsync(),
        UnowedTrial.HoldOffNotOver => await FailedOnceAsync(CameraCause.ExitFailed),
        UnowedTrial.NeverQualified => new CameraBench(),
        UnowedTrial.StoppedAfterAFailure => await StoppedAfterAFailureAsync(),
        _ => throw new ArgumentOutOfRangeException(nameof(why), why, null)
    };

    /// <summary>A driver whose qualification just failed on its own still.</summary>
    private static async Task<CameraBench> FailedAtTheStartAsync()
    {
        var bench = new CameraBench();
        bench.Hardware.Fail(CameraCause.ExitFailed);
        await CameraBench.OutcomeOfAsync(bench.Driver.QualifyAsync(CancellationToken.None));
        return bench;
    }

    /// <summary>A driver stopped straight after a still failed.</summary>
    private static async Task<CameraBench> StoppedAfterAFailureAsync()
    {
        var bench = await FailedOnceAsync(CameraCause.ExitFailed);
        await bench.Driver.StopAsync(CancellationToken.None);
        return bench;
    }
}
