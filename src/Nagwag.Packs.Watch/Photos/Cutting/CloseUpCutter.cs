using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Opening;

namespace Nagwag.Packs.Watch.Photos.Cutting;

/// <summary>
/// Cuts every close-up the program makes by itself out of the photo as it came, without any strip of ours. A small one
/// is drawn larger, so a model sees each question's close-ups at the same size.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
internal static class CloseUpCutter
{
    /// <summary>The close-up. It is work for the processor, so a caller runs it off its own thread.</summary>
    /// <param name="photo">The photo.</param>
    /// <param name="place">What it is of.</param>
    /// <param name="longest">The longest side of what a model gets, in pixels.</param>
    /// <param name="frame">Gives the place its room, in a photo this wide and high.</param>
    /// <exception cref="PictureRefusedException">The photo can't be opened or cut.</exception>
    public static ReadOnlyMemory<byte> Cut(EyePhoto photo, ViewArea place, int longest,
        Func<PictureBox, int, int, PictureBox> frame)
    {
        var jpeg = photo.Jpeg.ToArray();
        var strip = photo.ToPictureToRead().StripRows;
        var size = PictureSize.TryRead(jpeg) ?? throw new PictureRefusedException(PictureFault.Unreadable);
        var roomy = frame(PictureBox.Of(place, size, strip), size.Width, size.Height - strip);
        var order = new CutOrder(roomy, longest) { Enlarges = true };
        return PictureCutter.Cut(jpeg, strip, order).Jpeg;
    }
}
