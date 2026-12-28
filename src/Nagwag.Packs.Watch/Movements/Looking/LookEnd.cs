namespace Nagwag.Packs.Watch.Movements.Looking;

/// <summary>How a look at a photo that opened by itself ended.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum LookEnd
{
    /// <summary>The model read the photo.</summary>
    Read,

    /// <summary>No reading came of it, whatever the reason.</summary>
    NotRead,

    /// <summary>The hour had its looks already, so nothing was sent.</summary>
    HourFull
}
