using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Output;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Feed;

/// <summary>
/// Cuts what the open camera's program writes into its pictures, however the bytes are chopped up on their way: a JPEG,
/// the text about it up to an empty line, and then the next. It holds one picture at most, never past the cap.
/// </summary>
/// <remarks>
/// State machine: the JPEG is followed part by part by the lengths it states, so an end marker inside its header, such
/// as a thumbnail's, never ends it. Nothing is ever skipped to find the next start: bytes that don't fit end the feed.
/// </remarks>
internal sealed class FeedOutput(int capBytes)
{
    /// <summary>The most text one picture may have, many times what the camera writes.</summary>
    internal const int TextCapBytes = 64 * 1024;

    /// <summary>What every marker of a JPEG starts with.</summary>
    private const byte MarkerStart = 0xFF;

    /// <summary>The marker a JPEG starts with.</summary>
    private const byte PictureStart = 0xD8;

    /// <summary>The marker a JPEG ends with.</summary>
    private const byte PictureEnd = 0xD9;

    /// <summary>The marker of the part after which the picture's own bytes come.</summary>
    private const byte ScanStart = 0xDA;

    /// <summary>The first marker of a part that states its length.</summary>
    private const byte FirstPart = 0xC0;

    /// <summary>The first of the eight markers that only divide the picture's own bytes.</summary>
    private const byte FirstDivider = 0xD0;

    /// <summary>The last of them.</summary>
    private const byte LastDivider = 0xD7;

    /// <summary>The highest byte plain ASCII text holds.</summary>
    private const byte HighestAscii = 0x7F;

    /// <summary>How many bytes a part's length counts for itself.</summary>
    private const int LengthBytes = 2;

    private readonly MemoryStream _jpeg = new();
    private readonly List<byte> _text = [];
    private Place _place = Place.Start;
    private bool _isInScan;
    private byte _part;
    private int _left;

    /// <summary>Where in a picture the next byte stands.</summary>
    private enum Place
    {
        /// <summary>At the picture's first byte.</summary>
        Start,

        /// <summary>At the second byte of its start.</summary>
        StartCode,

        /// <summary>At the first byte of the next part's marker.</summary>
        Marker,

        /// <summary>At the byte that says which marker it is.</summary>
        MarkerCode,

        /// <summary>At the high byte of a part's length.</summary>
        LengthHigh,

        /// <summary>At the low byte of a part's length.</summary>
        LengthLow,

        /// <summary>Among a part's contents.</summary>
        Contents,

        /// <summary>Among the picture's own bytes.</summary>
        Scan,

        /// <summary>In the text after the picture.</summary>
        Text
    }

    /// <summary>
    /// How warm the camera was by the text under way, for a picture that never comes out whole, or none when that text
    /// hasn't said yet.
    /// </summary>
    public double? SaidCelsius => new StillMetadata([.. _text]).SensorCelsius;

    /// <summary>
    /// Takes from these bytes up to the end of the next whole picture and gives that one, or takes them all and gives
    /// none yet. Bytes that make no picture, or too big a one, throw.
    /// </summary>
    public WrittenPicture? TakeNext(ref ReadOnlyMemory<byte> bytes)
    {
        while (!bytes.IsEmpty)
        {
            if (_place is Place.Text)
            {
                bool isWhole = TakeText(bytes.Span[0]);
                bytes = bytes[1..];
                if (isWhole) return Finish();
            }
            else
            {
                bytes = bytes[TakeJpeg(bytes.Span)..];
            }
        }

        return null;
    }

    /// <summary>
    /// Takes the next bytes of the JPEG, and says how many: a run of plain ones, or a single other one.
    /// </summary>
    private int TakeJpeg(ReadOnlySpan<byte> bytes)
    {
        int count = _place switch
        {
            Place.Contents => Math.Min(_left, bytes.Length),
            Place.Scan when bytes.IndexOf(MarkerStart) is var marker and >= 0 => marker + 1,
            Place.Scan => bytes.Length,
            _ => 1
        };

        // Asked before they are kept, so it never holds more than the cap.
        if (_jpeg.Length + count > capBytes) throw new CaptureFailedException(CameraCause.JpegOversized);
        _jpeg.Write(bytes[..count]);
        _place = PlaceAfter(bytes[count - 1], count);
        return count;
    }

    /// <summary>Where the byte after this one stands, the last of as many as were taken.</summary>
    private Place PlaceAfter(byte last, int count)
    {
        switch (_place)
        {
            case Place.Start when last is MarkerStart:
                return Place.StartCode;
            case Place.StartCode when last is PictureStart:
                return Place.Marker;
            case Place.Marker when last is MarkerStart:
                return Place.MarkerCode;
            case Place.MarkerCode:
                return PlaceAfterMarker(last);
            case Place.LengthHigh:
                _left = last << 8;
                return Place.LengthLow;
            case Place.LengthLow when (_left | last) >= LengthBytes:
                _left = (_left | last) - LengthBytes;
                return _left > 0 ? Place.Contents : PlaceAfterPart();
            case Place.Contents:
                _left -= count;
                return _left > 0 ? Place.Contents : PlaceAfterPart();
            case Place.Scan:
                return last is MarkerStart ? Place.MarkerCode : Place.Scan;
            default:
                throw new CaptureFailedException(CameraCause.JpegInvalid);
        }
    }

    /// <summary>Where the byte after this marker stands.</summary>
    private Place PlaceAfterMarker(byte code)
    {
        switch (code)
        {
            // A marker may have any number of these before its own byte.
            case MarkerStart:
                return Place.MarkerCode;

            // A zero says that the byte before it was the picture's own and no marker.
            case 0 or (>= FirstDivider and <= LastDivider) when _isInScan:
                return Place.Scan;
            case PictureEnd when _isInScan:
                return Place.Text;
            case >= FirstPart and not (>= FirstDivider and <= PictureEnd):
                _part = code;
                return Place.LengthHigh;
            default:
                throw new CaptureFailedException(CameraCause.JpegInvalid);
        }
    }

    /// <summary>Where the byte after a whole part stands: the picture's own bytes, or the next part.</summary>
    private Place PlaceAfterPart()
    {
        _isInScan = _part is ScanStart;
        return _isInScan ? Place.Scan : Place.Marker;
    }

    /// <summary>
    /// Takes one byte of the text, and says whether it ended with an empty line. A byte that is no text is the next
    /// picture's already, so this one never says when it was taken.
    /// </summary>
    private bool TakeText(byte next)
    {
        if (next > HighestAscii || _text.Count == TextCapBytes)
            throw new CaptureFailedException(CameraCause.TimeInvalid) { SensorCelsius = SaidCelsius };

        _text.Add(next);
        return next is (byte)'\n' && _text is [_] or [.., (byte)'\n', _];
    }

    /// <summary>The picture that is whole now, and room for the next.</summary>
    private WrittenPicture Finish()
    {
        var whole = new WrittenPicture(_jpeg.ToArray(), [.. _text]);
        _jpeg.SetLength(0);
        _text.Clear();
        _isInScan = false;
        _place = Place.Start;
        return whole;
    }
}
