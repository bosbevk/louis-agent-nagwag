using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Maybe;

/// <summary>
/// How many people a photo holds by the verdict. The chat's lines and the scene both go by it, so they never differ.
/// </summary>
/// <param name="Sure">How many are sure.</param>
/// <param name="Most">The most that anybody counted, the sure ones too.</param>
/// <param name="Others">What a model said of those who aren't sure, as far as it said anything.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record CountedPeople(int Sure, int Most, IReadOnlyList<Sighting> Others)
{
    /// <summary>Nobody, for sure.</summary>
    public static CountedPeople Nobody { get; } = new(0, 0, []);

    /// <summary>Where the person finder has somebody whom no model described.</summary>
    public IReadOnlyList<ViewArea> Undescribed { get; init; } = [];

    /// <summary>The one number for everybody in the photo; none when only the sure ones are known.</summary>
    public int? Seen { get; init; }

    /// <summary>Where the person finder has somebody, described or not.</summary>
    public IReadOnlyList<ViewArea> Places { get; init; } = [];

    /// <summary>About how many there are; none while nobody is sure and somebody may be there.</summary>
    public int? About => Sure == 0 && Most > 0 ? null : Math.Max(Sure, Seen ?? 0);

    /// <summary>Whether one of those who may be there isn't muted, so they are worth a word when new.</summary>
    public bool IsOpen { get; init; }

    /// <summary>How many more there may be than are sure.</summary>
    public int Maybes => Math.Max(0, Most - Sure);
}
