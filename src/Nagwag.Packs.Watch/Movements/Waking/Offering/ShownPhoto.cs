namespace Nagwag.Packs.Watch.Movements.Waking.Offering;

/// <summary>What became of an offered photo the person asked to see.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum ShownPhoto
{
    /// <summary>It didn't open.</summary>
    NotShown,

    /// <summary>It opened.</summary>
    Shown,

    /// <summary>It opened, and shows people that nobody could point at.</summary>
    WithNobodyMarked,

    /// <summary>It opened, and somebody or something the person was told of has no mark on it.</summary>
    WithSomethingUnmarked
}
