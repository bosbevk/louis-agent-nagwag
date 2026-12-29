namespace Nagwag.Packs.Watch.Movements.Story.Room.Members;

/// <summary>
/// Whether a model's words say the same as others of before, however it put them: "a white cup" is still the cup, and
/// "is drinking" is what somebody who drinks does. In doubt they don't, so the person hears of it.
/// </summary>
internal static class ComparedWords
{
    /// <summary>The words that say nothing by themselves.</summary>
    private static readonly string[] Small =
    [
        "a", "an", "the", "is", "are", "be", "his", "her", "its", "their", "in", "on", "at", "of", "to", "with", "and",
        "still", "now", "some"
    ];

    /// <summary>The first word that says something, without its ending; empty when there is none.</summary>
    public static string FirstOf(string words) => StemsOf(words).FirstOrDefault("");

    /// <summary>Whether one word that says something stands in both.</summary>
    public static bool ShareOne(string words, string before) => StemsOf(words).Intersect(StemsOf(before)).Any();

    /// <summary>Whether these say anything that the others don't.</summary>
    public static bool SayMore(string words, string before) => StemsOf(words).Except(StemsOf(before)).Any();

    /// <summary>The words that say something, each without its ending.</summary>
    private static IEnumerable<string> StemsOf(string words) =>
        new string([.. words.Select(letter => char.IsLetterOrDigit(letter) ? char.ToLowerInvariant(letter) : ' ')])
            .Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(word => !Small.Contains(word)).Select(StemOf);

    /// <summary>
    /// The word without the ending of what goes on now: "sits" and "sitting" both give "sit". It may give half a word,
    /// which is fine to compare by.
    /// </summary>
    private static string StemOf(string word)
    {
        var stem = word switch
        {
            { Length: > 5 } when word.EndsWith("ing", StringComparison.Ordinal) => word[..^3],
            { Length: > 3 } when word.EndsWith('s') => word[..^1],
            _ => word
        };
        stem = stem.Length > 3 ? stem.TrimEnd('e') : stem;
        return stem.Length > 3 && stem[^1] == stem[^2] ? stem[..^1] : stem;
    }
}
