namespace Nagwag.Packs.Watch.Messages.EventTool.Holes;

/// <summary>How many events fit, which page of them this is, and that page inside its frame.</summary>
public sealed record FoundHoles(int Count, int Page, int Pages, string Framed);
