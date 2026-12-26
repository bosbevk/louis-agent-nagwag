namespace Nagwag.Bench.Testing.Messages.Holes.Pictures;

/// <summary>
/// How many readings of a photo came back in a turn, and in how many of them the reader couldn't tell whether anybody
/// is in it.
/// </summary>
public sealed record PeopleUnknownHoles(int CameBack, int Unknown);
