namespace Nagwag.Packs.Watch.Messages.Marks.Holes;

/// <summary>A thing's letter, and what the reader called it and why, once both passed our checks.</summary>
public sealed record ThingHoles(string Label, string Name, string Why);
