using System.Text.RegularExpressions;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding;

/// <summary>What the person knows of one look: what the program told them, and how all in it looks.</summary>
internal sealed partial class ToldLook
{
    /// <summary>Words that say who, or that somebody is there at all, and nothing of what happens.</summary>
    private static readonly HashSet<string> Idle =
    [
        .. ComparedWords.StemsOf("""
            i man woman person people somebody someone they them he she him it one both same adult there here who which
            that this while but though as looks like seems appears may maybe wearing wears dressed has have was were
            been present visible currently side area scene picture photo view parked
            at to towards by next near beside behind into inside onto your
            """)
    ];

    /// <summary>What somebody does who does nothing else, which is no news of whoever still does it.</summary>
    private static readonly HashSet<string> Resting =
    [
        .. ComparedWords.StemsOf("""
            stand standing stands sit sitting sits stay stays continue continues remain remains
            """)
    ];

    private readonly RoomLook _look;
    private readonly string[] _told;
    private readonly HashSet<string> _worn;
    private readonly HashSet<string> _known;

    /// <summary>What these sentences told of this look.</summary>
    public ToldLook(string[] told, RoomLook look)
    {
        told = [.. told.Select(OnIt)];
        (_told, _look) = (told, look);
        _worn =
        [
            .. look.People.Select(person => person.Looks).SelectMany(looks => new[]
                { looks.Colour.Wire(), looks.Clothing.Wire(), looks.Hat.Wire(), looks.Shoes.Wire() })
                .Concat(look.Reading.Persons.Select(person => person.Details.Hair.Wire()))
                .SelectMany(ComparedWords.StemsOf)
        ];
        _known =
        [
            .. Idle, .. _worn, .. told.SelectMany(StemsIn),
            .. look.Reading.Others.SelectMany(other => ComparedWords.StemsOf($"{other.Name} {other.Colour.Wire()}"))
        ];
    }

    /// <summary>Whether these words say something the person doesn't know.</summary>
    /// <param name="clause">What is said of somebody or something.</param>
    /// <param name="who">The number of whom it is about; none when it names nobody by one.</param>
    public bool Lacks(string clause, string? who)
    {
        clause = OnIt(clause);
        who ??= FindByClothes(clause);
        var isOfSomebody = Somebody.IsMatch(clause) || who is not null;
        if (IsSomebodyNew(clause) && !_look.People.Any(person => FitsTheWord(person, clause))) return true;

        var isGone = Gone.IsMatch(clause);
        if (isGone && !_told.Any(told => Gone.IsMatch(told) && IsOf(told, clause, isOfSomebody, who))) return true;

        var goesOn = GoesOn.IsMatch(clause);
        var words = Gone.Replace(clause, " ");
        if (StemsIn(words).Any(stem => !_known.Contains(stem) && !(goesOn && Resting.Contains(stem)) &&
                                       !stem.All(char.IsAsciiDigit)) || NamesNewThing(words))
            return true;

        // Where they were is no news of whoever is known to be gone.
        return !isGone && Places.Matches(words).Any(place => !IsKnown(place, clause, isOfSomebody, who, goesOn));
    }

    /// <summary>The number of the only one in the look who wears what is named here; none when unsure.</summary>
    private string? FindByClothes(string clause)
    {
        var said = new NamesSaid(clause);
        return _look.People.Where(said.HasInClothes).ToList() is [{ Number: { } number }] ? $"{number}" : null;
    }

    /// <summary>"A man is there", and not "a woman in a blue shirt" when somebody in the look wears that.</summary>
    private bool IsSomebodyNew(string clause) => OneMore.IsMatch(clause) && !StemsIn(clause).Any(_worn.Contains);

    /// <summary>Whether "a man" can be this one. Who is only "a person" can be anybody.</summary>
    private static bool FitsTheWord(SeenPerson person, string clause) =>
        person.Word is PersonWord.Person || !Sexes.IsMatch(clause) ||
        Sexes.Matches(clause).Any(said => Is(said.Value, person.Word.Wire()));

    /// <summary>Whether it names a thing that came or moved since the look before, and that wasn't told.</summary>
    private bool NamesNewThing(string words)
    {
        if (_look.Before is not { } before) return false;

        var stems = StemsIn(words).ToHashSet();
        return _look.Reading.Others
            .Where(now => !before.Others.Any(then => then.Name == now.Name && then.Spot == now.Spot))
            .Select(now => ComparedWords.StemsOf(now.Name).ToList())
            .Any(name => name.TrueForAll(stems.Contains) &&
                         !_told.Any(told => name.TrueForAll(StemsIn(told).Contains)));
    }

    private bool IsKnown(Match place, string clause, bool isOfSomebody, string? who, bool goesOn)
    {
        var (by, side) = (place.Groups["by"].Value, place.Groups["side"].Value);
        var what = ComparedWords.StemsOf(place.Groups["what"].Value).LastOrDefault("");
        // Whoever still stands on the left was there before. A thing on a side that didn't move is in the scene.
        if (side.Length > 0 && (goesOn || !isOfSomebody)) return true;
        if (side.Length > 0 && HasAFinder && !HasNewSide(side, who)) return true;
        // The boxes follow somebody after the photo that the AI looked at, so where they were in it is old by then.
        if (side.Length > 0 && !IsSomebodyNew(clause) &&
            _told.Any(told => WentAway.IsMatch(told) && IsOf(told, clause, isOfSomebody, who)))
            return true;
        if (side.Length == 0 && _worn.Contains(what)) return true;

        return _told.Any(told => IsOf(told, clause, isOfSomebody, who) && Places.Matches(told).Any(one =>
            side.Length > 0
                ? Is(one.Groups["side"].Value, side)
                : Is(one.Groups["by"].Value, by) &&
                  ComparedWords.StemsOf(one.Groups["what"].Value).LastOrDefault("") == what));
    }

    /// <summary>Whether a person finder looks at the photos. Without one an AI's word is all there is.</summary>
    private bool HasAFinder => _look.Counted is not null || _look.Reading.Persons.Any(person => person.IsInABox);

    /// <summary>
    /// Whether the visit has somebody on this side who came or moved there. It goes by the person finder's boxes, where
    /// an AI may say another side of whoever stands still.
    /// </summary>
    private bool HasNewSide(string side, string? who) => _look.Untold.Any(step =>
        step is { IsOfAPerson: true, How: { } how, Kind: StepKind.Came or StepKind.CameBack or StepKind.Moved
            or StepKind.Went } && Is(how.Spot.Wire(), side) && (who is null || $"{step.Of?.Number}" == who));

    /// <summary>
    /// Whether this was told of the same one. With more people in the look that is only sure by their number, and
    /// otherwise it is told of somebody for somebody, and of a thing by its name.
    /// </summary>
    private bool IsOf(string told, string clause, bool isOfSomebody, string? who)
    {
        if (!isOfSomebody)
        {
            var named = StemsIn(clause).ToHashSet();
            return _look.Reading.Others.Concat(_look.Before?.Others ?? [])
                .Select(other => ComparedWords.StemsOf(other.Name))
                .Any(name => name.ToList() is var stems && stems.TrueForAll(named.Contains) &&
                             stems.TrueForAll(StemsIn(told).Contains));
        }

        var people = _look.People.Select(person => $"{person.Number}")
            .Concat(_told.SelectMany(one => Ids.Matches(one)).Select(id => id.Groups["number"].Value)).Distinct();
        if (people.Count() > 1) return Ids.Match(told) is { Success: true } id && id.Groups["number"].Value == who;

        return Somebody.IsMatch(told);
    }

    /// <summary>The words that say something, without the sides, since "left" is also what somebody did.</summary>
    private static IEnumerable<string> StemsIn(string words) =>
        ComparedWords.StemsOf(Places.Replace(words, place => place.Groups["side"].Success ? " " : place.Value));

    /// <summary>
    /// "On top of a ledge" is on it, "in the centre of the yard" is in the middle, and "by metal gate" is by the gate.
    /// </summary>
    private static string OnIt(string words)
    {
        var said = words.Replace("on top of", "on", StringComparison.OrdinalIgnoreCase);
        said = SideOfThePlace.Replace(said,
            side => side.Groups["centre"].Success ? "middle" : side.Groups["side"].Value);
        return NoArticle.Replace(said, "${by} the ");
    }

    private static bool Is(string one, string other) => one.Equals(other, StringComparison.OrdinalIgnoreCase);

    /// <summary>A person by their number.</summary>
    [GeneratedRegex(@"\b(?:P|(?:man|woman|child|person)\s+)(?<number>\d+)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Ids { get; }

    [GeneratedRegex(@"\b(?:m[ae]n|wom[ae]n|child(?:ren)?|adult|person|people|some(?:body|one)|one|he|she|they|them)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Somebody { get; }

    /// <summary>Somebody still does what they did.</summary>
    [GeneratedRegex(@"\b(?:still|continues?\s+to|remains?)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex GoesOn { get; }

    /// <summary>Somebody or something isn't there, or not any more.</summary>
    [GeneratedRegex("""
        \bgone\b | \b(?:not|no\ longer|isn't|aren't|wasn't)\s+(?:visible|seen|present|in\ view|shown|there|here)
        (?:\s+any\ ?more)?\b | \b(?:can't|cannot|can\ not|couldn't|don't|do\ not)\s+see\b
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant)]
    private static partial Regex Gone { get; }

    /// <summary>"Went to the left" or "came nearer", as the program tells it, and not "goes on".</summary>
    [GeneratedRegex(@"\b(?:went\s+(?:to|further)|came\s+nearer)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WentAway { get; }

    /// <summary>"A man" or "somebody else", and not "the man" or "man 1".</summary>
    [GeneratedRegex("""
        \b(?:(?:an?|another|one\s+more|one|two|three)\s+(?:[a-z-]+\s+){0,2}?
              (?:m[ae]n|wom[ae]n|child(?:ren)?|person|people) | some(?:body|one))\b(?!\s+\d)
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant)]
    private static partial Regex OneMore { get; }

    [GeneratedRegex(@"\b(?:man|woman|child)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Sexes { get; }

    /// <summary>"Left side of the yard", and not "left of the van".</summary>
    [GeneratedRegex($$"""
        \b(?<side>left|right|middle|(?<centre>cent(?:re|er)))(?:\s+side)?(?:\s+{{StandsThere.OfThePlace}}\b)?
            (?!\s+(?:of|hand)\b)
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant)]
    private static partial Regex SideOfThePlace { get; }

    /// <summary>"By metal gate", as a small model writes it, and not "by the gate".</summary>
    [GeneratedRegex("""
        \b(?<by>at|by|near|beside|behind|against)\s+
        (?=(?:(?:metal|wooden|wire|brick|open|closed|front|back|garden)\s+)*(?:gate|fence|wall|door|window|railing)\b)
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant)]
    private static partial Regex NoArticle { get; }

    /// <summary>A side of the view, or what somebody is at, goes to or has with them.</summary>
    [GeneratedRegex("""
        \b(?:on|to|in|at|from|towards?)\s+the\s+(?:far\s+)?(?<side>left|right|middle)\b(?:\s+side)?
            (?!\s+(?:of|hand)\b) |
        \b(?<by>next\ to|close\ to|in\ front\ of|at|to|towards?|by|near|beside|behind|against|into|inside|in|onto|on|
            under|over|through|along|past|from|around|between|outside|off|of|with|has|have)\s+
        (?:(?<what>(?:man|woman|child|person)\s+\d+) |
           (?:the|an?|your|his|her|their|its|this|that|another|some)\s+
           (?<what>(?:(?!(?:is|are|and|or|but|who|which|that|while|now|in|on|at|by|to|with|near|of)\b)\w+\s*){1,4}))
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant)]
    private static partial Regex Places { get; }
}
