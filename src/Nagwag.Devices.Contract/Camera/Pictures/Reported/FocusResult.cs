namespace Nagwag.Devices.Contract.Camera.Pictures.Reported;

/// <summary>What came of a picture's focus, in the camera's own word.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum FocusResult
{
    /// <summary>The lens was held at one place, its usual one or a distance it was sent to.</summary>
    Held,

    /// <summary>
    /// The camera says that it found focus. That is its own word and no proof that the picture is sharp: a thing
    /// nearer or farther than the range it searched can read as found too.
    /// </summary>
    Found,

    /// <summary>The camera looked for focus and found none in time, so the picture may not be sharp.</summary>
    NotFound,

    /// <summary>The camera didn't say, or said something that can't be read.</summary>
    NotSaid
}
