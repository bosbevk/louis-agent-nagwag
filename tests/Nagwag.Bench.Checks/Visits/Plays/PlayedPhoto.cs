using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Bench.Checks.Visits.Plays;

/// <summary>What a visit made of one photo.</summary>
/// <param name="Number">The photo's number in its folder.</param>
/// <param name="Read">The verdict on it; none when no reading of it came.</param>
/// <param name="Answered">The seconds until the short answer was there; none when none came.</param>
/// <param name="Seconds">The seconds until the photo was done with; none when that never came.</param>
/// <param name="Lines">What was told while it was the newest.</param>
internal sealed record PlayedPhoto(int Number, WatchVerdict? Read, double? Answered, double? Seconds,
    IReadOnlyList<VisitLine> Lines)
{
    /// <summary>What it came to; none when it can't be told.</summary>
    public PersonVerdict? Verdict => Read?.Verdict;
}
