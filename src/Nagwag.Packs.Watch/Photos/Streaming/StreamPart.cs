using Nagwag.Devices.Contract.Kept;
using Nagwag.Packs.Watch.Photos.Losing;

namespace Nagwag.Packs.Watch.Photos.Streaming;

/// <summary>What the Eye's queue has at one number: a photo, or a run of numbers without one.</summary>
/// <param name="Number">Its number, the first of the run where photos are missing.</param>
/// <param name="Photo">The photo; none where it is missing.</param>
/// <param name="Why">Why it is missing, as the Eye says; none for a photo, and for one that can't be used.</param>
/// <param name="Missing">How many photos are missing here.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record StreamPart(KeptNumber Number, EyePhoto? Photo, GapReason? Why, long Missing)
{
    /// <summary>How long ago the photo was taken as the Eye gave it, by the Eye's steady clock.</summary>
    public TimeSpan Age { get; init; }

    /// <summary>How long the Eye couldn't be reached right before this; nothing when it could.</summary>
    public TimeSpan Away { get; init; }

    /// <summary>The last number it covers.</summary>
    public KeptNumber Last => new(Number.Start, Number.Place + Math.Max(Missing, 1) - 1);

    /// <summary>A photo at its number.</summary>
    public static StreamPart Of(KeptNumber number, EyePhoto photo, TimeSpan age) =>
        new(number, photo, Why: null, Missing: 0) { Age = age };

    /// <summary>A photo that came, and isn't what the Eye said of it.</summary>
    public static StreamPart OfUnusable(KeptNumber number) => new(number, Photo: null, Why: null, Missing: 1);

    /// <summary>Numbers without a photo.</summary>
    public static StreamPart Of(KeptGap gap) => new(gap.First, Photo: null, gap.Reason, gap.CountMissing());

    /// <summary>The loss of the photos that are missing here.</summary>
    public PhotoLoss ToLoss(DateTimeOffset at)
    {
        var cause = PhotoLoss.CauseOf(Why, Away > TimeSpan.Zero);
        return new PhotoLoss(cause, Missing, at, cause is LossCause.Network ? Away : TimeSpan.Zero);
    }
}
