namespace Nagwag.Packs.Watch.Movements.Waking.Told;

/// <summary>What was told since it was last asked for.</summary>
/// <param name="Notes">The newest of it, the oldest first.</param>
/// <param name="LeftOut">How many older ones are not among them.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record NewNotes(IReadOnlyList<ToldNote> Notes, int LeftOut)
{
    /// <summary>The visit so far, when a look was made since; empty otherwise. It holds a model's words.</summary>
    public string Story { get; init; } = "";
}
