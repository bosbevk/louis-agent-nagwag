using System.Buffers.Binary;
using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Output;

/// <summary>
/// What the still utility wrote on standard output: its JPEG, then the still's metadata as text. Only the JPEG decides
/// whether there is a still, whatever the text says.
/// </summary>
internal static class StillOutput
{
    /// <summary>How many bytes a JPEG's marker takes: FF, then the byte that says which one.</summary>
    private const int MarkerBytes = 2;

    /// <summary>The first of the markers a part of the header may start with; EXIF's own is one of them.</summary>
    private const byte FirstHeaderPart = 0xE0;

    /// <summary>The last of those markers.</summary>
    private const byte LastHeaderPart = 0xEF;

    /// <summary>Every whole JPEG ends with its end-of-image marker.</summary>
    private static ReadOnlySpan<byte> JpegEnd => [0xFF, 0xD9];

    /// <summary>
    /// Splits what was written for a picture asked for with this focus into the JPEG and what the camera says of it, or
    /// gives none when the picture has no end of its own, as one cut off after its thumbnail hasn't.
    /// </summary>
    public static CameraStill? Split(byte[] written, PictureFocus asked)
    {
        // The thumbnail sits inside the header, so an end marker there is the thumbnail's. After the header the JPEG
        // ends at the last one, since the metadata is ASCII, which never holds the byte FF.
        int headerEnd = HeaderEndIn(written);
        int end = written.AsSpan(headerEnd).LastIndexOf(JpegEnd);
        if (end < 0) return null;

        int metadataStart = headerEnd + end + JpegEnd.Length;
        var metadata = new StillMetadata(written.AsSpan(metadataStart));
        return new CameraStill(written[..metadataStart], metadata.SensorTimeUtc, metadata.ReadingFor(asked))
        {
            SensorCelsius = metadata.SensorCelsius
        };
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
}
