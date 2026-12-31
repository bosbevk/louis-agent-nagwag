using LouisAgent.Choices;
using Nagwag.Packs.Watch.Reading.Story;

namespace Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;

/// <summary>An animal, a vehicle or another thing the Looking agent saw in a photo.</summary>
/// <param name="Kind">What it is, by a fixed word.</param>
/// <param name="Name">What the model calls it; empty when it gave no name.</param>
/// <param name="Colour">Its main colour.</param>
/// <param name="Size">How big it is.</param>
/// <param name="Spot">Where across the photo it is.</param>
/// <param name="Box">The place itself; none when it gave none.</param>
/// <param name="Does">What it does or how it stands; empty for nothing.</param>
internal sealed record KeptOther(string Kind, string Name, string Colour, string Size, string Spot, KeptBox? Box,
    string Does)
{
    /// <summary>What is kept of it.</summary>
    public static KeptOther Of(StoryOther other) => new(other.Kind.Wire(), other.Name, other.Colour.Wire(),
        other.Size.Wire(), other.Spot.Wire(), other.Area is { } area ? KeptBox.Of(area) : null, other.Does);

    /// <summary>All the words about it in one text, to look for some in.</summary>
    public string ToWords() => string.Join(' ', Kind, Name, Colour, Size, Does);
}
