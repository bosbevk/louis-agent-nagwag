namespace Nagwag.Devices.Contract.Camera.Pictures;

/// <summary>
/// Where one picture is asked to be sharp: the lens held where it always is, the camera finding focus by itself, or
/// the lens sent to a distance.
/// </summary>
/// <remarks>
/// A closed set of cases: an abstract record no one outside can extend, with its three cases sealed inside it, so a
/// search that is also given a distance can't be written down.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public abstract record PictureFocus
{
    /// <summary>Only the three cases below are ways to focus.</summary>
    private PictureFocus()
    {
    }

    /// <summary>The lens stays where the camera always holds it.</summary>
    public sealed record Held : PictureFocus;

    /// <summary>The camera looks for focus by itself, within this range and at this speed.</summary>
    public sealed record Automatic(FocusRange Range, FocusSpeed Speed) : PictureFocus
    {
        /// <summary>The part of the view to focus on; none leaves it to the camera.</summary>
        public ViewArea? Window { get; init; }

        /// <summary>
        /// Whether the search has to fit in the time of an ordinary picture, so this one is never later or warmer than
        /// one with the lens held, and may more often find nothing.
        /// </summary>
        public bool KeepsTheUsualTime { get; init; }
    }

    /// <summary>
    /// The lens goes to this distance in dioptres, one divided by the metres, so 0 is far away and 10 is 10 cm.
    /// </summary>
    public sealed record AtDistance(double LensDioptres) : PictureFocus;
}
