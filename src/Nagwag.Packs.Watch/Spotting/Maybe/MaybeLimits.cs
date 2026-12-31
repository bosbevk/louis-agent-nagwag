using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Packs.Watch.Spotting.Maybe;

/// <summary>How long somebody who may be there is looked at, and how often the person hears of them.</summary>
/// <param name="SettledAfter">How long it has to stand still, with nobody seen in it, before it is muted.</param>
/// <param name="RecheckEvery">How often a muted one gets a few photos again.</param>
/// <param name="ToldAgainAfter">How long after it was told one that is still there is told again.</param>
/// <param name="LinesEvery">The least time between two lines about any of them.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record MaybeLimits(TimeSpan SettledAfter, TimeSpan RecheckEvery, TimeSpan ToldAgainAfter,
    TimeSpan LinesEvery)
{
    /// <summary>How many answers in a row have to see nobody in it before it is muted.</summary>
    internal const int AnswersToSettle = 3;

    /// <summary>How many looks it still gets once the sensors are quiet.</summary>
    internal const int LooksAfterQuiet = 3;

    /// <summary>What a program runs with when nobody set anything.</summary>
    public static MaybeLimits Default { get; } = new(TimeSpan.FromSeconds(12), TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(1));

    /// <summary>What <see cref="SettledAfter"/> may be. Sooner would mute somebody who stands still.</summary>
    public static AllowedRange<TimeSpan> SettledAfterRange { get; } =
        new(TimeSpan.FromSeconds(12), TimeSpan.FromMinutes(1));

    /// <summary>What <see cref="RecheckEvery"/> may be.</summary>
    public static AllowedRange<TimeSpan> RecheckEveryRange { get; } =
        new(TimeSpan.FromSeconds(15), TimeSpan.FromMinutes(1));

    /// <summary>What <see cref="ToldAgainAfter"/> may be.</summary>
    public static AllowedRange<TimeSpan> ToldAgainAfterRange { get; } =
        new(TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(10));

    /// <summary>What <see cref="LinesEvery"/> may be.</summary>
    public static AllowedRange<TimeSpan> LinesEveryRange { get; } =
        new(TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(1));
}
