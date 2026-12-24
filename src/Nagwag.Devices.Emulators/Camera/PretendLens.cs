using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;

namespace Nagwag.Devices.Emulators.Camera;

/// <summary>
/// The lens of a pretend camera, which says of each picture where it stood and what came of its focus. A search finds
/// focus at 50 cm until a test ends it another way, and no picture has a score until a test gives one.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendLens
{
    /// <summary>Where the lens stands while it is held, in dioptres: at 1 metre.</summary>
    public const double HeldAtDioptres = 1;

    private readonly Lock _gate = new();
    private (FocusResult Result, double? LensDioptres) _search = (FocusResult.Found, 2);
    private int? _score;

    /// <summary>
    /// Makes every search for focus from now on end this way, with the lens here, or nowhere the camera can say.
    /// </summary>
    public void EndSearches(FocusResult result, double? lensDioptres)
    {
        lock (_gate)
            _search = (result, lensDioptres);
    }

    /// <summary>Makes every picture from now on carry this focus score, or none.</summary>
    public void SetFocusScore(int? score)
    {
        lock (_gate)
            _score = score;
    }

    /// <summary>What the lens says of a picture asked for with this focus.</summary>
    internal PictureReading Read(PictureFocus focus)
    {
        lock (_gate)
            return focus switch
            {
                PictureFocus.Held => new PictureReading(HeldAtDioptres, FocusResult.Held, _score),
                PictureFocus.Automatic => new PictureReading(_search.LensDioptres, _search.Result, _score),
                PictureFocus.AtDistance at => new PictureReading(at.LensDioptres, FocusResult.Held, _score),
                _ => throw new ArgumentOutOfRangeException(nameof(focus), focus, null)
            };
    }
}
