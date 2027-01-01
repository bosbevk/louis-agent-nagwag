using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Spotter.RfDetr.Faint;
using Nagwag.Spotter.RfDetr.Numbers;
using Nagwag.Spotter.RfDetr.Tests.Pieces;

namespace Nagwag.Spotter.RfDetr.Tests.Faint;

/// <summary>A sure find is a box; a faint one only asks for a closer look, once while it stays where it is.</summary>
public sealed class FoundSplitTests
{
    private readonly FakeTimeProvider _clock = new();
    private FoundSplit _split = null!;

    [SetUp]
    public void SetUp() => _split = new FoundSplit(new RfDetrLimits(), _clock);

    /// <summary>Between the two thresholds there is no box, only the yes.</summary>
    [Test]
    public void AFaintFind_CallsForALook_AndIsNoBox()
    {
        var (boxes, calls) = _split.Split([Found.Person(0.3, 0.2, 0.4, 0.8, 0.2)]);

        Assert.That(boxes, Is.Empty);
        Assert.That(calls, Is.True);
    }

    /// <summary>A sure find is a box, and on its own asks for nothing more.</summary>
    [Test]
    public void ASureFind_IsABox_AndCallsForNothing()
    {
        var find = Found.Person(0.3, 0.2, 0.4, 0.8, 0.3);

        var (boxes, calls) = _split.Split([find]);

        Assert.That(boxes, Is.EqualTo(new[] { find.Box }));
        Assert.That(calls, Is.False);
    }

    /// <summary>An animal under another class's higher score is no box, however high, but it is worth a look.</summary>
    [Test]
    public void AnAnimalThatDoesNotLeadItsRow_IsNoBox_ButCalls()
    {
        var (boxes, calls) = _split.Split([Found.Animal(0.3, 0.2, 0.4, 0.8, 0.9) with { LeadsItsRow = false }]);

        Assert.That(boxes, Is.Empty);
        Assert.That(calls, Is.True);
    }

    /// <summary>
    /// A person sure enough for a box has one in every photo, whatever else its row says and however long they stay.
    /// With an animal in the same place it says so.
    /// </summary>
    [TestCase(0.3)]
    [TestCase(0.9)]
    public void ASurePersonWhoStaysPut_IsABoxEachTime_ThoughAnotherClassScoresHigher(double score)
    {
        var person = Found.Person(0.3, 0.2, 0.4, 0.8, score) with { LeadsItsRow = false };
        var chair = Found.Animal(0.3, 0.2, 0.4, 0.8, 0.95);

        for (var photo = 0; photo < 3; photo++)
        {
            Assert.That(_split.Split([chair, person]).Boxes,
                Is.EqualTo(new[] { person.Box with { MayBeAnimal = true } }),
                $"photo {photo}");
            _clock.Advance(TimeSpan.FromSeconds(0.5));
        }
    }

    /// <summary>
    /// A cut person who goes for a box over most of them may be somebody else, so each photo asks for a look.
    /// </summary>
    [Test]
    public void ACutPersonWhoGoes_CallsEachTime()
    {
        var front = Found.Person(0.28, 0.20, 0.40, 0.80, 0.9, run: 0);
        var cut = Found.Person(0.333, 0.25, 0.36, 0.75, 0.5, run: 2, cut: true);

        for (var photo = 0; photo < 2; photo++)
        {
            var (boxes, calls) = _split.Split([front, cut]);

            Assert.That(boxes, Is.EqualTo(new[] { front.Box }));
            Assert.That(calls, Is.True, $"photo {photo}");
        }
    }

    /// <summary>A cut box in nearly the place of the one that stays is the same person, and asks nothing.</summary>
    [Test]
    public void ACutPersonSeenTwice_CallsForNothing()
    {
        var whole = Found.Person(0.30, 0.20, 0.40, 0.80, 0.9, run: 0);
        var cut = Found.Person(0.30, 0.20, 0.39, 0.80, 0.8, run: 2, cut: true);

        Assert.That(_split.Split([whole, cut]).CallsForALook, Is.False);
    }

    /// <summary>
    /// The part of somebody that a piece shows, up to its side, is clearly them. It asks nothing, or one person who
    /// stands at a piece's side would ask for a look in every photo.
    /// </summary>
    [Test]
    public void ThePartOfOnePersonAPieceShows_CallsForNothing()
    {
        var whole = Found.Person(0.24, 0.20, 0.38, 0.80, 0.9, run: 0);
        var part = Found.Person(0.30, 0.21, 0.38, 0.80, 0.8, run: 2, cut: true);

        Assert.That(_split.Split([whole, part]).CallsForALook, Is.False);
    }

    /// <summary>With the still spots forgotten, what stayed put calls once more.</summary>
    [Test]
    public void AfterForgetting_WhatStayedPut_CallsAgain()
    {
        var shelf = Found.Person(0.30, 0.20, 0.40, 0.50, 0.2);
        Assert.That((Calls(shelf), Calls(shelf)), Is.EqualTo((true, false)));

        _split.Forget();

        Assert.That((Calls(shelf), Calls(shelf)), Is.EqualTo((true, false)));
    }

    /// <summary>A faint sliver at a piece's edge, of somebody who has a box, asks for nothing.</summary>
    [Test]
    public void AFaintEdgeOfABox_CallsForNothing()
    {
        var (boxes, calls) = _split.Split(
        [
            Found.Person(0.28, 0.20, 0.40, 0.80, 0.9, run: 0),
            Found.Person(0.333, 0.25, 0.36, 0.75, 0.2, run: 2, cut: true)
        ]);

        Assert.That(boxes, Has.Count.EqualTo(1));
        Assert.That(calls, Is.False);
    }

    /// <summary>What calls and never moves calls once, though the next photo finds it a hair elsewhere.</summary>
    [Test]
    public void APictureOnAShelf_CallsOnce()
    {
        Assert.That(Calls(Found.Person(0.30, 0.20, 0.40, 0.50, 0.2)), Is.True);

        _clock.Advance(TimeSpan.FromSeconds(3));

        Assert.That(Calls(Found.Person(0.301, 0.20, 0.401, 0.50, 0.25)), Is.False);
    }

    /// <summary>
    /// A faint person is told of on every photo, also once they stay still and call no more. An animal or somebody who
    /// has a box is none.
    /// </summary>
    [Test]
    public void AFaintPersonWhoStaysPut_IsToldOfEachTime()
    {
        var faint = Found.Person(0.30, 0.20, 0.40, 0.50, 0.2);
        Calls(faint);

        Assert.That((Calls(faint), _split.HasFaintPerson([faint])), Is.EqualTo((false, true)));
        Assert.That(_split.HasFaintPerson([Found.Animal(0.30, 0.20, 0.40, 0.50, 0.2)]), Is.False);
        Assert.That(_split.HasFaintPerson([faint, Found.Person(0.30, 0.20, 0.40, 0.50, 0.9)]), Is.False);
    }

    /// <summary>A cut person whom no box stands for is told of too.</summary>
    [Test]
    public void ACutPersonWhoWasLost_IsToldOf()
    {
        var front = Found.Person(0.24, 0.20, 0.38, 0.80, 0.9, run: 0);
        var cut = Found.Person(0.30, 0.40, 0.38, 0.60, 0.2, run: 2, cut: true);

        Assert.That(_split.HasFaintPerson([cut]), Is.True);
        Assert.That(_split.HasFaintPerson([front, cut]), Is.False, "the one in front stands for that sliver");
    }

    /// <summary>A still spot keeps only the yes away, never a box, even a box in the very place.</summary>
    [Test]
    public void AStillSpot_NeverTakesABoxAway()
    {
        Calls(Found.Person(0.3, 0.2, 0.4, 0.8, 0.2));

        var (boxes, _) = _split.Split([Found.Person(0.3, 0.2, 0.4, 0.8, 0.5)]);

        Assert.That(boxes, Has.Count.EqualTo(1));
    }

    /// <summary>A still spot an animal made keeps no person quiet who turns up in its place.</summary>
    [Test]
    public void AFaintPersonWhereAnAnimalStayed_Calls()
    {
        Calls(Found.Animal(0.3, 0.2, 0.4, 0.8, 0.2));

        Assert.That(Calls(Found.Person(0.3, 0.2, 0.4, 0.8, 0.2)), Is.True);
        Assert.That(Calls(Found.Person(0.3, 0.2, 0.4, 0.8, 0.2)), Is.False);
        Assert.That(Calls(Found.Animal(0.3, 0.2, 0.4, 0.8, 0.2)), Is.False);
    }

    /// <summary>
    /// A person whose box lies inside a likely animal's stays, and is marked. One beside it, partly behind it or in the
    /// box of an animal that is hardly one, isn't.
    /// </summary>
    [TestCase(0.40, 0.30, 0.60, 0.70, 0.9, true)]
    [TestCase(0.30, 0.20, 0.70, 0.80, 0.9, true)]
    [TestCase(0.28, 0.20, 0.68, 0.80, 0.9, true)]
    [TestCase(0.20, 0.20, 0.60, 0.80, 0.9, false)]
    [TestCase(0.72, 0.20, 0.90, 0.80, 0.9, false)]
    [TestCase(0.40, 0.30, 0.60, 0.70, 0.49, false)]
    public void APersonInsideAnAnimal_StaysAndIsMarked(double left, double top, double right, double bottom,
        double animal, bool isMarked)
    {
        var (boxes, _) = _split.Split(
            [Found.Animal(0.30, 0.20, 0.70, 0.80, animal), Found.Person(left, top, right, bottom, 0.6)]);

        Assert.That(boxes.Single(box => box.Kind == SpottedKind.Person).MayBeAnimal, Is.EqualTo(isMarked));
    }

    /// <summary>Whether a photo with this one find asks for a look.</summary>
    private bool Calls(RawFind find) => _split.Split([find]).CallsForALook;
}
