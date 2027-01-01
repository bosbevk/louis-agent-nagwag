using LouisAgent.Choices;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Reading.Story.Others;

/// <summary>
/// Knows a name that says no kind, such as "unknown" or "white object". A small model writes one when it can't tell
/// what it sees.
/// </summary>
internal static class UnknownNames
{
    private static readonly char[] Between = [' ', ',', '.', '(', ')', '_'];

    /// <summary>The words that say the kind isn't known.</summary>
    private static readonly HashSet<string> Unknown = new(StringComparer.OrdinalIgnoreCase)
    {
        "unknown", "unidentified", "unidentifiable", "unrecognized", "unrecognised", "unrecognizable", "unclear",
        "undetermined", "unspecified", "n/a"
    };

    /// <summary>The words that could be anything.</summary>
    private static readonly HashSet<string> Anything = new(StringComparer.OrdinalIgnoreCase)
        { "object", "objects", "thing", "things", "something", "item", "items", "other", "shape" };

    /// <summary>What may stand beside those and names no kind either.</summary>
    private static readonly HashSet<string> Beside = new(
    [
        "a", "an", "the", "some", "light", "dark", "type", "kind", "of",
        .. Enum.GetValues<ClothingColour>().Select(colour => colour.Wire()),
        .. Enum.GetValues<OtherSize>().Select(size => size.Wire())
    ], StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether this is a name that nobody can tell the kind by. No name at all is none of those.</summary>
    public static bool IsOne(string name)
    {
        var words = WordsOf(name);
        return words.Any(word => Unknown.Contains(word) || Anything.Contains(word)) &&
               words.All(word => Unknown.Contains(word) || Anything.Contains(word) || Beside.Contains(word));
    }

    /// <summary>The name without the words that say it isn't known: "unknown vehicle" is a vehicle.</summary>
    public static string LeaveOut(string name) => WordsOf(name).Any(Unknown.Contains)
        ? string.Join(' ', WordsOf(name).Where(word => !Unknown.Contains(word)))
        : name;

    private static string[] WordsOf(string name) => name.Split(Between, StringSplitOptions.RemoveEmptyEntries);
}
