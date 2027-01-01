using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.People;

/// <summary>Which of a picture's people an AI's words call by their name, and how surely.</summary>
/// <param name="words">The words as the person reads them.</param>
internal sealed partial class NamesSaid(string words)
{
    /// <summary>What follows no name: another figure, or the rest of a longer number.</summary>
    private const string End = @"(?!\w|[.,:]\d)";

    /// <summary>What stands between somebody and their clothes: "the woman in the", "a person wearing a".</summary>
    private const string Dressed =
        @"\b(?:man|woman|child|person|somebody|someone|one)\s+(?:in|wearing)\s+(?:an?\s+|the\s+)?";

    /// <summary>Whether they name this person. Nobody without a number has a name: any man may be "a man".</summary>
    public bool Has(SeenPerson person) => person.Number is not null && HasName(person.TellName());

    /// <summary>Whether this name stands in them, such as "man 1".</summary>
    public bool HasName(string name) => Finds(words, $@"\b{name}{End}");

    /// <summary>Whether they call this person by name or by their clothes, as "the man in the blue shirt".</summary>
    public bool HasInClothes(SeenPerson person) => IsCalled(words, person);

    /// <summary>
    /// Whether they say somewhere that somebody only looks like this person, by their name or as the one of before.
    /// </summary>
    /// <param name="person">The person.</param>
    /// <param name="isAlone">Whether the picture shows nobody else, so the words can mean nobody else.</param>
    public bool SaysLooksLike(SeenPerson person, bool isAlone) =>
        Finds(words, $@"\blook(?:s|ed|ing)?\s+like\s+{person.TellName()}{End}") ||
        words.Split(['.', '!', '?', ';']).Any(sentence =>
            LikeOneOfBefore.IsMatch(sentence) && (isAlone || IsCalled(sentence, person)));

    private static bool IsCalled(string said, SeenPerson person)
    {
        if (person.Number is not null && Finds(said, $@"\b{person.TellName()}{End}")) return true;

        var worn = person.Looks.TellClothing();
        // "In black" has its own "in".
        if (worn.StartsWith("in ", StringComparison.Ordinal)) worn = worn[3..];
        return worn.Length > 0 && Finds(said, $@"{Dressed}{worn}\b");
    }

    /// <summary>Whether this stands in them, in capitals or not. A name holds nothing but a word and figures.</summary>
    private static bool Finds(string said, string pattern) =>
        Regex.IsMatch(said, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>"Who looks like the one seen before", and not "looks like rain, as before".</summary>
    [GeneratedRegex("""
        \blook(?:s|ed|ing)?\s+like\s+
        (?:the\s+(?:same\s+)?(?:one|man|woman|child|person)|somebody|someone)\b.*\bbefore\b
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant |
             RegexOptions.NonBacktracking)]
    private static partial Regex LikeOneOfBefore { get; }
}
