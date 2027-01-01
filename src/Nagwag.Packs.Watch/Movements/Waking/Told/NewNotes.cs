namespace Nagwag.Packs.Watch.Movements.Waking.Told;

/// <summary>What was told since it was last asked for.</summary>
/// <param name="Notes">The newest of it, the oldest first.</param>
/// <param name="LeftOut">How many older ones are not among them.</param>
/// <param name="Opened">The one whose photo the program opened for the person since then; none when none.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record NewNotes(IReadOnlyList<ToldNote> Notes, int LeftOut, ToldNote? Opened = null)
{
    /// <summary>The visit so far, when a look was made since; empty otherwise. It holds a model's words.</summary>
    public string Story { get; init; } = "";

    /// <summary>
    /// The time of the newest look, as the person reads times; empty before the first. Unlike the story it goes with
    /// every line, so a question about now is answered by how old that look is.
    /// </summary>
    public string LookedAt { get; init; } = "";

    /// <summary>
    /// Who the newest look showed, when and where, in the program's own words, while that is so short ago that it
    /// answers who is there now; empty else.
    /// </summary>
    public string SeenNow { get; init; } = "";

    /// <summary>Whether the Eye can't be heard, so that only the kept events can be looked in.</summary>
    public bool IsEyeAway { get; init; }

    /// <summary>The time now, written the same way as the newest look's, and empty with it.</summary>
    public string Now { get; init; } = "";
}
