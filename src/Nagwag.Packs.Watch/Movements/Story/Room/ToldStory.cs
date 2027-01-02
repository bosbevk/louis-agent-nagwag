namespace Nagwag.Packs.Watch.Movements.Story.Room;

/// <summary>The story of a visit in words, as one look left it.</summary>
/// <param name="LookedAt">When that look's photo was taken, in UTC, by which a newer story is known.</param>
/// <param name="Words">The story, which holds a model's words, so it goes to an AI only in a frame.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record ToldStory(DateTimeOffset LookedAt, string Words)
{
    /// <summary>Who was last seen and when, in one sentence, while somebody counts as there; empty else.</summary>
    public string LastSeen { get; init; } = "";

    /// <summary>Who that look itself showed, when and where, in one sentence; empty when it showed nobody.</summary>
    public string Shown { get; init; } = "";
}
