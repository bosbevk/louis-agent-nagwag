using System.Buffers.Binary;
using Nagwag.Devices.Service.Frames.Strip;
using Nagwag.Devices.Service.Frames.Strip.Drawing;
using Nagwag.Devices.Service.Frames.Strip.Joining;
using Nagwag.Devices.Service.Frames.Strip.Jpeg;
using Nagwag.Devices.Service.Frames.Strip.Words;

namespace Nagwag.Devices.Drivers.IntegrationTests.Pictures.Bench;

/// <summary>Puts the service's strip under a photo for a trial, and looks whether the photo is still whole.</summary>
internal static class TrialStrip
{
    /// <summary>How high the Eye's usual photo is.</summary>
    public const int UsualRows = 1296;

    /// <summary>How high the camera's largest photo is, a size the painter has no letters for.</summary>
    private const int FullRows = 2592;

    /// <summary>
    /// A made-up time, so no picture tells when its photo was taken, and "Pretend", since no Eye gave these out.
    /// </summary>
    private static readonly StripWords Words = new("24 December 2026, 14:35", IsPretend: true);

    /// <summary>
    /// The photo with its strip, by the service's own painter. A photo of the camera's largest size, which gets none on
    /// the Eye, has the usual photo's strip here, by the painter's own steps.
    /// </summary>
    public static PaintedStrip PutUnder(byte[] photo, CancellationToken token)
    {
        var head = PhotoHeadReader.Read(photo);
        if (head.Height < FullRows) return new JoinedStripPainter().Paint(photo, Words, token);

        var layout = StripLayout.Measure(head.Width, UsualRows, Words, ReadSheet);
        var canvas = StripCanvas.Draw(head.Width, layout);
        var blocks = BlockTransform.ToBlocks(canvas, head.Roundings, token);
        return new PaintedStrip(StripJoiner.Join(photo, blocks, token), layout.Height, head.Height);
    }

    /// <summary>
    /// Whether everything after the photo's Exif stands in the picture byte for byte, its tables and its coded data,
    /// with only the height another.
    /// </summary>
    public static bool KeepsThePhoto(byte[] photo, PaintedStrip painted, CancellationToken token)
    {
        var head = PhotoHeadReader.Read(photo);
        var end = PhotoWalk.WalkToTheEnd(photo, head, token);

        // The bits of its last byte, which the strip's first ones share, are left out of this.
        var from = head.Exif.Select(range => range.End.Value).Append(2).Max();
        var expected = photo[from..end.WholeBytes];
        var height = (ushort)(painted.PhotoRows + painted.StripRows);
        BinaryPrimitives.WriteUInt16BigEndian(expected.AsSpan(head.HeightAt - from), height);

        return painted.Jpeg.Span.IndexOf(expected) >= 0;
    }

    /// <summary>The letters made for a strip of this height, beside the program.</summary>
    private static LetterSheet ReadSheet(int stripHeight) =>
        LetterSheet.ReadFrom(Path.Combine(JoinedStripPainter.BesideTheProgram, $"strip-{stripHeight}.pgm"));
}
