namespace Nagwag.DocDiagrams.Messages.Holes;

/// <summary>
/// The tool was run outside Nagwag's repository: the folder it started from, and the solution it looked for above it.
/// </summary>
public sealed record NoSolutionHoles(string Start, string Solution);
