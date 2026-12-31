using Nagwag.Devices.Contract.Kept;

namespace Nagwag.Packs.Watch.Photos.Streaming;

/// <summary>What the Eye's queue has at one number: a photo, or a run of numbers without one.</summary>
/// <param name="Number">Its number, the first of the run where photos are missing.</param>
/// <param name="Photo">The photo; none where it is missing.</param>
/// <param name="Why">Why it is missing, as the Eye says; none for a photo, and for one that can't be used.</param>
/// <param name="Missing">How many photos are missing here.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record StreamPart(KeptNumber Number, EyePhoto? Photo, GapReason? Why, long Missing)
{
    /// <summary>A photo at its number.</summary>
    public static StreamPart Of(KeptNumber number, EyePhoto photo) => new(number, photo, Why: null, Missing: 0);

    /// <summary>A photo that came, and isn't what the Eye said of it.</summary>
    public static StreamPart OfUnusable(KeptNumber number) => new(number, Photo: null, Why: null, Missing: 1);

    /// <summary>Numbers without a photo.</summary>
    public static StreamPart Of(KeptGap gap) => new(gap.First, Photo: null, gap.Reason, gap.CountMissing());
}
