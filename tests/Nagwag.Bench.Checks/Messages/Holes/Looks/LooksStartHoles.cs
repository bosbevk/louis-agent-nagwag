namespace Nagwag.Bench.Checks.Messages.Holes.Looks;

/// <summary>The model that is asked, how many photos it is asked about, and what that may cost.</summary>
public sealed record LooksStartHoles(string Model, int Photos, string Limit);
