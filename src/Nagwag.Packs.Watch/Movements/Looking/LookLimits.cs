using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Packs.Watch.Movements.Looking;

/// <summary>How many times a model may look by itself in an hour.</summary>
/// <param name="MostAnHour">The most looks in any 60 minutes, each of them paid for.</param>
/// <param name="KeptForNewVisits">
/// How many of those only the start of a new visit may use, so one long visit never leaves the next one unseen.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record LookLimits(int MostAnHour, int KeptForNewVisits)
{
    /// <summary>The limits a program runs with.</summary>
    public static LookLimits Default { get; } = new(MostAnHour: 12, KeptForNewVisits: 3);

    /// <summary>A person may have it look less often, never more.</summary>
    public static AllowedRange<int> MostAnHourRange { get; } = new(1, 12);

    /// <summary>The bounds of what is kept for new visits. With all of them kept a visit is looked at once.</summary>
    public static AllowedRange<int> KeptForNewVisitsRange { get; } = new(0, 12);

    /// <summary>The most looks the hour may hold already for one more of this kind to be taken.</summary>
    public int MostFor(bool newVisit) => newVisit ? MostAnHour : Math.Max(0, MostAnHour - KeptForNewVisits);
}
