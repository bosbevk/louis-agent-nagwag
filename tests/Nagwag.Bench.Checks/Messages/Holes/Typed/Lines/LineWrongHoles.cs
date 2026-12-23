namespace Nagwag.Bench.Checks.Messages.Holes.Typed.Lines;

/// <summary>Which line went wrong, of how many.</summary>
public sealed record LineWrongHoles(int Number, int Lines, string Line);
