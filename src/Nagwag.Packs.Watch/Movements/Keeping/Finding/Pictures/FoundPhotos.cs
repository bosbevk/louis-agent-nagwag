namespace Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;

/// <summary>What looking for kept photos gives.</summary>
/// <param name="How">How that went.</param>
/// <param name="Photos">The photos to open, the oldest first, or the nearest to the one time asked for.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record FoundPhotos(EventLookUp How, IReadOnlyList<FoundPhoto> Photos)
{
    /// <summary>How many more fit and aren't among them.</summary>
    public int More { get; init; }

    /// <summary>How many moments none of them shows, though a photo of it fits.</summary>
    public int MoreMoments { get; init; }

    /// <summary>The garments on them that were asked for by another name, such as the dress for a top.</summary>
    public IReadOnlyList<string> OtherNames { get; init; } = [];

    /// <summary>How many photos of that time were never read in full, so nobody can tell whether they fit.</summary>
    public int NotRead { get; init; }

    /// <summary>The fewest photos of that time that were lost; none when no loss was noted.</summary>
    public int? Lost { get; init; }

    /// <summary>How many events and photos couldn't be read now.</summary>
    public int Unreadable { get; init; }
}
