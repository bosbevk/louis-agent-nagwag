using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Spotting.Answers;

/// <summary>
/// The spotter looked, and these are its boxes. No box means none was found, never that nobody is there.
/// </summary>
/// <param name="Number">The number of the photo it looked at.</param>
/// <param name="TakenAt">When that photo was taken, or none.</param>
/// <param name="Boxes">What it found and is sure enough of to draw a box round.</param>
/// <param name="CallsForALook">
/// Whether it saw something worth a closer look that has no box of its own. It says no place, kind or score of it, so
/// nobody can take it for a box.
/// </param>
/// <param name="Care">How much of the photo it was asked to go through.</param>
/// <param name="Looked">The places it went through, each with how small a box it can find there.</param>
public sealed record Spotted(
    long Number,
    DateTimeOffset? TakenAt,
    IReadOnlyList<SpottedBox> Boxes,
    bool CallsForALook,
    SpotterCare Care,
    IReadOnlyList<LookedPlace> Looked)
    : SpotterAnswer(Number, TakenAt)
{
    /// <summary>
    /// Whether what it saw without a box may be a person, each time anew; none when it doesn't say. Unlike
    /// <see cref="CallsForALook"/> it goes on for one that stays still.
    /// </summary>
    public bool? HasFaintPerson { get; init; }

    /// <summary>
    /// The vehicles it found, faint ones too; none when it doesn't look for any. They are no boxes, so nobody counts a
    /// car as somebody, and they only bear out what a model calls one.
    /// </summary>
    public IReadOnlyList<SpottedBox>? Vehicles { get; init; }

    /// <summary>
    /// The things it is fairly sure of, vehicles among them; none when it looks for none. They are no boxes, so none
    /// takes the place of somebody, and none calls for a look.
    /// </summary>
    public IReadOnlyList<SpottedThing> Things { get; init; } = [];

    /// <summary>
    /// The animals it found that are part of the view, such as a tree that looks like one. They are no boxes, so none
    /// counts as somebody or calls for a look.
    /// </summary>
    public IReadOnlyList<SpottedBox> PartOfView { get; init; } = [];

    /// <summary>Those of them that are no vehicle, such as a bag, since a vehicle has a box of its own.</summary>
    public IReadOnlyList<SpottedThing> ListLooseThings() => [.. Things.Where(thing => !thing.Kind.IsVehicle())];

    /// <summary>Whether this look would likely have found somebody who stood here.</summary>
    public bool WouldShow(ViewArea somebody) => Looked.Any(place => place.WouldShow(somebody));
}
