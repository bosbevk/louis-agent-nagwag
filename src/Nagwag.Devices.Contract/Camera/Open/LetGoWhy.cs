namespace Nagwag.Devices.Contract.Camera.Open;

/// <summary>Why the owner of an open camera lets it go.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum LetGoWhy
{
    /// <summary>Nobody needs its pictures any more.</summary>
    Asked,

    /// <summary>The device went into a state in which the camera may not be open.</summary>
    State
}
