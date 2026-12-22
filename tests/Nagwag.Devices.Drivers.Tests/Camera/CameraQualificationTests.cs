using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;

namespace Nagwag.Devices.Drivers.Tests.Camera;

/// <summary>
/// The camera driver's qualification over the pretend hardware: one still proves the module, and only a qualification
/// that finished in time lets a capture in. A failed one leaves the module down for the reason it failed, until a
/// restart, and each notes the head's lack of a motor first.
/// </summary>
public sealed class CameraQualificationTests
{
    /// <summary>
    /// Before qualification a capture and a scene read are refused as the module's fault, and take no still.
    /// </summary>
    [Test]
    public async Task BeforeQualification_ACaptureIsRefusedNamingTheModule_AndTakesNoStill()
    {
        var bench = new CameraBench();

        var capture = await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(CancellationToken.None));
        var scene = await CameraBench.OutcomeOfAsync(bench.Driver.ReadSceneLightAsync(CancellationToken.None));

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(capture, CameraBench.FailedAsTheModule(PartReason.NoResponse));
            Assert.That(scene, CameraBench.FailedAsTheModule(PartReason.NoResponse));
            Assert.That((await bench.HealthOfAsync(DevicePart.CameraModule))?.Reason,
                Is.EqualTo(PartReason.NoResponse));
            Assert.That(bench.Hardware.StillsStarted, Is.Zero);
        });
    }

    /// <summary>A qualification takes one still, shows the module ok and lets a capture in.</summary>
    [Test]
    public async Task AQualification_TakesOneStill_AndLetsACaptureIn()
    {
        var bench = new CameraBench();

        await bench.Driver.QualifyAsync(CancellationToken.None);
        var stillsOfTheQualification = bench.Hardware.StillsStarted;
        var capture = await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(CancellationToken.None));

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(stillsOfTheQualification, Is.EqualTo(1));
            Assert.That(await bench.HealthOfAsync(DevicePart.CameraModule),
                Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(capture, Is.Null);
        });
    }

    /// <summary>
    /// A qualification whose still fails names the module, and the module stays down for that reason, refusing every
    /// capture without a still, even once the hardware would work.
    /// </summary>
    [Test]
    public async Task AFailedQualification_LeavesTheModuleDownForItsReason_AndRefusesEveryCapture()
    {
        var bench = new CameraBench();
        bench.Hardware.Fail(CameraCause.HeldElsewhere);
        var qualification = await CameraBench.OutcomeOfAsync(bench.Driver.QualifyAsync(CancellationToken.None));

        bench.Hardware.Mend();
        var capture = await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(CancellationToken.None));

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(qualification, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
            Assert.That(capture, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
            Assert.That((await bench.HealthOfAsync(DevicePart.CameraModule))?.Reason,
                Is.EqualTo(PartReason.HardwareFault));
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A failed qualification stays down past the hold-off a failed capture has: only a restart brings the module back.
    /// </summary>
    [Test]
    public async Task AFailedQualification_StaysDown_PastTheHoldOff()
    {
        var bench = new CameraBench();
        bench.Hardware.Fail(CameraCause.ExitFailed);
        await CameraBench.OutcomeOfAsync(bench.Driver.QualifyAsync(CancellationToken.None));
        bench.Hardware.Mend();

        bench.Clock.Advance(CameraModuleState.FailureHoldOff + TimeSpan.FromMinutes(1));
        var capture = await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(CancellationToken.None));

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(capture, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
            Assert.That((await bench.HealthOfAsync(DevicePart.CameraModule))?.Reason,
                Is.EqualTo(PartReason.HardwareFault));
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A qualification notes once, before its still, that the head has no motor, and only that while its still runs.
    /// </summary>
    [Test]
    public async Task AQualification_NotesTheHeadHasNoMotor_Once_BeforeItsStill()
    {
        var bench = new CameraBench();
        var held = bench.Hardware.Hold();
        var qualifying = bench.Driver.QualifyAsync(CancellationToken.None);
        await CameraBench.ReachedAsync(held);
        var whileTheStillRuns = bench.Journal.Notes;

        held.Release();
        await CameraBench.OutcomeOfAsync(qualifying);

        var headNote = new CameraNote(DevicePart.HeadPosition, CameraFinding.HeadHasNoMotor);
        Assert.Multiple(() =>
        {
            Assert.That(whileTheStillRuns, Is.EqualTo(new[] { headNote }));
            Assert.That(bench.Journal.Notes, Is.EqualTo(new[] { headNote }));
        });
    }

    /// <summary>A qualification whose still fails still notes the head first, then the failed still.</summary>
    [Test]
    public async Task AFailedQualification_NotesTheHeadFirst_ThenTheFailedStill()
    {
        var bench = new CameraBench();
        bench.Hardware.Fail(CameraCause.HeldElsewhere);

        await CameraBench.OutcomeOfAsync(bench.Driver.QualifyAsync(CancellationToken.None));

        Assert.That(bench.Journal.Findings,
            Is.EqualTo(new[] { CameraFinding.HeadHasNoMotor, CameraFinding.StillFailed }));
    }

    /// <summary>A qualification its caller had already given up takes no still, and lets no capture in.</summary>
    [Test]
    public async Task AQualificationAlreadyCancelled_TakesNoStill_AndLetsNoCaptureIn()
    {
        var bench = new CameraBench();

        var qualification =
            await CameraBench.OutcomeOfAsync(bench.Driver.QualifyAsync(new CancellationToken(canceled: true)));
        var capture = await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(qualification, Is.InstanceOf<OperationCanceledException>());
            Assert.That(capture, CameraBench.FailedAsTheModule(PartReason.NoResponse));
            Assert.That(bench.Hardware.StillsStarted, Is.Zero);
        });
    }

    /// <summary>
    /// A qualification called off while its still is taken ends as a cancellation, and lets no capture in.
    /// </summary>
    [Test]
    public async Task AQualificationCancelledMidStill_LetsNoCaptureIn()
    {
        var bench = new CameraBench();
        var held = bench.Hardware.Hold();
        using var callOff = new CancellationTokenSource();
        var qualifying = bench.Driver.QualifyAsync(callOff.Token);
        await CameraBench.ReachedAsync(held);

        await callOff.CancelAsync();
        var qualification = await CameraBench.OutcomeOfAsync(qualifying);
        var capture = await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(qualification, Is.InstanceOf<OperationCanceledException>());
            Assert.That(capture, CameraBench.FailedAsTheModule(PartReason.NoResponse));
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A still that comes back only after the qualification was called off counts for nothing: the qualification ends
    /// as a cancellation, and no capture is let in.
    /// </summary>
    [Test]
    public async Task ALateQualification_WhoseStillComesAfterItsCallOff_LetsNoCaptureIn()
    {
        var bench = new CameraBench();
        var held = bench.Hardware.HoldPastItsCallOff();
        using var callOff = new CancellationTokenSource();
        var qualifying = bench.Driver.QualifyAsync(callOff.Token);
        await CameraBench.ReachedAsync(held);

        await callOff.CancelAsync();
        held.Release();
        var qualification = await CameraBench.OutcomeOfAsync(qualifying);
        var capture = await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(qualification, Is.InstanceOf<OperationCanceledException>());
            Assert.That(capture, CameraBench.FailedAsTheModule(PartReason.NoResponse));
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(1));
        });
    }
}
