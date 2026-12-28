using Nagwag.Devices.Service.Frames.Strip.Joining;
using Nagwag.Devices.Service.Frames.Strip.Jpeg;
using Nagwag.Devices.Service.Frames.Strip.Words;

namespace Nagwag.Devices.Service.Frames.Strip.Drawing;

/// <summary>
/// Draws the strip from baked letters and joins it under the photo, which is never opened. The letters are read as each
/// strip is drawn, so a missing or damaged sheet costs a photo its strip and nothing else.
/// </summary>
internal sealed class JoinedStripPainter(string lettersFolder) : IStripPainter
{
    /// <summary>A painter with the letters that stand beside the program.</summary>
    public JoinedStripPainter()
        : this(BesideTheProgram)
    {
    }

    /// <summary>Where the build puts the sheets of letters.</summary>
    public static string BesideTheProgram { get; } =
        Path.Combine(AppContext.BaseDirectory, "Frames", "Strip", "Letters");

    /// <inheritdoc />
    public PaintedStrip Paint(ReadOnlyMemory<byte> jpeg, StripWords words, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var head = PhotoHeadReader.Read(jpeg.Span);
        var layout = StripLayout.Measure(head.Width, head.Height, words, ReadSheet);
        var canvas = StripCanvas.Draw(head.Width, layout);
        var blocks = BlockTransform.ToBlocks(canvas, head.Roundings, token);
        return new PaintedStrip(StripJoiner.Join(jpeg, blocks, token), layout.Height, head.Height);
    }

    /// <summary>The sheet made for a strip of this height.</summary>
    private LetterSheet ReadSheet(int stripHeight) =>
        LetterSheet.ReadFrom(Path.Combine(lettersFolder, $"strip-{stripHeight}.pgm"));
}
