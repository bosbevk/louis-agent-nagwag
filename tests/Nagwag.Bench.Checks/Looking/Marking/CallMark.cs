namespace Nagwag.Bench.Checks.Looking.Marking;

/// <summary>The mark of one call, with what was counted of its steps.</summary>
/// <param name="Mark">The mark.</param>
/// <param name="Found">The true steps it told.</param>
/// <param name="Missing">The true steps it left out that it had to tell.</param>
/// <param name="MadeUp">The steps it told as sure that didn't happen.</param>
public sealed record CallMark(Mark Mark, int Found = 0, int Missing = 0, int MadeUp = 0);
