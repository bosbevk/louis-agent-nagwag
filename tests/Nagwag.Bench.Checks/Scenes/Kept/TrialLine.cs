namespace Nagwag.Bench.Checks.Scenes.Kept;

/// <summary>
/// One line of the kept file. The first line of a question is written before it is sent, and the second once it is
/// answered, so a request that broke off is still counted.
/// </summary>
/// <param name="Key">Which question.</param>
/// <param name="MostUsd">The most it can cost, in US dollars.</param>
/// <param name="Answer">What came of it; none on the first line.</param>
public sealed record TrialLine(string Key, decimal MostUsd, TrialAnswer? Answer);
