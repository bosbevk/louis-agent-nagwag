namespace Nagwag.Packs.Watch.Marks.Checking;

/// <summary>How large a picture a model sees whole. A larger one is made smaller by it before it looks.</summary>
/// <param name="LongestSide">The most pixels a side may have.</param>
/// <param name="MostTokens">The most picture tokens it may cost.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record SeenLimits(int LongestSide, int MostTokens)
{
    /// <summary>Those of a model, as a person's settings say them.</summary>
    public static SeenLimits Of(int longestSide, int mostTokens) => new(longestSide, mostTokens);
}
