using LouisAgent.Choices;
using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Packs.Watch.Spotting.Boxes;

/// <summary>One box the spotter drew: what it is round, where in the view, and how sure it is from 0 to 1.</summary>
public sealed record SpottedBox(SpottedKind Kind, ViewArea Area, double Score)
{
    /// <summary>Which animal it looks like; none for a person, or when the spotter doesn't say.</summary>
    public AnimalKind? Animal { get; init; }

    /// <summary>Whether the spotter gave the same animal two names, of which this is the surer one.</summary>
    public bool IsUnsure { get; init; }

    /// <summary>Whether this person lies inside an animal's box, so it may be that animal.</summary>
    public bool MayBeAnimal { get; init; }

    /// <summary>What the spotter calls it, such as "car"; blank when it says no more than the kind.</summary>
    public string Name { get; init; } = "";

    /// <summary>The short name it has on a photo: the spotter's, or the animal it is sure of; else blank.</summary>
    public string TellShortName() => this switch
    {
        { Name.Length: > 0 } => Name,
        { Animal: { } animal, IsUnsure: false } => animal.Wire(),
        _ => ""
    };

    /// <summary>
    /// Makes a box of the four edges a model gives, in shares of the view: cut back to the view, and widened when a
    /// side is thinner than a view's area may be. Edges that say no box in the view are refused.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A number isn't finite, the edges are in the wrong order, the box has no part in the view, or the score isn't
    /// from 0 to 1.
    /// </exception>
    public static SpottedBox FromEdges(SpottedKind kind, double left, double top, double right, double bottom,
        double score)
    {
        var area = PlaceOf(left, top, right, bottom);
        if (score is not (>= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(score));

        return new SpottedBox(kind, area, score);
    }

    /// <summary>The part of the view within these four edges, cut back and widened as a box of them is.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The edges say no place in the view.</exception>
    public static ViewArea PlaceOf(double left, double top, double right, double bottom)
    {
        var across = SideInView(Finite(left, nameof(left)), Finite(right, nameof(right)), nameof(right));
        var down = SideInView(Finite(top, nameof(top)), Finite(bottom, nameof(bottom)), nameof(bottom));
        return new ViewArea(across.Start, down.Start, across.Length, down.Length);
    }

    /// <summary>Whether a box with these edges has any part in the view, its very border counted.</summary>
    public static bool ReachesTheView(double left, double top, double right, double bottom) =>
        ReachesIt(left, right) && ReachesIt(top, bottom);

    /// <summary>Whether one side of a box has any part in the view.</summary>
    private static bool ReachesIt(double near, double far) => far >= 0 && near <= 1;

    /// <summary>An edge that is a number we can reckon with, or a refusal by its name.</summary>
    private static double Finite(double edge, string name) =>
        double.IsFinite(edge) ? edge : throw new ArgumentOutOfRangeException(name);

    /// <summary>One side of the box as far as it is in the view: where it starts and how long it is.</summary>
    private static (double Start, double Length) SideInView(double near, double far, string farName)
    {
        if (far < near || !ReachesIt(near, far))
            throw new ArgumentOutOfRangeException(farName);

        var start = Math.Clamp(near, 0, 1);
        var length = Math.Clamp(far, 0, 1) - start;
        if (length >= ViewArea.ShortestSide)
            return (start, length);

        // A thin box is somebody far away, so it grows round its middle and then moves inside the view.
        var grown = start + (length / 2) - (ViewArea.ShortestSide / 2);
        return (Math.Clamp(grown, 0, 1 - ViewArea.ShortestSide), ViewArea.ShortestSide);
    }
}
