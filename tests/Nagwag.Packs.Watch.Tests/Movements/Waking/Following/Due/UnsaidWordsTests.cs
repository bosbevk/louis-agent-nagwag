using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding;
using Nagwag.Packs.Watch.Reading.Story;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Due;

/// <summary>
/// A weapon, a way in that is tried and climbing reach the person only when the Looking agent said them, and that
/// nothing happens doesn't reach them at all.
/// </summary>
public sealed class UnsaidWordsTests
{
    private const string Looks = "person jacket orange none boots else";

    /// <summary>A guess goes, and who is there, where, and all else beside it stays.</summary>
    [TestCase("Person 1 seems to be crossing the fence in the middle of the view. " +
              "Looks like they may be climbing over it; I can't tell for sure.",
        "Person 1 seems to be crossing the fence in the middle.")]
    [TestCase("Person 1 stands by the gate and is climbing over it.", "Person 1 stands by the gate.")]
    [TestCase("Person 1 holds a crowbar and is near the van.", "Person 1 is near the van.")]
    [TestCase("Person 1 is trying the gate, and woman 2 leaves.", "Woman 2 leaves.")]
    [TestCase("Person 1 walks to the gate, tries to open it, and woman 2 waits.",
        "Person 1 walks to the gate, and woman 2 waits.")]
    [TestCase("Get up and look now. Person 1 is at the gate. They are trying to open it.", "Person 1 is at the gate.")]
    [TestCase("Person 1, in a cap, is climbing over the wall.", "")]
    public void AWarningNobodySaw_IsTakenOut(string words, string told) =>
        Assert.That(Keep(words, "walk across the fence"), Is.EqualTo(told));

    /// <summary>What the Looking agent said is told whole, also when it said it in other words.</summary>
    [TestCase("climbs over the fence", "", "Get up and look now. Person 1 is climbing over the fence.")]
    [TestCase("climbs", "crowbar", "Get up and look now. Person 1 is climbing over the gate with a crowbar.")]
    [TestCase("open gate", "", "Person 1 is opening the gate.")]
    [TestCase("pulls at the gate", "", "Person 1 is trying to open the gate, and holds a bag.")]
    [TestCase("stands", "iron bar", "Person 1 has a crowbar in the left hand.")]
    [TestCase("climbs the wall, not the gate", "", "Person 1 climbs over the wall.")]
    public void AWarningOfTheReading_Stays(string does, string holds, string words) =>
        Assert.That(Keep(words, does, holds), Is.EqualTo(words));

    /// <summary>That somebody isn't climbing is no word of climbing.</summary>
    [Test]
    public void WhatTheReadingDenies_IsNoProof() =>
        Assert.That(Keep("Person 1 waits and is climbing over the wall.", "stands, isn't climbing the wall"),
            Is.EqualTo("Person 1 waits."));

    /// <summary>What it answered to a question of the AI's counts as much as its reading.</summary>
    [TestCase("They are climbing over the fence.", true)]
    [TestCase("No, nobody climbs the fence.", false)]
    public void AnAnswer_IsProofToo(string answer, bool isTold) =>
        Assert.That(Keep("Person 1 is climbing over the fence.", "stands", answers: [answer]),
            isTold ? Is.Not.Empty : Is.Empty);

    /// <summary>The call to get up stays where the program warns of something itself.</summary>
    [Test]
    public void TheCallToGetUp_StaysWithAnotherWarning()
    {
        var hides = new RoomStep(DateTimeOffset.UnixEpoch, StepKind.CoversTheirFace, "person 1", "");

        Assert.That(Keep("Get up and look now. Person 1 waits with a knife.", "stands", steps: [hides]),
            Is.EqualTo("Get up and look now. Person 1 waits."));
    }

    /// <summary>That nobody tries anything, and that a fixed thing isn't seen now, tell nobody anything.</summary>
    [TestCase("Nothing in the scene shows them trying a gate, door or vehicle.", "")]
    [TestCase("Person 1 seems to be walking away from the camera through the middle of the view. " +
              "Nothing shows them trying a gate, door or vehicle.",
        "Person 1 seems to be walking away from the camera through the middle.")]
    [TestCase("Person 1 is near the fence. They don't seem to be trying anything.", "Person 1 is near the fence.")]
    [TestCase("Person 1 waits, and isn't there any more. Nobody is trying anything.",
        "Person 1 waits, and isn't there any more.")]
    [TestCase("Person 1 is now on the left. I don't see the fence now; it may be hidden.",
        "Person 1 is now on the left.")]
    [TestCase("Person 1 waits, but the orange gate is no longer visible.", "Person 1 waits.")]
    public void ThatNothingHappens_IsTakenOut(string words, string told) =>
        Assert.That(Keep(words, "walks"), Is.EqualTo(told));

    /// <summary>In doubt it stays: who or what went, and what somebody does.</summary>
    [TestCase("I don't see person 1 now.")]
    [TestCase("I don't see the van now; it may be hidden.")]
    [TestCase("I don't see person 1 at the gate now.")]
    [TestCase("They don't seem to move.")]
    [TestCase("Nothing stands at the gate now but a box.")]
    public void NewsThatLooksAlike_Stays(string words) => Assert.That(Keep(words, "walks"), Is.EqualTo(words));

    /// <summary>A real climb is told at once by the program, whatever becomes of the AI's words.</summary>
    [Test]
    public async Task AClimbOfTheReading_IsToldAtOnce_AndAGuessedOneNever()
    {
        await using var climbs = new FollowRig();
        climbs.Show(FollowRig.AMan("climbs over the fence"));
        climbs.End(Finding.NothingNew, "");
        await climbs.LookAsync();
        await using var walks = new FollowRig();
        walks.Show(FollowRig.AMan("walks along the fence"));
        walks.End(Finding.SomethingNew, "Looks like P1 is climbing over the fence.");
        await walks.LookAsync();

        Assert.That(climbs.Steps, Has.Some.Contains("climb"));
        Assert.That(walks.Rig.Told.Select(news => $"{news.Steps}{news.Said}"), Has.None.Contains("climb"));
        Assert.That(walks.Steps.OfType<string>(), Is.Not.Empty, "who came is told");
    }

    private static string Keep(string words, string does, string holds = "", RoomStep[]? steps = null,
        string[]? answers = null)
    {
        var reading = new StoryReading(1, false, [Who(Looks, "standing", does, holds)], [], "", "");
        var look = new RoomLook(DateTimeOffset.UnixEpoch, reading, [], steps ?? [], null);
        return new BorneOutWords().Keep(words, look, answers);
    }
}
