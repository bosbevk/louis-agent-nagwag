namespace Nagwag.DocDiagrams.Messages.Holes;

/// <summary>The end of a run: how many pictures were written, were already right, and couldn't be drawn.</summary>
public sealed record SummaryHoles(int Written, int Unchanged, int Failed);
