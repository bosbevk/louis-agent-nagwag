using LouisAgent.Choices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.State;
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
    /// Its picture comes with when it was taken and that the camera can't turn. It names no angle, since a model that
    /// reads one may offer to change it.
    /// </summary>
    [Test]
    public async Task AFixedEyesPicture_SaysItCantTurn_AndNamesNoAngle()
    {
        await using var eye = new FixedEye();
        await eye.StartAsync();

        var picture = await eye.CallAsync(DeviceTool.CameraCaptureFrame);

        // The words around the time, which the camera's own clock gives.
        Assert.That(TextOf(picture),
            Does.Match(@"^Taken at \d{4}-\d\d-\d\dT\d\d:\d\d:\d\dZ, by a camera that can't turn\.\z"));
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
    /// The server holds no turning tool to run, so none is only left out of its list. It still holds the picture's.
    /// </summary>
    [Test]
    public async Task TheServer_HoldsNoTurningTool_ThatACallCouldRun()
    {
        await using var eye = new FixedEye();
        await eye.StartAsync();

        var server = eye.Services.GetRequiredService<IOptions<McpServerOptions>>().Value;
        var held = server.ToolCollection!.Select(tool => tool.ProtocolTool.Name).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(held, Does.Contain(DeviceTool.CameraCaptureFrame.Wire()));
            Assert.That(held, Does.Not.Contain(DeviceTool.CameraSetPan.Wire()));
            Assert.That(held, Does.Not.Contain(DeviceTool.CameraSetTilt.Wire()));
        });
    }

    /// <summary>
    /// A caller who knows of a head from before asks a turn by name, even home, and is refused in every state: no aim
    /// is asked, the camera is left free and the service still answers. Each state is set in the table the gate reads,
    /// past the controller.
    /// </summary>
    [Test]
    public async Task AnOldCallersTurn_IsRefused_InEveryState(
        [Values] OperatingState state,
        [Values(DeviceTool.CameraSetPan, DeviceTool.CameraSetTilt)] DeviceTool turn)
    {
        await using var eye = new FixedEye();
        await eye.StartAsync();
        var states = eye.Services.GetRequiredService<CameraStates>();
        foreach (var input in WayFromWatching(state))
            Assert.That(states.TryChange(input, out _), Is.True);
        var home = new Dictionary<string, object?> { ["degrees"] = 0 };

        var answer = await eye.CallAsync(turn, home);

        var turnsHere = state is OperatingState.Detection or OperatingState.Tracking or OperatingState.Alert;
        var words = turnsHere
            ? $"{turn.Wire()} needs a part that isn't ok, so nothing was asked: {HeadNotFitted}."
            : $"{turn.Wire()} isn't allowed while the camera is in {state}, so nothing was asked.";
        var page = await eye.PageAsync();
        var work = eye.Services.GetRequiredService<CameraWork>();
        var free = work.TryTake(CameraJob.Capture, states.Ticket, CancellationToken.None, out var taken, out _);
        taken?.Dispose();
        Assert.Multiple(() =>
        {
            Assert.That(answer.IsError, Is.True);
            Assert.That(TextOf(answer), Is.EqualTo(words));
            Assert.That(eye.Camera.AimsAsked, Is.Empty);
            Assert.That(free, Is.True, "the camera is left free");
            Assert.That((page.State, page.HeldWork), Is.EqualTo((state, (HeldWork?)null)));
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

    /// <summary>The inputs that take the table from Watching to this state.</summary>
    private static StateInput[] WayFromWatching(OperatingState state)
    {
        var sensed = StateInput.PresenceSensed(isNewVisit: true);
        var accepted = StateInput.Accepted(forDrivingEvent: true);
        var confirmed = StateInput.Confirmed(forDrivingEvent: true);
        var lost = StateInput.RequiredLost(afterFirstCheck: true);
        return state switch
        {
            OperatingState.Boot => [lost, StateInput.FaultCleared()],
            OperatingState.Watching => [],
            OperatingState.Detection => [sensed],
            OperatingState.Verification => [sensed, accepted],
            OperatingState.Tracking => [sensed, accepted, confirmed],
            OperatingState.Interaction => [sensed, accepted, confirmed, StateInput.TargetInZone()],
            OperatingState.Alert => [StateInput.AlertRequested(isNewRequest: true)],
            OperatingState.Recovery => [sensed, StateInput.PresenceGone(drivingEventAccepted: false)],
            OperatingState.Fault => [lost],
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, null)
        };
    }

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
}
