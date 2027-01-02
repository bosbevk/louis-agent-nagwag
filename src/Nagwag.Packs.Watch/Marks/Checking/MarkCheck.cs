using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.Messages.Marks;
using Nagwag.Packs.Watch.Outside;

namespace Nagwag.Packs.Watch.Marks.Checking;

/// <summary>Turns what a model said of places into the marks that can be drawn, and counts the rest.</summary>
public static class MarkCheck
{
    /// <summary>The most letters a thing's name may have.</summary>
    private const int LongestName = 30;

    /// <summary>The most letters the reason may have.</summary>
    private const int LongestWhy = 70;

    /// <summary>The signs a model's words may hold beside letters and digits.</summary>
    private const string SimpleSigns = " .,'-()/&";

    /// <summary>
    /// The marks that pass, people first and otherwise in the model's order. Of two that nearly cover each other the
    /// first stays, and somebody listed has no second box among the things. Every other one is left out and counted.
    /// </summary>
    /// <param name="said">What the model gave, the most important first.</param>
    /// <param name="seen">How it counted places in the picture it saw.</param>
    /// <param name="notListed">How many more people it counted than it listed, who may be among the things.</param>
    public static PhotoMarks Check(IReadOnlyList<SaidMark> said, PlaceScale seen, int notListed = 0)
    {
        var read = said.Select(mark => ReadMark(mark, seen)).ToList();
        var marks = read.OfType<PhotoMark>().ToList();
        var others = FindOthers(marks, notListed);
        var passed = marks.Where(mark => others.Contains(mark) || !IsListedAlready(mark, marks)).ToList();
        var leftOut = said.Count - passed.Count;
        var kept = new List<PhotoMark>();
        // A person put among the things is no thing, and what the model calls them is never said.
        var unplaced = said
            .Where((mark, at) => mark.PersonAt is null && read[at] is null && FindKind(mark) is { } kind &&
                                 !kind.IsPerson())
            .Select(FindName).OfType<string>().Where(name => !MarkKinds.IsPersonsName(name)).ToList();
        foreach (var mark in passed.OrderBy(mark => mark.PersonAt is not null ? 0 : others.Contains(mark) ? 1 : 2))
        {
            // One that nearly covers another shares its box, so only one with no room left goes without.
            var isShared = kept.Any(other => Overlap.AreOne(other.Area, mark.Area));
            if (!isShared && kept.Count < PhotoMarks.Most)
            {
                kept.Add(mark);
                continue;
            }

            leftOut++;
            if (!isShared && mark.PersonAt is null) unplaced.Add(mark.Name);
        }

        return new PhotoMarks(kept, leftOut) { Unplaced = [.. unplaced.Distinct()] };
    }

    /// <summary>The mark in what was said; none when its place, its kind or its words won't do.</summary>
    private static PhotoMark? ReadMark(SaidMark said, PlaceScale seen)
    {
        var (left, top, right, bottom) = said.Place;
        if (seen.FindPlace(left, top, right, bottom) is not { } area || FindKind(said) is not { } kind) return null;
        if (said.PersonAt is null && !kind.IsPerson()) return ReadThing(said, area, kind);

        // Somebody the list left out is called by their kind, never by the model's own words.
        var name = said.PersonAt is null ? kind.Wire() : "";
        return new PhotoMark(area, kind, name, MessageText.Format(MarkMessage.PersonWhy), said.PersonAt);
    }

    /// <summary>The kind that was said; none when it is unknown, or a thing where a listed person belongs.</summary>
    private static MarkKind? FindKind(SaidMark said) => Enum.GetValues<MarkKind>()
        .Cast<MarkKind?>()
        .FirstOrDefault(kind => kind!.Value.Wire() == said.Kind && (said.PersonAt is null || kind.Value.IsPerson()));

    /// <summary>A thing's mark; none without a name, or with words that are too long.</summary>
    private static PhotoMark? ReadThing(SaidMark said, ViewArea area, MarkKind kind)
    {
        var why = said.Why?.Trim() ?? "";
        if (FindName(said) is not { } shownName || OutsideWords.CountLetters(why) > LongestWhy) return null;

        var shownWhy = why.Length > 0 && IsPlain(why) ? why : MessageText.Format(
            kind is MarkKind.Writing ? MarkMessage.HasWriting : MarkMessage.Unclear);
        return new PhotoMark(area, kind, shownName, shownWhy, null);
    }

    /// <summary>
    /// What a thing is called, in our own words when the model's won't do; none when it has no name to go by.
    /// </summary>
    private static string? FindName(SaidMark said)
    {
        var name = said.Name?.Trim() ?? "";
        if (name.Length == 0 || OutsideWords.CountLetters(name) > LongestName) return null;
        // A label that says "unknown" tells nobody what it is on.
        if (name.Contains("unknown", StringComparison.OrdinalIgnoreCase)) return null;

        return IsPlain(name) ? name : MessageText.Format(MarkMessage.AThing);
    }

    /// <summary>Whether these words hold letters, digits and simple signs alone.</summary>
    private static bool IsPlain(string words) =>
        words.All(letter => char.IsLetterOrDigit(letter) || SimpleSigns.Contains(letter));

    /// <summary>
    /// Those among the things that are somebody the list left out: as many as the reading counts more, and first those
    /// who stand apart from everybody listed.
    /// </summary>
    private static IReadOnlyList<PhotoMark> FindOthers(IReadOnlyList<PhotoMark> marks, int notListed) =>
        [.. marks.Where(IsUnlistedPerson).OrderBy(mark => IsOverSomebody(mark, marks)).Take(notListed)];

    /// <summary>
    /// Whether this is somebody among the things who has no box there: a kind that belongs on the list, or a thing
    /// called a person that lies over the box of one who is on it.
    /// </summary>
    private static bool IsListedAlready(PhotoMark mark, IReadOnlyList<PhotoMark> marks) =>
        IsUnlistedPerson(mark) && (mark.Kind.IsPerson() || IsOverSomebody(mark, marks));

    /// <summary>Whether this mark among the things is somebody, by its kind or by its name.</summary>
    private static bool IsUnlistedPerson(PhotoMark mark) =>
        mark.PersonAt is null && (mark.Kind.IsPerson() || MarkKinds.IsPersonsName(mark.Name));

    /// <summary>Whether this mark lies for the most part over the box of somebody listed.</summary>
    private static bool IsOverSomebody(PhotoMark mark, IReadOnlyList<PhotoMark> marks) =>
        marks.Any(other => other.PersonAt is not null && Overlap.IsMostlyOver(mark.Area, other.Area));
}
