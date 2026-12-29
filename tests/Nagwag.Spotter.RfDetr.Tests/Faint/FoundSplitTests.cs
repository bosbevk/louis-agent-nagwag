using Microsoft.Extensions.Time.Testing;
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
    public void SetUp() => _split = new FoundSplit(0.3, 0.15, new StillSpots(_clock));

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

    /// <summary>A high score under another class is no box, however high, but it is worth a look.</summary>
    [Test]
    public void AFindThatDoesNotLeadItsRow_IsNoBox_ButCalls()
    {
        var (boxes, calls) = _split.Split([Found.Person(0.3, 0.2, 0.4, 0.8, 0.9) with { LeadsItsRow = false }]);

        Assert.That(boxes, Is.Empty);
        Assert.That(calls, Is.True);
    }

    /// <summary>A faint sliver at a piece's edge, of somebody who has a box, asks for nothing.</summary>
    [Test]
    public void AFaintEdgeOfABox_CallsForNothing()
    {
        var (boxes, calls) = _split.Split(
        [
            Found.Person(0.28, 0.20, 0.40, 0.80, 0.9, run: 0),
            Found.Person(0.333, 0.25, 0.36, 0.75, 0.2, run: 3, cut: true)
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

    /// <summary>Whether a photo with this one find asks for a look.</summary>
    private bool Calls(RawFind find) => _split.Split([find]).CallsForALook;
}
