using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Packs.Watch.Movements.Recording.Finds;

/// <summary>What the program that finds people and animals made of one photo, for whoever keeps it.</summary>
/// <param name="Boxes">Whoever it is sure enough of to draw a box round.</param>
/// <param name="Vehicles">The vehicles it saw, faint ones too; none when it doesn't look for any.</param>
public sealed record FoundInPhoto(IReadOnlyList<PhotoFind> Boxes, IReadOnlyList<PhotoFind>? Vehicles = null)
{
    /// <summary>What is kept of this answer.</summary>
    public static FoundInPhoto Of(Spotted spotted) => new(
        [.. spotted.Boxes.Select(PhotoFind.Of)],
        spotted.Vehicles is { } vehicles ? [.. vehicles.Select(PhotoFind.Of)] : null);
}
