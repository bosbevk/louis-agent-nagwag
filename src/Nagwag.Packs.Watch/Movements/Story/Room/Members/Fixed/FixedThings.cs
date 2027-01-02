namespace Nagwag.Packs.Watch.Movements.Story.Room.Members.Fixed;

/// <summary>
/// What belongs to the place itself, such as a fence or a gate. It stays in the scene, and that it stands there is news
/// to nobody.
/// </summary>
internal static class FixedThings
{
    private static readonly HashSet<string> Names =
    [
        .. ComparedWords.StemsOf("""
            fence gate wall hedge door window palisade railing path pavement road street driveway tree bush pole post
            house building garage roof bridge shutter barrier lock latch ground sidewalk kerb lawn grass garden yard sky
            """)
    ];

    /// <summary>The words that say that such a thing isn't as it was, beside those for how it stands.</summary>
    private static readonly HashSet<string> Changed = ListWords("""
        opens opening closes closing breaks moves moving missing gone fallen falls falling swings swinging slides
        sliding burns burning fire flames smoke
        """);

    /// <summary>The words that say no more of it than that it is there.</summary>
    private static readonly HashSet<string> OnlyThere = ListWords("""
        is are was were has have been be being appears appear seems seem looks look stands stand standing remains
        stays shown seen visible present view there here now still also again clearly partially partly slightly wide
        fully half currently to like it its a an the left right middle
        """);

    /// <summary>The words after which only a place is named.</summary>
    private static readonly HashSet<string> Places =
        ListWords("in on at by near behind beside between across along over under against from of around");

    /// <summary>The words after which something else may be named.</summary>
    private static readonly HashSet<string> Joins = ListWords("and with but while where as , ; .");

    /// <summary>
    /// The kind of fixed thing that a name or a line is about, such as "gate" for "metal gate is visible". None when it
    /// is about anything else, or says something of it that isn't understood.
    /// </summary>
    public static string? FindKind(string words)
    {
        string? kind = null;
        var part = new List<string>();
        foreach (var word in WordsOf(words).Append("."))
        {
            if (!Joins.Contains(word))
            {
                part.Add(word);
                continue;
            }

            if (part.Count > 0 && !TryReadPart(part, ref kind)) return null;
            part.Clear();
        }

        return kind;
    }

    /// <summary>Whether these words say that such a thing isn't as it was, or how it stands.</summary>
    public static bool SayChange(string words) =>
        WordsOf(words).Any(Changed.Contains) || StandingWays.ListIn(words).Any();

    /// <summary>Reads one part of a line; not when it names or says something else.</summary>
    private static bool TryReadPart(List<string> part, ref string? kind)
    {
        var at = part.FindIndex(IsName);
        // "A box near the gate" is about the box, and "a dog jumps the gate" about the dog.
        if (at >= 0 && part.Take(at).Any(word => Places.Contains(word) || IsDeed(word))) return false;

        // The last name counts, since a garage door is a door.
        while (at >= 0 && at + 1 < part.Count && IsName(part[at + 1])) at++;
        if (at >= 0) kind ??= ComparedWords.FirstOf(part[at]);
        return part.Skip(at + 1).TakeWhile(word => !Places.Contains(word)).All(word =>
            OnlyThere.Contains(word) || SayChange(word));
    }

    private static bool IsName(string word) => Names.Contains(ComparedWords.FirstOf(word));

    /// <summary>Whether this is what somebody does, and not what a thing is like.</summary>
    private static bool IsDeed(string word) =>
        word is "is" or "are" || word.EndsWith("ing", StringComparison.Ordinal) ||
        (word.Length > 3 && word[^1] == 's' && word[^2] != 's');

    /// <summary>The words in small letters, with what ends a part as a word of its own.</summary>
    private static string[] WordsOf(string words) =>
        words.ToLowerInvariant().Replace(",", " , ").Replace(";", " ; ").Replace(".", " . ")
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

    private static HashSet<string> ListWords(string words) =>
        [.. words.Split([' ', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries)];
}
