namespace Nagwag.Bench.Checks.Messages.Holes.Timing;

/// <summary>Which of the person finder's files can't be used, and why.</summary>
public sealed record FilesRefusedHoles(string File, string Why);
