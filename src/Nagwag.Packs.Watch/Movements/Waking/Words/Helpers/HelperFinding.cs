namespace Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;

/// <summary>What one helper found in a photo. It is what it says and never the answer.</summary>
/// <param name="Who">Which helper.</param>
/// <param name="Words">What it found, in a few words that may partly be a model's.</param>
/// <param name="Sees">Whether it sees anybody.</param>
/// <param name="PhotoAt">When the photo was taken, by which its lines are kept together.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record HelperFinding(HelperName Who, string Words, HelperSight Sees, DateTimeOffset PhotoAt)
{
    /// <summary>How many people it counts, so the same ones aren't shown again; none when it can't tell.</summary>
    public int? People { get; init; }

    /// <summary>Who found it, for a log say, and nothing of what.</summary>
    public override string ToString() => $"{nameof(HelperFinding)}, {Who}";
}
