using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes.Arguments;

namespace Nagwag.Devices.Service.Tests.Gate.Actions;

/// <summary>
/// Each tool whose name says what it does resolves to exactly its one action, whatever arguments it carries, so the
/// gate decides it as it did by its name; the lights' one tool resolves to its on or its off by its argument alone,
/// and anything else is refused.
/// </summary>
public class ToolActionsTests
{
    /// <summary>Each tool's one action, written out here rather than read from the code.</summary>
    private static readonly Dictionary<DeviceTool, DeviceAction> OneAction = new()
    {
        [DeviceTool.CameraSetPan] = DeviceAction.CameraSetPan,
        [DeviceTool.CameraSetTilt] = DeviceAction.CameraSetTilt,
        [DeviceTool.CameraCaptureFrame] = DeviceAction.CameraCaptureFrame,
        [DeviceTool.CameraCaptureAdjusted] = DeviceAction.CameraCaptureAdjusted,
        [DeviceTool.CameraWatch] = DeviceAction.CameraWatch,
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

    /// <summary>The lights' tool resolves to the on for "on" and to the off for "off".</summary>
    [TestCase("""{"output":"on"}""", DeviceAction.InfraredLightsOn)]
    [TestCase("""{"output":"off"}""", DeviceAction.InfraredLightsOff)]
    public void TheLightsTool_ResolvesOnAndOff(string json, DeviceAction expected)
    {
        var arguments = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json);

        var resolved = ToolActions.TryResolve(DeviceTool.InfraredSetIllumination, arguments, out var action,
            out var refusal);

        Assert.Multiple(() =>
        {
            Assert.That(resolved, Is.True, refusal);
            Assert.That(action, Is.EqualTo(expected));
        });
    }

    /// <summary>
    /// Anything but one argument, output, holding exactly "on" or "off" as a JSON string, is refused, naming the tool:
    /// another case, spaces, a list, a number, a Boolean, null, an array, an object, no argument, and a second one
    /// spelt like it.
    /// </summary>
    [TestCase("""{"output":"On"}""")]
    [TestCase("""{"output":"ON"}""")]
    [TestCase("""{"output":" on "}""")]
    [TestCase("""{"output":"off,on"}""")]
    [TestCase("""{"output":"1"}""")]
    [TestCase("""{"output":1}""")]
    [TestCase("""{"output":0}""")]
    [TestCase("""{"output":true}""")]
    [TestCase("""{"output":null}""")]
    [TestCase("""{"output":[]}""")]
    [TestCase("""{"output":{}}""")]
    [TestCase("{}")]
    [TestCase("""{"output":"off","Output":"on"}""")]
    public void TheLightsTool_RefusesAnythingElse(string json)
    {
        var arguments = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json);
        var refused = new ArgumentRefusedHoles(DeviceTool.InfraredSetIllumination.Wire());

        var resolved = ToolActions.TryResolve(DeviceTool.InfraredSetIllumination, arguments, out _, out var refusal);

        Assert.Multiple(() =>
        {
            Assert.That(resolved, Is.False);
            Assert.That(refusal, Is.EqualTo(MessageText.Format(GateToolMessage.ArgumentRefused, refused)));
        });
    }

    /// <summary>The lights' tool called with no arguments at all is refused too.</summary>
    [Test]
    public void TheLightsTool_WithNoArguments_IsRefused() =>
        Assert.That(ToolActions.TryResolve(DeviceTool.InfraredSetIllumination, null, out _, out _), Is.False);
}
