namespace Nagwag.Packs.Watch.Messages.Finding.Holes;

/// <summary>How many people are sure, the most there may be, and what each count of the photo came to.</summary>
public sealed record HowManyIsUnsureHoles(string Sure, int Most, string Finder, string Asked, string Told);
