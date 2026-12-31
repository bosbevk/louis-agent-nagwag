using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Tools;

/// <summary>
/// The resources a device serves for reading, each with the name it travels by. The device registers a resource under
/// this name, and its read gate knows the resource by it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0043-repeated-names-are-enums.md">the framework's ADR 0043: repeated names are enums</seealso>
public enum DeviceResource
{
    /// <summary>A picture the camera took, read back by its link.</summary>
    [WireName("camera_frame")] CameraFrame,

    /// <summary>How the device is doing, as its health register and its state stand now.</summary>
    [WireName("health")] Health,

    /// <summary>The infrared lights' latest trusted reading, from their driver's memory.</summary>
    [WireName("infrared")] Infrared,

    /// <summary>A group of the photos the device took for a watch, with the facts of each and every gap.</summary>
    [WireName("camera_watch_photos")] CameraWatchPhotos
}
