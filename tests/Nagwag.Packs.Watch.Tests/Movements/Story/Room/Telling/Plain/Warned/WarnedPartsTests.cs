using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;
using Nagwag.Packs.Watch.Reading.People.Details;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling.Plain.Warned;

/// <summary>What a warning says is said nowhere else, and what it doesn't say is never lost.</summary>
public sealed class WarnedPartsTests
{
    private const string Man = "man cannot_tell cannot_tell cap boots 1";
    private const string Woman = "woman cannot_tell cannot_tell beanie sandals else";
    private const string Armed = "They have what looks like a weapon or a break-in tool";
    private const string Tries = "They seem to be trying a gate, a door or a car";
    private const string Climbs = "They seem to be climbing a wall or a fence";

    /// <summary>The sentence says who and where, and the warning behind it says the thing or the deed.</summary>
    [TestCase("sitting", "", "knife", $"Somebody is sitting on the left. {Armed}: a knife.")]
    [TestCase("sitting", "holds a knife", "knife", $"Somebody is sitting on the left. {Armed}: a knife.")]
    [TestCase("standing", "", "knife and a phone", $"Somebody is standing on the left. {Armed}: a knife and a phone.")]
    [TestCase("walking", "walks along the road with a knife", "knife",
        $"Somebody is walking along the road, on the left. {Armed}: a knife.")]
    [TestCase("standing", "pulls the gate handle", "",
        $"Somebody is there, on the left. {Tries}: pulling the gate handle.")]
    [TestCase("standing", "climbs over the wall", "",
        $"Somebody is there, on the left. {Climbs}: climbing over the wall.")]
    [TestCase("standing", "pulls the gate handle", "phone",
        $"Somebody is there with a phone, on the left. {Tries}: pulling the gate handle.")]
    public void WhatAWarningSays_IsLeftOutOfTheSentence(string posture, string does, string holds, string told) =>
        Assert.That(new PlayedVisit().Tell(Who(Man, posture, does, holds, "left")), Is.EqualTo(told));

    /// <summary>One names the thing and the other the deed, wherever the model said the thing.</summary>
    [TestCase("opens the gate with a crowbar", "crowbar", $"{Armed}: a crowbar. {Tries}: opening the gate.")]
    [TestCase("opens the gate with a crowbar", "", $"{Armed}: a crowbar. {Tries}: opening the gate.")]
    [TestCase("climbs over the wall while holding a knife", "knife",
        $"{Armed}: a knife. {Climbs}: climbing over the wall.")]
    [TestCase("opens the gate with a crowbar and a torch", "crowbar",
        $"{Armed}: a crowbar. {Tries}: opening the gate with a crowbar and a torch.")]
    [TestCase("pulls the gate using a crowbar", "crowbar",
        $"{Armed}: a crowbar. {Tries}: pulling the gate using a crowbar.")]
    [TestCase("pulls the gate using a crowbar", "", $"{Armed}: pulling the gate using a crowbar. {Tries}.")]
    [TestCase("tries to climb over the gate", "", $"{Tries}: trying to climb over the gate. {Climbs}.")]
    public void TwoWarnings_DoNotSayTheSame(string does, string holds, string told) =>
        Assert.That(new PlayedVisit().Tell(Who(Man, "standing", does, holds, "left")),
            Is.EqualTo($"Somebody is there, on the left. {told}"));

    /// <summary>A deed keeps the thing when that has no warning of its own in this photo.</summary>
    [Test]
    public void WithTheCrowbarHeldBack_TheDeedNamesIt()
    {
        var visit = new PlayedVisit();
        visit.Tell(Who(Man, "standing", holds: "crowbar", spot: "left"));
        visit.See();
        visit.See();

        Assert.That(visit.Tell(Who(Woman, "standing", "opens the gate with a crowbar", "crowbar", "left")),
            Is.EqualTo($"Somebody is there, on the left. {Tries}: opening the gate with a crowbar."));
    }

    /// <summary>A warning that says none of it takes nothing away.</summary>
    [TestCase("rattles the gate", FaceKind.CannotTell, $"Somebody is standing on the left. {Tries}.")]
    [TestCase("", FaceKind.CoveredFace, "Somebody is standing on the left. Their face seems to be covered.")]
    public void WhatNoWarningSays_Stays(string does, FaceKind face, string told)
    {
        var night = AtOnceList.Default with { NightFrom = TimeSpan.FromHours(13) };
        var visit = new PlayedVisit(RoomLimits.Default with { AtOnce = night });

        var said = visit.Tell(Who(Man, "standing", does, spot: "left") with
        {
            Details = PersonDetails.NotSeen with { Face = face }
        });

        Assert.That(said, Is.EqualTo(told));
    }

    /// <summary>A warning that is held back says nothing, so the sentence says it, and so does the next one.</summary>
    [TestCase("sitting", "", "knife", "sitting with a knife, on the left.")]
    [TestCase("standing", "pulls the gate handle", "", "pulling the gate handle, on the left.")]
    [TestCase("standing", "climbs over the wall", "", "climbing over the wall, on the left.")]
    public void AWarningHeldBack_LosesNothing(string posture, string does, string holds, string told)
    {
        var visit = new PlayedVisit();
        visit.Tell(Who(Man, posture, does, holds, "left"));
        visit.See();
        visit.See();

        var said = visit.Tell(Who(Woman, posture, does, holds, "left"));

        Assert.That(said, Is.EqualTo($"Somebody is {told}"));
        Assert.That(visit.TakeStillThere(), Is.EqualTo($"They are still there, {told}"));
    }

    /// <summary>Who is still there isn't told again with what they were warned of, only with what is new.</summary>
    [TestCase("sitting", "", "knife", "sitting on the left.")]
    [TestCase("sitting", "", "big knife and a bag", "sitting with a bag, on the left.")]
    [TestCase("standing", "pulls the gate", "", "on the left.")]
    [TestCase("standing", "pulls the gate with a knife", "knife", "on the left.")]
    [TestCase("walking", "walks along the road", "knife", "walking along the road, on the left.")]
    public void TheNextUpdate_DoesNotRepeatIt(string posture, string does, string holds, string told)
    {
        var visit = new PlayedVisit();
        visit.Tell(Who(Man, "standing", "pulls the gate handle", "knife", "left"));

        visit.Tell(Who(Man, posture, does, holds, "left"));

        Assert.That(visit.TakeStillThere(), Is.EqualTo($"They are still there, {told}"));
    }

    /// <summary>Whoever comes back with it is told of with it, since that warning was long ago.</summary>
    [Test]
    public void WhoeverComesBackWithIt_IsToldOfWithIt()
    {
        var visit = new PlayedVisit();
        visit.Tell(Who(Man, "sitting", holds: "knife", spot: "left"));
        visit.See();
        visit.See();

        Assert.That(visit.Tell(Who(Man, "sitting", holds: "knife", spot: "left")),
            Is.EqualTo("I think they are back, sitting with a knife, on the left."));
    }
}
