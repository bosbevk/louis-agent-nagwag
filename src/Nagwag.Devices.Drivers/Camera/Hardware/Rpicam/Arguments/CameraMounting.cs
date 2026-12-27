using System.ComponentModel;
using LouisAgent.Choices;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Arguments;

/// <summary>
/// How the camera sits in its housing, chosen in the program's settings, so the picture of one that sits upside down
/// comes out the right way round.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
[TypeConverter(typeof(SettingChoiceConverter<CameraMounting>))]
public enum CameraMounting
{
    /// <summary>The default: the picture is already the right way up.</summary>
    [WireName("upright")] Upright,

    /// <summary>The camera sits upside down, and turns each picture half way round itself.</summary>
    [WireName("upsidedown")] UpsideDown
}
