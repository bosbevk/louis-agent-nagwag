using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Packs.Watch.People;

/// <summary>How many people of earlier pictures are remembered while the chat runs.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PeopleLimits(int Most)
{
    /// <summary>The limit a program runs with.</summary>
    public static PeopleLimits Default { get; } = new(Most: 20);

    /// <summary>
    /// The bounds of how many. With fewer, one busy evening forgets whoever came first. With more, each request is
    /// longer and one person is easier taken for another.
    /// </summary>
    public static AllowedRange<int> MostRange { get; } = new(5, 50);
}
