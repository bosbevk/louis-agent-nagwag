using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.People;

/// <summary>Which of a picture's people an AI's words call by their name, and how surely.</summary>
/// <param name="words">The words as the person reads them.</param>
internal sealed class NamesSaid(string words)
{
    /// <summary>What follows no name: another figure, or the rest of a longer number.</summary>
    private const string End = @"(?!\w|[.,:]\d)";

    /// <summary>Whether they name this person. Nobody without a number has a name: any man may be "a man".</summary>
    public bool Has(SeenPerson person) => person.Number is not null && HasName(person.TellName());

    /// <summary>Whether this name stands in them, such as "man 1".</summary>
    public bool HasName(string name) => Finds($@"\b{name}{End}");

    /// <summary>Whether they say somewhere that somebody only looks like this person.</summary>
    public bool SaysLooksLike(SeenPerson person) =>
        Finds($@"\blook(?:s|ed|ing)?\s+like\s+{person.TellName()}{End}");

    /// <summary>Whether this stands in them, in capitals or not. A name holds nothing but a word and figures.</summary>
    private bool Finds(string pattern) =>
        Regex.IsMatch(words, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}
