using Nagwag.Packs.Watch.Movements.Waking.Following;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Members.Parked;

/// <summary>A vehicle that only stands there wakes nobody, and one that does anything more does.</summary>
public sealed class ParkedVehicleTests
{
    /// <summary>An empty yard, and one with a parked car or truck told in other words each time, wake nobody.</summary>
    [TestCase("", "")]
    [TestCase("stands parked", "parked by the hedge")]
    [TestCase("is stationary", "")]
    [TestCase("", "stands there")]
    public void AParkedVehicle_WakesNobody(string first, string then)
    {
        var visit = new PlayedVisit();

        Assert.That(NeedsWords(visit), Is.False, "an empty yard");
        visit = new PlayedVisit();
        Assert.That(NeedsWords(visit, first), Is.False);
        Assert.That(NeedsWords(visit, then), Is.False);
        Assert.That(visit.Scene, Does.Contain("NEW: nothing").And.Contain("C1"), "it still stands in the scene");
    }

    /// <summary>What moves, or shows that somebody is at it, wakes the AI in the first look too.</summary>
    [TestCase("drives in")]
    [TestCase("parked, door open")]
    [TestCase("stands with its headlights on")]
    [TestCase("parked, engine running")]
    [TestCase("parked, broken window")]
    [TestCase("reversing")]
    public void AVehicleThatDoesMore_Wakes(string does)
    {
        Assert.That(NeedsWords(new PlayedVisit(), does), Is.True);

        var visit = new PlayedVisit();
        NeedsWords(visit, "stands parked");
        Assert.That(NeedsWords(visit, does), Is.True, "also after it was parked");
    }

    /// <summary>One that drove in and then parks is news once, and so is one that comes later without a word.</summary>
    [Test]
    public void AVehicleThatCame_IsNews()
    {
        var visit = new PlayedVisit();
        NeedsWords(visit, "drives in");
        Assert.That(NeedsWords(visit, "stands parked"), Is.True);
        Assert.That(NeedsWords(visit, "parked by the gate"), Is.False);

        visit = new PlayedVisit();
        NeedsWords(visit);
        Assert.That(NeedsWords(visit, ""), Is.True);
    }

    /// <summary>One that is gone, and one that is back, are news.</summary>
    [Test]
    public void AParkedVehicleThatGoes_IsNews()
    {
        var visit = new PlayedVisit();
        NeedsWords(visit, "stands parked");
        NeedsWords(visit);

        Assert.That(NeedsWords(visit), Is.True);
        Assert.That(NeedsWords(visit, "stands parked"), Is.True);
    }

    /// <summary>
    /// A vehicle with no name that does nothing may be a gate, so it is a maybe until it is in two looks in a row.
    /// </summary>
    [Test]
    public void ANamelessVehicle_IsAMaybe_UntilTwoLooksInARowHaveIt()
    {
        var (visit, thing) = (new PlayedVisit(), What("vehicle orange small", ""));
        foreach (var hasIt in new[] { true, false, true, false, false, true })
        {
            visit.See(hasIt ? [thing] : []);
            Assert.That(visit.Last.Untold, Is.Empty);
            Assert.That(visit.Scene, Does.Contain("NEW: nothing").And.Contain("C1: maybe"));
        }

        Assert.That(visit.See(thing), Does.Contain("The vehicle is there"));
        Assert.That(visit.Scene, Does.Contain("C1: sure"));
    }

    /// <summary>One that moves, or that has a name, is there at the first look.</summary>
    [TestCase("", "drives in")]
    [TestCase("van", "")]
    public void AVehicleThatIsSure_IsInTheFirstLook(string name, string does)
    {
        var visit = new PlayedVisit();
        visit.See(What("vehicle orange small", name, does));

        Assert.That(visit.Last.Untold, Has.Count.EqualTo(1));
        Assert.That(visit.Scene, Does.Contain("C1: sure"));
    }

    /// <summary>
    /// While the person finder gave no answer, even one with a name that moves is a maybe, however many looks have it.
    /// Once it found one, it is told.
    /// </summary>
    [Test]
    public void AVehicleNobodyBoreOut_IsAMaybe_UntilItIsFound()
    {
        var (visit, van) = (new PlayedVisit(), What("vehicle orange small", "van", "drives in"));
        foreach (var unproved in Enumerable.Repeat(van with { Proof = VehicleProof.NotLooked }, 3))
        {
            Assert.That(visit.See(unproved), Is.Empty);
            Assert.That(visit.Scene, Does.Contain("C1: maybe"));
        }

        Assert.That(visit.CountListed(), Is.Zero, "the model isn't asked whether its own gate is there again");
        Assert.That(visit.See(van with { Proof = VehicleProof.Found }), Does.Contain("The van is there"));
        Assert.That(visit.Scene, Does.Contain("C1: sure"));
    }

    /// <summary>Whether the AI is woken after a look at one van that does this, or at nothing.</summary>
    private static bool NeedsWords(PlayedVisit visit, string? does = null)
    {
        visit.See(does is null ? [] : [What("vehicle blue large", "van", does)]);
        return new FollowedLook(visit.Last, new TurnEnd()).NeedsWords;
    }
}
