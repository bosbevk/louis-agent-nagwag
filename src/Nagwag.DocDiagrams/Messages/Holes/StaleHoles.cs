namespace Nagwag.DocDiagrams.Messages.Holes;

/// <summary>
/// A picture whose SVG is missing or isn't what its JSON draws: the SVG's path from the repository's root.
/// </summary>
public sealed record StaleHoles(string Path);
