using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Arguments;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;

/// <summary>
/// The working numbers of a camera that is kept open: how many pictures a second its program gives, and the usual
/// still's own numbers, so a picture looks the same whichever way it was taken.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed record FeedSettings(StillSettings Still)
{
    /// <summary>
    /// The fewest pictures a second, so an open camera at work is not taken for a quiet one when some come late.
    /// </summary>
    // An open camera is lost after 2 seconds without a picture. At two a second that is four pictures' time, and at one
    // a second a single late picture would come close to it.
    public const int SlowestPace = 2;

    /// <summary>The most pictures a second: more has never been tried, and warms the camera faster.</summary>
    public const int FastestPace = 10;

    /// <summary>
    /// How many pictures the program takes and sends each second, from its first to its last.
    /// </summary>
    // The program can't change its pace while it runs, so the light settles at this same pace too, and every picture
    // sent is one to keep. At ten a second the light had settled by the ninth picture, and the camera's chip got too
    // warm in little over a minute. At two a second nobody has timed the settling yet.
    public int PicturesPerSecond { get; init; } = 2;

    /// <summary>
    /// The name of the first setting an open camera can't take, or none, beside what the still's own limits refuse.
    /// </summary>
    // Its pixels are joined in fours, so a wider picture would only be blown up, and a taller one too.
    public string? FindSettingOutside() => this switch
    {
        { PicturesPerSecond: < SlowestPace or > FastestPace } => nameof(PicturesPerSecond),
        _ when Still.Width > SensorMode.Joined.Width => nameof(StillSettings.Width),
        _ when Still.Height > SensorMode.Joined.Height => nameof(StillSettings.Height),
        _ => null
    };
}
