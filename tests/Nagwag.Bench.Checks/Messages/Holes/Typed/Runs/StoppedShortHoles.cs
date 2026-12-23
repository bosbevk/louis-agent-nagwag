namespace Nagwag.Bench.Checks.Messages.Holes.Typed.Runs;

/// <summary>How many lines were judged before the run stopped, and why it did.</summary>
public sealed record StoppedShortHoles(int Judged, string Reason);
