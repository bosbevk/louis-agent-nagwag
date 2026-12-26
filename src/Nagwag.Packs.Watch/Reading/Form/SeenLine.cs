namespace Nagwag.Packs.Watch.Reading.Form;

/// <summary>
/// One thing the pictures show, in the model's own words, and the numbers of the pictures that show it, the first being
/// 1. The words are text from outside.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record SeenLine(string What, IReadOnlyList<int> Pictures)
{
    /// <summary>The pictures' numbers alone, for a log say, and nothing the model said.</summary>
    public override string ToString() => $"{nameof(SeenLine)} of {string.Join(", ", Pictures)}";
}
