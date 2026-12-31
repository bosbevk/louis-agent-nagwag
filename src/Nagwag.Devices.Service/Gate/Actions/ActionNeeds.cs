using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.Health;

namespace Nagwag.Devices.Service.Gate.Actions;

/// <summary>
/// The parts each action needs to do its job, each need met by any one of its parts. The gate, and the controller
/// before its own lights' on, ask the register whether they are met; an action's needs are what it does, not which
/// device it is on.
/// </summary>
public static class ActionNeeds
{
    /// <summary>What this action needs, one rule per need.</summary>
    public static IReadOnlyList<CapabilityRule> For(DeviceAction action) =>
        action switch
        {
            DeviceAction.CameraCaptureFrame or DeviceAction.CameraCaptureAdjusted =>
                [Part(DevicePart.CameraModule), Part(DevicePart.FrameStore)],
            // Asking for a watch takes no photo, and its own answer says what stands in the way.
            DeviceAction.CameraWatch => [],
            DeviceAction.CameraSetPan or DeviceAction.CameraSetTilt => [Part(DevicePart.HeadPosition)],
            DeviceAction.MotionGetPresence => [new CapabilityRule(IPresenceSensor.Parts)],
            DeviceAction.ThermalGetHotspots => [Part(DevicePart.ThermalSensor)],
            DeviceAction.AudioSpeak => [Part(DevicePart.Speaker)],
            DeviceAction.InfraredLightsOn => [Part(DevicePart.InfraredLights)],
            // An off can only darken, so it is let in whatever the lights' health, and the driver alone answers it.
            DeviceAction.InfraredLightsOff => [],
            _ => throw new ArgumentOutOfRangeException(nameof(action), action, null)
        };

    /// <summary>A need only this one part meets.</summary>
    private static CapabilityRule Part(DevicePart part) => new([part]);
}
