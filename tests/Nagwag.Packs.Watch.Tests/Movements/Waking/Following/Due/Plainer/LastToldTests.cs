using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Before;
using Nagwag.Packs.Watch.Tests.Movements.Story.Room;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Due.Plainer;

/// <summary>What the person last read of somebody isn't told to them again by a later look.</summary>
public sealed class LastToldTests
{
    private const string InOrange = "man jacket orange none shoes";
    private const string Read = "Somebody in an orange jacket is standing by the fence, on the right.";

    /// <summary>He was told as standing by the fence ten seconds before.</summary>
    [TestCase("Man 1 is standing by the fence now.", "")]
    [TestCase("The man in the orange jacket is standing by the fence now.", "")]
    [TestCase("Man 1 is still there, standing by the fence.", "")]
    [TestCase("Man 1 is standing by the fence now. He looks at the camera.", "He looks at the camera.")]
    public void TheSameOfTheSameOne_IsNoLine(string words, string told)
    {
        var (visit, before) = AtTheFence();
        visit.See(Who($"{InOrange} 1", "standing", "stand by the fence"));

        Assert.That(before.TakeOut(words, visit.Last), Is.EqualTo(told));
    }

    /// <summary>
    /// The words real Gemma wrote of one still picture, after "Somebody in a blue dress is walking on the path". The
    /// path and the fence are both beside her, and that she is still there only the warning of two minutes says.
    /// </summary>
    [TestCase("The woman in the blue dress was seen walking along the path near the middle.")]
    [TestCase("The woman in the blue dress is still there walking along the wooden fence.")]
    [TestCase("They are still there, walking along a wooden fence, in the middle.")]
    public void WhatGemmaWroteOfOnePicture_IsNoLine(string words)
    {
        var (visit, before) = (new PlayedVisit(), new LastTold());
        visit.See(Who("woman dress blue none boots ?", "walking", "walk on the path"));
        before.Note(visit.Last.Untold, "Somebody in a blue dress is walking on the path, in the middle.");
        visit.See(Who("woman dress blue none boots 1", "walking", "walk along the wooden fence"));
        var afterOneLine = before.TakeOut(words, visit.Last);
        before.Note([new RoomStep(visit.Last.At, StepKind.StaysLong, "woman 1", "2 minutes") { IsOfAPerson = true }],
            "They have been here for more than 2 minutes.");

        Assert.That((afterOneLine, before.TakeOut(words, visit.Last)), Is.EqualTo(("", "")));
    }

    /// <summary>Whoever walks on to a gate or the other way is told of.</summary>
    [TestCase("Woman 1 is walking to the gate.")]
    [TestCase("Woman 1 is walking past the gate.")]
    [TestCase("Woman 1 is walking along the fence on the left.")]
    [TestCase("Woman 1 is running along the path.")]
    public void WhoWalksSomewhereElse_IsNews(string words)
    {
        var (visit, before) = (new PlayedVisit(), new LastTold());
        visit.See(Who("woman dress blue none boots ?", "walking", "walk on the path"));
        before.Note(visit.Last.Untold, "Somebody in a blue dress is walking on the path, in the middle.");

        Assert.That(before.TakeOut(words, visit.Last), Is.EqualTo(words));
    }

    /// <summary>Another place, another deed, a thing and a warning are news.</summary>
    [TestCase("Man 1 is standing by the gate now.")]
    [TestCase("Man 1 is now on the left.")]
    [TestCase("Man 1 is walking along the fence.")]
    [TestCase("I don't see man 1 now.")]
    [TestCase("The fence is open.")]
    [TestCase("A man stands by the fence with a crowbar.")]
    [TestCase("Get up and look now. Man 1 is climbing over the fence.")]
    public void WhatIsNew_Stays(string words)
    {
        var (visit, before) = AtTheFence();
        visit.See(Who($"{InOrange} 1", "standing", "stand by the fence"));

        Assert.That(before.TakeOut(words, visit.Last), Is.EqualTo(words));
    }

    /// <summary>Only the last of them counts: who went to the gate since and is back at the fence is news.</summary>
    [Test]
    public void WhoIsBackWhereTheyWere_IsNews()
    {
        const string words = "Man 1 is standing by the fence now.";
        var (visit, before) = AtTheFence();
        visit.See(Who($"{InOrange} 1", "standing", "stand by the gate"));
        before.Note("Man 1 is standing by the gate.", visit.Last);
        visit.See(Who($"{InOrange} 1", "standing", "stand by the fence"));

        Assert.That(before.TakeOut(words, visit.Last), Is.EqualTo(words));
    }

    /// <summary>What was told of one is never taken for the other.</summary>
    [Test]
    public void SomebodyElseThere_IsNews()
    {
        const string words = "Man 2 is standing by the fence now.";
        var (visit, before) = AtTheFence();
        visit.See(Who($"{InOrange} 1", "standing"), Who("man hoodie black cap boots else", "standing"));

        Assert.That(before.TakeOut(words, visit.Last), Is.EqualTo(words));
    }

    /// <summary>A new visit begins with nothing told.</summary>
    [Test]
    public void ANewVisit_ForgetsIt()
    {
        const string words = "Man 1 is standing by the fence now.";
        var (visit, before) = AtTheFence();
        before.Clear();

        Assert.That(before.TakeOut(words, visit.Last), Is.EqualTo(words));
    }

    /// <summary>One line told of a crowd as a whole, so who of them still stands there is news after it.</summary>
    [Test]
    public void AfterACrowd_WhoIsLeftIsNews()
    {
        const string words = "Man 1 is standing by the fence now.";
        var (visit, before) = AtTheFence();
        before.Note([new RoomStep(visit.Last.At, StepKind.Crowd, "", "")], "About 12 people are there.");

        Assert.That(before.TakeOut(words, visit.Last), Is.EqualTo(words));
    }

    /// <summary>In the program itself the AI's words of the next look are told no more.</summary>
    [Test]
    public async Task AcrossTwoLooks_TheSecondLineIsGone()
    {
        await using var rig = new FollowRig();
        rig.Show(FollowRig.AMan("stands by the fence", "standing", clothing: "jacket"));
        await rig.LookAsync();
        rig.Show(FollowRig.AMan("stands by the fence", "standing", like: 1, spot: "middle", clothing: "jacket"));
        rig.End(Finding.SomethingNew, "P1 is standing by the fence now.");
        await rig.LookAsync();

        Assert.That(rig.Steps, Has.One.Contains("by the fence"), "the program told of him as he came");
        Assert.That(rig.Rig.Told.Select(news => news.Said ?? ""), Has.None.Contains("fence"));
    }

    /// <summary>A visit in which the person just read of a man by the fence.</summary>
    private static (PlayedVisit Visit, LastTold Before) AtTheFence()
    {
        var (visit, before) = (new PlayedVisit(), new LastTold());
        visit.See(Who($"{InOrange} ?", "standing", "stand by the fence", spot: "right"));
        IReadOnlyList<RoomStep> steps = visit.Last.Untold;
        before.Note(steps, Read);
        return (visit, before);
    }
}
