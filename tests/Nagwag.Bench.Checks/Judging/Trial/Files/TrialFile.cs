namespace Nagwag.Bench.Checks.Judging.Trial.Files;

/// <summary>The judge's trial, as its file holds it: answers whose right marks are known.</summary>
public sealed record TrialFile(IReadOnlyList<TrialExample> Examples);
