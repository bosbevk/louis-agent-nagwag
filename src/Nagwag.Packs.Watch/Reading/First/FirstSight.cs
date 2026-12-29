namespace Nagwag.Packs.Watch.Reading.First;

/// <summary>What a small copy of a photo shows at first sight.</summary>
/// <param name="Count">How many people; none of them is never told from it.</param>
/// <param name="Who">What the one it places is.</param>
/// <param name="Where">Where in the picture they are.</param>
/// <param name="Sure">Whether the model is sure, or guesses.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record FirstSight(int Count, FirstWho Who, FirstPlace Where, bool Sure);
