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
    public static SKRectI Find(SKRectI box, SKSizeI plate, SKSizeI room, IReadOnlyList<SKRectI> taken)
    {
        var size = new SKSizeI(Math.Min(plate.Width, room.Width), Math.Min(plate.Height, room.Height));
        SKRectI[] beside =
        [
            Place(box.Left, box.Top - size.Height), Place(box.Left, box.Bottom), Place(box.Left, box.Top),
            Place(box.Right - size.Width, box.Top - size.Height), Place(box.Right - size.Width, box.Bottom)
        ];
        // A free place, if there is one, can be slid left and up until it meets the room's edge or another plate, so
        // these are all that need a look.
        var anywhere =
            from left in taken.Select(other => other.Right).Prepend(0)
            from top in taken.Select(other => other.Bottom).Prepend(0)
            let spot = Place(left, top)
            orderby Math.Abs(spot.Left - box.Left) + Math.Abs(spot.Top - box.Top)
            select spot;

        return beside.Concat(anywhere).Where(IsFree).Append(beside[0]).First();

        SKRectI Place(int left, int top) => SKRectI.Create(Math.Clamp(left, 0, room.Width - size.Width),
            Math.Clamp(top, 0, room.Height - size.Height), size.Width, size.Height);

        bool IsFree(SKRectI spot) => !taken.Any(spot.IntersectsWith);
    }
}
