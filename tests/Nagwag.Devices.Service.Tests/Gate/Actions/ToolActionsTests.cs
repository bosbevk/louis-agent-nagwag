using System.Text.Json;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Gate.Actions;

namespace Nagwag.Devices.Service.Tests.Gate.Actions;

/// <summary>
/// Each tool whose name says what it does resolves to exactly its one action, whatever arguments it carries, so the
/// gate decides it as it did by its name.
/// </summary>
public class ToolActionsTests
{
    /// <summary>Each tool's one action, written out here rather than read from the code.</summary>
    private static readonly Dictionary<DeviceTool, DeviceAction> OneAction = new()
    {
        [DeviceTool.CameraSetPan] = DeviceAction.CameraSetPan,
        [DeviceTool.CameraSetTilt] = DeviceAction.CameraSetTilt,
        [DeviceTool.CameraCaptureFrame] = DeviceAction.CameraCaptureFrame,
        [DeviceTool.MotionGetPresence] = DeviceAction.MotionGetPresence,
        [DeviceTool.ThermalGetHotspots] = DeviceAction.ThermalGetHotspots,
        [DeviceTool.AudioSpeak] = DeviceAction.AudioSpeak
    };

    /// <summary>Each such tool, called with no arguments at all, resolves to its own action.</summary>
    [Test]
    public void EachToolOfOneAction_WithNoArguments_ResolvesToItsAction()
    {
        foreach (var (tool, expected) in OneAction)
        {
            var resolved = ToolActions.TryResolve(tool, null, out var action, out var refusal);

            Assert.Multiple(() =>
            {
                Assert.That(resolved, Is.True, $"{tool}: {refusal}");
                Assert.That(action, Is.EqualTo(expected), tool.ToString());
            });
        }
    }

    /// <summary>
    /// Each such tool, called with the arguments it takes, resolves to the same action: what they say is its tool's
    /// to check.
    /// </summary>
    [TestCase(DeviceTool.CameraSetPan, """{"degrees":20}""")]
    [TestCase(DeviceTool.CameraSetTilt, """{"degrees":-10}""")]
    [TestCase(DeviceTool.AudioSpeak, """{"text":"Hello, this is Nagwag."}""")]
    [TestCase(DeviceTool.CameraCaptureFrame, "{}")]
    public void EachToolOfOneAction_WithItsArguments_ResolvesToItsAction(DeviceTool tool, string json)
    {
        var arguments = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json);

        var resolved = ToolActions.TryResolve(tool, arguments, out var action, out var refusal);

        Assert.Multiple(() =>
        {
            Assert.That(resolved, Is.True, refusal);
            Assert.That(action, Is.EqualTo(OneAction[tool]));
        });
    }
}
