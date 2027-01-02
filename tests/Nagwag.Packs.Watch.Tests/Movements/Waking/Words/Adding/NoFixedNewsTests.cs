using Nagwag.Packs.Watch.Movements.Waking.Words.Adding;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid.Parked;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Tests.Movements.Story.Room;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Words.Adding;

/// <summary>
/// The lines of the replay of 31 December in the window: a gate that is there or not is no news, no car has a number,
/// and that one is gone is told once, by the program.
/// </summary>
public sealed class NoFixedNewsTests
{
    private static readonly StoryOther Gate = What("thing orange large", "orange gate", "stands in place");
    private static readonly StoryOther Black = What("vehicle black large", "", "parked");
    private static readonly StoryOther White = What("vehicle white large", "vehicle", "parked");

    /// <summary>The Manager's lines as they stood in the window, with the ids it wrote.</summary>
    [TestCase("The vehicle is gone. Vehicle 2 was seen moving in the middle and is no longer visible. " +
              "The orange gate is still in place.")]
    [TestCase("The vehicle and vehicle 2, the black and white vehicles, are no longer visible. " +
              "The orange gate has also disappeared from view.")]
    [TestCase("C1 is gone. C2 was seen moving in the middle and is no longer visible. B1 is still in place.")]
    [TestCase("C1 and C2, the black and white vehicles, are no longer visible. B1 has also disappeared from view.")]
    [TestCase("The white car has vanished.")]
    public void TheWindowsLines_AreNoNews(string words)
    {
        var visit = new PlayedVisit();
        visit.See(Black);
        visit.See(Black, White with { IsAnotherOne = true });
        visit.See(Gate);

        Assert.That(Keep(visit, words), Is.Empty);
    }

    /// <summary>
    /// Once two looks missed the cars somebody may have taken them, so that is told, and told once. That one moved
    /// where nobody saw it is not.
    /// </summary>
    [TestCase("", "The vehicle is gone.")]
    [TestCase("The black vehicle is gone.", "")]
    public void AParkedCarThatStaysAway_IsToldOnce(string told, string left)
    {
        var visit = new PlayedVisit();
        visit.See(Black, White);
        visit.See(Gate);
        visit.See(Gate);

        Assert.That(Keep(visit, "The vehicle is gone. Vehicle 2 was seen moving in the middle and is no longer " +
                                "visible. The orange gate is still in place.", told), Is.EqualTo(left));
    }

    /// <summary>What somebody is not doing is no news, and the rest of the line stays.</summary>
    [TestCase("They are not seen trying anything at the fence yet.")]
    [TestCase("They are not seen trying the fence.")]
    [TestCase("The woman in the blue dress isn't climbing the fence.")]
    [TestCase("They do not touch the gate.")]
    public void WhatNobodyDoes_IsNoNews(string words)
    {
        var visit = new PlayedVisit();
        visit.See(Who("woman dress blue none shoes 1", "standing", "waits"));

        Assert.That(Keep(visit, $"Somebody has stopped there. {words}"), Is.EqualTo("Somebody has stopped there."));
    }

    /// <summary>That somebody stopped doing it, or lies still, is news.</summary>
    [TestCase("They are not moving.")]
    [TestCase("They are not trying the gate any more.")]
    public void WhatEnded_StillComes(string words)
    {
        var visit = new PlayedVisit();
        visit.See(Who("man jacket red none shoes 1", "standing", "tries the gate"));

        Assert.That(Keep(visit, words), Is.EqualTo(words));
    }

    /// <summary>A fixed thing is no news, neither there, still there nor gone.</summary>
    [TestCase("The orange gate remains in place.")]
    [TestCase("The fence is gone.")]
    [TestCase("The brick wall is still there.")]
    [TestCase("The street light has disappeared.")]
    [TestCase("The metal pole is no longer visible.")]
    [TestCase("The gate and the fence are no longer in view.")]
    public void AFixedThing_IsNoNews(string words)
    {
        var visit = new PlayedVisit();
        visit.See(Gate);

        Assert.That(Keep(visit, words), Is.Empty);
    }

    /// <summary>What happens at a gate, to it or with a car still comes.</summary>
    [TestCase("A man is standing at the orange gate.")]
    [TestCase("Somebody is trying the gate.")]
    [TestCase("A white car is driving through the gate.")]
    [TestCase("The white car has left through the gate.")]
    [TestCase("The man at the gate is gone.")]
    [TestCase("The man in the white car is no longer visible.")]
    public void WhatHappens_StillComes(string words)
    {
        var visit = new PlayedVisit();
        visit.See(Who("man jacket red none shoes 1", "standing", "tries the gate"), Gate);

        Assert.That(Keep(visit, words), Is.EqualTo(words));
    }

    /// <summary>Beside what is no news, the person at the gate stays.</summary>
    [Test]
    public void OnlyThatPart_Goes()
    {
        var visit = new PlayedVisit();
        visit.See(Who("man jacket red none shoes 1", "standing", "climbs over the gate"), Gate);

        Assert.That(Keep(visit, "The orange gate is still in place and a man is climbing over it."),
            Is.EqualTo("A man is climbing over it."));
    }

    /// <summary>Once the program told that a car is gone, the Manager's words for it are the same news.</summary>
    [TestCase("The white vehicle is gone.", "")]
    [TestCase("They are gone.", "The white car is no longer visible.")]
    public void GoneIsToldOnce(string read, string left) =>
        Assert.That(GoneCars.TakeOutRead("The white car is no longer visible.", read), Is.EqualTo(left));

    /// <summary>The program's own lines call a car by its colour, and never by a number.</summary>
    [Test]
    public void TheProgram_NamesACarByItsColour()
    {
        var visit = new PlayedVisit();
        List<string> told = [visit.Tell(Black with { Does = "drives in" })];
        told.Add(visit.Tell(Black, White with { IsAnotherOne = true, Does = "drives down road" }));
        for (var look = 0; look < 4; look++) told.Add(visit.Tell());

        var all = string.Join(' ', told).Trim();
        Assert.That(all, Does.Contain("A white vehicle is driving").And.EndsWith("The white vehicle is gone."));
        Assert.That(all, Does.Not.Match(@"(?i)vehicle \d"));
        Assert.That(all.Split("is gone"), Has.Length.EqualTo(2), "it is told once, and the parked one didn't go");
    }

    /// <summary>With nothing to tell two cars apart, one of them is "a car".</summary>
    [TestCase("white", "a white car")]
    [TestCase("cannot_tell", "a car")]
    public void TwoAlike_HaveNoNumber(string colour, string called)
    {
        var visit = new PlayedVisit();
        var car = What($"vehicle {colour} large", "car", "drives in");
        visit.See(car);
        visit.See(car, car with { IsAnotherOne = true });

        Assert.That(visit.TakeScene().Names.WriteNames("Look, C2 stops."), Is.EqualTo($"Look, {called} stops."));
    }

    private static string Keep(PlayedVisit visit, string words, string told = "")
    {
        var (scene, names) = visit.TakeScene();
        var borneOut = new BorneOutWords();
        borneOut.NoteWoken(scene, action: null, names);
        var look = told.Length == 0 ? visit.Last : visit.Last with { Told = [told] };
        return borneOut.Keep(names.WriteNames(words), look);
    }
}
