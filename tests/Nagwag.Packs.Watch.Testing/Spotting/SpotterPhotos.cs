using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;

namespace Nagwag.Packs.Watch.Testing.Spotting;

/// <summary>The photos the spotters' tests hand in, and how long they wait.</summary>
public static class SpotterPhotos
{
    /// <summary>How long a call that should end may take before a test gives up on it, in real time.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>When the photos of the tests were taken.</summary>
    public static readonly DateTimeOffset Taken = new(2026, 12, 29, 20, 0, 0, TimeSpan.Zero);

    /// <summary>A picture for a spotter that never reads its bytes.</summary>
    public static readonly PictureToRead Unread = new(new byte[] { 1 }, Strip: null);

    /// <summary>A whole photo with this number, for a spotter that never reads its bytes.</summary>
    public static PhotoToSpot Photo(long number) => new(number, Unread, Taken);
}
