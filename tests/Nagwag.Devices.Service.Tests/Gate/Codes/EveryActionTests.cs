using LouisAgent.Choices;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.State;

namespace Nagwag.Devices.Service.Tests.Gate.Codes;

/// <summary>
/// What a refusal says changes nothing of who is refused: through the whole service, each action gets in each state
/// exactly the yes or no the permissions have for it, with the bench's picture switch off and on.
/// </summary>
public class EveryActionTests
{
    /// <summary>
    /// Each action is asked for in this state. One the permissions refuse gets the state's words with the code, and one
    /// they allow gets past the state, with neither. Each state is set in the table the gate reads, past the
    /// controller.
    /// </summary>
    [Test]
    public async Task EveryActionInEveryState_GetsTheSameYesOrNo([Values] OperatingState state,
        [Values] bool isSwitchOn)
    {
        // The watch's tool is served only with fast photos on.
        await using var scenario = new CameraScenario(new PretendCamera(), $"--Bench:PicturesInWatching={isSwitchOn}",
            "--CameraFeed:KeepOpen=True", "--CameraFeed:FastPhotos=True");
        await scenario.StartWatchingAsync();
        var permissions = isSwitchOn ? CallPermissions.Camera.WithPicturesInWatching() : CallPermissions.Camera;

        foreach (var action in Enum.GetValues<DeviceAction>())
        {
            Enter(scenario.States, state);
            var (tool, arguments) = CallFor(action);
            var refused = $"{tool.Wire()} isn't allowed while the camera is in {state}, so nothing was asked.";

            var answer = await AskAsync(scenario.Client, tool, arguments);

            var hasTheCode = RefusalNote.FindIn(answer?.Meta) is ToolRefusal.StateRefused;
            Assert.That((WordsOf(answer) == refused, hasTheCode),
                Is.EqualTo((!permissions.Allows(state, action), !permissions.Allows(state, action))),
                $"{action.Wire()} in {state.Wire()}");
        }
    }

    /// <summary>
    /// The answer to one call. This device has no lights, so a call for them that the gate let through finds no tool
    /// behind it, and gets no answer.
    /// </summary>
    private static async Task<CallToolResult?> AskAsync(McpClient client, DeviceTool tool,
        Dictionary<string, object?> arguments)
    {
        try
        {
            return await client.CallToolAsync(tool.Wire(), arguments).AsTask().WaitAsync(CameraScenario.Patience);
        }
        catch (McpProtocolException) when (tool is DeviceTool.InfraredSetIllumination)
        {
            return null;
        }
    }

    /// <summary>The words of an answer, all in one.</summary>
    private static string WordsOf(CallToolResult? answer) =>
        string.Concat((answer?.Content ?? []).OfType<TextContentBlock>().Select(text => text.Text));

    /// <summary>Takes the table to this state from wherever a call left it.</summary>
    private static void Enter(CameraStates states, OperatingState state)
    {
        if (states.Current == state) return;

        foreach (var input in WayFromWatching(state)) states.TryChange(input, out _);
        Assert.That(states.Current, Is.EqualTo(state), "the state asked for");
    }

    /// <summary>The call that asks for this action.</summary>
    private static (DeviceTool Tool, Dictionary<string, object?> Arguments) CallFor(DeviceAction action) =>
        action switch
        {
            DeviceAction.CameraSetPan => (DeviceTool.CameraSetPan, Given("degrees", 0)),
            DeviceAction.CameraSetTilt => (DeviceTool.CameraSetTilt, Given("degrees", 0)),
            DeviceAction.CameraCaptureFrame => (DeviceTool.CameraCaptureFrame, []),
            DeviceAction.CameraCaptureAdjusted => (DeviceTool.CameraCaptureAdjusted, []),
            DeviceAction.CameraWatch => (DeviceTool.CameraWatch, []),
            DeviceAction.MotionGetPresence => (DeviceTool.MotionGetPresence, []),
            DeviceAction.ThermalGetHotspots => (DeviceTool.ThermalGetHotspots, []),
            DeviceAction.AudioSpeak => (DeviceTool.AudioSpeak, Given("text", "Hello, this is Nagwag.")),
            DeviceAction.InfraredLightsOn => (DeviceTool.InfraredSetIllumination, Given("output", "on")),
            DeviceAction.InfraredLightsOff => (DeviceTool.InfraredSetIllumination, Given("output", "off")),
            _ => throw new ArgumentOutOfRangeException(nameof(action), action, null)
        };

    /// <summary>One argument by its name.</summary>
    private static Dictionary<string, object?> Given(string name, object value) => new() { [name] = value };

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
}
