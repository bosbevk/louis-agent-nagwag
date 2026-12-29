using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Messages.People;
using Nagwag.Packs.Watch.Messages.People.Holes;
using Nagwag.Packs.Watch.Messages.People.Holes.Clothes;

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
        [
            ClothingColour.Black.Wire(), ClothingColour.Grey.Wire(), ClothingColour.Blue.Wire(),
            ClothingColour.Brown.Wire()
        ]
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
        var different = both.Count(look => look.Now != look.Then && IsSeen(look.Now) && IsSeen(look.Then) &&
                                           !(isNearAllowed && AreNear(look.Now, look.Then)));
        return (same, different);

        static bool IsSeen(string choice) => choice != Unknown && !Absent.Contains(choice);

        static bool AreNear(string one, string other) => Near.Any(row => row.Contains(one) && row.Contains(other));
    }

    /// <summary>What is known of it: a few words for each choice that says something.</summary>
    public IReadOnlyList<string> TellKnown() =>
        [.. All.Where(look => look.Choice != Unknown).Select(look => TellOne(look.Part, look.Choice))];

    /// <summary>
    /// What they wear in a word or two, such as "blue shirt", "shirt" or "in blue"; empty when neither is known.
    /// </summary>
    public string TellClothing()
    {
        var clothing = Clothing is ClothingKind.Other or ClothingKind.CannotTell ? "" : Clothing.Wire();
        // Mixed says that no colour stands out.
        if (Colour is ClothingColour.Mixed or ClothingColour.CannotTell) return clothing;
        if (clothing.Length == 0) return MessageText.Format(PeopleMessage.InColour, new ColourHoles(Colour.Wire()));

        var both = new ClothingHoles(Colour.Wire(), clothing);
        return MessageText.Format(PeopleMessage.Clothing, both);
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
