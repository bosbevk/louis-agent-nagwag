using System.Globalization;
using System.Text.RegularExpressions;
using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Packs.Watch.People;

/// <summary>
/// Keeps a name nobody was given from the person: in an AI's words it loses its number, so "man 7" becomes "man". The
/// rest of what it says stays as it is, at once, since asking it again would make them wait.
/// </summary>
/// <remarks>It knows a name by its English word and the figures after it.</remarks>
/// <param name="people">Knows which names were given.</param>
internal sealed partial class NameWall(PeopleInThisChat people)
{
    /// <summary>The words that name one person.</summary>
    private const string One = "man|woman|child|person";

    /// <summary>The words that name several, each of whom has a number after it.</summary>
    private const string Several = "men|women|children|people|persons";

    /// <summary>What may stand between a word and its number.</summary>
    private const string Gap = @"[\s#-]*(?:(?:number|nr|no)\b\.?\s*)?";

    /// <summary>What may stand between the numbers of several.</summary>
    private const string Between = @"(?:\s*[,&]\s*(?:and\s+)?|\s+(?:and|or)\s+)";

    /// <summary>A whole number that counts or measures nothing, as an age or a distance does.</summary>
    private const string Number =
        @"(?<number>\d+)(?![.,:]?\d)(?!\s*(?:%|(?:years?|months?|metres?|meters?|m|cm|km|feet|foot|ft|steps?|paces?|" +
        @"minutes?|hours?|times?)\b))";

    /// <summary>These words, with the number taken off each name that nobody was given.</summary>
    public string TakeOut(string words) =>
        Names().Replace(words, name => IsGiven(name) ? name.Value : name.Groups["word"].Value);

    /// <summary>Whether everybody named here was given just that name.</summary>
    private bool IsGiven(Match name)
    {
        var allowed = WordsOf(name.Groups["word"].Value);
        return name.Groups["number"].Captures.All(given =>
            int.TryParse(given.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) &&
            allowed.Any(word => people.HasGiven(word, number)));
    }

    /// <summary>What somebody may have been called to be named with this word.</summary>
    private static IReadOnlyList<PersonWord> WordsOf(string word) => word.ToLowerInvariant() switch
    {
        "man" or "men" => [PersonWord.Man],
        "woman" or "women" => [PersonWord.Woman],
        "child" or "children" => [PersonWord.Child],
        "person" => [PersonWord.Person],
        _ => Enum.GetValues<PersonWord>()
    };

    [GeneratedRegex(
        $@"\b(?:(?<word>{One}){Gap}{Number}|(?<word>{Several}){Gap}{Number}(?:{Between}{Number})*)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Names();
}
