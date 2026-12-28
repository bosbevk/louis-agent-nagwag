namespace Nagwag.Packs.Watch.Photos.Failures;

/// <summary>Why there is no photo.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum PhotoFailure
{
    /// <summary>The Eye's picture tool said no, or failed, in its own words.</summary>
    Refused,

    /// <summary>The Eye's state changed while the picture was taken, and that cut it off.</summary>
    CutOff,

    /// <summary>The camera was at work for somebody else, and didn't come free while this one waited.</summary>
    CameraBusy,

    /// <summary>The Eye took the picture and no longer had it when it was fetched.</summary>
    Gone,

    /// <summary>The Eye wasn't there, or broke off, or gave no answer of an Eye's.</summary>
    EyeLost,

    /// <summary>It all took longer than it may.</summary>
    TimedOut,

    /// <summary>A reply held more bytes than one may.</summary>
    TooBig,

    /// <summary>What came back isn't the one picture that was taken, as a whole JPEG.</summary>
    NotAPhoto
}
