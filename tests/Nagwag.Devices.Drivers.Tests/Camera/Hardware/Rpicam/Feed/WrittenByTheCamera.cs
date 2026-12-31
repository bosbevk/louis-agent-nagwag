using System.Globalization;
using System.Text;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Feed;

/// <summary>
/// The bytes the open camera's program writes for one picture, made part by part as a real JPEG is, with the text about
/// it after it.
/// </summary>
internal static class WrittenByTheCamera
{
    /// <summary>A part with contents that hold a whole small picture of their own, end marker and all.</summary>
    private static readonly byte[] ThumbnailPart = [0xFF, 0xE1, 0x00, 0x0A, 0xFF, 0xD8, 0xFF, 0xD9, 1, 2, 3, 4];

    /// <summary>The part that comes before the picture's own bytes.</summary>
    private static readonly byte[] ScanPart = [0xFF, 0xDA, 0x00, 0x04, 0, 0];

    /// <summary>
    /// A whole picture with this many plain bytes in it, which holds everything that looks like an end and isn't.
    /// </summary>
    public static byte[] Jpeg(int plainBytes = 2000) =>
    [
        0xFF, 0xD8,
        .. ThumbnailPart,
        .. ScanPart,

        // A byte of the picture that looks like a marker has a zero after it, and D0 only divides the picture's bytes.
        0xFF, 0x00, 0xD9, 0xFF, 0xD0,
        .. Enumerable.Repeat((byte)0xA5, plainBytes),

        // A second round of the picture's bytes, with a part of its own before it.
        0xFF, 0xC4, 0x00, 0x03, 0xD9,
        .. ScanPart,
        7, 0xFF, 0xD9
    ];

    /// <summary>
    /// The text about a picture taken this many nanoseconds after the board started, in this state of the light.
    /// </summary>
    public static byte[] Text(long nanoseconds, int lightState = 2, string celsius = "40.000000",
        int exposure = 10_000) =>
        Encoding.ASCII.GetBytes(string.Create(CultureInfo.InvariantCulture,
            $"SensorTimestamp={nanoseconds}\nDigitalGain=1.000000\nExposureTime={exposure}\nAnalogueGain=2.000000\n"
            + $"AeState={lightState}\nSensorTemperature={celsius}\n\n"));

    /// <summary>A whole picture taken now on this clock, with its text.</summary>
    public static byte[] PictureAt(TimeProvider clock, int lightState = 2) =>
        [.. Jpeg(), .. Text(NanosecondsNow(clock), lightState)];

    /// <summary>How many nanoseconds this clock's own count stands at.</summary>
    public static long NanosecondsNow(TimeProvider clock) =>
        (long)((Int128)clock.GetTimestamp() * 1_000_000_000 / clock.TimestampFrequency);
}
