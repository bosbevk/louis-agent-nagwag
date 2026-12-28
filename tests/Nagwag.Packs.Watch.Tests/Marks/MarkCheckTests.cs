using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Marks.Checking;

namespace Nagwag.Packs.Watch.Tests.Marks;

/// <summary>
/// Which of a model's marks can be drawn: a bad one is left out and counted, the good ones stay, people stand first and
/// there are at most five.
/// </summary>
public sealed class MarkCheckTests
{
    private static readonly SeenSize Photo = new(1000, 1000, 1000);

    /// <summary>A person's name and reason are never the model's.</summary>
    [Test]
    public void APersonsMark_HoldsOurWordsAlone()
    {
        var said = new SaidMark("man", At(100), Name: "Piet", Why: "up to no good", PersonAt: 0);

        var mark = MarkCheck.Check([said], Photo).Marks.Single();

        Assert.That((mark.Kind, mark.Name, mark.Why, mark.PersonAt),
            Is.EqualTo((MarkKind.Man, "", "to see what they are doing", (int?)0)));
    }

    /// <summary>One bad mark is left out and counted, and the good one beside it stays.</summary>
    [TestCaseSource(nameof(BadMarks))]
    public void ABadMark_IsLeftOutAndCounted(SaidMark bad)
    {
        var marks = MarkCheck.Check([bad, Dog()], Photo);

        Assert.That((marks.Marks.Single().Name, marks.LeftOut), Is.EqualTo(("dog", 1)));
    }

    /// <summary>A name and a reason as long as they may be are kept as they are.</summary>
    [Test]
    public void ANameAndAReason_AsLongAsTheyMayBe_AreKept()
    {
        var said = Dog() with { Name = new string('a', 30), Why = new string('b', 70) };

        var mark = MarkCheck.Check([said], Photo).Marks.Single();

        Assert.That((mark.Name, mark.Why), Is.EqualTo((said.Name, said.Why)));
    }

    /// <summary>Words with other signs than letters, digits and simple ones give way to our own.</summary>
    [TestCase("thing", "it isn't clear what it is")]
    [TestCase("writing", "it has writing")]
    public void WordsThatAreNotPlain_GiveWayToOurs(string kind, string ours)
    {
        var said = Dog() with { Kind = kind, Name = "\"STOP\"", Why = "reads <stop>" };

        var mark = MarkCheck.Check([said], Photo).Marks.Single();

        Assert.That((mark.Name, mark.Why), Is.EqualTo(("a thing", ours)));
    }

    /// <summary>People come before things, each in the model's order, and a sixth is left out.</summary>
    [Test]
    public void PeopleStandFirst_AndASixthIsLeftOut()
    {
        SaidMark[] said =
        [
            Dog() with { Place = At(0) },
            Dog() with { Place = At(100) },
            new("man", At(200), PersonAt: 0),
            new("woman", At(300), PersonAt: 1),
            Dog() with { Place = At(400) },
            Dog() with { Place = At(500) }
        ];

        var marks = MarkCheck.Check(said, Photo);

        Assert.That(marks.Marks.Select(mark => mark.Area.Left), Is.EqualTo(new[] { 0.2, 0.3, 0.0, 0.1, 0.4 }));
        Assert.That(marks.LeftOut, Is.EqualTo(1));
    }

    /// <summary>Two places that share four fifths of what they cover together are one, and the first stays.</summary>
    [TestCase(180, 1)]
    [TestCase(179, 2)]
    public void TwoMarksThatNearlyCoverEachOther_AreOne(int secondBottom, int kept)
    {
        var second = Dog() with { Name = "cat", Place = new SaidPlace(100, 100, 200, secondBottom) };

        var marks = MarkCheck.Check([Dog() with { Place = At(100) }, second], Photo);

        Assert.That((marks.Marks.Count, marks.Marks[0].Name, marks.LeftOut), Is.EqualTo((kept, "dog", 2 - kept)));
    }

    /// <summary>A square of 100 pixels that starts this far across and down.</summary>
    private static SaidPlace At(int start) => new(start, 100, start + 100, 200);

    /// <summary>A good mark round a thing.</summary>
    private static SaidMark Dog() => new("animal", new SaidPlace(600, 600, 700, 700), "dog", "it is by the gate");

    /// <summary>Each reason a mark is left out, one at a time.</summary>
    private static IEnumerable<TestCaseData> BadMarks()
    {
        var good = new SaidMark("animal", At(100), "fox", "it is at the bins");
        yield return Named(good with { Place = new SaidPlace(null, 100, 200, 200) }, "no place");
        yield return Named(good with { Kind = "ghost" }, "unknown kind");
        yield return Named(good with { Kind = null }, "no kind");
        yield return Named(good with { Kind = "man" }, "a person with no place in the list");
        yield return Named(good with { PersonAt = 0 }, "a listed person who is no person");
        yield return Named(good with { Name = " " }, "no name");
        yield return Named(good with { Name = new string('a', 31) }, "a long name");
        yield return Named(good with { Why = new string('b', 71) }, "a long reason");
    }

    /// <summary>A case by the name of what is wrong with it.</summary>
    private static TestCaseData Named(SaidMark mark, string wrong) => new TestCaseData(mark).SetArgDisplayNames(wrong);
}
