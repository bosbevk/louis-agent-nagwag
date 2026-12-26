namespace Nagwag.Packs.Watch.Messages.PhotoTool.Holes;

/// <summary>
/// A photo the person's screen didn't show: why, in that screen's own words, and what the Eye says of it in its frame.
/// </summary>
public sealed record NotShownHoles(string Why, string Framed);
