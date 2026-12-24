using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;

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

    /// <summary>How many bytes a JPEG's marker takes: FF, then the byte that says which one.</summary>
    private const int MarkerBytes = 2;

    /// <summary>The first of the markers a part of the header may start with; EXIF's own is one of them.</summary>
    private const byte FirstHeaderPart = 0xE0;

    /// <summary>The last of those markers.</summary>
    private const byte LastHeaderPart = 0xEF;

    /// <summary>Every whole JPEG ends with its end-of-image marker.</summary>
    private static ReadOnlySpan<byte> JpegEnd => [0xFF, 0xD9];

    /// <summary>
    /// Splits what was written into the JPEG and the sensor's time, or gives none when the picture has no end of its
    /// own, as one cut off after its thumbnail hasn't.
    /// </summary>
    public static CameraStill? Split(byte[] written)
    {
        // The thumbnail sits inside the header, so an end marker there is the thumbnail's. After the header the JPEG
        // ends at the last one, since the metadata is ASCII, which never holds the byte FF.
        int headerEnd = HeaderEndIn(written);
        int end = written.AsSpan(headerEnd).LastIndexOf(JpegEnd);
        if (end < 0) return null;

        // The text names the lens too, and none of that is read here, so the still says nothing of it.
        int metadataStart = headerEnd + end + JpegEnd.Length;
        var sensorTime = SensorTimeIn(written.AsSpan(metadataStart));
        return new CameraStill(written[..metadataStart], sensorTime, PictureReading.NotSaid);
    }

    /// <summary>
    /// Where the JPEG's header ends, by the length each of its parts states, and never past what was written.
    /// </summary>
    private static int HeaderEndIn(ReadOnlySpan<byte> written)
    {
        // The header starts after the start marker. Each part is its own marker, two bytes of length, the high one
        // first, and then its contents; the length counts itself and the contents, but not the marker.
        int at = Math.Min(MarkerBytes, written.Length);
        while (written[at..] is [0xFF, >= FirstHeaderPart and <= LastHeaderPart, _, _, ..])
        {
            int stated = BinaryPrimitives.ReadUInt16BigEndian(written[(at + MarkerBytes)..]);
            at = Math.Min(at + MarkerBytes + stated, written.Length);
        }

        return at;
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
