namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Bursts;

/// <summary>
/// How long one photo waited for the person finder and how long its look took, in seconds, and what came of it.
/// </summary>
public sealed record RowLookHoles(string PhotoAtUtc, string Waited, string Took, string Outcome, int Stopped,
    int PartOfView);
