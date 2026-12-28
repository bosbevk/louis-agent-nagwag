using Nagwag.Devices.Service.Frames.Strip.Words;

namespace Nagwag.Devices.Service.Frames.Strip;

/// <summary>Draws the strip under a photo.</summary>
public interface IStripPainter
{
    /// <summary>
    /// The photo with a strip that says these words. It gives a whole picture or throws, and stops soon once the token
    /// ends, since nobody waits for it any more.
    /// </summary>
    PaintedStrip Paint(ReadOnlyMemory<byte> jpeg, StripWords words, CancellationToken token);
}
