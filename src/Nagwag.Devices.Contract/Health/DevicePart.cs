using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Health;

/// <summary>
/// The camera's hardware, each part with the name it travels by. Every part is named whether or not a driver answers
/// for it yet, so the device's health describes the whole camera, and a part no driver answers for reads not
/// monitored.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0043-repeated-names-are-enums.md">the framework's ADR 0043: repeated names are enums</seealso>
public enum DevicePart
{
    /// <summary>The camera's sensor and lens, which take the pictures.</summary>
    [WireName("camera_module")] CameraModule,

    /// <summary>Where the device service keeps the pictures it took, for a caller to read back.</summary>
    [WireName("frame_store")] FrameStore,

    /// <summary>The head's position feedback and its calibration, which say where the mount faces.</summary>
    [WireName("head_position")] HeadPosition,

    /// <summary>The supply of the head's servos.</summary>
    [WireName("servo_supply")] ServoSupply,

    /// <summary>The supply of the board, the camera module and the controller.</summary>
    [WireName("core_supply")] CoreSupply,

    /// <summary>The radar that sees something move, and how far away.</summary>
    [WireName("radar")] Radar,

    /// <summary>The heat sensor that feels a body's warmth.</summary>
    [WireName("heat_sensor")] HeatSensor,

    /// <summary>The thermal sensor that finds warm places on its grid.</summary>
    [WireName("thermal_sensor")] ThermalSensor,

    /// <summary>The sonar that measures how far away something is.</summary>
    [WireName("sonar")] Sonar,

    /// <summary>The 940 nm lights the camera sees by at night, which an eye can't see.</summary>
    [WireName("infrared_lights")] InfraredLights,

    /// <summary>The two microphones, with their mute.</summary>
    [WireName("microphones")] Microphones,

    /// <summary>The speaker that says an utterance aloud, with its amplifier.</summary>
    [WireName("speaker")] Speaker,

    /// <summary>The link to the siren's board.</summary>
    [WireName("board_link")] BoardLink
}
