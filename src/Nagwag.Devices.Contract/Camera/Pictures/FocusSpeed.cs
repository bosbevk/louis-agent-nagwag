namespace Nagwag.Devices.Contract.Camera.Pictures;

/// <summary>How fast a camera moves its lens when it finds focus by itself.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum FocusSpeed
{
    /// <summary>The camera's own usual speed.</summary>
    Normal,

    /// <summary>Quicker than usual, which may settle less well.</summary>
    Fast
}
