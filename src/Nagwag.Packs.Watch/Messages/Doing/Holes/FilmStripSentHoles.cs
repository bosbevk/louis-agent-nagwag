namespace Nagwag.Packs.Watch.Messages.Doing.Holes;

/// <summary>How many photos a film strip shows, how far apart they are, and its first and last number.</summary>
public sealed record FilmStripSentHoles(int Count, string Apart, long First, long Last);
