using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Health;

namespace Nagwag.Devices.Service.Gate;

/// <summary>
/// The parts each tool needs to do its job, each need met by any one of its parts. The gate asks the register whether
/// they are met; a tool's needs are what it does, not which device it is on.
/// </summary>
public static class ToolNeeds
{
    /// <summary>What this tool needs, one rule per need.</summary>
    public static IReadOnlyList<CapabilityRule> For(DeviceTool tool) =>
        tool switch
        {
            DeviceTool.CameraCaptureFrame => [Part(DevicePart.CameraModule), Part(DevicePart.FrameStore)],
            DeviceTool.CameraSetPan or DeviceTool.CameraSetTilt => [Part(DevicePart.HeadPosition)],
            DeviceTool.MotionGetPresence => [new CapabilityRule(IPresenceSensor.Parts)],
            DeviceTool.ThermalGetHotspots => [Part(DevicePart.ThermalSensor)],
            DeviceTool.AudioSpeak => [Part(DevicePart.Speaker)],
            _ => throw new ArgumentOutOfRangeException(nameof(tool), tool, null)
        };

    /// <summary>A need only this one part meets.</summary>
    private static CapabilityRule Part(DevicePart part) => new([part]);
}
