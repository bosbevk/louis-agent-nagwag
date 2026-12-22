using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Camera;

/// <summary>
/// The qualified camera driver over the pretend hardware: a failing port is named as the module's fault, a scene read
/// is never judged, and the head with no motor stays at home.
/// </summary>
public sealed class CameraDriverTests
{
    /// <summary>Every cause the camera's port can name.</summary>
    private static readonly CameraCause[] Causes = Enum.GetValues<CameraCause>();

    /// <summary>
    /// Each failure the port names fails the capture as the module's fault, for the reason its cause gives.
    /// </summary>
    [TestCaseSource(nameof(Causes))]
    public async Task EachPortFailure_FailsTheCaptureNamingTheModule_ForTheReasonItsCauseGives(CameraCause cause)
    {
        var bench = await CameraBench.QualifiedAsync();
        bench.Hardware.Fail(cause);

        var outcome = await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(CancellationToken.None));

        Assert.That(outcome, CameraBench.FailedAsTheModule(new CaptureFailedException(cause).Reason));
    }

    /// <summary>A scene read takes one still and answers that it can't judge, never a level.</summary>
    [Test]
    public async Task ASceneRead_TakesOneStill_AndAnswersUnknown()
    {
        var bench = await CameraBench.QualifiedAsync();
        var before = bench.Hardware.StillsStarted;

        var light = await bench.Driver.ReadSceneLightAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(light, Is.EqualTo(SceneLight.Unknown));
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(before + 1));
        });
    }

    /// <summary>The head can't move, so its reach is home alone on both axes, and it faces home.</summary>
    [Test]
    public void TheReach_IsHomeAlone_OnBothAxes()
    {
        var bench = new CameraBench();

        Assert.Multiple(() =>
        {
            Assert.That(bench.Driver.Reach, Is.EqualTo(new AimReach(new AngleRange(0, 0), new AngleRange(0, 0))));
            Assert.That(bench.Driver.Aim, Is.EqualTo(AimAngles.Home));
        });
    }

    /// <summary>
    /// Every aim, home's too, fails as the head's hardware fault, as its health says, and the head stays at home.
    /// </summary>
    [TestCase(0, 0)]
    [TestCase(10, 0)]
    [TestCase(0, -5)]
    public async Task EveryAim_FailsAsTheHeadsHardwareFault_AndTheHeadStaysHome(int pan, int tilt)
    {
        var bench = await CameraBench.QualifiedAsync();

        var outcome = await CameraBench.OutcomeOfAsync(
            bench.Driver.AimAtAsync(new AimAngles(pan, tilt), CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(outcome, Is.TypeOf<PartFailedException>()
                .With.Property(nameof(PartFailedException.Part)).EqualTo(DevicePart.HeadPosition)
                .And.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.HardwareFault));
            Assert.That(bench.Driver.Aim, Is.EqualTo(AimAngles.Home));
        });
    }

    /// <summary>An aim writes no note: the head's lack of a motor was noted once, at qualification.</summary>
    [Test]
    public async Task NoAim_WritesANote()
    {
        var bench = await CameraBench.QualifiedAsync();
        var notesBefore = bench.Journal.Notes.Count;

        await CameraBench.OutcomeOfAsync(bench.Driver.AimAtAsync(new AimAngles(10, 0), CancellationToken.None));
        await CameraBench.OutcomeOfAsync(bench.Driver.AimAtAsync(AimAngles.Home, CancellationToken.None));

        Assert.That(bench.Journal.Notes, Has.Count.EqualTo(notesBefore));
    }

    /// <summary>An aim whose caller has already given up ends as a cancellation, not as the head's fault.</summary>
    [Test]
    public async Task AnAimAlreadyCancelled_EndsAsACancellation()
    {
        var bench = await CameraBench.QualifiedAsync();

        var outcome = await CameraBench.OutcomeOfAsync(
            bench.Driver.AimAtAsync(AimAngles.Home, new CancellationToken(canceled: true)));

        Assert.That(outcome, Is.InstanceOf<OperationCanceledException>());
    }

    /// <summary>The head with no motor is a hardware fault before qualification and after it.</summary>
    [Test]
    public async Task TheHead_IsAHardwareFault_BeforeAndAfterQualification()
    {
        var bench = new CameraBench();
        var before = await bench.HealthOfAsync(DevicePart.HeadPosition);

        await bench.Driver.QualifyAsync(CancellationToken.None);
        var after = await bench.HealthOfAsync(DevicePart.HeadPosition);

        var fault = new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.HardwareFault);
        Assert.Multiple(() =>
        {
            Assert.That(before, Is.EqualTo(fault));
            Assert.That(after, Is.EqualTo(fault));
        });
    }

    /// <summary>A health check answers from memory and never takes a still to find out.</summary>
    [Test]
    public async Task AHealthCheck_TakesNoStill()
    {
        var bench = await CameraBench.QualifiedAsync();
        var before = bench.Hardware.StillsStarted;

        var health = await bench.Driver.CheckHealthAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(health.Select(part => part.Part), Is.EqualTo(ICamera.Parts));
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(before));
        });
    }
}
