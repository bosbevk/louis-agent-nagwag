using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Arguments;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;

/// <summary>
/// The working numbers of one still: its size and quality, the most it may weigh, how long a capture may take warm
/// and cold, how long the light settles first, where the lens is held, and the two times of a still that looks for
/// focus, with how the camera sits beside them. Each number may be tuned only inside the camera's
/// <see cref="RpicamLimits"/>, and is provisional until the bench measures it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed record StillSettings
{
    /// <summary>The still's width in pixels: a native mode of the sensor, which reaches the model unresized.</summary>
    public int Width { get; init; } = 2304;

    /// <summary>The still's height in pixels.</summary>
    public int Height { get; init; } = 1296;

    /// <summary>The JPEG's quality, from 1 to 100; the utility's own default.</summary>
    public int Quality { get; init; } = 93;

    /// <summary>The most a still may weigh before the capture is killed as oversized.</summary>
    public int JpegCapBytes { get; init; } = 3 * 1024 * 1024;

    /// <summary>How long a capture may take once the camera has given a good still.</summary>
    public TimeSpan WarmTimeout { get; init; } = TimeSpan.FromSeconds(7);

    /// <summary>
    /// How long a capture may take until the camera's first good still, which pays for loading the camera's stack.
    /// </summary>
    public TimeSpan ColdTimeout { get; init; } = TimeSpan.FromSeconds(7);

    /// <summary>How long the exposure settles before the still is taken, in whole milliseconds.</summary>
    public TimeSpan Settle { get; init; } = TimeSpan.FromMilliseconds(1000);

    /// <summary>
    /// Where the lens is held, in dioptres, 3 metres unless set; none holds it at the lens's own hyperfocal position.
    /// </summary>
    public double? LensDioptres { get; init; } = 0.33;

    /// <summary>
    /// How long the camera may look for focus before a still that asks for it, in whole milliseconds. The still is
    /// taken when it ends, found or not.
    /// </summary>
    public TimeSpan FocusSettle { get; init; } = TimeSpan.FromSeconds(3);

    /// <summary>How long a capture that looks for focus may take, in place of the warm or the cold time.</summary>
    public TimeSpan FocusTimeout { get; init; } = TimeSpan.FromSeconds(7);

    /// <summary>How the camera sits in its housing, so that every picture comes out the right way up.</summary>
    public CameraMounting Mounting { get; init; } = CameraMounting.Upright;
}
