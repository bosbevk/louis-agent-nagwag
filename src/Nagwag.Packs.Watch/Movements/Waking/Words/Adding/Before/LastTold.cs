using System.Text.RegularExpressions;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling;
using Nagwag.Packs.Watch.People;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Before;

/// <summary>
/// What the person last read of everybody with a number in this visit, so a later look doesn't tell them the same
/// again.
/// </summary>
internal sealed partial class LastTold
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, Read> _last = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Forgets it all, for a new visit.</summary>
    public void Clear()
    {
        lock (_gate) _last.Clear();
    }

    /// <summary>The person read this line of the program's.</summary>
    /// <param name="steps">What it told, all of one photo.</param>
    /// <param name="plain">The line.</param>
    public void Note(IReadOnlyList<RoomStep> steps, string plain)
    {
        var people = steps.Where(step => step.IsOfAPerson && step.Who.Length > 0).GroupBy(step => step.Who).ToList();
        lock (_gate)
        {
            // After a line about a crowd as a whole, who of them is still where is news again.
            if (steps.Any(step => step.IsOfACrowd)) _last.Clear();
            foreach (var theirs in people)
            {
                // A line about several names them by their clothes, so each gets the sentences of their own steps.
                var words = people.Count == 1 ? plain : StepWords.Tell([.. theirs]);
                // That they stay long says nothing of what they do, so what was read of that still holds.
                var isBeside = theirs.All(step => step.Kind is StepKind.StaysLong);
                Keep(theirs.Key, words, theirs.First().At, isBeside);
            }
        }
    }

    /// <summary>
    /// The person read these words of the AI's. Where they don't say of whom, all in the look is forgotten.
    /// </summary>
    public void Note(string words, RoomLook look)
    {
        var named = FindNamed(words, look);
        lock (_gate)
        {
            if (named is [var one])
            {
                Keep(one.TellName(), words, look.At, isBeside: false);
                return;
            }

            foreach (var person in look.People) _last.Remove(person.TellName());
        }
    }

    /// <summary>These words without the sentences that only say again what was last read of the same people.</summary>
    public string TakeOut(string words, RoomLook look) =>
        NewSentences.KeepSince(words, look, sentence => TellKnown(sentence, look), sentence => Mend(sentence, look));

    /// <summary>What was last read of whom a sentence is about; empty when that is unsure or nothing.</summary>
    private string TellKnown(string sentence, RoomLook look)
    {
        var named = FindNamed(sentence, look);
        lock (_gate)
        {
            if (named.Count == 0 || named.Any(person => !_last.ContainsKey(person.TellName()))) return "";

            return string.Join(' ', named.SelectMany(person => Ends.Split(_last[person.TellName()].Words)
                .Select(told => $"{person.TellName()}: {Level(told)}")));
        }
    }

    /// <summary>
    /// The sentence in the words the program itself would use. Whoever still walks is no news for the fence or the path
    /// they walk along, which a reader names in turn.
    /// </summary>
    private string Mend(string sentence, RoomLook look)
    {
        var level = Level(sentence);
        return Walks.IsMatch(level) && Walks.IsMatch(TellKnown(sentence, look)) ? Route.Replace(level, "") : level;
    }

    private static string Level(string words) =>
        Near.Replace(MadeOf.Replace(NearMiddle.Replace(WasSeen.Replace(words, "is "), "in the middle"), ""), "by ");

    /// <summary>
    /// Whom these words are about: everybody they name, or whoever is alone in the look when they name nobody.
    /// </summary>
    private static IReadOnlyList<SeenPerson> FindNamed(string words, RoomLook look)
    {
        var said = new NamesSaid(words);
        List<SeenPerson> named = [.. look.People.Where(said.Has)];
        // A number that isn't in this look is of somebody else.
        if (Numbers.Count(words) > 0) return Numbers.Matches(words).All(id => IsOneOf(named, id)) ? named : [];

        named = [.. look.People.Where(person => person.Number is not null && said.HasInClothes(person))];
        if (named.Count > 0) return named;

        return look.People is [{ Number: not null } alone] ? [alone] : [];
    }

    private static bool IsOneOf(List<SeenPerson> people, Match id) =>
        people.Exists(person => $"{person.Number}" == id.Groups["number"].Value);

    /// <summary>What was read of the same look stands beside it, and that of a later look takes its place.</summary>
    private void Keep(string who, string words, DateTimeOffset at, bool isBeside)
    {
        if (_last.TryGetValue(who, out var before) && (isBeside || before.At >= at))
            _last[who] = new Read(before.At, $"{before.Words} {words.Trim()}");
        else
            _last[who] = new Read(at, words.Trim());
    }

    /// <summary>What was read of somebody.</summary>
    /// <param name="At">When the photo was taken that it is about, in UTC.</param>
    /// <param name="Words">What was read.</param>
    private sealed record Read(DateTimeOffset At, string Words);

    /// <summary>"Man 12", and not "the man".</summary>
    [GeneratedRegex(@"\b(?:man|woman|child|person)\s+(?<number>\d+)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Numbers { get; }

    /// <summary>Where a sentence ends, as after "He waits. ", and not inside "12.5".</summary>
    [GeneratedRegex(@"(?<=[.!?;])\s+")]
    private static partial Regex Ends { get; }

    /// <summary>"Was seen walking", and not "was seen".</summary>
    [GeneratedRegex(@"\b(?:is|are|was|were)\s+(?:(?:seen|spotted|visible)\s+)?(?=\w+ing\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WasSeen { get; }

    /// <summary>"Near the middle", and not "near the gate".</summary>
    [GeneratedRegex(@"\b(?:near|around|at|towards?)\s+the\s+middle\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NearMiddle { get; }

    /// <summary>The "wooden" of "the wooden fence", and not the one of "a wooden box".</summary>
    [GeneratedRegex(
        @"\b(?:wooden|metal|wire|brick|stone|concrete)\s+(?=(?:fence|gate|wall|railing|path|bridge|door)\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MadeOf { get; }

    /// <summary>The "near" of "near the gate", and not "near the left".</summary>
    [GeneratedRegex(@"\b(?:next\s+to|close\s+to|near|beside)\s+(?=(?:the|an?)\s+(?!left\b|right\b|middle\b))",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Near { get; }

    /// <summary>"Is walking", and not "stands".</summary>
    [GeneratedRegex(@"\bwalk(?:s|ing)?\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Walks { get; }

    /// <summary>"Along the path", and not "towards the path" or "along the van".</summary>
    [GeneratedRegex("""
        \b(?:along|on|by|past)\s+(?:the|an?)\s+
        (?:fence|path|pavement|road|wall|hedge|railing)\b(?!\s+(?:on|towards?|to)\b)
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant)]
    private static partial Regex Route { get; }
}
