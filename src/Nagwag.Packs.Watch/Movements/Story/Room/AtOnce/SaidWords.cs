using Nagwag.Packs.Watch.Movements.Story.Room.Members;

namespace Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;

/// <summary>
/// What a model said, word by word and in its order, each as it was written and without its ending. A comma or a full
/// stop is a word of its own here, since what it parts doesn't belong together.
/// </summary>
internal sealed class SaidWords
{
    private const string Stop = ",";

    private readonly string[] _raw;
    private readonly string[] _stems;

    /// <summary>These words.</summary>
    public SaidWords(string said)
    {
        var parted = said.ToLowerInvariant().SelectMany(letter => letter switch
        {
            // "Can't" is one word.
            '\'' or '’' => "",
            '-' or '/' or '_' => " ",
            _ when char.IsLetterOrDigit(letter) || char.IsWhiteSpace(letter) => $"{letter}",
            _ => $" {Stop} "
        });
        _raw = new string([.. parted]).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        _stems = [.. _raw.Select(StemOf)];
    }

    /// <summary>How many there are.</summary>
    public int Count => _raw.Length;

    /// <summary>The word at this place as it was written; empty past either end.</summary>
    public string RawAt(int at) => _raw.ElementAtOrDefault(at) ?? "";

    /// <summary>The word at this place without its ending; empty past either end.</summary>
    public string StemAt(int at) => _stems.ElementAtOrDefault(at) ?? "";

    /// <summary>The places of the words that are one of these.</summary>
    public IEnumerable<int> PlacesOf(IReadOnlySet<string> stems) =>
        Enumerable.Range(0, Count).Where(at => stems.Contains(_stems[at]));

    /// <summary>
    /// A word without its ending, such as "climb" for "climbs", "climbing" and "climbed". It may give half a word,
    /// which is fine to compare by.
    /// </summary>
    public static string StemOf(string word)
    {
        var bare = word.Length > 4 && word.EndsWith("ed", StringComparison.Ordinal) ? word[..^2] : word;
        return ComparedWords.StemsOf(bare).FirstOrDefault(word);
    }
}
