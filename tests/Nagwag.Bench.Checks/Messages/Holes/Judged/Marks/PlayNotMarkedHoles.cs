namespace Nagwag.Bench.Checks.Messages.Holes.Judged.Marks;

/// <summary>A play by its number that got no mark, what code found, what was asked and what the agent said.</summary>
public sealed record PlayNotMarkedHoles(int Play, int Plays, string Facts, string Criterion, string Answer);
