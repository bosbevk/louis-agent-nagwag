namespace Nagwag.Devices.Contract.Camera.Pictures;

/// <summary>
/// A part of what the camera sees, as shares from 0 to 1 of its whole view, never of a part shown larger. It lies
/// wholly inside the view and is never a sliver, or it can't be made.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
/// <seealso href="https://martinfowler.com/bliki/ValueObject.html">Fowler: Value Object</seealso>
public sealed record ViewArea
{
    /// <summary>
    /// The shortest a side may be. A thinner one could round to nothing, which a camera may take as its whole view.
    /// </summary>
    public const double ShortestSide = 0.01;

    /// <summary>
    /// An area from its left and top edges, its width and its height. One that reaches outside the view, has a side
    /// under <see cref="ShortestSide"/>, or holds a number that isn't finite is refused.
    /// </summary>
    public ViewArea(double left, double top, double width, double height)
    {
        Left = Edge(left, nameof(Left));
        Top = Edge(top, nameof(Top));
        Width = Side(left, width, nameof(Width));
        Height = Side(top, height, nameof(Height));
    }

    /// <summary>Where it starts, from 0 at the view's left edge.</summary>
    public double Left { get; }

    /// <summary>Where it starts, from 0 at the view's top edge.</summary>
    public double Top { get; }

    /// <summary>How wide it is.</summary>
    public double Width { get; }

    /// <summary>How high it is.</summary>
    public double Height { get; }

    /// <summary>An edge the area starts from, refused by its name when it isn't inside the view.</summary>
    private static double Edge(double start, string name)
    {
        if (start is >= 0 and <= 1) return start;

        throw new ArgumentOutOfRangeException(name);
    }

    /// <summary>
    /// A side from where it starts, refused by its name when it is too short or reaches past the view.
    /// </summary>
    private static double Side(double start, double side, string name)
    {
        // The sum is what is compared: 1 less 0.9 comes out just under 0.1, which would refuse an area at the edge. A
        // number that isn't one fails either comparison.
        if (side >= ShortestSide && start + side <= 1) return side;

        throw new ArgumentOutOfRangeException(name);
    }
}
