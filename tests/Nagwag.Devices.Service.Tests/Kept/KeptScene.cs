using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Service.Frames.Strip;
using Nagwag.Devices.Service.Kept;
using Nagwag.Devices.Service.Tests.Clocks;

namespace Nagwag.Devices.Service.Tests.Kept;

/// <summary>
/// A queue of a watch's photos on a clock a test moves, with short ways to put a photo in, draw its strip and say what
/// a read gave.
/// </summary>
internal sealed class KeptScene : IDisposable
{
    /// <summary>One MiB, for a photo's size.</summary>
    public const int MiB = 1024 * 1024;

    /// <summary>A scene within these limits, or the real ones.</summary>
    public KeptScene(KeptLimits? limits = null) =>
        Pictures = new KeptPictures(limits ?? KeptLimits.Default, Clock);

    /// <summary>The start every number here is of.</summary>
    public StartName Start => Pictures.Start;

    /// <summary>The clock, which stands still until a test moves it.</summary>
    public SteppedClock Clock { get; } = new();

    /// <summary>The queue.</summary>
    public KeptPictures Pictures { get; }

    /// <summary>The number at this place of this start.</summary>
    public KeptNumber NumberAt(long place) => new(Start, place);

    /// <summary>A shot of this many bytes, taken now.</summary>
    public KeptShot Shot(int bytes = 100) =>
        new(new CameraFrame(new byte[bytes], Clock.GetUtcNow(), PictureReading.NotSaid), Measurement.Of(40), 1, true);

    /// <summary>Puts in one photo of this many bytes, its strip not drawn yet.</summary>
    public KeptNumber AddUndrawn(int bytes = 100) => Pictures.Add(Shot(bytes));

    /// <summary>Puts in one photo and draws its strip, which adds no bytes. No other may wait for its strip.</summary>
    public KeptNumber AddDrawn(int bytes = 100)
    {
        var number = Pictures.Add(Shot(bytes));
        DrawNext();
        return number;
    }

    /// <summary>Draws the strip of the photo whose turn it is, making it this many bytes larger.</summary>
    public void DrawNext(int more = 0)
    {
        if (Pictures.TryTakeForStrip(out var number, out var frame))
            Pictures.FinishStrip(number, WithStrip(frame, more));
    }

    /// <summary>This photo with a strip that makes it this many bytes larger.</summary>
    public static FrameWithStrip WithStrip(CameraFrame frame, int more = 0) =>
        new(frame.CopyWithJpeg(new byte[frame.Jpeg.Length + more]), StripRows: 60, PhotoRows: 1296);

    /// <summary>The places of the photos a read gave.</summary>
    public static IEnumerable<long> PlacesIn(KeptGroup group) =>
        group.Pictures.Select(picture => picture.Facts.Number.Place);

    /// <summary>The gaps a read gave, each as its two places and its reason.</summary>
    public static IEnumerable<(long First, long Last, GapReason Reason)> GapsIn(KeptGroup group) =>
        group.Gaps.Select(gap => (gap.First.Place, gap.Last.Place, gap.Reason));

    /// <summary>Lets the queue go.</summary>
    public void Dispose() => Pictures.Dispose();
}
