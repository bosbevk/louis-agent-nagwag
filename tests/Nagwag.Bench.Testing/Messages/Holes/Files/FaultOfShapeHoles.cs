namespace Nagwag.Bench.Testing.Messages.Holes.Files;

/// <summary>Where the file can't be read, as a path and a line, and why.</summary>
public sealed record FaultOfShapeHoles(string Place, long Line, string Reason);
