using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Messages.People;
using Nagwag.Packs.Watch.Messages.People.Holes;
using Nagwag.Packs.Watch.Messages.People.Holes.Clothes;
using Nagwag.Packs.Watch.Messages.Room;
using Nagwag.Packs.Watch.Messages.Room.Holes;

namespace Nagwag.Packs.Watch.Reading.People.Looks;

/// <summary>
/// What somebody looks like, in fixed choices alone. No word of the reader's own is in it, so nothing it copied out of
/// a picture is told on with it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PersonLooks(ClothingKind Clothing, ClothingColour Colour, HatKind Hat, ShoeKind Shoes,
    CarriedThing Carries)
{
    /// <summary>How each choice says that the picture doesn't show it.</summary>
    private static readonly string Unknown = ClothingKind.CannotTell.Wire();

    /// <summary>The choices for what isn't on somebody now, and may be the next time, or the other way round.</summary>
    private static readonly string[] Absent = [HatKind.None.Wire(), CarriedThing.Nothing.Wire()];

    /// <summary>The choices that fit almost anybody, so nobody is known by them.</summary>
    private static readonly string[] TellNothing = [Unknown, .. Absent, ClothingKind.Other.Wire()];

    /// <summary>
    /// Choices that are near each other, every two in one row. A reading wavers between these garments, and a dark one
    /// of these colours is read as another. The form has no shade, so whether it was dark can't be asked.
    /// </summary>
    private static readonly string[][] Near =
    [
        [ClothingKind.Hoodie.Wire(), ClothingKind.Shirt.Wire(), ClothingKind.Jacket.Wire(), ClothingKind.Coat.Wire()],
        Dark
    ];

    private static string[] Dark =>
    [
        ClothingColour.Black.Wire(), ClothingColour.Grey.Wire(), ClothingColour.Blue.Wire(),
        ClothingColour.Brown.Wire()
    ];

    /// <summary>
    /// Garments that are one top. A shirt is none with a jacket or a coat, and a hoodie is read as any of them.
    /// </summary>
    private static readonly string[][] OneTop =
    [
        [ClothingKind.Hoodie.Wire(), ClothingKind.Jacket.Wire(), ClothingKind.Coat.Wire()],
        [ClothingKind.Hoodie.Wire(), ClothingKind.Shirt.Wire()]
    ];

    /// <summary>Colours one thing is read as from photo to photo: dark ones, and red, which turns orange.</summary>
    private static readonly string[][] OneColour =
    [
        Dark,
        [ClothingColour.Red.Wire(), ClothingColour.Orange.Wire(), ClothingColour.Brown.Wire()]
    ];

    /// <summary>
    /// Colours that light, shade or a poor picture may turn into each other, every two in one row. In the same garment
    /// these leave it open whether it is somebody else, and red after blue doesn't.
    /// </summary>
    private static readonly string[][] NearColours =
    [
        [.. Dark, ClothingColour.Purple.Wire(), ClothingColour.Green.Wire()],
        [.. OneColour[1], ClothingColour.Pink.Wire(), ClothingColour.Purple.Wire()],
        [ClothingColour.Red.Wire(), ClothingColour.Black.Wire()],
        [ClothingColour.Yellow.Wire(), ClothingColour.Orange.Wire(), ClothingColour.White.Wire()],
        [ClothingColour.Yellow.Wire(), ClothingColour.Green.Wire()],
        [ClothingColour.White.Wire(), ClothingColour.Grey.Wire(), ClothingColour.Pink.Wire()]
    ];

    /// <summary>Every choice with the form's part it is for, always in the same order.</summary>
    private IReadOnlyList<(string Part, string Choice)> All =>
    [
        (nameof(Clothing), Clothing.Wire()), (nameof(Colour), Colour.Wire()), (nameof(Hat), Hat.Wire()),
        (nameof(Shoes), Shoes.Wire()), (nameof(Carries), Carries.Wire())
    ];

    /// <summary>How many of these looks somebody can be known by.</summary>
    public int CountTelling() => All.Count(look => !TellNothing.Contains(look.Choice));

    /// <summary>
    /// Whether these may be the same person's as those of before: at least one look they can be known by is the same,
    /// and no more differ than are the same. What the picture doesn't show, or isn't on them, is no difference.
    /// </summary>
    /// <param name="before">The looks of before.</param>
    /// <param name="isNearAllowed">Whether near choices are no difference either. They are never the same.</param>
    public bool SpeakFor(PersonLooks before, bool isNearAllowed)
    {
        var (same, different) = Compare(before, isNearAllowed);
        return same >= 1 && different <= same;
    }

    /// <summary>
    /// Whether these are clearly otherwise than those of before: more differ than are the same, near choices left out.
    /// Looks that say nothing never speak against anybody.
    /// </summary>
    public bool SpeakAgainst(PersonLooks before)
    {
        var (same, different) = Compare(before, isNearAllowed: true);
        return different > same;
    }

    /// <summary>
    /// Whether their top is plainly another than that of before: another garment in another colour, or a colour that no
    /// light makes of the other one. What the picture doesn't show tells nothing either way.
    /// </summary>
    public bool WearsAnotherTop(PersonLooks before)
    {
        if (NameGarment().Length == 0 || before.NameGarment().Length == 0 ||
            NameColour().Length == 0 || before.NameColour().Length == 0) return false;

        var (now, then) = (Colour.Wire(), before.Colour.Wire());
        return !AreOne(NearColours, now, then) ||
               (!AreOne(OneTop, Clothing.Wire(), before.Clothing.Wire()) && !AreOne(OneColour, now, then));
    }

    /// <summary>
    /// Whether their top may well be the one of before: the same garment, in that colour or one that light makes of it.
    /// What the picture doesn't show is never the same.
    /// </summary>
    public bool WearsTheSameTop(PersonLooks before) =>
        NameGarment().Length > 0 && Clothing == before.Clothing &&
        NameColour().Length > 0 && before.NameColour().Length > 0 && !WearsAnotherTop(before);

    /// <summary>
    /// Whether their top has the very colour of the one before. A reading wavers between a shirt and a dress from
    /// photo to photo, so with the same colour the garment says nothing of who it is.
    /// </summary>
    public bool WearsItsColour(PersonLooks before) =>
        NameGarment().Length > 0 && before.NameGarment().Length > 0 &&
        NameColour().Length > 0 && Colour == before.Colour;

    /// <summary>Whether two choices are the same, or stand in one of these rows.</summary>
    private static bool AreOne(string[][] rows, string now, string then) =>
        now == then || rows.Any(row => row.Contains(now) && row.Contains(then));

    /// <summary>These looks, with what they don't say as it was before.</summary>
    public PersonLooks FillFrom(PersonLooks before) => new(
        Clothing is ClothingKind.CannotTell or ClothingKind.Other ? before.Clothing : Clothing,
        Colour is ClothingColour.CannotTell ? before.Colour : Colour,
        Hat is HatKind.CannotTell ? before.Hat : Hat,
        Shoes is ShoeKind.CannotTell ? before.Shoes : Shoes,
        Carries is CarriedThing.CannotTell ? before.Carries : Carries);

    /// <summary>
    /// What of their clothes, head and feet is clearly otherwise than before, such as "a red jacket now, not a blue
    /// shirt"; empty when nothing clearly is. What they carry is left out, since anybody puts things down.
    /// </summary>
    public string TellOtherwise(PersonLooks before)
    {
        List<(string Now, string Then)> otherwise = [];
        if ((IsOtherwise(Clothing.Wire(), before.Clothing.Wire()) && !WearsItsColour(before)) ||
            IsOtherwise(Colour.Wire(), before.Colour.Wire()))
            otherwise.Add((TellClothes(), before.TellClothes()));
        if (IsOtherwise(Hat.Wire(), before.Hat.Wire())) otherwise.Add((TellHat(), before.TellHat()));
        if (IsOtherwise(Shoes.Wire(), before.Shoes.Wire())) otherwise.Add((TellShoes(), before.TellShoes()));
        if (otherwise.Count == 0) return "";

        var said = new WithHoles(Join(otherwise.Select(look => look.Now)), Join(otherwise.Select(look => look.Then)));
        return MessageText.Format(RoomMessage.NowNot, said);

        static string Join(IEnumerable<string> words) =>
            words.Aggregate((all, next) => MessageText.Format(RoomMessage.And, new WithHoles(all, next)));
    }

    /// <summary>How many more of these looks are the same as those of before than differ from them.</summary>
    public int CountCloseness(PersonLooks before)
    {
        var (same, different) = Compare(before, isNearAllowed: true);
        return same - different;
    }

    /// <summary>How many looks somebody can be known by are the same, and how many differ.</summary>
    private (int Same, int Different) Compare(PersonLooks before, bool isNearAllowed)
    {
        var both = All.Zip(before.All, (now, then) => (Now: now.Choice, Then: then.Choice)).ToList();
        var same = both.Count(look => look.Now == look.Then && !TellNothing.Contains(look.Now));
        var different = both.Count(look => Differ(look.Now, look.Then, isNearAllowed));
        return (same, different);
    }

    /// <summary>Whether two choices for a part differ: each is seen, and near ones don't count where allowed.</summary>
    private static bool Differ(string now, string then, bool isNearAllowed) =>
        now != then && IsSeen(now) && IsSeen(then) &&
        !(isNearAllowed && Near.Any(row => row.Contains(now) && row.Contains(then)));

    private static bool IsSeen(string choice) => choice != Unknown && !Absent.Contains(choice);

    /// <summary>Whether it is clearly otherwise: different, not near, and neither is only "other".</summary>
    private static bool IsOtherwise(string now, string then) =>
        Differ(now, then, isNearAllowed: true) && now != ClothingKind.Other.Wire() &&
        then != ClothingKind.Other.Wire();

    /// <summary>
    /// Their clothes as a sentence names them, such as "a blue shirt", "a shirt" or "blue clothes". Here many colours
    /// are said, since the sentence sets these clothes beside those of before.
    /// </summary>
    private string TellClothes()
    {
        var colour = Colour is ClothingColour.Mixed
            ? MessageText.Format(RoomMessage.ManyColoured)
            : NameColour();
        var garment = NameGarment();
        if (garment.Length == 0) return MessageText.Format(RoomMessage.Clothes, new WordsHoles(colour));

        return TellOneOf(Pair(colour, garment));
    }

    /// <summary>What they wear, in a word; empty when the picture doesn't show it or the form has no word.</summary>
    private string NameGarment() => Clothing is ClothingKind.Other or ClothingKind.CannotTell ? "" : Clothing.Wire();

    /// <summary>The word for its colour; empty when the picture doesn't show it, or no one colour stands out.</summary>
    private string NameColour() =>
        Colour is ClothingColour.Mixed or ClothingColour.CannotTell ? "" : Colour.Wire();

    /// <summary>A colour and a garment as one, such as "blue shirt"; the garment alone with no colour.</summary>
    private static string Pair(string colour, string garment) => colour.Length == 0
        ? garment
        : MessageText.Format(PeopleMessage.Clothing, new ClothingHoles(colour, garment));

    private string TellHat() => TellOneOf(Hat.Wire().Replace('_', ' '));

    private string TellShoes() =>
        Shoes is ShoeKind.Barefoot ? MessageText.Format(RoomMessage.BareFeet) : Shoes.Wire();

    /// <summary>One of it, as "a shirt" or "an overall".</summary>
    private static string TellOneOf(string thing)
    {
        var article = "aeiou".Contains(thing[0]) ? RoomMessage.AnOtherSomething : RoomMessage.Somebody;
        return MessageText.Format(article, new WordsHoles(thing));
    }

    /// <summary>What is known of it: a few words for each choice that says something.</summary>
    public IReadOnlyList<string> TellKnown() =>
        [.. All.Where(look => look.Choice != Unknown).Select(look => TellOne(look.Part, look.Choice))];

    /// <summary>
    /// What they wear in a word or two, such as "blue shirt", "shirt" or "in blue"; empty when neither is known.
    /// </summary>
    public string TellClothing()
    {
        var (colour, garment) = (NameColour(), NameGarment());
        if (garment.Length > 0 || colour.Length == 0) return Pair(colour, garment);

        return MessageText.Format(PeopleMessage.InColour, new ColourHoles(colour));
    }

    /// <summary>That it is somebody's looks, for a log say, and none of them.</summary>
    public override string ToString() => nameof(PersonLooks);

    /// <summary>One choice after the form's own name for it.</summary>
    private static string TellOne(string part, string choice)
    {
        var look = new LookHoles(JsonNamingPolicy.SnakeCaseLower.ConvertName(part), choice);
        return MessageText.Format(PeopleMessage.Look, look);
    }
}
