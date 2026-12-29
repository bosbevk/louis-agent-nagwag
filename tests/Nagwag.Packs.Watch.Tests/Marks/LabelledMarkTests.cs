using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.People;
using static Nagwag.Packs.Watch.Tests.People.Descriptions;

namespace Nagwag.Packs.Watch.Tests.Marks;

/// <summary>A person's mark carries the name the chat gave, and every other mark a letter.</summary>
public sealed class LabelledMarkTests
{
    private static readonly ViewArea Somewhere = new(0.1, 0.1, 0.2, 0.2);

    /// <summary>
    /// People go by name, whether or not there is a doubt, and the rest from A on. One with no number yet is only
    /// called what they are.
    /// </summary>
    [Test]
    public void PeopleGoByName_AndTheRestByLetter()
    {
        SeenPerson[] people =
        [
            new(1, PersonWord.Man, Clear, IsAgain: false),
            new(2, PersonWord.Man, Other, IsAgain: true, IsUnsure: true),
            new(null, PersonWord.Woman, Other, IsAgain: false)
        ];
        var marks = new PhotoMarks([Person(1), Person(0), Person(2), Thing(), Thing()], 0);

        var labelled = LabelledMark.LabelAll(marks, [.. people.Select(person => person.TellName())]);

        Assert.That(labelled.Select(mark => mark.Label),
            Is.EqualTo(new[] { "man 2", "man 1", "woman", "A", "B" }));
    }

    /// <summary>A mark for somebody who has no name is left out, and the letters still start at A.</summary>
    [Test]
    public void APersonWithoutAName_GetsNoMark()
    {
        var labelled = LabelledMark.LabelAll(new PhotoMarks([Person(3), Thing()], 0), ["man 1"]);

        Assert.That(labelled.Select(mark => mark.Label), Is.EqualTo(new[] { "A" }));
    }

    /// <summary>The mark of the person listed here.</summary>
    private static PhotoMark Person(int at) => new(Somewhere, MarkKind.Man, "", "to see them", at);

    /// <summary>The mark of a thing.</summary>
    private static PhotoMark Thing() => new(Somewhere, MarkKind.Thing, "box", "it is new", null);
}
