namespace Nagwag.Bench.Checks.Messages.Holes.Visits;

/// <summary>Why the person finder never looked, with the fault behind it.</summary>
public sealed record NoFinderHoles(string Why, string Fault, string Told);
