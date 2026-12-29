using Nagwag.Spotter.RfDetr.Numbers;
using Nagwag.Spotter.RfDetr.Pieces;

namespace Nagwag.Spotter.RfDetr.Tests.Pieces;

/// <summary>What the runs of one photo found twice becomes one box, and nobody is lost in the joining.</summary>
public sealed class PieceJoinerTests
{
    /// <summary>The same person in the whole view and in a piece is one box, the surer one, as it was.</summary>
    [Test]
    public void OnePersonInTwoPieces_IsOneBox()
    {
        var whole = Found.Person(0.40, 0.20, 0.50, 0.80, 0.7, run: 0);
        var piece = Found.Person(0.41, 0.22, 0.52, 0.81, 0.9, run: 3);

        var kept = PieceJoiner.Join([whole, piece]);

        Assert.That(kept, Is.EqualTo(new[] { piece }));
    }

    /// <summary>Two people who barely cover each other are two.</summary>
    [Test]
    public void TwoPeopleSideBySide_StayTwo()
    {
        var one = Found.Person(0.30, 0.20, 0.40, 0.80, 0.9, run: 0);
        var other = Found.Person(0.37, 0.20, 0.47, 0.80, 0.8, run: 2);

        Assert.That(PieceJoiner.Join([one, other]), Has.Count.EqualTo(2));
    }

    /// <summary>Within one run two people may stand behind each other, so only near one place are they one.</summary>
    [Test]
    public void WithinOneRun_ItTakesMoreToBeOne()
    {
        var front = Found.Person(0.30, 0.20, 0.40, 0.80, 0.9);
        var behind = Found.Person(0.32, 0.20, 0.42, 0.80, 0.8);
        var again = Found.Person(0.301, 0.20, 0.401, 0.80, 0.5);

        Assert.That(PieceJoiner.Join([front, behind, again]), Is.EqualTo(new[] { front, behind }));
    }

    /// <summary>A small box inside a larger one stays, so a dog held by a person keeps its box.</summary>
    [Test]
    public void ADogHeldByAPerson_IsBoth()
    {
        var person = Found.Person(0.30, 0.20, 0.50, 0.90, 0.9);
        var dog = Found.Animal(0.34, 0.40, 0.46, 0.60, 0.8, run: 2);

        Assert.That(PieceJoiner.Join([person, dog]), Is.EquivalentTo(new[] { person, dog }));
    }

    /// <summary>A person and an animal in one place are the person, though the animal scores higher.</summary>
    [Test]
    public void APersonAndAnAnimalInOnePlace_IsThePerson()
    {
        var animal = Found.Animal(0.30, 0.20, 0.50, 0.90, 0.9, run: 1);
        var person = Found.Person(0.31, 0.20, 0.50, 0.90, 0.4);

        Assert.That(PieceJoiner.Join([animal, person]), Is.EqualTo(new[] { person }));
    }

    /// <summary>A person cut in two by a piece's edge, and seen whole elsewhere, is no second person.</summary>
    [Test]
    public void APersonCutByAPiece_IsNotASecondOne()
    {
        var whole = Found.Person(0.28, 0.20, 0.40, 0.80, 0.7, run: 0);
        var sliver = Found.Person(0.333, 0.25, 0.36, 0.75, 0.95, run: 3, cut: true);

        Assert.That(PieceJoiner.Join([whole, sliver]), Is.EqualTo(new[] { whole }));
    }

    /// <summary>A cut box that no other run saw any of stays: it may be all there is of somebody.</summary>
    [Test]
    public void ACutBoxNobodyElseSaw_Stays()
    {
        var elsewhere = Found.Person(0.70, 0.20, 0.80, 0.80, 0.9, run: 0);
        var cut = Found.Person(0.333, 0.25, 0.36, 0.75, 0.5, run: 3, cut: true);

        Assert.That(PieceJoiner.Join([elsewhere, cut]), Is.EquivalentTo(new[] { elsewhere, cut }));
    }

    /// <summary>Two cut boxes that lie mostly on each other never take each other away: the surer one stays.</summary>
    [Test]
    public void TwoCutHalvesAndNothingElse_LeaveOne()
    {
        var left = Found.Person(0.30, 0.20, 0.50, 0.80, 0.8, run: 1, cut: true);
        var right = Found.Person(0.42, 0.20, 0.56, 0.80, 0.6, run: 3, cut: true);

        Assert.That(PieceJoiner.Join([left, right]), Is.EqualTo(new[] { left }));
    }

    /// <summary>An animal's box never drops a cut person, though the person lies wholly in it.</summary>
    [Test]
    public void AnAnimalsBox_NeverDropsACutPerson()
    {
        var animal = Found.Animal(0.28, 0.20, 0.40, 0.80, 0.9, run: 0);
        var person = Found.Person(0.333, 0.25, 0.36, 0.75, 0.5, run: 3, cut: true);

        Assert.That(PieceJoiner.Join([animal, person]), Is.EquivalentTo(new[] { animal, person }));
        Assert.That(PieceJoiner.IsTaken(person, [animal]), Is.False);
    }

    /// <summary>A box that covers only a little of a cut person may be somebody else's, so the person stays.</summary>
    [Test]
    public void ACutPersonOnlyTouched_IsStillThere()
    {
        var other = Found.Person(0.20, 0.20, 0.34, 0.80, 0.9, run: 0);
        var cut = Found.Person(0.333, 0.20, 0.45, 0.80, 0.6, run: 3, cut: true);

        Assert.That(PieceJoiner.Join([other, cut]), Is.EquivalentTo(new[] { other, cut }));
    }

    /// <summary>A cut box is dropped only for one that stays, never for one that is dropped itself.</summary>
    [Test]
    public void ACutBox_IsNeverDroppedForOneThatGoes()
    {
        var first = Found.Person(0.30, 0.20, 0.40, 0.80, 0.5, run: 1, cut: true);
        var second = Found.Person(0.34, 0.20, 0.46, 0.80, 0.6, run: 2, cut: true);
        var third = Found.Person(0.39, 0.20, 0.53, 0.80, 0.7, run: 3, cut: true);

        Assert.That(PieceJoiner.Join([first, second, third]), Is.EquivalentTo(new[] { first, third }));
    }

    /// <summary>A faint find is taken by a box that covers it, and by none that lies elsewhere.</summary>
    [Test]
    public void AFaintOne_IsTakenOnlyByABoxThatStandsForIt()
    {
        IReadOnlyList<RawFind> kept = [Found.Person(0.30, 0.20, 0.50, 0.90, 0.9)];

        Assert.That(PieceJoiner.IsTaken(Found.Animal(0.30, 0.20, 0.50, 0.90, 0.2), kept), Is.True);
        Assert.That(PieceJoiner.IsTaken(Found.Person(0.31, 0.20, 0.50, 0.90, 0.2, run: 2), kept), Is.True);
        Assert.That(PieceJoiner.IsTaken(Found.Person(0.45, 0.2, 0.52, 0.9, 0.2, run: 3, cut: true), kept), Is.True);
        Assert.That(PieceJoiner.IsTaken(Found.Person(0.47, 0.2, 0.55, 0.9, 0.2, run: 3, cut: true), kept), Is.False);
        Assert.That(PieceJoiner.IsTaken(Found.Person(0.45, 0.2, 0.52, 0.9, 0.2, run: 3), kept), Is.False);
        Assert.That(PieceJoiner.IsTaken(Found.Person(0.70, 0.20, 0.80, 0.90, 0.2), kept), Is.False);
    }

    /// <summary>A faint person under an animal's box is not taken: it may be a person called an animal.</summary>
    [Test]
    public void AFaintPersonWhereAnAnimalIs_IsNotTaken()
    {
        IReadOnlyList<RawFind> kept = [Found.Animal(0.30, 0.20, 0.50, 0.90, 0.9)];

        Assert.That(PieceJoiner.IsTaken(Found.Person(0.30, 0.20, 0.50, 0.90, 0.2), kept), Is.False);
    }
}
