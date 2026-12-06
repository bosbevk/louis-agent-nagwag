namespace Nagwag.DocDiagrams;

/// <summary>
/// What happened to one picture's SVG: written again, already what its JSON draws, or, in a check run, found stale.
/// </summary>
public enum SyncOutcome
{
    Written,
    Unchanged,
    Stale
}
