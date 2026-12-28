namespace Nagwag.Packs.Watch.Movements.Looking;

/// <summary>How many photos a model may look at by itself in an hour.</summary>
/// <param name="MostAnHour">The most looks in any 60 minutes, each of them paid for.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record LookLimits(int MostAnHour)
{
    /// <summary>The limits a program runs with.</summary>
    public static LookLimits Default { get; } = new(MostAnHour: 12);
}
