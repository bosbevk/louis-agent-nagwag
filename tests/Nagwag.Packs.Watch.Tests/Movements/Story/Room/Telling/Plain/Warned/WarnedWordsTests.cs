using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;
using Nagwag.Packs.Watch.Reading.People.Details;
using Nagwag.Packs.Watch.Reading.Story;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling.Plain.Warned;

/// <summary>What is warned of reads like the rest of the story, and says who it is where that isn't clear.</summary>
public sealed class WarnedWordsTests
{
    private const string One = "man jacket black none boots 1";
    private const string Another = "woman dress red none sandals 2";

    /// <summary>The model's words go along only where they fit the sentence, and writing leaves them all out.</summary>
    [TestCase("", "crowbar", false, "They have what looks like a weapon or a break-in tool: a crowbar.")]
    [TestCase("", "crowbar", true, "They have what looks like a weapon or a break-in tool.")]
    [TestCase("swings an axe", "", false, "They have what looks like a weapon or a break-in tool.")]
    [TestCase("pulls the gate handle", "", false,
        "They seem to be trying a gate, a door or a car: pulling the gate handle.")]
    [TestCase("rattles the gate", "", false, "They seem to be trying a gate, a door or a car.")]
    [TestCase("pulls the gate handle", "", true, "They seem to be trying a gate, a door or a car.")]
    [TestCase("climbs over the wall", "", false,
        "They seem to be climbing a wall or a fence: climbing over the wall.")]
    [TestCase("climbs over the wall", "", true, "They seem to be climbing a wall or a fence.")]
    public void AWarning_IsAWholeSentence(string does, string holds, bool hasWriting, string told)
    {
        var visit = new PlayedVisit();
        visit.Tell(Who(One));

        visit.See(new StoryReading(1, hasWriting, [Who(One, does: does, holds: holds)], [], "", ""));

        Assert.That(visit.InTheChat, Does.StartWith(told));
    }

    /// <summary>A covered face and a long stay need no word of the model's.</summary>
    [Test]
    public void AFaceAndALongStay_AreTold()
    {
        var visit = AtNight();
        var covered = Who(One) with { Details = PersonDetails.NotSeen with { Face = FaceKind.CoveredFace } };
        visit.Tell(covered);
        var hidden = visit.Tell(covered);
        List<string> later = [.. Enumerable.Range(0, 41).Select(_ => visit.Tell(Who(One)))];

        Assert.That(hidden, Is.EqualTo("Their face seems to be covered."));
        Assert.That(later.Where(told => told.Length > 0),
            Is.EqualTo(new[] { "They have been here for more than 2 minutes." }));
    }

    /// <summary>With two there, each warning says whom it is about.</summary>
    [TestCase("", "knife", FaceKind.CannotTell,
        "The one in the black jacket has what looks like a weapon or a break-in tool: a knife.")]
    [TestCase("climbs the fence", "", FaceKind.CannotTell,
        "The one in the black jacket seems to be climbing a wall or a fence: climbing the fence.")]
    [TestCase("", "", FaceKind.CoveredFace, "The face of the one in the black jacket seems to be covered.")]
    public void WithTwo_ItSaysWhoItIs(string does, string holds, FaceKind face, string told)
    {
        var visit = AtNight();
        var warned = Who(One, does: does, holds: holds) with { Details = PersonDetails.NotSeen with { Face = face } };
        var before = Who(One) with { Details = warned.Details };
        visit.Tell(before, Who(Another));

        Assert.That(visit.Tell(warned, Who(Another)), Is.EqualTo(told));
    }

    /// <summary>The played visits are at two in the afternoon, so here the night begins before that.</summary>
    private static PlayedVisit AtNight() => new(RoomLimits.Default with
    {
        AtOnce = AtOnceList.Default with { NightFrom = TimeSpan.FromHours(13) }
    });
}
