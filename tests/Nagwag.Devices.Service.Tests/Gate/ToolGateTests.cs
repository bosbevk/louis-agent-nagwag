using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.Tests.Gate.Failures.PartsDown;
using Nagwag.Devices.Service.Tests.State;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Contract.Tools.DeviceTool;

namespace Nagwag.Devices.Service.Tests.Gate;

/// <summary>
/// The gate on the whole service: the camera is walked to a state through what its controller reads, and each tool
/// is called there over MCP. A call the state allows reaches its tool; one it doesn't is refused, naming the tool and
/// the state, and nothing is asked.
/// </summary>
public class ToolGateTests
{
    private CameraScenario _scenario = null!;

    /// <summary>A complete camera around the pretend parts, not yet started.</summary>
    [SetUp]
    public void SetUp() => _scenario = new CameraScenario();

    /// <summary>Stops the camera and lets its parts go.</summary>
    [TearDown]
    public async Task TearDown() => await _scenario.DisposeAsync();

    /// <summary>A call the state doesn't allow is refused, naming the tool and the state.</summary>
    [TestCase(CameraSetPan, Watching)]
    [TestCase(CameraSetTilt, Watching)]
    [TestCase(CameraCaptureFrame, Watching)]
    [TestCase(ThermalGetHotspots, Detection)]
    [TestCase(AudioSpeak, Detection)]
    public async Task ACallTheStateDoesNotAllow_IsRefused_NamingTheToolAndTheState(DeviceTool tool,
        OperatingState state)
    {
        await _scenario.StartInAsync(state);
        var refused = new StateRefusedHoles(tool.Wire(), state);

        var result = await CallAsync(tool);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Format(GateToolMessage.StateRefused, refused)));
        });
    }

    /// <summary>A call the state allows reaches its tool, which answers it.</summary>
    [TestCase(CameraSetPan, Detection)]
    [TestCase(CameraSetPan, Alert)]
    [TestCase(CameraSetTilt, Detection)]
    [TestCase(CameraSetTilt, Alert)]
    [TestCase(CameraCaptureFrame, Detection)]
    [TestCase(MotionGetPresence, Watching)]
    [TestCase(MotionGetPresence, Alert)]
    [TestCase(ThermalGetHotspots, Watching)]
    [TestCase(AudioSpeak, Alert)]
    public async Task ACallTheStateAllows_ReachesItsTool(DeviceTool tool, OperatingState state)
    {
        await _scenario.StartInAsync(state);

        var result = await CallAsync(tool);

        Assert.That(result.IsError, Is.Not.True, TextOf(result));
    }

    /// <summary>
    /// While the controller sweeps in Watching, a caller's pan is refused, and the head stays where the sweep put it.
    /// </summary>
    [Test]
    public async Task ACallersPan_WhileTheControllerSweeps_IsRefused()
    {
        await _scenario.StartWatchingAsync();
        await _scenario.PassTimeAsync(TimeSpan.FromSeconds(2.5));
        var swept = _scenario.Camera.Aim;
        var refused = new StateRefusedHoles(CameraSetPan.Wire(), Watching);

        var result = await CallAsync(CameraSetPan);

        Assert.Multiple(() =>
        {
            Assert.That(swept, Is.Not.Zero, "the sweep never turned the head");
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Format(GateToolMessage.StateRefused, refused)));
            Assert.That(_scenario.Camera.Aim, Is.EqualTo(swept));
        });
    }

    /// <summary>
    /// A name that isn't exactly one of the device's tools is refused by the gate, saying so, and nothing is asked: a
    /// tool's name in another case, or as its member's name, is no tool.
    /// </summary>
    [TestCase("camera_fly")]
    [TestCase("CameraSetPan")]
    [TestCase("CAMERA_SET_PAN")]
    public async Task ANameThatIsNotExactlyATool_IsRefused_AndNothingIsAsked(string name)
    {
        await _scenario.StartInDetectionAsync();
        var notATool = new NotAToolHoles(name);
        var pan = new Dictionary<string, object?> { ["degrees"] = 20 };

        var result = await _scenario.Client.CallToolAsync(name, pan).AsTask().WaitAsync(CameraScenario.Patience);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Format(GateToolMessage.NotATool, notATool)));
            Assert.That(_scenario.Camera.Aim, Is.EqualTo(AimAngles.Home));
        });
    }

    /// <summary>
    /// The thermal sensor marked down while the camera watches leaves the state as it was, but its tool is refused,
    /// naming the part, how it is and why, and the sensor isn't asked.
    /// </summary>
    [Test]
    public async Task AToolWhosePartHasFailed_IsRefused_NamingThePartAndWhy()
    {
        await _scenario.StartWatchingAsync();
        _scenario.Register.MarkDown(DevicePart.ThermalSensor, PartReason.NoResponse);
        var part = new PartNotOkHoles("thermal_sensor", "unavailable", "no_response");
        var reason = MessageText.Format(GateToolMessage.PartNotOk, part);
        var refused = new PartsNotOkHoles(ThermalGetHotspots.Wire(), reason);

        var result = await CallAsync(ThermalGetHotspots);

        Assert.Multiple(() =>
        {
            Assert.That(_scenario.States.Current, Is.EqualTo(Watching));
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Format(GateToolMessage.PartsNotOk, refused)));
        });
    }

    /// <summary>
    /// A caller's tilt whose driver loses the head's position is answered as failed, never "ask again", though the head
    /// it leaves marked down brings Fault, and the next pan is refused by the gate, never reaching the head.
    /// </summary>
    [Test]
    public async Task ATiltThatLosesTheHeadsPosition_LeavesItDown_AndTheNextPanIsRefused()
    {
        var camera = new PretendCamera();
        await using var scenario = new CameraScenario(camera);
        await scenario.StartInDetectionAsync();
        var lost = new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.PositionLost);
        var refused = new StateRefusedHoles(CameraSetPan.Wire(), Fault);

        camera.Answer(lost);
        var tilt = await CallOnAsync(scenario, CameraSetTilt);
        await scenario.UntilAsync(Fault);
        var pan = await CallOnAsync(scenario, CameraSetPan);

        var head = scenario.Register.Parts.Single(health => health.Part == DevicePart.HeadPosition);
        Assert.Multiple(() =>
        {
            Assert.That(tilt.IsError, Is.True);
            Assert.That(TextOf(tilt), Is.EqualTo(FixedFailure.TextFor(CameraSetTilt)));
            Assert.That(head.Reason, Is.EqualTo(PartReason.PositionLost));
            Assert.That(pan.IsError, Is.True);
            Assert.That(TextOf(pan), Is.EqualTo(MessageText.Format(GateToolMessage.StateRefused, refused)));
            Assert.That(camera.Aim, Is.EqualTo(AimAngles.Home));
        });
    }

    /// <summary>Presence stays open while either the radar or the heat sensor is ok.</summary>
    [TestCase(DevicePart.Radar)]
    [TestCase(DevicePart.HeatSensor)]
    public async Task Presence_WithOneSensorDown_StillReachesItsTool(DevicePart down)
    {
        await _scenario.StartWatchingAsync();
        _scenario.Register.MarkDown(down, PartReason.NoResponse);

        var result = await CallAsync(MotionGetPresence);

        Assert.That(result.IsError, Is.Not.True, TextOf(result));
    }

    /// <summary>
    /// With both presence sensors down the camera goes to Fault, where presence is allowed, and the gate refuses it,
    /// naming each sensor with its own reason.
    /// </summary>
    [Test]
    public async Task Presence_WithBothSensorsDown_IsRefused_NamingEach()
    {
        await _scenario.StartWatchingAsync();
        _scenario.Register.MarkDown(DevicePart.Radar, PartReason.NoResponse);
        _scenario.Register.MarkDown(DevicePart.HeatSensor, PartReason.BadReadings);
        await _scenario.UntilAsync(Fault);
        var radar = new PartNotOkHoles("radar", "unavailable", "no_response");
        var heat = new PartNotOkHoles("heat_sensor", "unavailable", "bad_readings");
        var radarReason = MessageText.Format(GateToolMessage.PartNotOk, radar);
        var heatReason = MessageText.Format(GateToolMessage.PartNotOk, heat);
        var both = $"{radarReason}; {heatReason}";
        var refused = new PartsNotOkHoles(MotionGetPresence.Wire(), both);

        var result = await CallAsync(MotionGetPresence);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Format(GateToolMessage.PartsNotOk, refused)));
        });
    }

    /// <summary>
    /// Calls the tool as the brain would, with what it needs: an angle for a pan or a tilt, words for speech.
    /// </summary>
    private Task<CallToolResult> CallAsync(DeviceTool tool) => CallOnAsync(_scenario, tool);

    /// <summary>Calls the tool on this camera as the brain would, with what it needs.</summary>
    private static async Task<CallToolResult> CallOnAsync(CameraScenario scenario, DeviceTool tool)
    {
        var arguments = tool switch
        {
            CameraSetPan or CameraSetTilt => new Dictionary<string, object?> { ["degrees"] = 20 },
            AudioSpeak => new Dictionary<string, object?> { ["text"] = "Hello, this is Nagwag." },
            _ => new Dictionary<string, object?>()
        };
        return await scenario.Client.CallToolAsync(tool.Wire(), arguments).AsTask().WaitAsync(CameraScenario.Patience);
    }

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
}
