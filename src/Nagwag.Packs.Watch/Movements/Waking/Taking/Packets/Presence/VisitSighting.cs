namespace Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;

/// <summary>A local observation about the frame, with the steady time it describes.</summary>
/// <param name="Subject">What the observation saw.</param>
/// <param name="At">The still's capture timestamp from the desktop watch's steady clock.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record VisitSighting(VisitSubject Subject, long At);
