namespace Nagwag.Bench.Checks.Messages.Holes;

/// <summary>What a run may spend, in dollars and in the currency the person is shown.</summary>
public sealed record LimitInBothHoles(string Dollars, string Converted);
