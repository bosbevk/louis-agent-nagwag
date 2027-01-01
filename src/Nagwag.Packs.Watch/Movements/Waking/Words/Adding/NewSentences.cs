using System.Text.RegularExpressions;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Plainer;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid.Parked;
using Nagwag.Packs.Watch.Reading.Story;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding;

/// <summary>
/// Leaves of an AI's words the sentences that tell the person something, once the program told them of the same look.
/// What somebody wears and which things are there is in the scene and is no news, and neither is what couldn't be told.
/// Who is where, and who or what is gone, is news until the program told just that.
/// </summary>
/// <remarks>
/// A sentence stays whole or goes whole, so none is ever left broken. In doubt it stays: a line too many is better
/// than news that nobody reads.
/// </remarks>
internal static partial class NewSentences
{
    /// <summary>These words without the sentences that only say again what was read, or couldn't be told.</summary>
    /// <param name="words">The AI's words.</param>
    /// <param name="told">What the program told of this look, as an AI and as a person reads it.</param>
    /// <param name="look">The look, which has how everybody and everything looks.</param>
    public static string Keep(string words, string told, RoomLook look)
    {
        var (known, hasPutDown) = (new ToldLook(Ends.Split(told), look), HasPutDown(look));
        return KeepThose(words, part => IsNews(part, known, hasPutDown));
    }

    /// <summary>
    /// These words without the sentences that only say again what an earlier look told of the same person. Whatever is
    /// about nobody stays, and so does every warning.
    /// </summary>
    /// <param name="words">The AI's words.</param>
    /// <param name="look">The look.</param>
    /// <param name="tellKnown">What the person last read of whom a sentence is about; empty for nothing.</param>
    /// <param name="mend">Writes a sentence of the AI's so that it can be held against those.</param>
    public static string KeepSince(string words, RoomLook look, Func<string, string> tellKnown,
        Func<string, string> mend)
    {
        return KeepThose(words, part =>
        {
            if (LongestLine.IsWarning(part) || !IsOfSomebody.IsMatch(part)) return true;

            var told = tellKnown(part);
            return told.Length == 0 || IsNews(mend(part), new ToldLook(Ends.Split(told), look), HasPutDown(look));
        });
    }

    private static bool IsNews(string part, ToldLook known, bool hasPutDown)
    {
        string? who = null;
        foreach (var clause in Clauses.Split(BlankNothings(part, hasPutDown)))
        {
            // "And she is at the gate" is of whom the words before it name.
            who = Subject.Match(clause) is { Success: true } named ? named.Groups["number"].Value : who;
            if (known.Lacks(clause, who)) return true;
        }

        return false;
    }

    /// <summary>
    /// These words without what tells nothing whoever reads it: that something couldn't be told, or that somebody
    /// holds nothing. Whoever is named beside it stays, and so does that they put something down.
    /// </summary>
    /// <param name="words">The AI's words.</param>
    /// <param name="look">The look, which knows if somebody put something down.</param>
    public static string TakeOutNothings(string words, RoomLook look)
    {
        var (nothing, hasPutDown) = (new ToldLook([], look), HasPutDown(look));
        var told = hasPutDown ? words : AlsoEmptyHands.Replace(words, "");
        return KeepThose(told, part =>
        {
            var (left, isAllTold) = (BlankNothings(part, hasPutDown), !NotTold.IsMatch(part));
            // "A man is there, but I can't tell more" is the one sentence that says he is.
            return left == part || (!isAllTold && NamesSomebody.IsMatch(left)) || nothing.Lacks(left, who: null);
        });
    }

    /// <summary>
    /// These words without the sentences about an animal that the person read in this visit already: the same one, that
    /// still does the same. One that is elsewhere than in the look before is news.
    /// </summary>
    /// <param name="words">The AI's words.</param>
    /// <param name="look">The look, which has what was told before it.</param>
    public static string TakeOutToldAnimals(string words, RoomLook look)
    {
        string[] told = [.. look.Told.SelectMany(said => Ends.Split(said))];
        var animals = look.Reading.Others.Where(other => other.IsAnimal).ToList();
        if (told.Length == 0 || animals.Count == 0) return words;

        return KeepThose(words, part =>
        {
            if (NamesSomebody.IsMatch(part) || animals.Find(one => IsNamedIn(part, one)) is not { } animal) return true;

            string[] toldOfIt = [.. told.Where(said => IsNamedIn(said, animal))];
            return toldOfIt.Length == 0 || HasMoved(animal, look) ||
                   new ToldLook(toldOfIt, look).Lacks(part, who: null);
        });
    }

    /// <summary>
    /// These words without the sentences about a vehicle alone. A warning stays, and so does that one isn't seen now.
    /// </summary>
    public static string TakeOutVehicles(string words) => KeepThose(words, part =>
        !ParkedThere.TellsOfOne(part) || IsOfSomebody.IsMatch(part) || BorneOutWords.Warns(part));

    private static bool IsNamedIn(string words, StoryOther animal) =>
        ComparedWords.StemsOf(animal.Name).LastOrDefault() is { } name && ComparedWords.StemsOf(words).Contains(name);

    private static bool HasMoved(StoryOther animal, RoomLook look) =>
        look.Before?.Others.FirstOrDefault(one => one.Name == animal.Name) is { } before && before.Spot != animal.Spot;

    private static string BlankNothings(string part, bool hasPutDown)
    {
        var left = NotTold.Replace(part, " ");
        return hasPutDown ? left : EmptyHands.Replace(left, " ");
    }

    private static bool HasPutDown(RoomLook look) => look.Untold.Any(step => step.Kind is StepKind.PutDown);

    /// <summary>The sentences of these words that this holds for, each as it was written.</summary>
    private static string KeepThose(string words, Func<string, bool> isNews)
    {
        var (kept, holdsUnclear) = ("", false);
        foreach (var part in Ends.Split(words.Trim()).Where(part => part.Length > 0))
        {
            // That nobody can make out what somebody holds is part of the news that they hold it.
            if (!(holdsUnclear && WhatIsHeld.IsMatch(part)) && !isNews(part))
            {
                holdsUnclear = false;
                continue;
            }

            holdsUnclear = HoldsSomething.IsMatch(part);
            // Half a sentence that stands by itself now is a whole one.
            var isHalf = kept.EndsWith(';');
            if (kept.Length > 0) kept += ' ';
            kept += isHalf ? part : $"{char.ToUpperInvariant(part[0])}{part[1..]}";
        }

        return kept.EndsWith(';') ? $"{kept[..^1]}." : kept;
    }

    /// <summary>"He holds something small", and not "he holds a bag".</summary>
    [GeneratedRegex(@"\b(?:hold(?:s|ing)?|carr(?:y|ies|ying))\b[^.!?;]*\b(?:something|object|item|thing)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    internal static partial Regex HoldsSomething { get; }

    /// <summary>"I can't make out what", and not "I can't make out what they do".</summary>
    [GeneratedRegex("""
        ^(?:but\s+)?(?:i\s+)?(?:can['’]t|cannot|can\ not|couldn['’]t|could\ not|don['’]t)\s+
        (?:make\ out|tell|say|see|know)\s+(?:clearly\s+|exactly\s+)?what
        (?:\s+(?:it|that|this)\s+is|\s+it['’]s)?(?:\s+(?:exactly|clearly|yet|from\s+here))?\s*[.;!?]?$
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant)]
    private static partial Regex WhatIsHeld { get; }

    /// <summary>Where a sentence ends, or the half of one.</summary>
    [GeneratedRegex(@"(?<=[.!?;])\s+")]
    private static partial Regex Ends { get; }

    /// <summary>Where a sentence goes on about somebody else, or about them once more.</summary>
    [GeneratedRegex(@"(?:,|\b(?:and|but|while))\s+(?=(?:man|woman|child|person)\s+\d|(?:he|she|they)\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Clauses { get; }

    /// <summary>Whom a clause is about: the first one it names.</summary>
    [GeneratedRegex(@"\b(?:man|woman|child|person)\s+(?<number>\d+)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Subject { get; }

    /// <summary>
    /// What couldn't be told, and that nothing changed, up to where something else begins. That somebody can't be seen
    /// any more is none of it.
    /// </summary>
    [GeneratedRegex("""
        (?:\b(?:can't|cannot|can\ not|couldn't|could\ not|don't|do\ not|
              (?:(?:am|is|are|it's)\ )?(?:unable|not\ able|not\ possible)\ to)\s+
           (?:tell|make\ out|say|know|determine|describe|identify|confirm|
              see\s+(?:what|who|where|if|whether|how|enough|clearly|well))\b |
        \b(?:(?:(?:do|does|did|is|are)\s+not|don't|doesn't|didn't|isn't|aren't|there\s+is|have|has)\s+)?
           (?:(?:have|show|give|provide|contain)\s+)?
           (?:(?:not\s+)?enough|insufficient|(?:no|any)(?:\s+(?:further|more|other|new))?)\s+
           (?:information|details?|context)\b |
        ^\s*look\s+again\s+to\s+(?:confirm|check|see)\b |
        \b(?:hands?|face)\s+(?:can't|cannot|isn't|aren't|is\ not|are\ not)\s+(?:be\ )?(?:seen|visible|known|clear)\b
           (?!\s+(?:behind|under|through)\b) |
        (?:\bwhat\b|(?:'s\ current\ |'s\ )position\b)[^,;.]*?\b(?:unknown|unclear|not\ known|not\ clear)\b |
        \b(?:not|isn't)\s+(?:known|clear|sure|certain)\b | \bun(?:known|clear)\b |
        \b(?:nothing|no)\s+(?:new|changes?|changed|has\ changed)\b)
        (?:(?!\b(?:but|while|though|although)\b|\band\s+(?:he|she|they|the|an?|man|woman|child|person|somebody)\b).)*?
        (?=[,;.!?]|$|\b(?:but|while|though|although|and)\b)
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant)]
    private static partial Regex NotTold { get; }

    /// <summary>"Is not holding anything visible", and not "is not holding anything any more".</summary>
    private const string HoldsNothing = """
        (?:(?:(?:is|are|was|were|does|do)\s+not|isn't|aren't|doesn't|don't)\s+
              (?:hold(?:ing)?|carry(?:ing)?)\s+any(?:thing|\s+(?:items?|objects?))|
           (?:(?:is|are)\s+)?(?:holds?|holding|carry|carries|carrying)\s+(?:nothing|no\s+(?:items?|objects?))|
           (?:has|have)\s+(?:nothing|no\s+(?:items?|objects?))\s+in\s+(?:his|her|their)\s+hands?)
        (?:\s+(?:visible|visibly|else|in\s+(?:his|her|their)\s+hands?))*(?=\s*(?:[,;.!?]|$|\b(?:and|but|while)\b))
        """;

    /// <summary>A whole part that says so.</summary>
    [GeneratedRegex(HoldsNothing,
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant)]
    private static partial Regex EmptyHands { get; }

    /// <summary>"..., and is not holding anything", behind something else of the same one.</summary>
    [GeneratedRegex($@"(?:,\s+(?:(?:and|but)\s+)?|\s+(?:and|but)\s+)(?:(?:he|she|they)\s+)?{HoldsNothing}",
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant)]
    private static partial Regex AlsoEmptyHands { get; }

    /// <summary>"They are at the gate", and not "the gate is open".</summary>
    [GeneratedRegex(@"\b(?:m[ae]n|wom[ae]n|child(?:ren)?|adults?|persons?|people|some(?:body|one)|he|she|they)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex IsOfSomebody { get; }

    /// <summary>"The woman", and not "she", who is known from the words before.</summary>
    [GeneratedRegex(@"\b(?:m[ae]n|wom[ae]n|child(?:ren)?|persons?|people|some(?:body|one))\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NamesSomebody { get; }
}
