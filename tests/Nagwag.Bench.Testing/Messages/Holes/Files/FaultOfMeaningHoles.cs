namespace Nagwag.Bench.Testing.Messages.Holes.Files;

/// <summary>Where the file says something that makes no sense, as a path, and why.</summary>
public sealed record FaultOfMeaningHoles(string Place, string Reason);
