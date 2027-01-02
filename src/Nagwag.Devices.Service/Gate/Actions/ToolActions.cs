using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes.Arguments;

namespace Nagwag.Devices.Service.Gate.Actions;

/// <summary>
/// Finds what a tool call does, from its tool and its arguments, before the gate decides whether it may: a tool whose
/// name says it all is its one action, the lights' tool is its on or its off by its one argument, and anything it
/// can't read is refused.
/// </summary>
public static class ToolActions
{
    /// <summary>The one argument the lights' tool takes, by the name it travels under.</summary>
    private const string OutputArgument = "output";

    /// <summary>The lights' actions by the exact names their outputs travel under, the only values let in.</summary>
    private static readonly FrozenDictionary<string, DeviceAction> LightsActionsByName =
        Enum.GetValues<LightsOutput>().ToFrozenDictionary(output => output.Wire(), For, StringComparer.Ordinal);

    /// <summary>The action this call of the tool asks for, or why it can't be read as one.</summary>
    public static bool TryResolve(
        DeviceTool tool,
        IDictionary<string, JsonElement>? arguments,
        out DeviceAction action,
        [NotNullWhen(false)] out string? refusal)
    {
        refusal = null;
        if (tool != DeviceTool.InfraredSetIllumination)
        {
            // A tool whose name says what it does leaves its arguments to the tool, which checks them against its
            // schema.
            action = OneActionOf(tool);
            return true;
        }

        if (TryReadLightsAction(arguments, out action))
            return true;

        var refused = new ArgumentRefusedHoles(tool.Wire());
        refusal = MessageText.Format(GateToolMessage.ArgumentRefused, refused);
        return false;
    }

    /// <summary>The lights' action that switches them to this output.</summary>
    public static DeviceAction For(LightsOutput output) =>
        output switch
        {
            LightsOutput.On => DeviceAction.InfraredLightsOn,
            LightsOutput.Off => DeviceAction.InfraredLightsOff,
            _ => throw new ArgumentOutOfRangeException(nameof(output), output, null)
        };

    /// <summary>
    /// Reads the lights' action from exactly one argument, named exactly output, holding a JSON string that is exactly
    /// one output's name; any other shape, spelling or kind of value fails closed, before the SDK reads it.
    /// </summary>
    private static bool TryReadLightsAction(IDictionary<string, JsonElement>? arguments, out DeviceAction action)
    {
        action = default;
        if (arguments is not { Count: 1 })
            return false;

        var (name, value) = arguments.Single();
        if (!string.Equals(name, OutputArgument, StringComparison.Ordinal) || value.ValueKind != JsonValueKind.String)
            return false;

        return LightsActionsByName.TryGetValue(value.GetString()!, out action);
    }

    /// <summary>The one action of a tool whose name says what it does.</summary>
    private static DeviceAction OneActionOf(DeviceTool tool) =>
        tool switch
        {
            DeviceTool.CameraSetPan => DeviceAction.CameraSetPan,
            DeviceTool.CameraSetTilt => DeviceAction.CameraSetTilt,
            DeviceTool.CameraCaptureFrame => DeviceAction.CameraCaptureFrame,
            DeviceTool.CameraCaptureAdjusted => DeviceAction.CameraCaptureAdjusted,
            DeviceTool.CameraWatch => DeviceAction.CameraWatch,
            DeviceTool.MotionGetPresence => DeviceAction.MotionGetPresence,
            DeviceTool.ThermalGetHotspots => DeviceAction.ThermalGetHotspots,
            DeviceTool.AudioSpeak => DeviceAction.AudioSpeak,
            _ => throw new ArgumentOutOfRangeException(nameof(tool), tool, null)
        };
}
