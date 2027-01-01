namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Naming;

/// <summary>
/// Says a name once where an agent wrote it beside its own id: "The metal gate, the metal gate, is open" becomes "The
/// metal gate is open".
/// </summary>
internal static class DoubledName
{
    private const string Article = "the ";

    /// <summary>These words with this name said once wherever it stands twice in a row.</summary>
    public static string Mend(string words, string name)
    {
        var bare = name.StartsWith(Article, StringComparison.OrdinalIgnoreCase) ? name[Article.Length..] : name;
        for (var at = 0; (at = words.IndexOf(bare, at, StringComparison.OrdinalIgnoreCase)) >= 0;)
        {
            var end = at + bare.Length;
            if (IsWhole(words, at, end) && FindEndOfSecond(words, end, bare) is { } second)
                words = $"{words[..end]}{words[second..]}";
            else
                at = end;
        }

        return words;
    }

    /// <summary>Where the same name ends that stands right behind this place; none when none does.</summary>
    private static int? FindEndOfSecond(string words, int from, string bare)
    {
        var at = from;
        while (at < words.Length && " ,(".Contains(words[at])) at++;
        var between = words[from..at];
        if (string.Compare(words, at, Article, 0, Article.Length, StringComparison.OrdinalIgnoreCase) == 0)
            at += Article.Length;

        var end = at + bare.Length;
        if (between.Length == 0 || end > words.Length || !IsWhole(words, at, end) ||
            string.Compare(words, at, bare, 0, bare.Length, StringComparison.OrdinalIgnoreCase) != 0) return null;

        // The comma or the bracket behind it belongs to the one before it.
        var closes = between.Contains('(') ? ')' : ',';
        return end < words.Length && words[end] == closes && between.Trim().Length > 0 ? end + 1 : end;
    }

    private static bool IsWhole(string words, int at, int end) =>
        (at == 0 || !char.IsLetterOrDigit(words[at - 1])) &&
        (end == words.Length || !char.IsLetterOrDigit(words[end]));
}
