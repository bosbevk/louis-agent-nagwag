using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Health.Reporting.Temperatures;

/// <summary>
/// What an Eye can take the temperature of, by the name it travels by. Each is a chip of its own, and none says how
/// warm the room is.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum Thermometer
{
    /// <summary>The chip in the Eye's own small computer, which every Eye has.</summary>
    [WireName("pi_chip")] PiChip,

    /// <summary>The chip in the camera of an Eye that watches its heat. It is off while the camera is.</summary>
    [WireName("camera_chip")] CameraChip
}
