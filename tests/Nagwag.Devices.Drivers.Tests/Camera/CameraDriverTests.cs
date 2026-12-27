using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;

namespace Nagwag.Devices.Drivers.Tests.Camera;

/// <summary>
/// The qualified camera driver over the pretend hardware: a picture is asked for as the caller did, and every still of
/// the driver's own as usual. A failing port is the module's fault, no scene is judged, and it has no head to turn.
/// </summary>
public sealed class CameraDriverTests
{
    /// <summary>Every cause the camera's port can name.</summary>
    private static readonly CameraCause[] Causes = Enum.GetValues<CameraCause>();

    /// <summary>A capture hands its port the very request it was given.</summary>
    [Test]
    public async Task ACapture_HandsItsPortTheVeryRequestItWasGiven()
    {
        var bench = await CameraBench.QualifiedAsync();
        var request = new PictureRequest();

        await bench.Driver.CaptureAsync(request, CancellationToken.None);

        // The very object, here and below, since two requests that ask the same are equal.
        Assert.That(bench.Hardware.Requests.LastOrDefault(), Is.SameAs(request));
    }

    /// <summary>The start's check takes a usual still.</summary>
    [Test]
    public async Task TheStartsCheck_TakesAUsualStill()
    {
        var bench = await CameraBench.QualifiedAsync();

        Assert.That(bench.Hardware.Requests.LastOrDefault(), Is.SameAs(PictureRequest.Usual));
    }

    /// <summary>A trial takes a usual still, whatever the picture that failed before it was asked for with.</summary>
    [Test]
    public async Task ATrial_TakesAUsualStill_WhateverThePictureThatFailedAskedFor()
    {
        var bench = await CameraBench.QualifiedAsync();
        bench.Hardware.Fail(CameraCause.ExitFailed);
        await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(new PictureRequest(), CancellationToken.None));
        bench.Hardware.Mend();
        var before = bench.Hardware.StillsStarted;

        bench.Clock.Advance(CameraModuleState.FailureHoldOff);
        await bench.Driver.TakeTrialAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(before + 1));
            Assert.That(bench.Hardware.Requests.LastOrDefault(), Is.SameAs(PictureRequest.Usual));
        });
    }

    /// <summary>A scene read takes a usual still, whatever the picture before it was asked for with.</summary>
    [Test]
    public async Task ASceneRead_TakesAUsualStill_WhateverThePictureBeforeItAskedFor()
    {
        var bench = await CameraBench.QualifiedAsync();
        await bench.Driver.CaptureAsync(new PictureRequest(), CancellationToken.None);

        await bench.Driver.ReadSceneLightAsync(CancellationToken.None);

        Assert.That(bench.Hardware.Requests.LastOrDefault(), Is.SameAs(PictureRequest.Usual));
    }

    /// <summary>
    /// The driver lets a lens be sent exactly as near as the adapter's own limits do, so neither takes what the other
    /// refuses.
    /// </summary>
    [Test]
    public void TheLimits_ReachAsNearAsTheAdaptersOwn() =>
        Assert.That(new CameraBench().Driver.Limits.Lens.NearestDioptres,
            Is.EqualTo(RpicamLimits.Provisional.NearestLensDioptres));

    /// <summary>
    /// A module that is down is what a picture fails with, even one past the limits: the fault is asked first.
    /// </summary>
    [Test]
    public async Task APicturePastTheLimits_WhileTheModuleIsDown_FailsAsTheModule()
    {
        var bench = await CameraBench.QualifiedAsync();
        bench.Hardware.Fail(CameraCause.TimedOut);
        await bench.OutcomeOfAPictureAsync();
        var tooNear = new PictureRequest { Focus = new PictureFocus.AtDistance(11) };

        var outcome = await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(tooNear, CancellationToken.None));

        Assert.That(outcome, CameraBench.FailedAsTheModule(new CaptureFailedException(CameraCause.TimedOut).Reason));
    }

    /// <summary>
    /// Each failure the port names fails the capture as the module's fault, for the reason its cause gives.
    /// </summary>
    [TestCaseSource(nameof(Causes))]
    public async Task EachPortFailure_FailsTheCaptureNamingTheModule_ForTheReasonItsCauseGives(CameraCause cause)
    {
        var bench = await CameraBench.QualifiedAsync();
        bench.Hardware.Fail(cause);

        var outcome = await bench.OutcomeOfAPictureAsync();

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

    /// <summary>The camera can't turn, so its reach is home alone on both axes, and it faces home.</summary>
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
    /// Every aim, home's too, is refused as something this camera can't do, never as a part's fault. The camera faces
    /// home still, and its module is ok.
    /// </summary>
    [TestCase(0, 0)]
    [TestCase(10, 0)]
    [TestCase(0, -5)]
    public async Task EveryAim_IsRefused_AsNoPartsFault(int pan, int tilt)
    {
        var bench = await CameraBench.QualifiedAsync();

        var outcome = await CameraBench.OutcomeOfAsync(
            bench.Driver.AimAtAsync(new AimAngles(pan, tilt), CancellationToken.None));

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(outcome, Is.TypeOf<NotSupportedException>());
            Assert.That(bench.Driver.Aim, Is.EqualTo(AimAngles.Home));
            Assert.That(await bench.HealthOfAsync(DevicePart.CameraModule),
                Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        });
    }

    /// <summary>An aim writes no note, since nothing is wrong with a camera that has no motors.</summary>
    [Test]
    public async Task NoAim_WritesANote()
    {
        var bench = await CameraBench.QualifiedAsync();
        var notesBefore = bench.Journal.Notes.Count;

        await CameraBench.OutcomeOfAsync(bench.Driver.AimAtAsync(new AimAngles(10, 0), CancellationToken.None));
        await CameraBench.OutcomeOfAsync(bench.Driver.AimAtAsync(AimAngles.Home, CancellationToken.None));

        Assert.That(bench.Journal.Notes, Has.Count.EqualTo(notesBefore));
    }

    /// <summary>An aim whose caller has already given up ends as a cancellation, not as a refusal.</summary>
    [Test]
    public async Task AnAimAlreadyCancelled_EndsAsACancellation()
    {
        var bench = await CameraBench.QualifiedAsync();

        var outcome = await CameraBench.OutcomeOfAsync(
            bench.Driver.AimAtAsync(AimAngles.Home, new CancellationToken(canceled: true)));

        Assert.That(outcome, Is.InstanceOf<OperationCanceledException>());
    }

    /// <summary>The driver answers for its module alone before and after qualification, and names no head.</summary>
    [Test]
    public async Task TheDriver_AnswersForItsModuleAlone_BeforeAndAfterQualification()
    {
        var bench = new CameraBench();
        var before = await bench.Driver.CheckHealthAsync(CancellationToken.None);

        await bench.Driver.QualifyAsync(CancellationToken.None);
        var after = await bench.Driver.CheckHealthAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(before.Select(health => health.Part), Is.EqualTo(new[] { DevicePart.CameraModule }));
            Assert.That(after, Is.EqualTo(new[] { PartHealth.Ok(DevicePart.CameraModule) }));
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
            Assert.That(health.Select(part => part.Part), Is.EqualTo(ICamera.FixedParts));
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(before));
        });
    }
}
