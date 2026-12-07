using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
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

    [SetUp]
    public void SetUp() => _scenario = new CameraScenario();

    [TearDown]
    public async Task TearDown() => await _scenario.DisposeAsync();

    /// <summary>A call the state doesn't allow is refused, naming the tool and the state.</summary>
    [TestCase(CameraSetPan, Watching)]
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
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Format(GateMessage.StateRefused, refused)));
        });
    }

    /// <summary>A call the state allows reaches its tool, which answers it.</summary>
    [TestCase(CameraSetPan, Detection)]
    [TestCase(CameraSetPan, Alert)]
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
        var swept = _scenario.Camera.Degrees;
        var refused = new StateRefusedHoles(CameraSetPan.Wire(), Watching);

        var result = await CallAsync(CameraSetPan);

        Assert.Multiple(() =>
        {
            Assert.That(swept, Is.Not.Zero, "the sweep never turned the head");
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Format(GateMessage.StateRefused, refused)));
            Assert.That(_scenario.Camera.Degrees, Is.EqualTo(swept));
        });
    }

    /// <summary>A name that isn't one of the device's tools is refused by the gate, saying so.</summary>
    [Test]
    public async Task ANameThatIsNotATool_IsRefused()
    {
        await _scenario.StartInDetectionAsync();
        var notATool = new NotAToolHoles("camera_fly");

        var result = await _scenario.Client.CallToolAsync("camera_fly").AsTask().WaitAsync(CameraScenario.Patience);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Format(GateMessage.NotATool, notATool)));
        });
    }

    /// <summary>Calls the tool as the brain would, with what it needs: an angle for a pan, words for speech.</summary>
    private async Task<CallToolResult> CallAsync(DeviceTool tool)
    {
        Dictionary<string, object?> arguments = tool switch
        {
            CameraSetPan => new() { ["degrees"] = 20 },
            AudioSpeak => new() { ["text"] = "Hello, this is Nagwag." },
            _ => []
        };
        return await _scenario.Client.CallToolAsync(tool.Wire(), arguments).AsTask().WaitAsync(CameraScenario.Patience);
    }

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
}
