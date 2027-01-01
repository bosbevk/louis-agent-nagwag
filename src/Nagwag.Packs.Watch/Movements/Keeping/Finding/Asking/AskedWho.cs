namespace Nagwag.Packs.Watch.Movements.Keeping.Finding.Asking;

/// <summary>
/// Whom a question is about, in its own words: "the man in the blue shirt" of "what was the man in the blue shirt
/// holding?". What it asks of them is left out, since that is what nobody knows yet.
/// </summary>
internal static class AskedWho
{
    /// <summary>What it asks of them. Who it is about stands before the last of these.</summary>
    private static readonly HashSet<string> Verbs = new(StringComparer.OrdinalIgnoreCase)
    {
        "carried", "carry", "carrying", "did", "do", "doing", "held", "hold", "holding", "wear", "wearing", "wore"
    };

    /// <summary>Words of a question that say nothing of how somebody looks.</summary>
    private static readonly HashSet<string> Asking = new(StringComparer.OrdinalIgnoreCase)
    {
        "can", "could", "hand", "hands", "has", "have", "had", "he", "her", "him", "his", "is", "it", "know", "last",
        "me", "night", "please", "s", "say", "see", "she", "tell", "the", "their", "them", "there", "they", "up", "to",
        "was", "were", "what", "when", "which", "yesterday", "you"
    };

    /// <summary>Words that only join others.</summary>
    private static readonly HashSet<string> Joining = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "an", "and", "in", "of", "on", "or", "that", "who", "with"
    };

    /// <summary>The words that say who it is; empty when it names nobody, as "he" does.</summary>
    public static string Read(string question)
    {
        var letters = question.Select(letter => char.IsLetterOrDigit(letter) ? letter : ' ').ToArray();
        List<string> words = [.. new string(letters).Split(' ', StringSplitOptions.RemoveEmptyEntries)];
        var verb = words.FindLastIndex(Verbs.Contains);
        var before = verb < 0 ? words : words[..verb];
        List<string> who = [.. before.Where(word => !Asking.Contains(word) && !Verbs.Contains(word))];
        return who.TrueForAll(Joining.Contains) ? "" : string.Join(' ', who);
    }
}
