using Nagwag.Devices.Contract.Ranges;
using Nagwag.Packs.Watch.Spotting.Maybe;
using Nagwag.Packs.Watch.Spotting.Stills.Fixed;
using Nagwag.Packs.Watch.Spotting.Tracks;

namespace Nagwag.Packs.Watch.Spotting;

/// <summary>How long the watch waits for what the spotter finds, and how much of it goes to a model.</summary>
/// <param name="LookWaits">How long a look waits for its photo's finds before it goes on without them.</param>
/// <param name="CloseUps">The most close-ups that go along with one question.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record SpotLimits(TimeSpan LookWaits, int CloseUps)
{
    /// <summary>How long a packet's reader waits for the finds of its last still.</summary>
    internal static readonly TimeSpan PacketWaits = TimeSpan.FromSeconds(0.5);

    /// <summary>How long what was found on a still says who is there now.</summary>
    internal static readonly TimeSpan FreshFor = TimeSpan.FromSeconds(3);

    /// <summary>How somebody is followed from still to still.</summary>
    public TrackLimits Tracks { get; init; } = new();

    /// <summary>What becomes of somebody only one of the two sees.</summary>
    public MaybeLimits Maybe { get; init; } = MaybeLimits.Default;

    /// <summary>When an animal that stays at one place is part of the view.</summary>
    public FixedAnimalLimits FixedAnimals { get; init; } = FixedAnimalLimits.Default;

    /// <summary>What a program runs with when nobody set anything.</summary>
    public static SpotLimits Default { get; } = new(TimeSpan.FromSeconds(1), CloseUps: 2);

    /// <summary>What <see cref="LookWaits"/> may be. Longer would keep the person waiting for the look.</summary>
    public static AllowedRange<TimeSpan> LookWaitsRange { get; } = new(TimeSpan.Zero, TimeSpan.FromSeconds(2));

    /// <summary>What <see cref="CloseUps"/> may be.</summary>
    public static AllowedRange<int> CloseUpsRange { get; } = new(1, 4);
}
