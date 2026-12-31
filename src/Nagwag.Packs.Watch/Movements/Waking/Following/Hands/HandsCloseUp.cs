using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Photos;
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
    public static PictureToRead Cut(EyePhoto photo, ViewArea person)
    {
        var jpeg = photo.Jpeg.ToArray();
        var strip = photo.ToPictureToRead().StripRows;
        var size = PictureSize.TryRead(jpeg) ?? throw new PictureRefusedException(PictureFault.Unreadable);
        var box = PictureBox.Of(person, size, strip);
        var across = (int)((box.Right - box.Left) * Room) + MorePixels;
        var down = (int)((box.Bottom - box.Top) * Room / 2) + MorePixels;
        var roomy = new PictureBox(Math.Max(0, box.Left - across), Math.Max(0, box.Top - down),
            Math.Min(size.Width, box.Right + across), Math.Min(size.Height - strip, box.Bottom + down));
        var order = new CutOrder(roomy, LongestSide) { Enlarges = true };
        return new PictureToRead(PictureCutter.Cut(jpeg, strip, order).Jpeg, Strip: null, IsPart: true);
    }
}
