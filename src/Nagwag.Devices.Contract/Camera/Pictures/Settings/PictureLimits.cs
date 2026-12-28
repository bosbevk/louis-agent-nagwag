namespace Nagwag.Devices.Contract.Camera.Pictures.Settings;

/// <summary>
/// What a picture may be asked for with on one camera: how near its lens may be sent, how small a part and how wide a
/// picture, and how much lighter and sharper. The camera asks it before anything reaches its hardware.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed record PictureLimits(LensReach Lens)
{
    /// <summary>The shortest a side of the part shown may be, as a share of the whole view.</summary>
    public const double SmallestPartSide = 0.08;

    /// <summary>
    /// Each side of a picture is so many whole blocks of this many pixels, the blocks a JPEG is made of. The Eye's
    /// still utility refuses an odd side.
    /// </summary>
    // A strip can be joined under a JPEG without opening it only where its last row and column of blocks are whole.
    public const int BlockSide = 16;

    /// <summary>
    /// The narrowest a picture may be asked for, about the smallest part's own pixels. A tall part that nobody asked a
    /// width for may come narrower.
    /// </summary>
    public const int NarrowestPicture = 368;

    /// <summary>The widest a picture may come, a part's and the whole view's.</summary>
    // The sensor's full 4608 waits for a trial of the Pi's memory on the real Eye.
    public const int WidestPicture = 2304;

    /// <summary>
    /// The highest a picture may come, the whole view's height at its widest, so a tall part is no heavier than that.
    /// </summary>
    public const int HighestPicture = 1296;

    /// <summary>
    /// The lowest a picture may come. A narrow one needs no such limit, since the narrowest a part ever comes is 192
    /// pixels.
    /// </summary>
    // The Pi's image chip makes no side shorter than this, and raises one without a word, which would stretch the
    // picture.
    public const int LowestPicture = 64;

    /// <summary>The darkest a picture may be asked for, in exposure steps.</summary>
    public const double LeastEv = -3;

    /// <summary>The lightest a picture may be asked for, in exposure steps.</summary>
    public const double MostEv = 3;

    /// <summary>The least sharpening, which is none.</summary>
    public const double LeastSharpness = 0;

    /// <summary>The most sharpening, where 1 is usual.</summary>
    public const double MostSharpness = 4;

    /// <summary>
    /// The Eye's own limits until the bench measures them: its lens is made to focus from 10 cm, 10 dioptres, to far
    /// away.
    /// </summary>
    public static PictureLimits Provisional { get; } = new(new LensReach(10));

    /// <summary>Whether a picture may be asked for with these settings.</summary>
    public bool Allows(PictureRequest request) =>
        AllowsFocus(request.Focus)
        && AllowsFraming(request.Framing)
        && IsWithin(request.Light.Ev, LeastEv, MostEv)
        && IsWithin(request.Finish.Sharpness, LeastSharpness, MostSharpness);

    /// <summary>Whether the lens may go where this focus sends it.</summary>
    private bool AllowsFocus(PictureFocus focus) => focus switch
    {
        PictureFocus.Held or PictureFocus.Automatic => true,
        PictureFocus.AtDistance at => Lens.Allows(at.LensDioptres),
        _ => throw new ArgumentOutOfRangeException(nameof(focus), focus, null)
    };

    /// <summary>
    /// Whether the part is large enough, a width named is in whole blocks, and the picture is neither too narrow, too
    /// wide, too low nor too high. That the part lies inside the view is <see cref="ViewArea"/>'s own to hold.
    /// </summary>
    private static bool AllowsFraming(PictureFraming framing)
    {
        if (framing.Area is { } area && Math.Min(area.Width, area.Height) < SmallestPartSide) return false;
        if (framing.Width is { } width && !IsWithin(width, NarrowestPicture, WidestPicture)) return false;
        if (framing.Width % BlockSide is not (null or 0)) return false;

        return framing.WorkOutSize().Height is >= LowestPicture and <= HighestPicture;
    }

    /// <summary>Whether a number lies between two, both allowed. One that isn't a number never does.</summary>
    private static bool IsWithin(double value, double least, double most) => value >= least && value <= most;
}
