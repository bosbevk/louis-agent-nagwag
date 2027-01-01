using LouisAgent.Choices;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;

/// <summary>One thing that was found in a photo before a model read it.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Sure">How sure that is, from 0 to 1.</param>
/// <param name="Box">Where it is.</param>
internal sealed record KeptFind(string Kind, double Sure, KeptBox Box)
{
    /// <summary>Every word the index has for an animal: its own name, or only that it is one.</summary>
    private static readonly string[] Animals =
        [SpottedKind.Animal.Wire(), .. Enum.GetValues<AnimalKind>().Select(kind => kind.Wire())];

    /// <summary>Whether this is an animal. Whoever else has a box among the finds may be a person.</summary>
    public bool IsAnimal() => Animals.Contains(Kind);

    /// <summary>What is kept of this find.</summary>
    public static KeptFind Of(PhotoFind find) => new(find.Kind, Math.Round(find.Sure, 2), KeptBox.Of(find.Area));

    /// <summary>What is kept of all of these; none where nothing looked for them.</summary>
    public static IReadOnlyList<KeptFind>? AllOf(IReadOnlyList<PhotoFind>? finds) =>
        finds is null ? null : [.. finds.Select(Of)];
}
