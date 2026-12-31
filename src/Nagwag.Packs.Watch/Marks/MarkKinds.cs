using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Marks;

/// <summary>What a kind of mark says of what it is round.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public static class MarkKinds
{
    /// <summary>The kinds that are somebody.</summary>
    private static readonly MarkKind[] People = [MarkKind.Person, MarkKind.Man, MarkKind.Woman, MarkKind.Child];

    /// <summary>What else a model calls somebody.</summary>
    private static readonly string[] OtherWords = ["boy", "girl", "baby", "adult", "somebody", "someone"];

    /// <summary>What more may mean somebody inside a sentence.</summary>
    private static readonly string[] WordsInASentence =
    [
        "people", "men", "women", "children", "babies", "anybody", "anyone", "human", "figure", "face", "silhouette"
    ];

    /// <summary>Whether this kind is somebody.</summary>
    public static bool IsPerson(this MarkKind kind) => People.Contains(kind);

    /// <summary>
    /// Whether this is what somebody is called, such as "man" or "a small child". What has more words around it is a
    /// thing of theirs, such as "bag of the man".
    /// </summary>
    public static bool IsPersonsName(string name)
    {
        var words = name.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length is > 0 and <= 3 && !words.Contains("of") &&
               IsAPersonsWord(words[^1]);
    }

    /// <summary>
    /// Whether any word here may mean a person, one or several. That it says nobody is there isn't looked at, so
    /// "no person" does too.
    /// </summary>
    public static bool MayMeanAPerson(string words) =>
        new string([.. words.Select(letter => char.IsLetter(letter) ? char.ToLowerInvariant(letter) : ' ')])
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Any(word => IsInASentence(word) || (word.EndsWith('s') && IsInASentence(word[..^1])));

    private static bool IsInASentence(string word) => IsAPersonsWord(word) || WordsInASentence.Contains(word);

    private static bool IsAPersonsWord(string word) =>
        OtherWords.Contains(word) || People.Any(kind => kind.Wire() == word);
}
