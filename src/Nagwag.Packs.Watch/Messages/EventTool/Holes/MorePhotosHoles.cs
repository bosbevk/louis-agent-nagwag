namespace Nagwag.Packs.Watch.Messages.EventTool.Holes;

/// <summary>How many more photos fit, and how many moments of theirs weren't shown at all.</summary>
public sealed record MorePhotosHoles(int Count, int Moments);
