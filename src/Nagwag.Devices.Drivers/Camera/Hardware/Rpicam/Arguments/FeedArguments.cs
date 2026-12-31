using System.Globalization;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Arguments;

/// <summary>
/// What the camera's video program is started with to stay open, each argument one item of data. It sends whole JPEGs
/// one after another, each with its metadata after it, until it is asked to end.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0004-arguments-as-data.md">the framework's ADR 0004: arguments as data</seealso>
internal static class FeedArguments
{
    /// <summary>
    /// The arguments for these settings: no preview and no end of its own, one JPEG a picture at this pace, the way the
    /// sensor is read, the usual still's look, and everything to standard output as soon as it is there.
    /// </summary>
    public static IReadOnlyList<string> For(FeedSettings settings) =>
    [
        "--nopreview",

        // Zero is no end at all, so it runs until it is asked to end on its input, which this lets it read.
        "--timeout", "0",
        "--keypress",
        "--codec", "mjpeg",
        "--framerate", settings.PicturesPerSecond.ToString(CultureInfo.InvariantCulture),

        // Named, or the program chooses by the size and the pace, and may see only the middle of the view.
        "--mode", SensorMode.Joined.ToArgument(),
        .. new StillArguments(settings.Still).UsualLook,
        "--flush",
        "-o", "-",
        "--metadata", "-",
        "--metadata-format", "txt"
    ];
}
