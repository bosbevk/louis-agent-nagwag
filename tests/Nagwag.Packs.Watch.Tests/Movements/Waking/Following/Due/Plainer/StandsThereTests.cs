using Nagwag.Packs.Watch.Movements.Waking.Words.Adding;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Tests.Movements.Story.Room;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Due.Plainer;

/// <summary>An AI that tells of a gate or a fence only because it can be seen tells nothing.</summary>
public sealed class StandsThereTests
{
    /// <summary>The fixed thing goes, and who is there stays.</summary>
    [TestCase("Somebody in the blue jacket is walking across the wooden bridge. A wooden fence is now visible.",
        "Somebody in the blue jacket is walking across the wooden bridge.")]
    [TestCase("The metal gate is visible and looks like it is open.", "")]
    [TestCase("B1, the metal gate, is visible and looks like it is open.", "")]
    [TestCase("A wooden fence is visible, and person 1 is on the left.", "Person 1 is on the left.")]
    [TestCase("Person 1 is on the left, and a fence can be seen in the background.", "Person 1 is on the left.")]
    [TestCase("I can now see a metal gate on the right.", "")]
    [TestCase("There is a wooden fence in the background.", "")]
    public void ThatAFixedThingIsSeen_Goes(string words, string told) =>
        Assert.That(Keep(words, "stands open"), Is.EqualTo(told));

    /// <summary>What is more than that, or about something else, stays.</summary>
    [TestCase("A white car is visible on the left.")]
    [TestCase("The fence is visible through the smoke.")]
    [TestCase("I can see a wooden fence that burns.")]
    [TestCase("There is a fence post in the road.")]
    public void AllElse_Stays(string words) => Assert.That(Keep(words, "stands open"), Is.EqualTo(words));

    /// <summary>A gate that was shut a look ago and is open now is told, and not that it is visible.</summary>
    [Test]
    public void AGateThatOpened_IsTold() => Assert.That(
        Keep("The metal gate is visible and looks like it is open.", "is closed", "stands open"),
        Is.EqualTo("The metal gate looks like it is open."));

    /// <summary>What is left of an AI's words about the last of these looks at the gate.</summary>
    private static string Keep(string words, params string[] gate)
    {
        var visit = new PlayedVisit();
        foreach (var does in gate)
        {
            visit.See(new StoryReading(1, false, [Who("person jacket blue none shoes ?", "standing")],
                [What("thing orange large", "metal gate", does)], "", ""));
        }

        var (scene, names) = visit.TakeScene();
        var borneOut = new BorneOutWords();
        borneOut.NoteWoken(scene, action: null, names);
        return borneOut.Keep(names.WriteNames(words), visit.Last);
    }
}
