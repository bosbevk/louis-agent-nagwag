using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Tools;

/// <summary>
/// The tools a device offers, each with the name it travels by. The device, the brain and the tests all take a
/// tool's name from here, so none of them can spell it differently.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0043-repeated-names-are-enums.md">the framework's ADR 0043: repeated names are enums</seealso>
public enum DeviceTool
{
    /// <summary>Turns the camera to face a pan angle, keeping its tilt.</summary>
    [WireName("camera_set_pan")] CameraSetPan,

    /// <summary>Tilts the camera to face a tilt angle, keeping its pan.</summary>
    [WireName("camera_set_tilt")] CameraSetTilt,

    /// <summary>Takes one picture with the camera.</summary>
    [WireName("camera_capture_frame")] CameraCaptureFrame,

    /// <summary>Takes one picture with settings of its own, which gives way when other work needs the camera.</summary>
    [WireName("camera_capture_adjusted")] CameraCaptureAdjusted,

    /// <summary>Asks for the camera to be watched through for a while, which has to be asked again to go on.</summary>
    [WireName("camera_watch")] CameraWatch,

    /// <summary>Reads the radar and the heat sensor, each on its own.</summary>
    [WireName("motion_get_presence")] MotionGetPresence,

    /// <summary>Finds the warm places on the thermal sensor's grid.</summary>
    [WireName("thermal_get_hotspots")] ThermalGetHotspots,

    /// <summary>Says one short utterance aloud.</summary>
    [WireName("audio_speak")] AudioSpeak,

    /// <summary>Switches the infrared lights on or off.</summary>
    [WireName("infrared_set_illumination")]
    InfraredSetIllumination
}
