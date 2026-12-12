namespace Nagwag.Devices.Service.Gate.Actions;

/// <summary>
/// What a tool call does once its arguments are read: one action for each tool whose name says it all, and the two of
/// the lights' one tool, on and off. The gate decides by the action, never by the tool's name alone.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public enum DeviceAction
{
    /// <summary>Turns the camera to face a pan angle.</summary>
    CameraSetPan,

    /// <summary>Tilts the camera to face a tilt angle.</summary>
    CameraSetTilt,

    /// <summary>Takes one picture.</summary>
    CameraCaptureFrame,

    /// <summary>Reads the radar and the heat sensor.</summary>
    MotionGetPresence,

    /// <summary>Finds the warm places on the thermal sensor's grid.</summary>
    ThermalGetHotspots,

    /// <summary>Says one short utterance aloud.</summary>
    AudioSpeak,

    /// <summary>Switches the infrared lights on.</summary>
    InfraredLightsOn,

    /// <summary>Switches the infrared lights off.</summary>
    InfraredLightsOff
}
