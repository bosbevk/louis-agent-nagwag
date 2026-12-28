using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Packs.Watch.People;

/// <summary>
/// Keeps a name nobody was given from the person: in an AI's words it loses its number, so "man 7" becomes "man". The
/// rest of what it says stays as it is, at once, since asking it again would make them wait.
/// </summary>
/// <remarks>
/// A name is an English word, a space and figures, with nothing after them that makes them an age, a count, a time or a
/// distance. In doubt it is no name, since the person may need the number.
/// </remarks>
/// <param name="people">Knows which names were given.</param>
internal sealed partial class NameWall(PeopleInThisChat people)
{
    /// <summary>The words that name one person or several.</summary>
    private const string Words = "man|woman|child|person|men|women|children|people|persons";

    /// <summary>What a number counts or measures when it stands before this.</summary>
    private const string Unit =
        @"(?:%|(?:years?|months?|weeks?|days?|hours?|minutes?|seconds?|times?|metres?|meters?|m|cm|km|kg|feet|foot|" +
        @"ft|yards?|miles?|steps?|paces?|doors?|houses?|am|pm|o'clock|or\s+so|or\s+more)\b)";

    /// <summary>Whole figures.</summary>
    private const string Number = @"(?<number>\d+)(?!\w)";

    /// <summary>What joins the numbers of several.</summary>
    private const string Between = @"(?<between>\s*,\s*(?:and\s+)?|\s+(?:and|or)\s+)";

    /// <summary>What follows a later number that is one of the names, and not a count of something else.</summary>
    private const string EndsAName =
        @"(?=\s*(?:$|[;!?)]|[.,](?!\d))|\s+(?:and|or|are|were|is|was|have|has|both|wait|stand|sit|walk|run|try|look|" +
        @"leave|left|came|come|go|went|at|in|on|by|near|with|behind|outside)\b)";

    /// <summary>What makes the figures before it no name: more figures, or what they count or measure.</summary>
    private const string NoName =
        @"(?!\s*" + Unit + @"|[.,:]\d|\s*[-\u2013]\s*\d|\s+\d|\s+(?:or|to)\s+\d|" +
        @"\s*(?:,|&|\s(?:and|or))\s*\d+\s*" + Unit + ")";

    /// <summary>These words, with the number taken off each name that nobody was given.</summary>
    public string TakeOut(string words) => Names().Replace(words, KeepGiven);

    /// <summary>The word with those of its numbers that somebody was given.</summary>
    private string KeepGiven(Match name)
    {
        var word = name.Groups["word"].Value;
        var numbers = name.Groups["number"].Captures;
        var between = name.Groups["between"].Captures;
        var kept = new StringBuilder(word);
        for (var at = 0; at < numbers.Count; at++)
        {
            // Behind "man 1 and" there may be a woman's number.
            var allowed = at == 0 ? WordsOf(word) : Enum.GetValues<PersonWord>();
            if (!IsGiven(numbers[at].Value, allowed)) continue;

            kept.Append(kept.Length == word.Length ? " " : between[at - 1].Value).Append(numbers[at].Value);
        }

        return kept.ToString();
    }

    /// <summary>Whether somebody was given this number with one of these words.</summary>
    private bool IsGiven(string figures, IReadOnlyList<PersonWord> allowed) =>
        int.TryParse(figures, NumberStyles.None, CultureInfo.InvariantCulture, out var number) &&
        allowed.Any(word => people.HasGiven(word, number));

    /// <summary>What somebody may have been called to be named with this word.</summary>
    private static IReadOnlyList<PersonWord> WordsOf(string word) => word.ToLowerInvariant() switch
    {
        "man" or "men" => [PersonWord.Man],
        "woman" or "women" => [PersonWord.Woman],
        "child" or "children" => [PersonWord.Child],
        "person" => [PersonWord.Person],
        _ => Enum.GetValues<PersonWord>()
    };

    // The numbers are taken together or not at all, so what follows the last of them counts for each.
    [GeneratedRegex($@"\b(?<word>{Words})\s(?>{Number}(?:{Between}{Number}{EndsAName})*){NoName}",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Names();
}
