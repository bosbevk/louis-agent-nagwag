using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Opening;

namespace Nagwag.Packs.Watch.Photos.Cutting;

/// <summary>
/// Cuts one place out of a photo, with its room round it, and lighter when the place itself is dark. The cut is kept
/// nowhere, so whoever wants it again makes it again from the photo.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public static class PlaceCutter
{
    /// <summary>
    /// The place cut from the photo as it came, above any strip of ours. It is work for the processor, so a caller
    /// runs it off its own thread.
    /// </summary>
    /// <exception cref="PictureRefusedException">The photo can't be opened or cut.</exception>
    public static PictureCut Cut(EyePhoto photo, ViewArea place, Closeness closeness) =>
        Cut(photo, place, closeness, PictureCutter.Cut);

    /// <summary>The same, made by the cutter that is handed in.</summary>
    internal static PictureCut Cut(EyePhoto photo, ViewArea place, Closeness closeness,
        Func<byte[], int, CutOrder, PictureCut> cutter)
    {
        var jpeg = photo.Jpeg.ToArray();
        var strip = photo.ToPictureToRead().StripRows;
        var size = PictureSize.TryRead(jpeg) ?? throw new PictureRefusedException(PictureFault.Unreadable);
        var box = PictureBox.Of(CloserArea.GrowAround(place, closeness), size, strip);
        // The cutter measures the light on the place itself, without its room, and lifts only a dark one.
        var order = new CutOrder(box, OpeningLimits.MaxLongSide, PictureBox.Of(place, size, strip));
        return cutter(jpeg, strip, order);
    }
}
