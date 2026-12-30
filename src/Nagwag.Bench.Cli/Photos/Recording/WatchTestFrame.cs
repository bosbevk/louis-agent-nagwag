using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Bench.Cli.Photos.Recording;

/// <summary>One original still and the evidence associated with it.</summary>
/// <param name="CaptureSequence">The still's sequence in this chat. Other camera asks can leave gaps.</param>
/// <param name="TakenAtUtc">The capture time reported by the camera, when available.</param>
/// <param name="Original">The relative path of the original JPEG.</param>
/// <param name="Readings">The readings and lines associated with this capture.</param>
internal sealed record WatchTestFrame(long CaptureSequence, DateTime? TakenAtUtc, string Original,
    IReadOnlyList<WatchTestReading> Readings)
{
    /// <summary>Starts the index entry for a still the test is about to keep.</summary>
    public static WatchTestFrame Of(EyePhoto photo, string original) =>
        new(photo.CaptureSequence, photo.TakenAt?.UtcDateTime, original, []);
}
