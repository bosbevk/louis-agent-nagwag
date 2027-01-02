using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Packs.Watch.Movements.Recording.Finds;

/// <summary>What the program that finds people and animals made of one photo, for whoever keeps it.</summary>
/// <param name="Boxes">Whoever it is sure enough of to draw a box round.</param>
/// <param name="Vehicles">The vehicles it saw, faint ones too; none when it doesn't look for any.</param>
/// <param name="Things">The other things it is fairly sure of, such as a bag; none when nobody says.</param>
public sealed record FoundInPhoto(
    IReadOnlyList<PhotoFind> Boxes,
    IReadOnlyList<PhotoFind>? Vehicles = null,
    IReadOnlyList<PhotoFind>? Things = null)
{
    /// <summary>
    /// Whether it saw something too faint for a box that may be a person; none when it doesn't say.
    /// </summary>
    public bool? HasFaintPerson { get; init; }

    /// <summary>How many places it went through, the whole view among them; none when nobody says.</summary>
    public int? PlacesLooked { get; init; }

    /// <summary>What is kept of this answer.</summary>
    public static FoundInPhoto Of(Spotted spotted) => new(
        [.. spotted.Boxes.Select(PhotoFind.Of)],
        spotted.Vehicles is { } vehicles ? [.. vehicles.Select(PhotoFind.Of)] : null,
        [.. spotted.ListLooseThings().Select(PhotoFind.Of)])
    {
        HasFaintPerson = spotted.HasFaintPerson,
        PlacesLooked = spotted.Looked.Count
    };
}
