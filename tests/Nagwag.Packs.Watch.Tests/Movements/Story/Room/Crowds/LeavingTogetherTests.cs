using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.Crowds.CrowdTests;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Crowds;

/// <summary>Several who leave together are one sentence, and an animal of long before them isn't in it.</summary>
public sealed class LeavingTogetherTests
{
    private const string AllGone = "They are all gone. I didn't see which way they went.";
    private const string Dog = "dog black large";

    /// <summary>A whole crowd goes in one sentence, once.</summary>
    [Test]
    public void ACrowd_GoesInOneSentence()
    {
        var visit = new PlayedVisit();
        visit.See(Crowd(6));

        string[] told = [visit.Tell(), visit.Tell(), visit.Tell()];

        Assert.That(told, Is.EqualTo(new[] { "", AllGone, "" }));
    }

    /// <summary>Somebody who may have been another one is gone with the rest, in the same sentence.</summary>
    [Test]
    public void WhoWasInDoubt_GoesWithTheRest()
    {
        var visit = new PlayedVisit();
        visit.See(Who("man hoodie black none boots 1"), Who("woman shirt red cap sandals 2"),
            Who("man jacket green none shoes 3"));
        visit.See(Who("man hoodie black none boots 1"), Who("woman shirt red cap sandals 2"),
            Who("person cannot_tell cannot_tell cannot_tell cannot_tell 3"));

        string[] told = [visit.Tell(), visit.Tell()];

        Assert.That(told, Is.EqualTo(new[] { "", AllGone }));
    }

    /// <summary>One who was seen walking off goes in the same sentence as those nobody saw go.</summary>
    [Test]
    public void WhoWasSeenLeaving_GoesWithTheRest()
    {
        var visit = new PlayedVisit();
        visit.See(Who("man hoodie black none boots 1", "leaving"), Who("woman shirt red cap sandals 2"),
            Who("man jacket green none shoes 3"));
        visit.See();

        Assert.That(visit.Tell(), Is.EqualTo(AllGone));
    }

    /// <summary>A dog from half a minute before the crowd is news to neither the person nor the Manager.</summary>
    [TestCase(30, false)]
    [TestCase(0, true)]
    public void AnAnimalOfLongBefore_IsNotNamed(int secondsBefore, bool isNamed)
    {
        var visit = new PlayedVisit();
        visit.See(What(Dog, "dog", "walks"));
        visit.Wait(TimeSpan.FromSeconds(secondsBefore));
        visit.See([.. Crowd(6), What(Dog, "dog", "walks")]);

        visit.See();
        visit.See();

        Assert.That(visit.InTheChat, isNamed ? Is.EqualTo($"{AllGone} The dog is gone.") : Is.EqualTo(AllGone));
        Assert.That(visit.Last.Untold.Any(step => step.Who.Contains("dog")), Is.EqualTo(isNamed));
    }

    /// <summary>An animal by itself is still told as gone.</summary>
    [Test]
    public void AnAnimalAlone_IsToldAsGone()
    {
        var visit = new PlayedVisit();
        visit.See(What(Dog, "dog", "walks"));
        visit.See();

        Assert.That(visit.Tell(), Is.EqualTo("The dog is gone."));
    }
}
