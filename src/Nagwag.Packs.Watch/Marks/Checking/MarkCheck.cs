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

    /// <summary>The share of what two places cover together that makes them one, when both cover it.</summary>
    private const double SamePlace = 0.8;

    /// <summary>
    /// The marks that pass, people first and otherwise in the model's order. Of two that nearly cover each other the
    /// first stays. Every other one is left out and counted.
    /// </summary>
    /// <param name="said">What the model gave, the most important first.</param>
    /// <param name="seen">How it counted places in the picture it saw.</param>
    public static PhotoMarks Check(IReadOnlyList<SaidMark> said, PlaceScale seen)
    {
        var read = said.Select(mark => ReadMark(mark, seen)).ToList();
        var leftOut = read.Count(mark => mark is null);
        var kept = new List<PhotoMark>();
        foreach (var mark in read.OfType<PhotoMark>().OrderBy(mark => mark.PersonAt is null))
        {
            if (kept.Count < PhotoMarks.Most && !kept.Any(other => AreOne(other.Area, mark.Area))) kept.Add(mark);
            else leftOut++;
        }

        return new PhotoMarks(kept, leftOut);
    }

    /// <summary>The mark in what was said; none when its place, its kind or its words won't do.</summary>
    private static PhotoMark? ReadMark(SaidMark said, PlaceScale seen)
    {
        var (left, top, right, bottom) = said.Place;
        if (seen.FindPlace(left, top, right, bottom) is not { } area || FindKind(said) is not { } kind) return null;
        if (said.PersonAt is null) return ReadThing(said, area, kind);

        return new PhotoMark(area, kind, "", MessageText.Format(MarkMessage.PersonWhy), said.PersonAt);
    }

    /// <summary>The kind that was said, if it goes with whether this is a listed person.</summary>
    private static MarkKind? FindKind(SaidMark said) => Enum.GetValues<MarkKind>()
        .Cast<MarkKind?>()
        .FirstOrDefault(kind => kind!.Value.Wire() == said.Kind && IsPerson(kind.Value) == said.PersonAt is not null);

    /// <summary>Whether this kind is somebody.</summary>
    private static bool IsPerson(MarkKind kind) =>
        kind is MarkKind.Person or MarkKind.Man or MarkKind.Woman or MarkKind.Child;

    /// <summary>A thing's mark; none without a name, or with words that are too long.</summary>
    private static PhotoMark? ReadThing(SaidMark said, ViewArea area, MarkKind kind)
    {
        var name = said.Name?.Trim() ?? "";
        var why = said.Why?.Trim() ?? "";
        if (name.Length == 0 || OutsideWords.CountLetters(name) > LongestName ||
            OutsideWords.CountLetters(why) > LongestWhy)
            return null;

        var shownName = IsPlain(name) ? name : MessageText.Format(MarkMessage.AThing);
        var shownWhy = why.Length > 0 && IsPlain(why) ? why : MessageText.Format(
            kind is MarkKind.Writing ? MarkMessage.HasWriting : MarkMessage.Unclear);
        return new PhotoMark(area, kind, shownName, shownWhy, null);
    }

    /// <summary>Whether these words hold letters, digits and simple signs alone.</summary>
    private static bool IsPlain(string words) =>
        words.All(letter => char.IsLetterOrDigit(letter) || SimpleSigns.Contains(letter));

    /// <summary>Whether two places nearly cover each other.</summary>
    private static bool AreOne(ViewArea one, ViewArea other)
    {
        var across = Math.Min(one.Left + one.Width, other.Left + other.Width) - Math.Max(one.Left, other.Left);
        var down = Math.Min(one.Top + one.Height, other.Top + other.Height) - Math.Max(one.Top, other.Top);
        if (across <= 0 || down <= 0) return false;

        var shared = across * down;
        var together = one.Width * one.Height + other.Width * other.Height - shared;
        // Shares of pixels don't come out exact, so a hair under still counts.
        return shared / together >= SamePlace - 1e-9;
    }
}
