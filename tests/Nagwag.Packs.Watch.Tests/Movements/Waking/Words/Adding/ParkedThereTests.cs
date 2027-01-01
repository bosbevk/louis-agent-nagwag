using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid.Parked;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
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
    [TestCase("The dark sedan, a dark sedan, is no longer seen in the garage; it may be hidden. " +
              "The light sedan, a light sedan, is not seen now and may be hidden.", "")]
    [TestCase("A light-colored sedan, the light sedan, is now parked in the middle of the garage.", "")]
    [TestCase("A dark sedan was seen move from the middle to the right side of the garage.", "")]
    [TestCase("The man waits, and the white car has moved to the right.", "The man waits.")]
    [TestCase("The car remains parked near the gate.", "")]
    [TestCase("The yard is empty.", "")]
    [TestCase("I see an empty yard.", "")]
    public void WhatOnlyStandsThere_Goes(string words, string told) =>
        Assert.That(Keep(words, Parked()), Is.EqualTo(told));

    /// <summary>What a car does, and what somebody does at one, stays.</summary>
    [TestCase("A white car is driving in on the left.")]
    [TestCase("The white car has left.")]
    [TestCase("The man moved the white car.")]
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

    /// <summary>
    /// What an AI makes of a car that drove on goes, and with it in the photo, or with somebody in the words, it stays.
    /// </summary>
    [TestCase("A grey sedan was seen driving through the fence after it was moved.", false, "")]
    [TestCase("The dog barks. The sedan drove off.", false, "The dog barks.")]
    [TestCase("A man got out of the sedan.", false, "A man got out of the sedan.")]
    [TestCase("The sedan drives through the fence.", true, "The sedan drives through the fence.")]
    public void OfACarThatDroveOn_TheAiTellsNothing(string words, bool isThere, string told)
    {
        var (visit, car) = (new PlayedVisit(), What("vehicle grey medium", "grey sedan", "drives forward"));
        visit.See(car);
        if (isThere) visit.See(car with { Like = 1 });
        else visit.See();

        Assert.That(Keep(words, visit), Is.EqualTo(told));
    }

    /// <summary>
    /// A car on the move that the reader and the finder both miss is gone at once. A parked one, or one that only the
    /// reader misses, isn't.
    /// </summary>
    [TestCase("drives forward", true, "The grey sedan is gone.")]
    [TestCase("drives forward", false, "")]
    [TestCase("parked", true, "")]
    public void ACarBothMiss_IsGoneAtOnce(string does, bool finderHasNone, string told)
    {
        var visit = new PlayedVisit();
        visit.See(What("vehicle grey medium", "grey sedan", does));

        visit.See(new StoryReading(0, false, [], [], "", "") { FinderHasNoVehicle = finderHasNone });

        Assert.That(visit.InTheChat, Is.EqualTo(told));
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

    /// <summary>A model that puts a parked car in another part of the next photo is no proof; its boxes are.</summary>
    [TestCase(0.1, false)]
    [TestCase(0.6, true)]
    public void ACarMoved_OnlyWhereItsBoxesShowIt(double left, bool isTold)
    {
        const string words = "The white car moved from the left to the right.";
        var car = What("vehicle white large", "white car", "parked");
        var visit = new PlayedVisit();
        visit.See(Who(AMan, "standing"), car with { Area = new ViewArea(0.1, 0.2, 0.3, 0.3) });
        visit.See(Who(AMan, "standing"),
            car with { Spot = StorySpot.Right, Area = new ViewArea(left, 0.2, 0.3, 0.3) });

        Assert.That(Keep(words, visit), Is.EqualTo(isTold ? words : ""));
    }

    /// <summary>What the program told of a car in the same look isn't said once more.</summary>
    [TestCase("A grey light sedan is parked in the middle.", "")]
    [TestCase("Man 1 is gone.", "The light sedan is now parked in the middle of the garage.")]
    public void WhatTheProgramToldOfACar_IsNotSaidAgain(string read, string told) =>
        Assert.That(ParkedThere.TakeOutRead("The light sedan is now parked in the middle of the garage.", read),
            Is.EqualTo(told));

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
