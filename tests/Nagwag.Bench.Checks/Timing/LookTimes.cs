namespace Nagwag.Bench.Checks.Timing;

/// <summary>How long each of a row of looks took.</summary>
/// <param name="Looks">The time of each look, one at least.</param>
/// <param name="HadToWait">How many photos had to wait for the look before them.</param>
public sealed record LookTimes(IReadOnlyList<TimeSpan> Looks, int HadToWait)
{
    /// <summary>The time within which this share of the looks was done, from above 0 to 1, the slowest.</summary>
    public TimeSpan Within(double share) => Looks.Order().ElementAt((int)Math.Ceiling(Looks.Count * share) - 1);
}
