using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Spotter.RfDetr.Numbers;
using Nagwag.Spotter.RfDetr.Pieces;

namespace Nagwag.Spotter.RfDetr.Tests.Pieces;

/// <summary>What the runs of one photo found twice becomes one box, and nobody is lost in the joining.</summary>
public sealed class PieceJoinerTests
{
    /// <summary>One on the default numbers.</summary>
    private static readonly PieceJoiner Joiner = new(new JoinLimits());

    /// <summary>Each number set stricter keeps a box that the default makes one with another, or drops.</summary>
    [Test]
    public void AStricterNumber_KeepsBothBoxes()
    {
        var person = Found.Person(0.30, 0.20, 0.50, 0.80, 0.9);
        var nearlyThere = Found.Person(0.31, 0.20, 0.51, 0.80, 0.8);
        var animal = Found.Animal(0.31, 0.20, 0.51, 0.80, 0.8);
        var sliver = Found.Person(0.45, 0.20, 0.52, 0.80, 0.8, run: 2, cut: true);

        Assert.Multiple(() =>
        {
            Holds(new JoinLimits(sameAcrossRuns: 0.95), nearlyThere with { Run = 2 });
            Holds(new JoinLimits(sameInOneRun: 0.95), nearlyThere);
            Holds(new JoinLimits(sameAsPerson: 0.95), animal);
            Holds(new JoinLimits(cutCovered: 0.9), sliver);
        });

        void Holds(JoinLimits stricter, RawFind other)
        {
            Assert.That(Joiner.Join([person, other]), Is.EqualTo(new[] { person }));
            Assert.That(new PieceJoiner(stricter).Join([person, other]), Is.EquivalentTo(new[] { person, other }));
        }
    }

    /// <summary>The same person in the whole view and in a piece is one box, the surer one, as it was.</summary>
    [Test]
    public void OnePersonInTwoPieces_IsOneBox()
    {
        var whole = Found.Person(0.40, 0.20, 0.50, 0.80, 0.7, run: 0);
        var piece = Found.Person(0.41, 0.22, 0.52, 0.81, 0.9, run: 2);

        var kept = Joiner.Join([whole, piece]);

        Assert.That(kept, Is.EqualTo(new[] { piece }));
    }

    /// <summary>Two people who barely cover each other are two.</summary>
    [Test]
    public void TwoPeopleSideBySide_StayTwo()
    {
        var one = Found.Person(0.30, 0.20, 0.40, 0.80, 0.9, run: 0);
        var other = Found.Person(0.37, 0.20, 0.47, 0.80, 0.8, run: 2);

        Assert.That(Joiner.Join([one, other]), Has.Count.EqualTo(2));
    }

    /// <summary>Within one run two people may stand behind each other, so only near one place are they one.</summary>
    [Test]
    public void WithinOneRun_ItTakesMoreToBeOne()
    {
        var front = Found.Person(0.30, 0.20, 0.40, 0.80, 0.9);
        var behind = Found.Person(0.32, 0.20, 0.42, 0.80, 0.8);
        var again = Found.Person(0.301, 0.20, 0.401, 0.80, 0.5);

        Assert.That(Joiner.Join([front, behind, again]), Is.EqualTo(new[] { front, behind }));
    }

    /// <summary>A small box inside a larger one stays, so a dog held by a person keeps its box.</summary>
    [Test]
    public void ADogHeldByAPerson_IsBoth()
    {
        var person = Found.Person(0.30, 0.20, 0.50, 0.90, 0.9);
        var dog = Found.Animal(0.34, 0.40, 0.46, 0.60, 0.8, run: 2);

        Assert.That(Joiner.Join([person, dog]), Is.EquivalentTo(new[] { person, dog }));
    }

    /// <summary>A person and an animal in one place are the person, though the animal scores higher.</summary>
    [Test]
    public void APersonAndAnAnimalInOnePlace_IsThePerson()
    {
        var animal = Found.Animal(0.30, 0.20, 0.50, 0.90, 0.9, run: 1);
        var person = Found.Person(0.31, 0.20, 0.50, 0.90, 0.4);

        Assert.That(Joiner.Join([animal, person]), Is.EqualTo(new[] { person }));
    }

    /// <summary>A person cut in two by a piece's edge, and seen whole elsewhere, is no second person.</summary>
    [Test]
    public void APersonCutByAPiece_IsNotASecondOne()
    {
        var whole = Found.Person(0.28, 0.20, 0.40, 0.80, 0.7, run: 0);
        var sliver = Found.Person(0.333, 0.25, 0.36, 0.75, 0.95, run: 2, cut: true);

        Assert.That(Joiner.Join([whole, sliver]), Is.EqualTo(new[] { whole }));
    }

    /// <summary>A cut box that no other run saw any of stays: it may be all there is of somebody.</summary>
    [Test]
    public void ACutBoxNobodyElseSaw_Stays()
    {
        var elsewhere = Found.Person(0.70, 0.20, 0.80, 0.80, 0.9, run: 0);
        var cut = Found.Person(0.333, 0.25, 0.36, 0.75, 0.5, run: 2, cut: true);

        Assert.That(Joiner.Join([elsewhere, cut]), Is.EquivalentTo(new[] { elsewhere, cut }));
    }

    /// <summary>Two cut boxes that lie mostly on each other never take each other away: the surer one stays.</summary>
    [Test]
    public void TwoCutHalvesAndNothingElse_LeaveOne()
    {
        var left = Found.Person(0.30, 0.20, 0.50, 0.80, 0.8, run: 1, cut: true);
        var right = Found.Person(0.42, 0.20, 0.56, 0.80, 0.6, run: 2, cut: true);

        Assert.That(Joiner.Join([left, right]), Is.EqualTo(new[] { left }));
    }

    /// <summary>
    /// Somebody anywhere in the view is one person, whole in a piece or cut by two or by all of them. That holds
    /// however wide they are, also when the whole view missed them, and asks for no other look.
    /// </summary>
    [Test]
    public void SomebodyAnywhere_IsOnePerson([Values] bool onTheCard,
        [Values(0.04, 0.12, 0.2, 0.4)] double wide, [Values] bool isInTheView)
    {
        for (var left = 0.0; left <= 1 - wide; left += 0.01)
        {
            List<RawFind> finds = [.. Found.InPieces(PiecesOf(onTheCard), left, left + wide)];
            if (isInTheView) finds.Insert(0, Found.Person(left, 0.20, left + wide, 0.80, 0.7));

            var kept = Joiner.Join(finds);

            Assert.That((kept.Count, Joiner.HasLostACutPerson(finds, kept)), Is.EqualTo((1, false)), $"at {left:0.00}");
        }
    }

    /// <summary>Two people beside each other at a seam, each in several pieces and cut by some, stay two.</summary>
    [TestCase(false, 0.30, 0.47, 0.48, 0.70)]
    [TestCase(true, 0.20, 0.33, 0.34, 0.49)]
    [TestCase(true, 0.22, 0.49, 0.51, 0.80)]
    [TestCase(true, 0.05, 0.45, 0.47, 0.90)]
    public void TwoPeopleAtASeam_StayTwo(bool onTheCard, double left, double right, double nextLeft, double nextRight)
    {
        var pieces = PiecesOf(onTheCard);
        IReadOnlyList<RawFind> finds =
            [.. Found.InPieces(pieces, left, right), .. Found.InPieces(pieces, nextLeft, nextRight)];

        var kept = Joiner.Join(finds).Select(find => find.Box.Area.Left + (find.Box.Area.Width / 2)).ToList();

        Assert.That((kept.Count, kept.Count(middle => middle < right)), Is.EqualTo((2, 1)));
    }

    /// <summary>Somebody who reaches a sliver into a piece where another was cut is no part of them.</summary>
    [Test]
    public void ASliverInAPiece_IsNobodysPart()
    {
        var reachesIn = Found.Person(0.40, 0.20, 0.453, 0.80, 0.9);
        var beside = Found.Person(0.47, 0.20, 0.56, 0.80, 0.9);
        var cut = Found.Person(0.45, 0.20, 0.52, 0.80, 0.5, run: 2, cut: true);

        Assert.That(Joiner.HasLostACutPerson([reachesIn, beside, cut], [reachesIn, beside]), Is.True);
    }

    private static LookPieces PiecesOf(bool onTheCard) =>
        onTheCard ? LookPieces.ForTheCard : LookPieces.ForTheProcessor;

    /// <summary>An animal's box never drops a cut person, though the person lies wholly in it.</summary>
    [Test]
    public void AnAnimalsBox_NeverDropsACutPerson()
    {
        var animal = Found.Animal(0.28, 0.20, 0.40, 0.80, 0.9, run: 0);
        var person = Found.Person(0.333, 0.25, 0.36, 0.75, 0.5, run: 2, cut: true);

        Assert.That(Joiner.Join([animal, person]), Is.EquivalentTo(new[] { animal, person }));
        Assert.That(Joiner.IsTaken(person, [animal]), Is.False);
    }

    /// <summary>A box that covers only a little of a cut person may be somebody else's, so the person stays.</summary>
    [Test]
    public void ACutPersonOnlyTouched_IsStillThere()
    {
        var other = Found.Person(0.20, 0.20, 0.34, 0.80, 0.9, run: 0);
        var cut = Found.Person(0.333, 0.20, 0.45, 0.80, 0.6, run: 2, cut: true);

        Assert.That(Joiner.Join([other, cut]), Is.EquivalentTo(new[] { other, cut }));
    }

    /// <summary>A cut box is dropped only for one that stays, never for one that is dropped itself.</summary>
    [Test]
    public void ACutBox_IsNeverDroppedForOneThatGoes()
    {
        var first = Found.Person(0.30, 0.20, 0.40, 0.80, 0.5, run: 1, cut: true);
        var second = Found.Person(0.34, 0.20, 0.46, 0.80, 0.6, run: 2, cut: true);
        var third = Found.Person(0.39, 0.20, 0.53, 0.80, 0.7, run: 1, cut: true);

        Assert.That(Joiner.Join([first, second, third]), Is.EquivalentTo(new[] { first, third }));
    }

    /// <summary>A faint find is taken by a box that covers it, and by none that lies elsewhere.</summary>
    [Test]
    public void AFaintOne_IsTakenOnlyByABoxThatStandsForIt()
    {
        IReadOnlyList<RawFind> kept = [Found.Person(0.30, 0.20, 0.50, 0.90, 0.9)];

        Assert.That(Joiner.IsTaken(Found.Animal(0.30, 0.20, 0.50, 0.90, 0.2), kept), Is.True);
        Assert.That(Joiner.IsTaken(Found.Person(0.31, 0.20, 0.50, 0.90, 0.2, run: 2), kept), Is.True);
        Assert.That(Joiner.IsTaken(Found.Person(0.45, 0.2, 0.52, 0.9, 0.2, run: 2, cut: true), kept), Is.True);
        Assert.That(Joiner.IsTaken(Found.Person(0.47, 0.2, 0.55, 0.9, 0.2, run: 2, cut: true), kept), Is.False);
        Assert.That(Joiner.IsTaken(Found.Person(0.45, 0.2, 0.52, 0.9, 0.2, run: 2), kept), Is.False);
        Assert.That(Joiner.IsTaken(Found.Person(0.70, 0.20, 0.80, 0.90, 0.2), kept), Is.False);
    }

    /// <summary>One animal called a cat and a dog in one run is one animal, by its surer name and unsure.</summary>
    [Test]
    public void OneAnimalUnderTwoNames_IsOneAndUnsure()
    {
        var cat = Found.Animal(0.30, 0.20, 0.50, 0.60, 0.84).Named(AnimalKind.Cat);
        var dog = Found.Animal(0.30, 0.20, 0.52, 0.66, 0.73).Named(AnimalKind.Dog);

        var kept = Joiner.Join([dog, cat]);

        Assert.That(kept.Single().Box, Is.EqualTo(cat.Box with { IsUnsure = true }));
    }

    /// <summary>A cat beside a dog are two, and two boxes of one name make nothing unsure.</summary>
    [Test]
    public void AnimalsApart_OrOfOneName_AreSure()
    {
        var cat = Found.Animal(0.10, 0.20, 0.30, 0.60, 0.8).Named(AnimalKind.Cat);
        var dog = Found.Animal(0.60, 0.20, 0.80, 0.60, 0.9).Named(AnimalKind.Dog);
        var again = Found.Animal(0.10, 0.20, 0.30, 0.61, 0.7, run: 1).Named(AnimalKind.Cat);

        Assert.That(Joiner.Join([cat, dog, again]), Is.EquivalentTo(new[] { cat, dog }));
    }

    /// <summary>A faint person under an animal's box is not taken: it may be a person called an animal.</summary>
    [Test]
    public void AFaintPersonWhereAnAnimalIs_IsNotTaken()
    {
        IReadOnlyList<RawFind> kept = [Found.Animal(0.30, 0.20, 0.50, 0.90, 0.9)];

        Assert.That(Joiner.IsTaken(Found.Person(0.30, 0.20, 0.50, 0.90, 0.2), kept), Is.False);
    }
}
