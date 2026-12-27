namespace Nagwag.Devices.Contract.Camera.HeldBack;

/// <summary>Why a camera that works doesn't do now what it was asked.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum HeldBackWhy
{
    /// <summary>
    /// It may not be open now, since it is too warm or nobody can tell how warm it is. It may still take single photos.
    /// </summary>
    KeptClosed
}
