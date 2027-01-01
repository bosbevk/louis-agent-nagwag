using System.Text.RegularExpressions;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding;

/// <summary>
/// Leaves of an AI's words the sentences that tell the person something, once the program told them of the same look.
/// What somebody wears, which things are there and where they stand is in the scene and is no news, and neither is what
/// couldn't be seen.
/// </summary>
/// <remarks>A sentence stays whole or goes whole, so none is ever left broken. In doubt it stays.</remarks>
internal static partial class NewSentences
{
    /// <summary>Words that say who or where, or that somebody is there at all, and nothing of what happens.</summary>
    private static readonly HashSet<string> Idle =
    [
        .. ComparedWords.StemsOf("""
            man woman child person people somebody someone they them he she him it one two both other another different
            same adult there here who which that this while as by next near beside behind looks like seems appears may
            maybe wearing wears dressed has have was were been present visible currently left right middle side scene
            picture photo view new nothing changed parked
            """)
    ];

    /// <summary>What somebody does who does nothing else, which is no news of whoever still does it.</summary>
    private static readonly HashSet<string> Resting =
        [.. ComparedWords.StemsOf("stand standing stands sit sitting sits stay stays")];

    /// <summary>The words that say somebody still does something.</summary>
    private static readonly HashSet<string> Going =
        [.. ComparedWords.StemsOf("still continue continues remain remains")];

    /// <summary>These words without the sentences that only say again what the person read or can't be seen.</summary>
    /// <param name="words">The AI's words.</param>
    /// <param name="told">What the program told of this look, as an AI and as a person reads it.</param>
    /// <param name="look">The look, which has how everybody and everything looks.</param>
    public static string Keep(string words, string told, RoomLook look)
    {
        var known = ComparedWords.StemsOf($"{told} {TellLooks(look)}").Concat(Idle).ToHashSet();
        var kept = "";
        foreach (var part in Ends.Split(words.Trim()).Where(IsNews))
        {
            // Half a sentence that stands by itself now is a whole one.
            var isHalf = kept.EndsWith(';');
            if (kept.Length > 0) kept += ' ';
            kept += isHalf ? part : $"{char.ToUpperInvariant(part[0])}{part[1..]}";
        }

        return kept.EndsWith(';') ? $"{kept[..^1]}." : kept;

        bool IsNews(string part)
        {
            if (Unseen.IsMatch(part)) return false;

            var goesOn = GoesOn.IsMatch(part);
            return ComparedWords.StemsOf(part).Any(stem => !known.Contains(stem) &&
                !(goesOn && (Resting.Contains(stem) || Going.Contains(stem))) && !stem.All(char.IsAsciiDigit));
        }
    }

    /// <summary>What everybody wears, and every other thing by its name and colour.</summary>
    private static string TellLooks(RoomLook look) => string.Join(' ',
    [
        .. look.People.Select(person => person.Looks).SelectMany(looks => new[]
            { looks.Colour.Wire(), looks.Clothing.Wire(), looks.Hat.Wire(), looks.Shoes.Wire() }),
        .. look.Reading.Persons.Select(person => person.Details.Hair.Wire()),
        .. look.Reading.Others.Select(other => $"{other.Name} {other.Colour.Wire()}")
    ]);

    /// <summary>Where a sentence ends, or the half of one.</summary>
    [GeneratedRegex(@"(?<=[.!?;])\s+")]
    private static partial Regex Ends { get; }

    /// <summary>Somebody still does what they did.</summary>
    [GeneratedRegex(@"\b(?:still|continues?\s+to|remains?)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex GoesOn { get; }

    /// <summary>What isn't there, or couldn't be told.</summary>
    [GeneratedRegex("""
        \b(?:can't|cannot|can\ not|couldn't|could\ not|unable\ to)\s+(?:tell|see|make\ out|say|know|determine)\b |
        \b(?:don't|do\ not)\s+(?:see|know)\s+(?:what|who|where|if|whether)\b |
        \b(?:not|no\ longer|isn't|aren't)\s+(?:visible|seen|known|clear|present|in\ view|shown|there)\b |
        \bunknown\b | \bnothing\s+(?:else|new|more|has)\b | \bno\s+(?:other|change|new)\b
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant)]
    private static partial Regex Unseen { get; }
}
