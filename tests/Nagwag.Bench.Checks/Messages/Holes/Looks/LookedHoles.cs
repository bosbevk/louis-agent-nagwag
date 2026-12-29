namespace Nagwag.Bench.Checks.Messages.Holes.Looks;

/// <summary>One look at one photo: what it placed, how long it took and what it used, as far as was told.</summary>
public sealed record LookedHoles(string Photo, string Look, int Boxes, string Seconds, long? TokensIn, long? TokensOut);
