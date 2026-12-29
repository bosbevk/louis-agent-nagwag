using SkiaSharp;

namespace Nagwag.Pictures.Marking;

/// <summary>Where a label's plate goes.</summary>
internal static class PlateSpot
{
    /// <summary>
    /// A place for a plate of this size: by its box when a place there is free, else the free place nearest to the
    /// box. It never reaches outside the room, and lies over another plate only when nothing is free.
    /// </summary>
    /// <param name="box">The box the plate belongs to.</param>
    /// <param name="plate">The plate's size.</param>
    /// <param name="room">The size of the picture without its strip.</param>
    /// <param name="taken">The plates already there.</param>
    /// <param name="keepOff">
    /// What else to stay off, the best wish first. Each is given up for the next only when it leaves no free place.
    /// </param>
    public static SKRectI Find(SKRectI box, SKSizeI plate, SKSizeI room, IReadOnlyList<SKRectI> taken,
        params IReadOnlyList<SKRectI>[] keepOff)
    {
        var size = Fit(plate, room);
        return keepOff.Append([]).Select(others => FindFree(box, size, room, [.. taken, .. others]))
            .FirstOrDefault(spot => spot is not null) ?? Clamp(box.Left, box.Top - size.Height, size, room);
    }

    /// <summary>
    /// A place that touches the box from outside, above it, at a side or below it; none when there is none that is
    /// free.
    /// </summary>
    public static SKRectI? FindBeside(SKRectI box, SKSizeI plate, SKSizeI room, IReadOnlyList<SKRectI> taken)
    {
        SKRectI[] beside =
        [
            SKRectI.Create(box.Left, box.Top - plate.Height, plate.Width, plate.Height),
            SKRectI.Create(box.Right - plate.Width, box.Top - plate.Height, plate.Width, plate.Height),
            SKRectI.Create(box.Right, box.Top, plate.Width, plate.Height),
            SKRectI.Create(box.Left - plate.Width, box.Top, plate.Width, plate.Height),
            SKRectI.Create(box.Left, box.Bottom, plate.Width, plate.Height),
            SKRectI.Create(box.Right - plate.Width, box.Bottom, plate.Width, plate.Height)
        ];
        return beside.Cast<SKRectI?>()
            .FirstOrDefault(spot => SKRectI.Create(room).Contains(spot!.Value) &&
                                    !taken.Any(spot.Value.IntersectsWith));
    }

    /// <summary>A place that is off all of these; none when there is none.</summary>
    private static SKRectI? FindFree(SKRectI box, SKSizeI size, SKSizeI room, IReadOnlyList<SKRectI> taken)
    {
        SKRectI[] beside =
        [
            Place(box.Left, box.Top - size.Height), Place(box.Left, box.Bottom), Place(box.Left, box.Top),
            Place(box.Right - size.Width, box.Top - size.Height), Place(box.Right - size.Width, box.Bottom)
        ];
        // A free place, if there is one, can be slid left and up until it meets the room's edge or something taken, so
        // these are all that need a look.
        var anywhere =
            from left in taken.Select(other => other.Right).Prepend(0)
            from top in taken.Select(other => other.Bottom).Prepend(0)
            let spot = Place(left, top)
            orderby Math.Abs(spot.Left - box.Left) + Math.Abs(spot.Top - box.Top)
            select spot;

        return beside.Concat(anywhere).Cast<SKRectI?>()
            .FirstOrDefault(spot => !taken.Any(spot!.Value.IntersectsWith));

        SKRectI Place(int left, int top) => Clamp(left, top, size, room);
    }

    /// <summary>This size, no larger than the room.</summary>
    private static SKSizeI Fit(SKSizeI plate, SKSizeI room) =>
        new(Math.Min(plate.Width, room.Width), Math.Min(plate.Height, room.Height));

    /// <summary>A place as near to this corner as the room allows.</summary>
    private static SKRectI Clamp(int left, int top, SKSizeI size, SKSizeI room) =>
        SKRectI.Create(Math.Clamp(left, 0, room.Width - size.Width), Math.Clamp(top, 0, room.Height - size.Height),
            size.Width, size.Height);
}
