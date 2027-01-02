using System.Text.RegularExpressions;

namespace Nagwag.Bench.Cli.Telling.Names;

/// <summary>
/// Names somebody once in a sentence, in whatever order a model named them twice: "woman 1 is a woman in a blue dress
/// walking" is "woman 1 is walking", since her name says what she wears.
/// </summary>
internal static partial class TwiceNamed
{
    private const RegexOptions Options =
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant;

    /// <summary>"Man 2", with his number.</summary>
    private const string Name = @"(?<name>\b(?:man|woman|child)\s(?<number>\d{1,3})\b)";

    /// <summary>"An adult man in an orange jacket", with what he wears.</summary>
    private const string Described = """
        (?<described>\b(?:an?|the)\s+(?:(?:adult|new|young)\s+)*(?:man|woman|child|person)\s+
           (?:who\s+is\s+)?(?:wearing|dressed\s+in|in)\s+(?:an?\s+|the\s+)?(?<worn>[a-z][a-z\ -]{0,40}?))
        """;

    /// <summary>These words with everybody named once.</summary>
    /// <param name="words">What the AI or the program wrote, with the program's numbers.</param>
    /// <param name="findClothes">What somebody with this number wears; empty when nobody knows.</param>
    public static string Mend(string words, Func<string, string> findClothes)
    {
        var told = PersonBefore.Replace(words, found => StartAs(found.Value, found.Groups["name"].Value));
        told = PersonTwice.Replace(told, "${first}");
        told = PersonThen.Replace(told, found => StartAs(found.Value, found.Groups["described"].Value));
        told = Before.Replace(told, found =>
            StartAs(found.Value, found.Groups[IsSame(found, findClothes) ? "name" : "described"].Value));
        told = AndMore.Replace(told, found => IsSame(found, findClothes) ? TellMore(found) : found.Value);
        told = ThingTwice.Replace(told, "${thing}");
        return IsDescribed.Replace(told, found => TellOnce(found, findClothes));
    }

    /// <summary>Whether the name says these clothes already.</summary>
    private static bool IsSame(Match found, Func<string, string> findClothes)
    {
        var clothes = findClothes(found.Groups["number"].Value);
        // "In black" has its own "in".
        if (clothes.StartsWith("in ", StringComparison.Ordinal)) clothes = clothes[3..];
        return clothes.Equals(found.Groups["worn"].Value, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>"Man 1, in a cap,", of somebody whose jacket his name says.</summary>
    private static string TellMore(Match found)
    {
        var (article, more) = (found.Groups["article"].Value, found.Groups["more"].Value);
        if (article.Length == 0 && !more.EndsWith('s')) article = "a ";
        return $"{found.Groups["name"].Value}, in {article}{more},";
    }

    /// <summary>
    /// One whose clothes differ from their name's keeps both, since that may be news; one whose clothes the name
    /// doesn't say is called by them.
    /// </summary>
    private static string TellOnce(Match found, Func<string, string> findClothes)
    {
        var isUnknown = findClothes(found.Groups["number"].Value).Length == 0;
        if (!isUnknown && !IsSame(found, findClothes)) return found.Value;

        var who = isUnknown
            ? StartAs(found.Value, found.Groups["described"].Value)
            : found.Groups["name"].Value;
        var verb = found.Groups["verb"].Value;
        if (found.Groups["acts"].Success) return $"{who} ";
        if (found.Groups["also"].Success) return $"{who}{verb} ";
        // With nothing behind the clothes, all it says is that they are there.
        return found.Groups["goes"].Success ? $"{who}{verb}" : $"{who}{verb} there";
    }

    /// <summary>These words, with a capital letter where the ones they stand for had one.</summary>
    private static string StartAs(string before, string words) =>
        char.IsUpper(before[0]) ? $"{char.ToUpperInvariant(words[0])}{words[1..]}" : words;

    /// <summary>"The person man 1" and "a new person, man 1,", and not "the person near man 1".</summary>
    [GeneratedRegex($@"\b(?:an?|the)\s+(?:new\s+)?person(?:\s+{Name}|,\s+{Name},?)", Options)]
    private static partial Regex PersonBefore { get; }

    /// <summary>"A new person, person 2,", and not "a new person and person 2".</summary>
    [GeneratedRegex(@"(?<first>\b(?:an?|another|the)\s+(?:new\s+|other\s+)?person)(?:,\s+person\s\d{1,3}\b,?|
                      \s+\(person\s\d{1,3}\))", Options)]
    private static partial Regex PersonTwice { get; }

    /// <summary>"Person 2, a new person in an orange jacket,", and not "person 2, a dog and a cat".</summary>
    [GeneratedRegex(
        @"\bperson\s\d{1,3},\s+(?<described>an?\s+(?:new\s+)?person\b[^,.;!?]*)(?:,|(?=[.;!?]|$))", Options)]
    private static partial Regex PersonThen { get; }

    /// <summary>"The white van, the van," and "the van, a white van,", and not "the van, the gate".</summary>
    [GeneratedRegex("""
        (?:\b(?<thing>(?:an?|the)\s+(?:[a-z]+\s+){0,2}?(?<last>(?!(?:man|woman|child|person)\b)[a-z]+)),?\s+the\s+
              \k<last>\b |
           \bthe\s+(?<last>(?!(?:man|woman|child|person)\b)[a-z]+),\s+(?<thing>an?\s+[a-z]+\s+\k<last>)\b),?
        """, Options)]
    private static partial Regex ThingTwice { get; }

    /// <summary>"A woman in a blue dress, woman 1,", and not "a woman in a blue dress and man 2".</summary>
    [GeneratedRegex($@"{Described}(?:,\s+(?:the\s+)?{Name},?|\s+\((?:the\s+)?{Name}\))(?!')", Options)]
    private static partial Regex Before { get; }

    /// <summary>"Man 1, a man in an orange jacket and cap,", and not "man 1, a man in an orange jacket,".</summary>
    [GeneratedRegex($$"""
        {{Name}},\s+(?:who\s+(?:looks\s+like|is|was)\s+)?{{Described}}\s+and\s+(?<article>an?\s+)?
        (?<more>(?!(?:an?|the|man|woman|child|person|is|who)\b)[a-z]+(?:\s(?!in\b)[a-z]+)?),
        """, Options)]
    private static partial Regex AndMore { get; }

    /// <summary>"Woman 1 is a woman in a blue dress walking", and not "woman 1 is walking".</summary>
    [GeneratedRegex($$"""
        {{Name}}(?<verb>\s+(?:is|was)(?:\s+now|\s+still)?)\s+{{Described}}
        (?:(?<also>\s(?:who|and)\sis\s)|(?<acts>\swho\s)|
           (?=(?<goes>\s(?:\w+ing|at|on|in|near|by|behind|beside|next|with)\b))|(?=\s*(?:[,.;!?]|$|and\b)))
        """, Options)]
    private static partial Regex IsDescribed { get; }
}
