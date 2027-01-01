namespace Nagwag.Packs.Watch.Messages.EventTool.Holes.Finding;

/// <summary>How many events fit, which page of them this is, the time now, and that page inside its frame.</summary>
public sealed record FoundHoles(int Count, int Page, int Pages, string Now, string Framed);
