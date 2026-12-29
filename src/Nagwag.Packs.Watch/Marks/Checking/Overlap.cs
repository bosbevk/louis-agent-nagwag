using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Packs.Watch.Marks.Checking;

/// <summary>How far two places on one photo cover each other.</summary>
internal static class Overlap
{
    /// <summary>The share of what two places cover together that makes them one, when both cover it.</summary>
    private const double SamePlace = 0.8;

    /// <summary>Whether two places nearly cover each other.</summary>
    public static bool AreOne(ViewArea one, ViewArea other)
    {
        var shared = FindShared(one, other);
        var together = AreaOf(one) + AreaOf(other) - shared;
        // Shares of pixels don't come out exact, so a hair under still counts.
        return shared / together >= SamePlace - 1e-9;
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
