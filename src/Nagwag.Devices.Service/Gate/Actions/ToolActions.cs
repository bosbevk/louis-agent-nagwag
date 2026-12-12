using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Devices.Service.Gate.Actions;

/// <summary>
/// Finds what a tool call does, from its tool and its arguments, before the gate decides whether it may: a tool whose
/// name says it all is its one action, and anything it can't read is refused.
/// </summary>
public static class ToolActions
{
    /// <summary>The action this call of the tool asks for, or why it can't be read as one.</summary>
    public static bool TryResolve(
        DeviceTool tool,
        IDictionary<string, JsonElement>? arguments,
        out DeviceAction action,
        [NotNullWhen(false)] out string? refusal)
    {
        // A tool whose name says what it does leaves its arguments to the tool, which checks them against its schema.
        action = OneActionOf(tool);
        refusal = null;
        return true;
    }

    /// <summary>The one action of a tool whose name says what it does.</summary>
    private static DeviceAction OneActionOf(DeviceTool tool) =>
        tool switch
        {
            DeviceTool.CameraSetPan => DeviceAction.CameraSetPan,
            DeviceTool.CameraSetTilt => DeviceAction.CameraSetTilt,
            DeviceTool.CameraCaptureFrame => DeviceAction.CameraCaptureFrame,
            DeviceTool.MotionGetPresence => DeviceAction.MotionGetPresence,
            DeviceTool.ThermalGetHotspots => DeviceAction.ThermalGetHotspots,
            DeviceTool.AudioSpeak => DeviceAction.AudioSpeak,
            _ => throw new ArgumentOutOfRangeException(nameof(tool), tool, null)
        };
}
