using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Before;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Tests.Movements.Story.Room;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Due.Plainer;

/// <summary>
/// A visit as the window had it: one in a blue shirt walks in and out, one in a red jacket after her, and then the yard
/// is empty. The AI added a line to each that was no news, and here each look is read as it was then.
/// </summary>
public sealed class NoOldNewsTests
{
    private const string InBlue = "woman shirt blue none shoes";
    private const string InRed = "woman jacket red none shoes";

    /// <summary>A fixed thing in an empty yard is never news, however the AI says where it is.</summary>
    [TestCase("The orange metal fence is visible in the middle of the area.")]
    [TestCase("B1 is visible in the middle of the area.")]
    [TestCase("The orange metal fence stands in the foreground of the yard.")]
    [TestCase("There is a metal fence in an open area.")]
    [TestCase("I can see the metal gate in the middle of the outdoor area.")]
    [TestCase("A metal gate is on the left side of the yard.")]
    [TestCase("The area is empty. The metal fence is still visible in the middle of the place.")]
    [TestCase("A silver car is parked on the right side of the area.")]
    public void AnEmptyYard_IsNoNews(string words)
    {
        var visit = new PlayedVisit();
        visit.See(AFence());
        visit.See(AFence());

        Assert.That(Keep(visit, words), Is.Empty);
    }

    /// <summary>After the program told that she went to the left, where the photo had her before that is old.</summary>
    [TestCase("P1 is now in the middle of the area.")]
    [TestCase("The woman in the blue shirt is now in the middle of the area.")]
    [TestCase("A woman in a blue shirt is now in the middle of the area.")]
    [TestCase("Woman 1 is in the middle.")]
    public void WhereSheWasBeforeSheWent_IsOld(string words)
    {
        var visit = AfterTheFirst();

        Assert.That(Keep(visit, words, "Woman 1 went to the left. They went to the left."), Is.Empty);
    }

    /// <summary>The program told just that, in its own words and with the other one named beside her.</summary>
    [TestCase("P2 is now in the middle of the area standing by the metal gate.", true)]
    [TestCase("The woman in the red jacket is now in the middle of the area standing by the metal gate.", true)]
    [TestCase("P2 is standing by the metal gate in the centre of the yard.", false)]
    public void WhatTheProgramJustTold_IsNotSaidAgain(string words, bool hasLeft)
    {
        var (visit, told) = AfterTheSecond();
        if (hasLeft) told += " Woman 2 went to the left and went further away.";

        Assert.That(Keep(visit, words, told), Is.Empty);
    }

    /// <summary>A warning, a new deed, something held and somebody new still come, also behind what is old.</summary>
    [TestCase("P2 is climbing over the metal gate in the middle of the area.")]
    [TestCase("P2 opens the metal gate.")]
    [TestCase("P2 is now in the middle of the area, carrying a box.")]
    [TestCase("P2 puts down a bag in the middle of the area.")]
    [TestCase("P2 is at the car on the right.")]
    [TestCase("A man is standing in the middle of the area.")]
    [TestCase("Get up and look now. P2 has a crowbar.")]
    public void WhatIsNew_StillComes(string words)
    {
        var (visit, _) = AfterTheSecond(
            "stands by metal gate. climbs over the gate, opens the gate, has a crowbar");

        var kept = Keep(visit, words,
            "Woman 2 is there: in the middle, stands by metal gate. Woman 2 went to the left.");

        Assert.That(kept, Is.EqualTo(words.Replace("P2", "Woman 2")));
    }

    /// <summary>A fence that is broken, burns or is climbed is no fence that only stands there.</summary>
    [TestCase("The metal fence in the middle of the area burns.")]
    [TestCase("There is smoke in the middle of the area.")]
    [TestCase("A bag lies in the middle of the area.")]
    [TestCase("A dog is in the middle of the area.")]
    public void WhatHappensInAnEmptyYard_StillComes(string words)
    {
        var visit = new PlayedVisit();
        visit.See(AFence());

        Assert.That(Keep(visit, words), Is.EqualTo(words));
    }

    /// <summary>Which side she is on is news as long as no way was told of her.</summary>
    [Test]
    public void AnotherSide_WithNoWayTold_IsNews()
    {
        var visit = AfterTheFirst();

        Assert.That(Keep(visit, "Woman 1 is on the right.", "Woman 1 is there: on the left."),
            Is.EqualTo("Woman 1 is on the right."));
    }

    /// <summary>In the program itself the AI then says nothing, and the program's own line is the only one.</summary>
    [Test]
    public async Task InTheProgram_OnlyItsOwnLineIsLeft()
    {
        await using var rig = new FollowRig();
        rig.Show(FollowRig.InAJacket("red", "stands by metal gate", "standing", "middle", like: null));
        rig.End(Finding.SomethingNew, "P1 is now in the middle of the area standing by the metal gate.");
        await rig.LookAsync();

        Assert.That(rig.Steps, Has.One.Contains("metal gate"));
        Assert.That(rig.Rig.Told.Select(news => news.Said ?? ""), Has.All.Empty);
    }

    private static PlayedVisit AfterTheFirst()
    {
        var visit = new PlayedVisit();
        visit.See(Who($"{InBlue} ?", "standing", "walk towards a gate", spot: "left"));
        visit.See(Who($"{InBlue} 1", "standing", "walk towards the fence"));
        return visit;
    }

    /// <summary>The one in red is there and the first is gone, and this is what the program told of it.</summary>
    private static (PlayedVisit Visit, string Told) AfterTheSecond(string does = "stands by metal gate")
    {
        var visit = AfterTheFirst();
        visit.See(AFence());
        var told = visit.See(Who($"{InRed} else", "standing", does), What("thing orange large", "metal gate"));
        return (visit, $"{told} {visit.InTheChat}");
    }

    private static StoryOther AFence() => What("thing orange large", "metal fence", "stands in foreground");

    /// <summary>What is left of the AI's words about the last look, after all the program does with them.</summary>
    private static string Keep(PlayedVisit visit, string words, string told = "")
    {
        var (scene, names) = visit.TakeScene();
        var borneOut = new BorneOutWords();
        borneOut.NoteWoken(scene, action: null, names);
        var kept = borneOut.Keep(names.WriteNames(words), visit.Last);
        kept = new LastTold().TakeOut(kept, visit.Last);
        return told.Length == 0 ? kept : NewSentences.Keep(kept, told, visit.Last);
    }
}
