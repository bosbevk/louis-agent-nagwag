namespace Nagwag.Devices.Contract.Camera.Pictures;

/// <summary>How near and how far a camera looks when it finds focus by itself.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum FocusRange
{
    /// <summary>The camera's own usual range, which leaves out what is very near.</summary>
    Normal,

    /// <summary>Only what is near.</summary>
    Macro,

    /// <summary>Everything the lens can reach, near and far.</summary>
    Full
}
