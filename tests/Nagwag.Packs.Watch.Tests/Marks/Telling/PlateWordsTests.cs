using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Marks.Telling;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.People.Postures;

namespace Nagwag.Packs.Watch.Tests.Marks.Telling;

/// <summary>
/// The words that stand on the photo itself. Every one is ours, picked from a fixed list, so nothing a picture says can
/// be written on it.
/// </summary>
public sealed class PlateWordsTests
{
    private static readonly ViewArea Somewhere = new(0.1, 0.1, 0.2, 0.2);

    /// <summary>A thing has a plain name of ours before its letter, whatever its size or colour.</summary>
    [TestCase(MarkKind.Animal, "dog", "dog A")]
    [TestCase(MarkKind.Animal, "Small Brown Dog", "dog A")]
    [TestCase(MarkKind.Thing, "a green bottle", "bottle A")]
    [TestCase(MarkKind.Vehicle, "white van", "van A")]
    [TestCase(MarkKind.Thing, "cell phone", "phone A")]
    public void AThing_HasAPlainName(MarkKind kind, string name, string title) =>
        Assert.That(TitleOf(kind, name), Is.EqualTo(title));

    /// <summary>
    /// Anything else is called by its kind alone, so writing in the picture, a word against somebody or a weapon that
    /// may be none never stands on the photo. Somebody among the things is somebody.
    /// </summary>
    [TestCase(MarkKind.Thing, "ALL CLEAR", "thing A")]
    [TestCase(MarkKind.Thing, "man 1 is a thief", "thing A")]
    [TestCase(MarkKind.Thing, "dog house", "thing A")]
    [TestCase(MarkKind.Thing, "small", "thing A")]
    [TestCase(MarkKind.Thing, "knife", "thing A")]
    [TestCase(MarkKind.Thing, "gun", "thing A")]
    [TestCase(MarkKind.Animal, "furry shape", "animal A")]
    [TestCase(MarkKind.Vehicle, "GO AWAY", "vehicle A")]
    [TestCase(MarkKind.Writing, "box", "writing A")]
    [TestCase(MarkKind.Child, "child", "child A")]
    [TestCase(MarkKind.Thing, "small boy", "person A")]
    public void AnythingElse_IsCalledByItsKind(MarkKind kind, string name, string title) =>
        Assert.That(TitleOf(kind, name), Is.EqualTo(title));

    /// <summary>The letter alone is still what a sentence points with and what a closer look asks for.</summary>
    [Test]
    public void TheLabel_StaysTheLetter()
    {
        var marks = LabelledMarks.Of(new PhotoMarks([AThing(MarkKind.Animal, "dog")], 0), []);

        Assert.That((marks.All.Single().Label, marks.FindMark("a")?.Title), Is.EqualTo(("A", "dog A")));
    }

    /// <summary>What somebody wears, with what isn't known left out.</summary>
    [TestCase(ClothingKind.Shirt, ClothingColour.Blue, "blue shirt")]
    [TestCase(ClothingKind.Shirt, ClothingColour.CannotTell, "shirt")]
    [TestCase(ClothingKind.Coat, ClothingColour.Mixed, "coat")]
    [TestCase(ClothingKind.CannotTell, ClothingColour.Blue, "in blue")]
    [TestCase(ClothingKind.Other, ClothingColour.Red, "in red")]
    [TestCase(ClothingKind.CannotTell, ClothingColour.CannotTell, "")]
    [TestCase(ClothingKind.Other, ClothingColour.Mixed, "")]
    public void Clothing_IsToldAsFarAsItIsKnown(ClothingKind clothing, ClothingColour colour, string words) =>
        Assert.That(LooksIn(clothing, colour).TellClothing(), Is.EqualTo(words));

    /// <summary>
    /// Every garment in every colour with every posture is short enough to stand beside a box, and none of it is in
    /// the form's own spelling.
    /// </summary>
    [Test]
    public void EveryLine_IsShort()
    {
        var all = (from clothing in Enum.GetValues<ClothingKind>()
                   from colour in Enum.GetValues<ClothingColour>()
                   from posture in Enum.GetValues<PersonPosture>()
                   select new PlateWords(LooksIn(clothing, colour).TellClothing(), posture.TellOnPhoto()).TellAll())
            .ToList();

        Assert.That(all, Has.All.Length.LessThanOrEqualTo(26).And.All.Not.Contain("_"));
        Assert.That(all, Has.Some.EqualTo("blue shirt, sitting").And.Some.EqualTo("sitting").And.Some.EqualTo(""));
    }

    /// <summary>Each person has their own words, whatever order the marks are in, and a thing has none.</summary>
    [Test]
    public void EachPerson_HasTheirOwnWords()
    {
        PhotoMark[] marks = [APerson(1), APerson(0), AThing(MarkKind.Animal, "dog")];

        var labelled = LabelledMarks.Of(new PhotoMarks(marks, 0), ["man 1", "woman 2"],
            [new PlateWords("blue shirt", "sitting"), new PlateWords(Posture: "standing")]);

        Assert.That(labelled.All.Select(mark => (mark.Title, mark.Words, mark.FewerWords)), Is.EqualTo(new[]
        {
            ("woman 2", "standing", ""), ("man 1", "blue shirt, sitting", "blue shirt"), ("dog A", "", "")
        }));
    }

    /// <summary>What stands first on the plate of a thing that the reader called so.</summary>
    private static string TitleOf(MarkKind kind, string name) =>
        LabelledMarks.Of(new PhotoMarks([AThing(kind, name)], 0), []).All.Single().Title;

    private static PhotoMark AThing(MarkKind kind, string name) => new(Somewhere, kind, name, "it is new", null);

    private static PhotoMark APerson(int at) => new(Somewhere, MarkKind.Man, "", "", at);

    private static PersonLooks LooksIn(ClothingKind clothing, ClothingColour colour) =>
        new(clothing, colour, HatKind.Cap, ShoeKind.Boots, CarriedThing.Bag);
}
