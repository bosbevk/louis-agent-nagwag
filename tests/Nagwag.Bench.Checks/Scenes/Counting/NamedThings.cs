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

    /// <summary>How many of the groups this answer names and this scene doesn't.</summary>
    public static int CountInvented(string answer, string scene)
    {
        // "No bag" tells of no bag.
        var said = WordsOf(Denied.Replace(answer, " "));
        var known = WordsOf(scene);
        return Groups.Count(group => group.Any(said.Contains) && !group.Any(known.Contains));
    }

    private static HashSet<string> WordsOf(string text) =>
        [.. Word.Matches(text).Select(word => word.Value.ToLowerInvariant())];

    [GeneratedRegex(@"\b(?:no|not|without)\s+(?:an?\s+|any\s+)?\w+", RegexOptions.IgnoreCase)]
    private static partial Regex Denied { get; }

    [GeneratedRegex("[A-Za-z]+")]
    private static partial Regex Word { get; }
}
