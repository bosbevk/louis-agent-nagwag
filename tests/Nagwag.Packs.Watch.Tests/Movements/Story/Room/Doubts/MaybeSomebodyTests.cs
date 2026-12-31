using Nagwag.Packs.Watch.Movements.Waking.Following;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Reading.Story;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Doubts;

/// <summary>Somebody who may be there always wakes the AI, once for as long as nothing changes.</summary>
public sealed class MaybeSomebodyTests
{
    /// <summary>
    /// A shape called a person, a car with somebody in it, words on what can't be seen and a count beyond the list are
    /// each a maybe that wakes, and stays one.
    /// </summary>
    [TestCase("thing black large", "dark figure", "stands", "", 0)]
    [TestCase("vehicle blue large", "van", "parked, man inside", "", 0)]
    [TestCase("vehicle blue large", "van", "stands parked", "if somebody is behind the hedge", 0)]
    [TestCase("vehicle blue large", "van", "stands parked", "", 1)]
    public void AMaybe_WakesTheAi_AndOnce(string looks, string name, string does, string cannotSee, int count)
    {
        var maybe = new StoryReading(count, false, [], [What(looks, name, does)], "", cannotSee);
        var visit = new PlayedVisit();
        visit.See();

        visit.See(maybe);
        var first = new FollowedLook(visit.Last, new TurnEnd());
        Assert.That((first.NeedsWords, first.HasNews, visit.Last.IsMaybe), Is.EqualTo((true, true, true)));
        Assert.That(visit.Scene, Does.Contain("maybe").And.Not.Contain("NEW: nothing"));

        visit.See(maybe);
        Assert.That(new FollowedLook(visit.Last, new TurnEnd()).NeedsWords, Is.False);
        Assert.That(visit.Last.IsMaybe, Is.True, "it is still not known");

        visit.See();
        Assert.That(visit.Last.IsMaybe, Is.False);
    }

    /// <summary>A look that can't count, or whose answer broke off, may have left somebody out.</summary>
    [Test]
    public void ALookThatCannotCount_WakesTheAiOnce([Values] bool brokeOff)
    {
        var open = new StoryReading(brokeOff ? 0 : null, false, [], [], "", "") { MayBeMore = brokeOff };
        var visit = new PlayedVisit();

        visit.See(open);
        Assert.That(new FollowedLook(visit.Last, new TurnEnd()).NeedsWords, Is.True);
        Assert.That(visit.Scene, Does.Contain("I couldn't tell how many people there are"));

        visit.See(open);
        Assert.That(new FollowedLook(visit.Last, new TurnEnd()).NeedsWords, Is.False);
    }

    /// <summary>What can't be seen of a man who was pointed out is no second one.</summary>
    [Test]
    public void TheFaceOfAManWhoIsThere_IsNoMaybe()
    {
        var visit = new PlayedVisit();
        visit.See(new StoryReading(1, false, [Who("man hoodie black none boots ?")], [], "", "the man's face"));

        Assert.That(visit.Last.IsMaybe, Is.False);
        Assert.That(visit.Scene, Does.Not.Contain("maybe a person"));
    }
}
