namespace Nagwag.Packs.Watch.Photos.Showing.Marked;

/// <summary>What became of a photo on its way to the person's screen, and of its marks.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum ShownPhoto
{
    /// <summary>It didn't open.</summary>
    NotShown,

    /// <summary>It opened.</summary>
    Shown,

    /// <summary>It opened, and shows people that nobody could point at.</summary>
    WithNobodyMarked,

    /// <summary>
    /// It opened with no box round anybody, and the reader counted nobody for sure. The person may still have been told
    /// of somebody, since its words and its count don't always agree.
    /// </summary>
    WithNoBox,

    /// <summary>It opened, and somebody or something the person was told of has no mark on it.</summary>
    WithSomethingUnmarked
}
