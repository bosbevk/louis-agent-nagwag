using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Packs.Watch.Spotting.Stills.Fixed;

/// <summary>When an animal that stays at one place is part of the view.</summary>
/// <param name="StaysFor">How long it has to be found at that place.</param>
/// <param name="Photos">On how many photos it has to be found there.</param>
/// <param name="Overlap">The share two boxes have in common when they are at one place.</param>
/// <param name="ForgottenAfter">How long after it was last found there the place is forgotten.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record FixedAnimalLimits(TimeSpan StaysFor, int Photos, double Overlap, TimeSpan ForgottenAfter)
{
    /// <summary>What a program runs with when nobody set anything.</summary>
    public static FixedAnimalLimits Default { get; } =
        new(TimeSpan.FromMinutes(1), Photos: 3, Overlap: 0.4, TimeSpan.FromMinutes(10));

    /// <summary>What <see cref="StaysFor"/> may be. Sooner would leave out one that only stands a while.</summary>
    public static AllowedRange<TimeSpan> StaysForRange { get; } =
        new(TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(10));

    /// <summary>What <see cref="Photos"/> may be.</summary>
    public static AllowedRange<int> PhotosRange { get; } = new(3, 20);

    /// <summary>What <see cref="Overlap"/> may be. Less would take in an animal beside the place.</summary>
    public static AllowedRange<double> OverlapRange { get; } = new(0.3, 0.9);

    /// <summary>What <see cref="ForgottenAfter"/> may be.</summary>
    public static AllowedRange<TimeSpan> ForgottenAfterRange { get; } =
        new(TimeSpan.FromMinutes(1), TimeSpan.FromHours(1));
}
