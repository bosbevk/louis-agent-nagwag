namespace Nagwag.Packs.Watch.Messages.Finding.Holes;

/// <summary>How many people were found, and how sure that is of the surest.</summary>
public sealed record FoundSureHoles(string People, int Percent);
