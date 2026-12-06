namespace Nagwag.DocDiagrams.Messages.Holes;

/// <summary>
/// A picture that can't be drawn: its JSON's path from the repository's root, and why the reader refused it.
/// </summary>
public sealed record UnreadableHoles(string Path, string Reason);
