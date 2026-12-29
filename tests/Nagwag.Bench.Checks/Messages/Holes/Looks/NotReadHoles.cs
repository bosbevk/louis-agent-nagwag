namespace Nagwag.Bench.Checks.Messages.Holes.Looks;

/// <summary>One look at one photo that came to nothing, how long it took, and why, in a fixed word.</summary>
public sealed record NotReadHoles(string Photo, string Look, string Seconds, string Why);
