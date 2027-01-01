using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding;
using Nagwag.Packs.Watch.Tests.Movements.Story.Room;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Words.Adding;

/// <summary>A car that only stands parked and a yard with nobody in it are no news.</summary>
public sealed class ParkedThereTests
{
    private const string AMan = "man jacket blue none shoes ?";

    /// <summary>They go, and who is there stays.</summary>
    [TestCase("A white car is parked on the left.", "")]
    [TestCase("The man is at the gate, and a white car is still parked next to the fence.", "The man is at the gate.")]
    [TestCase("There is a truck parked in the background.", "")]
    [TestCase("A white utility vehicle is parked on the left.", "")]
    [TestCase("The white utility vehicle, which looks like a white utility vehicle, is parked on the left.", "")]
    [TestCase("The white utility vehicle is not visible now.", "")]
    [TestCase("I don't see the white car any more.", "")]
    [TestCase("I don't see the white car now; it may be hidden.", "")]
    [TestCase("Somebody is walking in the middle of the street while the white utility vehicle is parked on the left.",
        "Somebody is walking in the middle of the street.")]
    [TestCase("The yard is empty.", "")]
    [TestCase("I see an empty yard.", "")]
    public void WhatOnlyStandsThere_Goes(string words, string told) =>
        Assert.That(Keep(words, Parked()), Is.EqualTo(told));

    /// <summary>What a car does, and what somebody does at one, stays.</summary>
    [TestCase("A white car is driving in on the left.")]
    [TestCase("The white car has left.")]
    [TestCase("The man is standing by the parked car.")]
    [TestCase("A white car is parked with its lights on.")]
    [TestCase("A white car is parked across the gate.")]
    public void AllElse_Stays(string words) => Assert.That(Keep(words, Parked()), Is.EqualTo(words));

    /// <summary>A car that wasn't there a look ago is news, also when it stands by now.</summary>
    [Test]
    public void ACarThatJustCame_IsToldOf()
    {
        const string words = "A white car is parked on the left.";
        var visit = new PlayedVisit();
        visit.See(Who(AMan, "standing"));
        visit.See(Who(AMan, "standing"), What("vehicle white large", "white car", "driving in"));

        Assert.That(Keep(words, visit), Is.EqualTo(words));
    }

    /// <summary>A parked car that one photo missed neither left nor came.</summary>
    [Test]
    public void ACarThatOnePhotoMissed_IsNoNews()
    {
        var visit = Parked();
        visit.See(Who(AMan, "standing"));
        Assert.That(Keep("The white car is not visible now.", visit), Is.Empty);

        visit.See(Who(AMan, "standing"), What("vehicle white large", "white car", "parked"));
        Assert.That(Keep("The white car is parked on the left.", visit), Is.Empty);
    }

    /// <summary>One that is missing for longer may have been taken, which only the AI says.</summary>
    [Test]
    public void AParkedCarThatStaysAway_IsToldOf()
    {
        const string words = "The white car is not visible now.";
        var visit = Parked();
        visit.See(Who(AMan, "standing"));
        visit.See(Who(AMan, "standing"));

        Assert.That(Keep(words, visit), Is.EqualTo(words));
    }

    /// <summary>That a car the look itself tells of as gone isn't seen any more stays.</summary>
    [Test]
    public void ACarThatDroveAway_IsToldOf()
    {
        const string words = "I don't see the white car any more.";
        var visit = new PlayedVisit();
        visit.See(Who(AMan, "standing"), What("vehicle white large", "white car", "driving past"));
        for (var look = 0; look < 4 && !visit.Last.Untold.Any(Went); look++) visit.See(Who(AMan, "standing"));

        Assert.That(Keep(words, visit), Is.EqualTo(words));
    }

    private static bool Went(RoomStep step) => step.Kind is StepKind.Left or StepKind.LostSight;

    /// <summary>A visit in which a car stood from the first look on.</summary>
    private static PlayedVisit Parked()
    {
        var visit = new PlayedVisit();
        visit.See(Who(AMan, "standing"), What("vehicle white large", "white car", "parked"));
        visit.See(Who(AMan, "standing"), What("vehicle white large", "white car", "parked"));
        return visit;
    }

    private static string Keep(string words, PlayedVisit visit)
    {
        var (scene, names) = visit.TakeScene();
        var borneOut = new BorneOutWords();
        borneOut.NoteWoken(scene, action: null, names);
        return borneOut.Keep(words, visit.Last);
    }
}
