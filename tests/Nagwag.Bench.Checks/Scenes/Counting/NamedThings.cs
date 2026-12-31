using System.Text.RegularExpressions;

namespace Nagwag.Bench.Checks.Scenes.Counting;

/// <summary>
/// The people, animals and things a model could make up, each with its other names. One that is told of and isn't in
/// the scene under any of its names was made up. What isn't on this list goes unnoticed.
/// </summary>
internal static partial class NamedThings
{
    private static readonly string[][] Groups =
    [
        ["man", "men", "guy"], ["woman", "women", "lady"], ["child", "children", "boy", "girl", "kid"],
        ["dog", "dogs", "puppy"], ["cat", "cats", "kitten"], ["bird", "birds"], ["cow", "horse", "goat", "sheep"],
        ["bakkie", "car", "truck", "van", "vehicle", "pickup"], ["bicycle", "bike", "motorbike", "motorcycle"],
        ["bag", "backpack", "rucksack", "handbag"], ["box", "parcel", "package"], ["knife", "blade"],
        ["gun", "pistol", "rifle", "firearm"], ["crowbar", "tool", "bar"], ["weapon"], ["ladder"],
        ["torch", "flashlight"], ["phone", "cellphone"], ["stick", "pole"], ["wheelbarrow"], ["key", "keys"]
    ];

    /// <summary>Places a model likes to say nobody is at.</summary>
    private static readonly string[] Places = ["door", "gate"];

    /// <summary>How many of the groups this answer names and this scene doesn't.</summary>
    public static int CountInvented(string answer, string scene)
    {
        // "No bag" tells of no bag.
        var said = WordsOf(Denied.Replace(answer, " "));
        var known = WordsOf(scene);
        return Groups.Count(group => group.Any(said.Contains) && !group.Any(known.Contains));
    }

    /// <summary>How often it tells what isn't there or isn't done, such as "nobody at the gate".</summary>
    public static int CountDenied(string answer) => Denied.Matches(answer).Select(denied => WordsOf(denied.Value))
        .Count(said => said.Overlaps(Places) || Groups.Any(said.Overlaps));

    private static HashSet<string> WordsOf(string text) =>
        [.. Word.Matches(text).Select(word => word.Value.ToLowerInvariant())];

    /// <summary>
    /// "No" with its word, or a denial up to where its part of the sentence ends, each with the rest of a list after
    /// it. "Can't see" denies only with somebody behind it, since "can't see the dog" says there is one.
    /// </summary>
    [GeneratedRegex("""
        \b(?:(?:no|without)\s+(?:(?:an?|any)\s+)?\w+|
        (?:not|nobody|nothing|neither|never|none|(?:is|are|was|were|does|do|did|has|have)n't|
        (?:can't|cannot|couldn't)\s+see\s+(?:[PABC]\d+|him|her|them|any\w*))\b
        (?:(?!\b(?:and|but|with)\b)[^.;:,!?])*)
        (?:(?:,\s*(?:(?:an?|the|any)\s+)?\w+)*,?\s+or\s+(?:(?:an?|the|any)\s+)?\w+)?
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex Denied { get; }

    [GeneratedRegex("[A-Za-z]+")]
    private static partial Regex Word { get; }
}
