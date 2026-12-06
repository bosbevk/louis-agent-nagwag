using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Tools;

/// <summary>
/// The tools a device offers, each with the name it travels by. The device, the brain and the tests all take a
/// tool's name from here, so none of them can spell it differently.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0043-repeated-names-are-enums.md">the framework's ADR 0043: repeated names are enums</seealso>
public enum DeviceTool
{
    /// <summary>Turns the camera to face an angle.</summary>
    [WireName("camera_set_pan")] CameraSetPan
}
