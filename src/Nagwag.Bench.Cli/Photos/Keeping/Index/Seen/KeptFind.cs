using Nagwag.Packs.Watch.Movements.Recording.Finds;

namespace Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;

/// <summary>One thing that was found in a photo before a model read it.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Sure">How sure that is, from 0 to 1.</param>
/// <param name="Box">Where it is.</param>
internal sealed record KeptFind(string Kind, double Sure, KeptBox Box)
{
    /// <summary>What is kept of this find.</summary>
    public static KeptFind Of(PhotoFind find) => new(find.Kind, Math.Round(find.Sure, 2), KeptBox.Of(find.Area));

    /// <summary>What is kept of all of these; none where nothing looked for them.</summary>
    public static IReadOnlyList<KeptFind>? AllOf(IReadOnlyList<PhotoFind>? finds) =>
        finds is null ? null : [.. finds.Select(Of)];
}
