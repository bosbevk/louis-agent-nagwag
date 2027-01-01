using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding;
using Nagwag.Packs.Watch.Tests.Movements.Story.Room;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Due.Plainer;

/// <summary>That somebody is gone, and that nobody saw which way, is told once.</summary>
public sealed class GoneOnceTests
{
    private const string InBlue = "person shirt blue none shoes ?";
    private const string InOrange = "man jacket orange none shoes ?";

    /// <summary>The words real Haiku wrote after the person had read both, and others for the same.</summary>
    [TestCase("Nobody saw which way they went.", "")]
    [TestCase("I don't see the person in the blue shirt, who walked along it earlier, " +
              "and I still can't tell which way they went.", "")]
    [TestCase("I don't know where they went.", "")]
    [TestCase("It isn't known which way person 1 went.", "")]
    [TestCase("The man is at the gate, and nobody saw which way person 1 went.", "The man is at the gate.")]
    [TestCase("The person in the blue shirt isn't there any more.", "")]
    public void WhoWasToldAsGone_IsNotToldAgain(string words, string told)
    {
        var visit = Gone();
        visit.See(Who(InOrange, "standing", "stand by the fence", spot: "right"));

        Assert.That(Keep(words, visit), Is.EqualTo(told));
    }

    /// <summary>Which way somebody did go stays, and so does all of whoever has only just gone.</summary>
    [TestCase("They went to the left.")]
    [TestCase("I saw which way they went, to the left.")]
    [TestCase("I don't see the man who holds a crowbar.")]
    public void WhichWayTheyWent_Stays(string words)
    {
        var visit = Gone();
        visit.See(Who(InOrange, "standing", holds: "crowbar"));

        Assert.That(Keep(words, visit), Is.EqualTo(words));
    }

    /// <summary>The one look that shows that they went may say so in the AI's words.</summary>
    [Test]
    public void WhoHasJustGone_IsToldOf()
    {
        const string words = "Person 1 is gone, and nobody saw which way they went.";

        Assert.That(Keep(words, Gone()), Is.EqualTo(words));
    }

    /// <summary>The program says it itself when they go, so the AI's own words for it add nothing.</summary>
    [Test]
    public async Task OnceTheProgramSaidIt_TheAiDoesNot()
    {
        await using var rig = new FollowRig();
        rig.Show(FollowRig.AMan("stands by the fence", "standing"));
        await rig.LookAsync();
        rig.Show(FollowRig.Nobody);
        await rig.LookAsync();
        rig.End(Finding.SomethingNew, "Nobody saw which way they went.");
        await rig.LookAsync();

        Assert.That(rig.Steps, Has.Some.Contains("which way they went"), "the program told it");
        Assert.That(rig.Rig.Told.Select(news => news.Said ?? ""), Has.None.Contains("which way"));
    }

    /// <summary>A visit in which the one in the blue shirt was seen, and then not any more.</summary>
    private static PlayedVisit Gone()
    {
        var visit = new PlayedVisit();
        visit.See(Who(InBlue, "walking", "walk along the fence"));
        visit.See();
        visit.See();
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
