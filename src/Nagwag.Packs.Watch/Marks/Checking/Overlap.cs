using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Packs.Watch.Marks.Checking;

/// <summary>How far two places on one photo cover each other.</summary>
internal static class Overlap
{
    /// <summary>The share of what two places cover together that makes them one, when both cover it.</summary>
    private const double SamePlace = 0.8;

    /// <summary>Whether two places nearly cover each other.</summary>
    // Shares of pixels don't come out exact, so a hair under still counts.
    public static bool AreOne(ViewArea one, ViewArea other) => CountShare(one, other) >= SamePlace - 1e-9;

    /// <summary>
    /// Whether two places are round the same one thing, each drawn a little otherwise. A small one inside a large one
    /// isn't: that may be a dog in somebody's arms.
    /// </summary>
    public static bool AreAlike(ViewArea one, ViewArea other) => CountShare(one, other) >= 0.5;

    /// <summary>
    /// Whether what stood in the first place still stands there: the second covers nearly all of it, and isn't so much
    /// larger that somebody came closer.
    /// </summary>
    public static bool StandsOver(ViewArea stood, ViewArea now) =>
        FindShared(stood, now) >= (SamePlace - 1e-9) * AreaOf(stood) && AreAlike(stood, now);

    /// <summary>
    /// How much of what two places cover together both cover, from 0 when they lie apart to 1 for the same place.
    /// </summary>
    public static double CountShare(ViewArea one, ViewArea other)
    {
        var shared = FindShared(one, other);
        return shared / (AreaOf(one) + AreaOf(other) - shared);
    }

    /// <summary>Whether the smaller of the two lies for more than half in the larger.</summary>
    public static bool IsMostlyOver(ViewArea one, ViewArea other) =>
        FindShared(one, other) > Math.Min(AreaOf(one), AreaOf(other)) / 2;

    /// <summary>How much both cover; nothing when they lie apart.</summary>
    private static double FindShared(ViewArea one, ViewArea other)
    {
        var across = Math.Min(one.Left + one.Width, other.Left + other.Width) - Math.Max(one.Left, other.Left);
        var down = Math.Min(one.Top + one.Height, other.Top + other.Height) - Math.Max(one.Top, other.Top);
        return across <= 0 || down <= 0 ? 0 : across * down;
    }

    /// <summary>How much of the photo a place covers.</summary>
    private static double AreaOf(ViewArea place) => place.Width * place.Height;
}
