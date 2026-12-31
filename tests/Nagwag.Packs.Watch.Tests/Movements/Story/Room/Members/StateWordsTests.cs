using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Reading.People.Postures;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Members;

/// <summary>How somebody was is said once, also when a model says it in two places of its form.</summary>
public sealed class StateWordsTests
{
    /// <summary>Somebody who stands and does nothing but "Standing" stands once.</summary>
    [Test]
    public void APostureSaidTwice_IsToldOnce()
    {
        var seen = new Sighting(StorySpot.Right, Area: null, PersonPosture.Standing, "Standing", Holds: null);

        Assert.That(StateWords.Tell(seen), Is.EqualTo("on the right, standing"));
    }
}
