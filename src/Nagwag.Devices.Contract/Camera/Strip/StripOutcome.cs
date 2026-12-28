namespace Nagwag.Devices.Contract.Camera.Strip;

/// <summary>What became of the strip under a photo, which says whose photo it is and when it was taken.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum StripOutcome
{
    /// <summary>It lies under the photo.</summary>
    PutOn,

    /// <summary>The Eye couldn't put it on this photo.</summary>
    NotPutOn
}
