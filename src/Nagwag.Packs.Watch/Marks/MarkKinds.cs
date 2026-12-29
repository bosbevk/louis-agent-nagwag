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
               (OtherWords.Contains(words[^1]) || People.Any(kind => kind.Wire() == words[^1]));
    }
}
