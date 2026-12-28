using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Packs.Watch.Photos.Cutting;

/// <summary>The part of a photo that is cut for a closer look at one place in it.</summary>
internal static class CloserArea
{
    // The least of a photo a cut shows, 276 by 259 pixels of one of 2304 by 1296, since a smaller cut holds too
    // little for a model to judge by. A starting number, not measured.
    private const double LeastWidth = 0.12;
    private const double LeastHeight = 0.20;

    // How much of the place's own size goes on each of its sides. Places are approximate, so there is always some.
    private const double Room = 0.5;
    private const double LittleRoom = 0.1;

    /// <summary>The place with its room round it, never less than the least and always inside the photo.</summary>
    public static ViewArea GrowAround(ViewArea place, Closeness how)
    {
        var room = how is Closeness.Close ? LittleRoom : Room;
        var (left, width) = GrowSide(place.Left, place.Width, room, LeastWidth);
        var (top, height) = GrowSide(place.Top, place.Height, room, LeastHeight);
        return new ViewArea(left, top, width, height);
    }

    /// <summary>One side grown around its middle and moved inside at an edge.</summary>
    private static (double Start, double Length) GrowSide(double start, double length, double room, double least)
    {
        var grown = Math.Min(Math.Max(length * (1 + 2 * room), least), 1);
        var from = Math.Clamp(start + (length - grown) / 2, 0, 1 - grown);
        // A share and what is left beside it may add up to a hair over 1.
        return (from, Math.Min(grown, 1 - from));
    }
}
