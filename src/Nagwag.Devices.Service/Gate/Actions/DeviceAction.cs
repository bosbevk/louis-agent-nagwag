using LouisAgent.Choices;

namespace Nagwag.Devices.Service.Gate.Actions;

/// <summary>
/// What a tool call does once its arguments are read: one action for each tool whose name says it all, and the two of
/// the lights' one tool, on and off. The gate decides by the action, never by the tool's name alone.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public enum DeviceAction
{
    /// <summary>Turns the camera to face a pan angle.</summary>
    [WireName("camera_set_pan")] CameraSetPan,

    /// <summary>Tilts the camera to face a tilt angle.</summary>
    [WireName("camera_set_tilt")] CameraSetTilt,

    /// <summary>Takes one picture.</summary>
    [WireName("camera_capture_frame")] CameraCaptureFrame,

    /// <summary>Takes one picture with settings of its own.</summary>
    [WireName("camera_capture_adjusted")] CameraCaptureAdjusted,

    /// <summary>Asks for a photo every half second for a short while.</summary>
    [WireName("camera_watch")] CameraWatch,

    /// <summary>Reads the radar and the heat sensor.</summary>
    [WireName("motion_get_presence")] MotionGetPresence,

    /// <summary>Finds the warm places on the thermal sensor's grid.</summary>
    [WireName("thermal_get_hotspots")] ThermalGetHotspots,

    /// <summary>Says one short utterance aloud.</summary>
    [WireName("audio_speak")] AudioSpeak,

    /// <summary>Switches the infrared lights on.</summary>
    [WireName("infrared_lights_on")] InfraredLightsOn,

    /// <summary>Switches the infrared lights off.</summary>
    [WireName("infrared_lights_off")] InfraredLightsOff
}
