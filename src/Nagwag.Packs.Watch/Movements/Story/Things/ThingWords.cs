using System.Text.RegularExpressions;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Open;

namespace Nagwag.Packs.Watch.Movements.Story.Things;

/// <summary>
/// Finds the things on the safety list in a model's words. Only our own word for a thing goes on from here, so nothing
/// a model wrote does.
/// </summary>
internal static class ThingWords
{
    /// <summary>
    /// What says of the word after it that it isn't there: "no knife", "isn't holding a bat". A "but" ends that, as in
    /// "no knife but a bat".
    /// </summary>
    private const string Denied = @"(?<!\b(?:no|not|without|never|\w+n't)\s+(?:(?!but\b)\w+\s+){0,3})";

    private static readonly IReadOnlyList<(WatchedThing Thing, string OurWord, Regex Finds)> All =
        [.. Enum.GetValues<WatchedThing>().Select(Read)];

    /// <summary>The things these words name as being there, each once.</summary>
    public static IReadOnlyList<WatchedThing> FindIn(string words)
    {
        var plain = words.Replace('\u2019', '\'');
        return [.. All.Where(one => one.Finds.IsMatch(plain)).Select(one => one.Thing)];
    }

    /// <summary>What the person reads for it.</summary>
    public static string NameOf(WatchedThing thing) => All.First(one => one.Thing == thing).OurWord;

    /// <summary>One entry of the list: its first word is ours, and any of them finds it, only as whole words.</summary>
    private static (WatchedThing, string, Regex) Read(WatchedThing thing)
    {
        var spellings = MessageText.Format(thing).Split(", ");
        var any = string.Join('|', spellings.Select(word => word.Replace(" ", @"[\s-]+", StringComparison.Ordinal)));
        return (thing, spellings[0],
            new Regex($@"{Denied}\b(?:{any})\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));
    }
}
