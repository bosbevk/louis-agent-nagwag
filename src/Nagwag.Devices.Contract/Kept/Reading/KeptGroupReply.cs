namespace Nagwag.Devices.Contract.Kept.Reading;

/// <summary>
/// What a program is told by one read of a watch's photos. The photos themselves come beside it, one for each line of
/// facts and in the same order.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record KeptGroupReply
{
    /// <summary>One read's answer. A place in either list that holds nothing is refused.</summary>
    public KeptGroupReply(StartName start, IReadOnlyList<KeptFacts> pictures, IReadOnlyList<KeptGap> gaps,
        KeptNumber? readUpTo, KeptNumber? firstHeld)
    {
        // A reader of JSON lets an empty place in a list through, so it is looked for here.
        if (pictures.Any(one => one is null)) throw new ArgumentException(null, nameof(pictures));
        if (gaps.Any(one => one is null)) throw new ArgumentException(null, nameof(gaps));

        Start = start;
        Pictures = pictures;
        Gaps = gaps;
        ReadUpTo = readUpTo;
        FirstHeld = firstHeld;
    }

    /// <summary>
    /// The start these numbers are of. Another one than the program last saw means that the Eye was started again.
    /// </summary>
    public StartName Start { get; }

    /// <summary>What is known of each photo, in the order they were taken.</summary>
    public IReadOnlyList<KeptFacts> Pictures { get; }

    /// <summary>The numbers without a photo, in the same order, each run with its reason.</summary>
    public IReadOnlyList<KeptGap> Gaps { get; }

    /// <summary>The last number this read covers, to ask after next time; none when nothing was taken yet.</summary>
    public KeptNumber? ReadUpTo { get; }

    /// <summary>The oldest photo the Eye still holds, or none when it holds none.</summary>
    public KeptNumber? FirstHeld { get; }
}
