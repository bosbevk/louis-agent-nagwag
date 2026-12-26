namespace Nagwag.Devices.Contract.Camera.Pictures.Settings;

/// <summary>
/// What a picture may be asked for with on one camera: how near its lens may be sent. The camera asks it before
/// anything reaches its hardware.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed record PictureLimits(LensReach Lens)
{
    /// <summary>
    /// The Eye's own limits until the bench measures them: its lens is made to focus from 10 cm, 10 dioptres, to far
    /// away.
    /// </summary>
    public static PictureLimits Provisional { get; } = new(new LensReach(10));

    /// <summary>Whether a picture may be asked for with these settings.</summary>
    public bool Allows(PictureRequest request) => request.Focus switch
    {
        PictureFocus.Held or PictureFocus.Automatic => true,
        PictureFocus.AtDistance at => Lens.Allows(at.LensDioptres),
        _ => throw new ArgumentOutOfRangeException(nameof(request), request, null)
    };
}
