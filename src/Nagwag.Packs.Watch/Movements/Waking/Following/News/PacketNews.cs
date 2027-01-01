using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.News;

/// <summary>What a packet says of the one person in it, not yet held against what is known of the visit.</summary>
/// <param name="Photo">Its newest photo, which the person sees with what is told.</param>
/// <param name="At">When that was taken, in UTC.</param>
/// <param name="Does">What they do; empty when only their place is known.</param>
/// <param name="Area">Where the person finder has them in that photo; none when it doesn't say.</param>
/// <param name="Verdict">What the program made of who is in it; none where no person finder looks.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record PacketNews(EyePhoto Photo, DateTimeOffset At, string Does, ViewArea? Area,
    WatchVerdict? Verdict)
{
    /// <summary>The visit its photos are of; none where no person finder looks.</summary>
    public VisitVerdicts? Visit { get; init; }

    /// <summary>Quiet's count when its watch began; none when nobody gave it.</summary>
    public int? QuietChanges { get; init; }

    /// <summary>That it is news, for a log say, and nothing a model said.</summary>
    public override string ToString() => nameof(PacketNews);
}
