using LouisAgent.Choices;

namespace Nagwag.Devices.Service.Tools.Adjusting.Focusing;

/// <summary>What a caller may ask of a picture's focus.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum FocusMode
{
    /// <summary>The lens stays where the camera always holds it.</summary>
    [WireName("held")] Held,

    /// <summary>The camera looks for focus by itself.</summary>
    [WireName("automatic")] Automatic,

    /// <summary>The lens goes to the distance the caller gives.</summary>
    [WireName("at_distance")] AtDistance
}
