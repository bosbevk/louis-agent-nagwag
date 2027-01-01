using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Marks.Telling;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Tests.Marks.Found;

/// <summary>
/// The person finder's boxes carry what the chat calls everybody, with no number and no letter to point with.
/// </summary>
public sealed class FoundLabelsTests
{
    private static readonly ViewArea Somewhere = new(0.1, 0.1, 0.2, 0.2);

    private static readonly PhotoMark ADog = new(Somewhere, MarkKind.Animal, "dog", "", null);

    /// <summary>Somebody goes by their clothes, or is a person, and an animal and a car by their kind.</summary>
    [Test]
    public void APlate_HasNoNumberAndNoLetter()
    {
        var marks = Found([Person(0), Person(1), ADog, ADog with { Kind = MarkKind.Vehicle, Name = "car" }],
            new PlateWords("blue shirt", "sitting"), new PlateWords());

        Assert.That(marks.All.Select(mark => (mark.Title, mark.Words)), Is.EqualTo(new[]
        {
            ("blue shirt", "sitting"), ("person", ""), ("dog", ""), ("car", "")
        }));
    }

    /// <summary>The names the program goes by stay, so the watch still knows who stands where.</summary>
    [Test]
    public void AName_StillLeadsToItsPlace() => Assert.That(
        Found([Person(0)], new PlateWords("blue shirt")).FindPlace("man 1"), Is.EqualTo(Somewhere));

    /// <summary>Each has a label of its own for a closer look, somebody the model left out too.</summary>
    [Test]
    public void EveryLabel_IsOnesAlone()
    {
        var unnamed = new PhotoMark(Somewhere, MarkKind.Person, "person", "", null);

        Assert.That(Found([Person(0), unnamed, ADog, ADog], new PlateWords("blue shirt")).TellLabels(),
            Is.EqualTo("man 1, unnamed person, dog, dog (2)"));
    }

    /// <summary>The AI gets no letters for them, its own brackets stay, and all stay on the photo unnamed.</summary>
    [Test]
    public void NothingPointsByALetter_AndEverythingStays()
    {
        var marks = Found([ADog]);

        Assert.That((marks.HasLetters, marks.TellThings().Count), Is.EqualTo((false, 0)));
        Assert.That(marks.TakeOutUnknown("At door (D)."), Is.EqualTo("At door (D)."));
        Assert.That(marks.KeepTold("").All, Has.Count.EqualTo(1));
    }

    /// <summary>A photo with only a dog in a box says nothing of pointing, whoever may be there.</summary>
    [Test]
    public void ADogAlone_BringsNoSentence([Values(PeopleSeen.None, PeopleSeen.CannotTell)] PeopleSeen people)
    {
        var photo = new OfferedPhoto(new EyePhoto(new byte[] { 1 }, "Taken."), Found([ADog]), people);

        Assert.That(photo.TellShown(isMarked: true).How, Is.EqualTo(ShownPhoto.Shown));
    }

    private static PhotoMark Person(int at) => new(Somewhere, MarkKind.Man, "", "", at);

    private static LabelledMarks Found(PhotoMark[] marks, params PlateWords[] plates) => LabelledMarks.Of(
        new PhotoMarks(marks, 0) { AreFound = true }, [.. plates.Select((_, at) => $"man {at + 1}")], plates);
}
