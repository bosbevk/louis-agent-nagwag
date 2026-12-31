namespace Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;

/// <summary>One checkpoint of a sensor watch, with the six places for stills leading up to it.</summary>
/// <param name="Number">Which checkpoint this is, counted from one even if others were missed.</param>
/// <param name="Earlier">Six half-second slots in capture order. A missing still leaves its slot empty.</param>
/// <param name="Current">The separate full still taken for this checkpoint.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record VisitPacket(int Number, IReadOnlyList<VisitPhoto?> Earlier, VisitPhoto Current)
{
    /// <summary>This is the event's last confirmation check.</summary>
    public bool IsFinalCheck { get; init; }
}
