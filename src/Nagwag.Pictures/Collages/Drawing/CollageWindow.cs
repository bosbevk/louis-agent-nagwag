using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Opening;

namespace Nagwag.Pictures.Collages.Drawing;

/// <summary>The one square of the photos that every cell of a collage shows.</summary>
internal static class CollageWindow
{
    /// <summary>
    /// A square round all these boxes with room on every side, wholly inside the photo. When that is larger than the
    /// photo is high, the room is what goes, and the square is as large as the photo allows. None when even that square
    /// can't hold the boxes, or the photo is lower than the smallest square; a cell then shows its photo whole.
    /// </summary>
    /// <param name="photo">The size of a photo without its strip.</param>
    /// <param name="boxes">Where people and animals are, on all the photos together.</param>
    public static PictureBox? Of(PictureSize photo, IReadOnlyList<ViewArea> boxes)
    {
        if (boxes.Count == 0)
            return null;

        var places = boxes.Select(box => PictureBox.Of(box, photo, stripHeight: 0)).ToList();
        int left = places.Min(place => place.Left), right = places.Max(place => place.Right);
        int top = places.Min(place => place.Top), bottom = places.Max(place => place.Bottom);
        var held = Math.Max(right - left, bottom - top);
        var largest = Math.Min(photo.Width, photo.Height);
        if (held > largest || largest < CollageSizes.SmallestSquare)
            return null;

        var wanted = Math.Max(CollageSizes.SmallestSquare, (1 + (2 * CollageSizes.Room)) * held);
        var side = Math.Min((int)Math.Ceiling(wanted), largest);
        var across = Start(left, right, side, photo.Width);
        var down = Start(top, bottom, side, photo.Height);
        return new PictureBox(across, down, across + side, down + side);
    }

    /// <summary>Where a side this long starts: round the middle of what it holds, slid back into the photo.</summary>
    private static int Start(int from, int to, int side, int room) =>
        Math.Clamp((from + to - side) / 2, 0, room - side);
}
