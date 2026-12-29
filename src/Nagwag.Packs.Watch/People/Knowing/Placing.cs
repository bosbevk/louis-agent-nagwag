namespace Nagwag.Packs.Watch.People.Knowing;

/// <summary>Who one person of a picture is, and why.</summary>
/// <param name="Why">Why they have the number they have, or none yet.</param>
/// <param name="Known">Whose number they keep; none for somebody new, or who waits for a second picture.</param>
/// <param name="IsUnsure">Whether it is news that they may be that one.</param>
/// <param name="Stranger">Who they are of those who wait, or waited until this picture; none for anybody else.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record Placing(NumberReason Why, KnownPerson? Known = null, bool IsUnsure = false,
    Stranger? Stranger = null)
{
    /// <summary>Whether they have no number yet.</summary>
    public bool Waits => Why is NumberReason.Waits;
}
