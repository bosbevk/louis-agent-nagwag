namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes;

/// <summary>How much of a scene is told, so one of many hours is no longer than a short one.</summary>
/// <param name="TextLetters">The most letters of the text. The other two forms hold the same and follow it.</param>
/// <param name="Happenings">The most happenings, the newest ones.</param>
/// <param name="News">The most news with an id. Older ones are counted.</param>
/// <param name="UnknownLetters">The most letters of what isn't known.</param>
/// <param name="WordsLetters">The most letters of one piece of a model's words, and of the place's name.</param>
/// <param name="MoveLines">The most sentences of one's way: the first and then the newest.</param>
/// <param name="PathPoints">The most points of one's way: the first and then the newest.</param>
/// <param name="HiddenCounts">How long whoever is out of sight, and not seen leaving, may still be there.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SceneLimits(int TextLetters, int Happenings, int News, int UnknownLetters, int WordsLetters,
    int MoveLines, int PathPoints, TimeSpan HiddenCounts)
{
    /// <summary>The limits a program runs with.</summary>
    public static SceneLimits Default { get; } = new(TextLetters: 2400, Happenings: 8, News: 8, UnknownLetters: 160,
        WordsLetters: 60, MoveLines: 5, PathPoints: 12, HiddenCounts: TimeSpan.FromMinutes(2));
}
