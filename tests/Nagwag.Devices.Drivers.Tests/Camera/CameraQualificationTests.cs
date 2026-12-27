using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Fakes;
using Nagwag.Devices.Drivers.Tests.Camera.Notes;

namespace Nagwag.Devices.Drivers.Tests.Camera;

/// <summary>
/// The camera driver's qualification over the pretend hardware: one still proves the module, and only a qualification
/// that finished in time lets a capture in. A failed one leaves the module down for the reason it failed, until a
/// restart, and only a failed one notes anything.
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

        var capture = await bench.OutcomeOfAPictureAsync();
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
        var capture = await bench.OutcomeOfAPictureAsync();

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
        var capture = await bench.OutcomeOfAPictureAsync();

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(qualification, CameraBench.FailedAsTheModule(PartReason.InUse));
            Assert.That(capture, CameraBench.FailedAsTheModule(PartReason.InUse));
            Assert.That((await bench.HealthOfAsync(DevicePart.CameraModule))?.Reason, Is.EqualTo(PartReason.InUse));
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
        var capture = await bench.OutcomeOfAPictureAsync();

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(capture, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
            Assert.That((await bench.HealthOfAsync(DevicePart.CameraModule))?.Reason,
                Is.EqualTo(PartReason.HardwareFault));
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A qualification that goes well notes nothing, while its still runs or after it: a camera without motors is no
    /// finding.
    /// </summary>
    [Test]
    public async Task AGoodQualification_NotesNothing()
    {
        var bench = new CameraBench();
        var held = bench.Hardware.Hold();
        var qualifying = bench.Driver.QualifyAsync(CancellationToken.None);
        await CameraBench.ReachedAsync(held);
        var whileTheStillRuns = bench.Journal.Notes;

        held.Release();
        var outcome = await CameraBench.OutcomeOfAsync(qualifying);

        Assert.Multiple(() =>
        {
            Assert.That(outcome, Is.Null, "the qualification went well");
            Assert.That(whileTheStillRuns, Is.Empty);
            Assert.That(bench.Journal.Notes, Is.Empty);
        });
    }

    /// <summary>A qualification whose still fails notes the failed still, and nothing else.</summary>
    [Test]
    public async Task AFailedQualification_NotesTheFailedStillAlone()
    {
        var bench = new CameraBench();
        bench.Hardware.Fail(CameraCause.HeldElsewhere);

        await CameraBench.OutcomeOfAsync(bench.Driver.QualifyAsync(CancellationToken.None));

        Assert.That(bench.Journal.Findings, Is.EqualTo(new[] { CameraFinding.StillFailed }));
    }

    /// <summary>A qualification its caller had already given up takes no still, and lets no capture in.</summary>
    [Test]
    public async Task AQualificationAlreadyCancelled_TakesNoStill_AndLetsNoCaptureIn()
    {
        var bench = new CameraBench();

        var qualification =
            await CameraBench.OutcomeOfAsync(bench.Driver.QualifyAsync(new CancellationToken(canceled: true)));
        var capture = await bench.OutcomeOfAPictureAsync();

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
        var capture = await bench.OutcomeOfAPictureAsync();

        Assert.Multiple(() =>
        {
            Assert.That(qualification, Is.InstanceOf<OperationCanceledException>());
            Assert.That(capture, CameraBench.FailedAsTheModule(PartReason.NoResponse));
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A qualification called off in the moment its still has come back counts for nothing: it ends as a cancellation,
    /// and no capture is let in.
    /// </summary>
    [Test]
    public async Task ALateQualification_WhoseStillHadComeBack_LetsNoCaptureIn()
    {
        using var callOff = new CancellationTokenSource();
        var hardware = new LateCallOffHardware(callOff) { CallerLeaves = true };
        var clock = new FakeTimeProvider();
        var watch = QuietWatch.BuildOver(new CameraHeat(HeatLimits.Highest, clock));
        var driver = new CameraDriver(hardware, watch, new RecordingCameraJournal(), clock);

        var qualification = await CameraBench.OutcomeOfAsync(driver.QualifyAsync(callOff.Token));
        var capture = await CameraBench.OutcomeOfAsync(
            driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(qualification, Is.InstanceOf<OperationCanceledException>());
            Assert.That(capture, CameraBench.FailedAsTheModule(PartReason.NoResponse));
            Assert.That(hardware.StillsStarted, Is.EqualTo(1));
        });
    }
}
