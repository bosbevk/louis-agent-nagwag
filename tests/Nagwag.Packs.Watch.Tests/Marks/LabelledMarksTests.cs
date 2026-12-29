using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;

namespace Nagwag.Packs.Watch.Tests.Marks;

/// <summary>What the labels on one photo point at, and which of them the watchman may say.</summary>
public sealed class LabelledMarksTests
{
    private static readonly ViewArea AtTheDoor = new(0.1, 0.2, 0.2, 0.5);
    private static readonly ViewArea ByTheGate = new(0.5, 0.7, 0.1, 0.1);
    private static readonly ViewArea OnTheRoad = new(0.7, 0.1, 0.2, 0.2);

    private static readonly LabelledMarks Marks = new(
    [
        new LabelledMark(new PhotoMark(AtTheDoor, MarkKind.Man, "", "to see what they are doing", 0), "man 1?"),
        new LabelledMark(new PhotoMark(ByTheGate, MarkKind.Thing, "small dark shape", "it isn't clear what it is",
            null), "A"),
        new LabelledMark(new PhotoMark(OnTheRoad, MarkKind.Vehicle, "white van", "its lights are on", null), "B")
    ]);

    /// <summary>A label leads to its place, however it is written, and one nobody was given leads nowhere.</summary>
    [Test]
    public void ALabel_LeadsToItsPlace()
    {
        string[] labels = ["A", " b ", "man 1", "Man 1?", "C", "man 2", "", "?"];

        Assert.That(labels.Select(Marks.FindPlace).ToArray(), Is.EqualTo((ViewArea?[])
            [ByTheGate, OnTheRoad, AtTheDoor, AtTheDoor, null, null, null, null]));
    }

    /// <summary>Each thing is one line, and people have their names already.</summary>
    [Test]
    public void EachThing_IsOneLine() => Assert.That(Marks.TellThings(), Is.EqualTo((string[])
        ["A: small dark shape, it isn't clear what it is", "B: white van, its lights are on"]));

    /// <summary>A letter that stands on this photo stays in the words, and any other goes, brackets and all.</summary>
    [TestCase("Something lies by the gate (A).", "Something lies by the gate (A).")]
    [TestCase("Something lies by the gate (C).", "Something lies by the gate.")]
    [TestCase("A shape (A) and a van (B, C).", "A shape (A) and a van (B).")]
    [TestCase("Two things (A and B) lie there.", "Two things (A and B) lie there.")]
    [TestCase("Two things (D, E and F) lie there.", "Two things lie there.")]
    [TestCase("A van (white) stands there (at 3).", "A van (white) stands there (at 3).")]
    [TestCase("A shape [A] and a dog [D].", "A shape [A] and a dog.")]
    [TestCase("Both ( A / D ) are new.", "Both (A) are new.")]
    public void ALetterNobodyWasGiven_IsTakenOut(string said, string told) =>
        Assert.That(Marks.TakeOutUnknown(said), Is.EqualTo(told));

    /// <summary>With no letter given, a capital in brackets is a word like any other.</summary>
    [Test]
    public void WithNoLetters_NoneIsTakenOut([Values] bool hasPerson)
    {
        const string said = "Man 1 stands at door (D).";
        var marks = new LabelledMarks(hasPerson ? [Marks.All[0]] : []);

        Assert.That((marks.TakeOutUnknown(said), marks.TakeOutAll(said)), Is.EqualTo((said, said)));
    }

    /// <summary>
    /// Everybody is on the photo the person sees, and a thing only when the words point at it or call it by its name.
    /// </summary>
    [TestCase("A White van stands there.", "man 1?,B")]
    [TestCase("White vans stand there.", "man 1?")]
    [TestCase("Something lies by the gate (A).", "man 1?,A")]
    [TestCase("Both (A, B) are new.", "man 1?,A,B")]
    [TestCase("Both (A/B) are new.", "man 1?,A,B")]
    [TestCase("A van [B] stands there.", "man 1?,B")]
    [TestCase("A van ( B ) stands there.", "man 1?,B")]
    [TestCase("A van stands there.", "man 1?")]
    [TestCase("", "man 1?")]
    public void AThing_IsShownOnlyWhenToldOf(string said, string shown) =>
        Assert.That(string.Join(",", Marks.KeepTold(said).All.Select(mark => mark.Label)), Is.EqualTo(shown));

    /// <summary>A thing with no mark goes along only when the words name it.</summary>
    [TestCase("A cat sits there.", "cat")]
    [TestCase("Nothing is new.", "")]
    public void AThingWithNoMark_IsKeptWhenNamed(string said, string kept) =>
        Assert.That(string.Join(",", (Marks with { Unplaced = ["cat", "cup"] }).KeepTold(said).Unplaced),
            Is.EqualTo(kept));
}
