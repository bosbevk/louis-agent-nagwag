namespace Nagwag.Packs.Watch.Photos.Losing;

/// <summary>How the photos of this chat's watch fared so far.</summary>
/// <param name="Taken">Every photo the Eye took for it, those that were lost counted in.</param>
/// <param name="Lost">Those that aren't on the disk here and never will be.</param>
/// <param name="LastCause">Why the last ones were lost; none while none were.</param>
/// <param name="MayMissMore">Whether others may be lost that nobody can count.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PhotoCount(long Taken, long Lost, LossCause? LastCause, bool MayMissMore)
{
    /// <summary>Those that are kept and that no look was given, since newer ones came meanwhile.</summary>
    public long NotLooked { get; init; }
}
