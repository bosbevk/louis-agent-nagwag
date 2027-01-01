using LouisAgent.Choices;
using Nagwag.Packs.Watch.Movements.Recording;

namespace Nagwag.Bench.Cli.Photos.Keeping.Index.Seen.Looks;

/// <summary>How one person looked in the newest of a few photos that were read together.</summary>
/// <param name="Spot">Where across the photo they were.</param>
/// <param name="Hair">Their hair, by its length and shade.</param>
/// <param name="Face">What was on their face, such as glasses.</param>
/// <param name="Age">How old they looked.</param>
internal sealed record KeptLooks(string Spot, string Hair, string Face, string Age)
{
    /// <summary>The looks in an answer about a few photos; none when it isn't one, or tells of nobody.</summary>
    public static IReadOnlyList<KeptLooks>? AllOf(WatchPhotoRead read) =>
        read.Action?.Answer is { Persons: { Count: > 0 } persons }
            ?
            [
                .. persons.Select(one => new KeptLooks(one.Spot.Wire(), one.Details.Hair.Wire(),
                    one.Details.Face.Wire(), one.Details.Age.Wire()))
            ]
            : null;

    /// <summary>All the words about them in one text, to look for some in.</summary>
    public string ToWords() => string.Join(' ', Hair, Face, Age);
}
