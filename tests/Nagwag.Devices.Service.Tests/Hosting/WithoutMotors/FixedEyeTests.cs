using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.State;

namespace Nagwag.Devices.Service.Tests.Hosting.WithoutMotors;

/// <summary>
/// The pretend Eye without motors, run as a whole: it is ready and watches with no head, wakes and rests as any other,
/// goes to Fault for what it does need, and never turns its camera, for itself or for a caller.
/// </summary>
public sealed class FixedEyeTests
{
    /// <summary>How long nobody is in view before a visit and then its recovery are over, with room to spare.</summary>
    private static readonly TimeSpan AWholeVisitsEnd = TimeSpan.FromSeconds(60);

    /// <summary>What a caller hears of a head that isn't there.</summary>
    private const string HeadNotFitted = "head_position is not_fitted, not_fitted";

    /// <summary>
    /// With one of its two sensors broken it is ready and watches for five quiet minutes, and the camera is never
    /// turned nor found busy: a caller's picture is taken each minute.
    /// </summary>
    [TestCase(DevicePart.Radar)]
    [TestCase(DevicePart.HeatSensor)]
    public async Task AFixedEye_WithOneWorkingSensor_ReachesWatching_AndNeverTakesTheCameraItself(DevicePart broken)
    {
        await using var eye = new FixedEye();
        eye.Presence.Answer(FixedEye.Down(broken));
        await eye.StartAsync();
        List<CallToolResult> pictures = [];

        for (var minute = 0; minute < 5; minute++)
        {
            await eye.ReadForAsync(ControllerRig.Nobody(), TimeSpan.FromMinutes(1));
            pictures.Add(await eye.CallAsync(DeviceTool.CameraCaptureFrame));
        }

        var page = await eye.PageAsync();
        Assert.Multiple(() =>
        {
            Assert.That(eye.Camera.AimsAsked, Is.Empty);
            Assert.That(pictures.Where(picture => picture.IsError == true).Select(TextOf), Is.Empty);
            Assert.That(page.State, Is.EqualTo(OperatingState.Watching));
            Assert.That(page.Readiness, Is.EqualTo(Readiness.Ready));
            Assert.That(page.HeldWork, Is.Null);
        });
    }

    /// <summary>
    /// Once somebody has left it recovers and watches again, with no turn home past the time a head would have
    /// started one, and no work held as failed.
    /// </summary>
    [Test]
    public async Task AfterAnEvent_ItTurnsHomeFromNowhere()
    {
        await using var eye = new FixedEye();
        await eye.StartAsync();

        await eye.ReadUntilAsync(FixedEye.Somebody(), OperatingState.Detection, TimeSpan.FromSeconds(5));
        await eye.ReadUntilAsync(ControllerRig.Nobody(), OperatingState.Recovery, AWholeVisitsEnd);
        await eye.ReadForAsync(ControllerRig.Nobody(), TimeSpan.FromSeconds(10));
        var observed = eye.State;
        await eye.ReadUntilAsync(ControllerRig.Nobody(), OperatingState.Watching, AWholeVisitsEnd);

        var page = await eye.PageAsync();
        Assert.Multiple(() =>
        {
            Assert.That(observed, Is.EqualTo(OperatingState.Recovery), "ten seconds into its recovery");
            Assert.That(eye.Camera.AimsAsked, Is.Empty);
            Assert.That(page.HeldWork, Is.Null);
        });
    }

    /// <summary>Its health page says the head isn't fitted, which is no fault: it is ready all the same.</summary>
    [Test]
    public async Task TheHead_IsNotFitted_AndNoFault()
    {
        await using var eye = new FixedEye();
        await eye.StartAsync();

        var page = await eye.PageAsync();

        Assert.Multiple(() =>
        {
            Assert.That(page.Parts.Single(part => part.Part == DevicePart.HeadPosition),
                Is.EqualTo(new PartHealth(DevicePart.HeadPosition, PartCondition.NotFitted, PartReason.NotFitted)));
            Assert.That(page.Parts.Single(part => part.Part == DevicePart.CameraModule),
                Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That((page.State, page.Readiness), Is.EqualTo((OperatingState.Watching, Readiness.Ready)));
        });
    }

    /// <summary>
    /// A caller who knows of a head from before is refused both turns, even home, and no aim is asked for. Where the
    /// state would let a turn in, the words say that the head isn't fitted.
    /// </summary>
    [Test]
    public async Task AnOldCallersTurn_IsRefused_AndNoAimIsAsked(
        [Values(OperatingState.Watching, OperatingState.Detection, OperatingState.Alert, OperatingState.Fault)]
        OperatingState state,
        [Values(DeviceTool.CameraSetPan, DeviceTool.CameraSetTilt)] DeviceTool turn)
    {
        await using var eye = new FixedEye();
        await eye.StartAsync();
        await WalkToAsync(eye, state);
        var home = new Dictionary<string, object?> { ["degrees"] = 0 };

        var answer = await eye.CallAsync(turn, home);

        var notNow = new StateRefusedHoles(turn.Wire(), state);
        var words = state is OperatingState.Detection or OperatingState.Alert
            ? $"{turn.Wire()} needs a part that isn't ok, so nothing was asked: {HeadNotFitted}."
            : MessageText.Format(GateToolMessage.StateRefused, notNow);
        Assert.Multiple(() =>
        {
            Assert.That(answer.IsError, Is.True);
            Assert.That(TextOf(answer), Is.EqualTo(words));
            Assert.That(eye.Camera.AimsAsked, Is.Empty);
        });
    }

    /// <summary>With either sensor broken, the other alone still wakes it.</summary>
    [TestCase(DevicePart.Radar)]
    [TestCase(DevicePart.HeatSensor)]
    public async Task OneSensorGone_StillWakes(DevicePart broken)
    {
        await using var eye = new FixedEye();
        eye.Presence.Answer(FixedEye.Down(broken));
        await eye.StartAsync();

        await eye.ReadUntilAsync(FixedEye.Somebody(), OperatingState.Detection, TimeSpan.FromSeconds(5));

        Assert.That(eye.State, Is.EqualTo(OperatingState.Detection));
    }

    /// <summary>With both sensors broken it is in Fault, and it watches again once one of them answers.</summary>
    [TestCase(DevicePart.Radar)]
    [TestCase(DevicePart.HeatSensor)]
    public async Task BothGone_IsFault_UntilOneIsBack(DevicePart back)
    {
        await using var eye = new FixedEye();
        eye.Presence.Answer(FixedEye.Down(DevicePart.Radar));
        eye.Presence.Answer(FixedEye.Down(DevicePart.HeatSensor));
        await eye.StartAsync(OperatingState.Fault);
        var broken = (await eye.PageAsync()).Readiness;

        eye.Presence.Answer(PartHealth.Ok(back));
        await eye.CheckAsync();
        await eye.UntilAsync(OperatingState.Watching);

        Assert.That(broken, Is.EqualTo(Readiness.Lost));
    }

    /// <summary>
    /// Its camera is still needed: a picture that fails takes it to Fault, and once the module answers its check
    /// again it watches again by itself.
    /// </summary>
    [Test]
    public async Task ACameraThatFails_StillGoesToFault_AndComesBack()
    {
        await using var eye = new FixedEye();
        await eye.StartAsync();

        eye.Camera.Answer(FixedEye.Down(DevicePart.CameraModule));
        var failed = await eye.CallAsync(DeviceTool.CameraCaptureFrame);
        await eye.UntilAsync(OperatingState.Fault);
        eye.Camera.Answer(PartHealth.Ok(DevicePart.CameraModule));
        await eye.ReadUntilAsync(ControllerRig.Nobody(), OperatingState.Watching, AWholeVisitsEnd);

        Assert.Multiple(() =>
        {
            Assert.That(failed.IsError, Is.True);
            Assert.That(eye.Camera.AimsAsked, Is.Empty);
        });
    }

    /// <summary>
    /// The motion sensor alone never says that they left, so ten quiet minutes later it is still awake; with a radar
    /// that counts it watches again.
    /// </summary>
    [TestCase(false, OperatingState.Detection)]
    [TestCase(true, OperatingState.Watching)]
    public async Task TheMotionSensorAlone_NeverSaysTheyLeft(bool radarCounts, OperatingState afterwards)
    {
        await using var eye = new FixedEye();
        if (!radarCounts)
            eye.Presence.Answer(FixedEye.Down(DevicePart.Radar));
        await eye.StartAsync();

        await eye.ReadUntilAsync(FixedEye.Somebody(), OperatingState.Detection, TimeSpan.FromSeconds(5));
        await eye.ReadForAsync(ControllerRig.Nobody(), TimeSpan.FromMinutes(10));

        Assert.That(eye.State, Is.EqualTo(afterwards));
    }

    /// <summary>
    /// A moving Eye that loses its head is no Eye without motors: it goes to Fault, and still lists its turning tools.
    /// </summary>
    [Test]
    public async Task AMovingEye_ThatLosesItsHead_StillGoesToFault_AndKeepsItsTurningTools()
    {
        var camera = new PretendCamera();
        await using var moving = new CameraScenario(camera);
        await moving.StartWatchingAsync();

        camera.Answer(new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.PositionLost));
        await moving.Register.RefreshAsync(CancellationToken.None);
        await moving.UntilAsync(OperatingState.Fault);

        var tools = await moving.Client.ListToolsAsync();
        Assert.That(tools.Select(tool => tool.Name),
            Is.SupersetOf(new[] { DeviceTool.CameraSetPan.Wire(), DeviceTool.CameraSetTilt.Wire() }));
    }

    /// <summary>From Watching, brings the Eye to this state as the world would.</summary>
    private static async Task WalkToAsync(FixedEye eye, OperatingState state)
    {
        switch (state)
        {
            case OperatingState.Detection:
                await eye.ReadUntilAsync(FixedEye.Somebody(), state, TimeSpan.FromSeconds(5));
                break;
            case OperatingState.Alert:
                await eye.RaiseAlertAsync();
                break;
            case OperatingState.Fault:
                eye.Camera.Answer(FixedEye.Down(DevicePart.CameraModule));
                await eye.CheckAsync();
                await eye.UntilAsync(state);
                break;
        }
    }

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
}
