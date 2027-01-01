using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Cutting;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Opening;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Hands;

/// <summary>Cuts one person out of a photo, large enough to see what is in their hands.</summary>
internal static class HandsCloseUp
{
    /// <summary>The longest side of the close-up, which somebody small in the photo is drawn up to.</summary>
    public const int LongestSide = 896;

    // The room round the person, by which the question was measured: a share of their width on the left and the right,
    // half as much of their height above and below, and a few pixels more.
    private const double Room = 0.15;
    private const int MorePixels = 10;

    /// <summary>The close-up. It is work for the processor, so a caller runs it off its own thread.</summary>
    /// <exception cref="PictureRefusedException">The photo can't be opened or cut.</exception>
    public static PictureToRead Cut(EyePhoto photo, ViewArea person) =>
        new(CloseUpCutter.Cut(photo, person, LongestSide, GiveRoom), Strip: null, IsPart: true);

    /// <summary>The person with their room, as far as a photo of this size has it.</summary>
    private static PictureBox GiveRoom(PictureBox box, int width, int height)
    {
        var across = (int)((box.Right - box.Left) * Room) + MorePixels;
        var down = (int)((box.Bottom - box.Top) * Room / 2) + MorePixels;
        return new PictureBox(Math.Max(0, box.Left - across), Math.Max(0, box.Top - down),
            Math.Min(width, box.Right + across), Math.Min(height, box.Bottom + down));
    }
}
