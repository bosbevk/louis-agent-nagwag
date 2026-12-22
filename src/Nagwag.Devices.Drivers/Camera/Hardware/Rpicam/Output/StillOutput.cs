using System.Globalization;
using System.Text;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Output;

/// <summary>
/// What the still utility wrote on standard output: its JPEG, then the still's metadata as text, one name and value a
/// line. Only a well-formed sensor time is read from the text; a time missing or unreadable is none, never a failure.
/// </summary>
internal static class StillOutput
{
    /// <summary>The start of the metadata line that names when the sensor's first row was exposed.</summary>
    private const string WallClockKey = "FrameWallClock=";

    /// <summary>The highest byte plain ASCII text holds.</summary>
    private const byte HighestAscii = 0x7F;

    /// <summary>Every whole JPEG ends with its end-of-image marker.</summary>
    private static ReadOnlySpan<byte> JpegEnd => [0xFF, 0xD9];

    /// <summary>
    /// Splits what was written into the JPEG and the sensor's time. Output with no end marker at all is given whole,
    /// for the adapter to refuse as no JPEG.
    /// </summary>
    public static CameraStill Split(byte[] written)
    {
        // The metadata is ASCII, which never holds the byte FF, so the JPEG ends at the last end marker, and a
        // thumbnail's own marker inside it comes earlier.
        int end = written.AsSpan().LastIndexOf(JpegEnd);
        if (end < 0) return new CameraStill(written, null);

        int metadataStart = end + JpegEnd.Length;
        return new CameraStill(written[..metadataStart], SensorTimeIn(written.AsSpan(metadataStart)));
    }

    /// <summary>The time the sensor's line names, when the text is plain ASCII and the line is well formed.</summary>
    private static DateTimeOffset? SensorTimeIn(ReadOnlySpan<byte> metadata)
    {
        if (metadata.ContainsAnyInRange((byte)(HighestAscii + 1), byte.MaxValue)) return null;

        string? line = Encoding.ASCII.GetString(metadata).Split('\n')
            .FirstOrDefault(each => each.StartsWith(WallClockKey, StringComparison.Ordinal));
        return line is null ? null : TimeOf(line[WallClockKey.Length..]);
    }

    /// <summary>
    /// The moment these digits name, in nanoseconds since 1970 in UTC; a sign, a space, a fraction or a number past
    /// a long is none.
    /// </summary>
    private static DateTimeOffset? TimeOf(string nanoseconds)
    {
        if (!long.TryParse(nanoseconds, NumberStyles.None, CultureInfo.InvariantCulture, out long since)) return null;
        return DateTimeOffset.UnixEpoch.AddTicks(since / TimeSpan.NanosecondsPerTick);
    }
}
