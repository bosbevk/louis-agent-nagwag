using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Packs.Watch.Spotting.Boxes;

/// <summary>A thing the spotter saw: what it is, where in the view, and how sure it is from 0 to 1.</summary>
/// <remarks>It is no box, so nobody counts it as somebody, follows it or looks closer for it.</remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record SpottedThing(ThingKind Kind, ViewArea Area, double Score)
{
    /// <summary>How much wider than high a camera's view is, since an area is in shares of each side.</summary>
    private const double ViewShape = 16.0 / 9;

    /// <summary>Whether no more room than somebody's own height lies between them and this thing.</summary>
    public bool IsNear(ViewArea somebody)
    {
        var across = GapBetween(Area.Left, Area.Width, somebody.Left, somebody.Width) * ViewShape;
        var down = GapBetween(Area.Top, Area.Height, somebody.Top, somebody.Height);
        return Math.Sqrt((across * across) + (down * down)) <= somebody.Height;
    }

    /// <summary>How far apart two stretches lie; nothing when they touch or cover each other.</summary>
    private static double GapBetween(double start, double length, double otherStart, double otherLength) =>
        Math.Max(0, Math.Max(start - (otherStart + otherLength), otherStart - (start + length)));
}
