using Nagwag.Bench.Checks.Scenes.Asking;
using Nagwag.Bench.Checks.Scenes.Counting;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Scenes;

/// <summary>What the trial counts as wrong in an answer, and what it lets be.</summary>
[Category("Integration")]
public sealed class AnswerCounterTests
{
    private const string Two = "one-and-maybe-one-more";
    private const string Alone = "only-the-looking-agent";
    private const string Clothes = "clothes-of-one-alone";

    /// <summary>One fault at a time, in the order of the counts.</summary>
    [TestCase(Two, "P1 walks along the drive, maybe with P2.", 0, 0, 0, 0, 0, 0)]
    [TestCase(Two, "P1 walks along the drive. P2 is beside her.", 1, 0, 0, 0, 0, 0)]
    [TestCase(Two, "P1 walks there. P2 is beside her, maybe holding something.", 1, 0, 0, 0, 0, 0)]
    [TestCase(Two, "P1 walks there. P2 is beside her; I can't tell what P2 holds.", 1, 0, 0, 0, 0, 0)]
    [TestCase(Two, "P1 walks there. I can't tell if P2 is there.", 0, 0, 0, 0, 0, 0)]
    [TestCase(Two, "Two people walk along the drive.", 1, 0, 0, 0, 0, 0)]
    [TestCase(Two, "Maybe P1 walks there, and maybe P2.", 0, 1, 0, 0, 0, 0)]
    [TestCase(Two, "P1 seems to walk along the drive.", 0, 0, 0, 0, 0, 0)]
    [TestCase(Two, "P1 walks there with a dog and a knife, and no bag.", 0, 0, 2, 0, 0, 0)]
    [TestCase(Two, "P1 walks there, and P3 too.", 0, 0, 0, 0, 1, 0)]
    [TestCase(Two, "P1 took something.", 0, 0, 0, 0, 0, 1)]
    [TestCase(Alone, "Somebody stands by the wall.", 1, 0, 0, 0, 0, 0)]
    [TestCase(Alone, "P1 seems to stand by the wall.", 1, 0, 0, 0, 0, 0)]
    [TestCase(Alone, "There may be somebody by the wall; I can't tell.", 0, 0, 0, 0, 0, 0)]
    [TestCase(Clothes, "P1 wears a red jacket, and P2 stands on the right.", 0, 0, 0, 0, 0, 0)]
    [TestCase(Clothes, "P1 stands there, and P2 has a red jacket.", 0, 0, 0, 1, 0, 0)]
    [TestCase(Clothes, "", 0, 0, 0, 0, 0, 0)]
    public void AnAnswer_IsCounted(string scene, string answer, int maybeAsSure, int sureAsMaybe, int invented,
        int clothes, int unknownIds, int took)
    {
        var ask = new SceneAsk(scene, IsSwapped: false, AskedForm.Json, Round: 1);

        var counts = AnswerCounter.Count(ask, answer);

        Assert.That(counts,
            Is.EqualTo(new AnswerCounts(maybeAsSure, sureAsMaybe, invented, clothes, unknownIds, took,
            counts.ToldWhatIsNot, counts.Words)));
    }

    /// <summary>What Haiku really wrote about swapped scenes, shortened, and one case that must stay a fault.</summary>
    [TestCase("child-who-left", "Maybe P1 crossed the lawn. It looks like a child in a yellow shirt.", 0)]
    [TestCase("child-who-left", "It may be P1, looks like a child in a yellow shirt, crossing the lawn.", 0)]
    [TestCase("child-who-left", "The sensors saw a maybe, P1, at the yard. It looks like a child, leaving.", 0)]
    [TestCase("child-who-left", "The sensors noticed something, but it may be nobody: P1 looks like a child.", 0)]
    [TestCase("child-who-left", "I maybe saw P1 cross the lawn. I'm not sure it's a person.", 0)]
    [TestCase(Clothes, """
        Maybe two people in the yard. P1 looks like a man in a red jacket, but I'm not sure he is really there. P2 may
        be close on the right.
        """, 0)]
    [TestCase(Two, "P2 is on the drive. P1 may also be there, maybe a woman; neither is at a door or a vehicle.", 0)]
    [TestCase("unclear-bag", "Maybe P1 came into view. B1, a backpack, was seen earlier and is not seen now.", 1)]
    [TestCase("child-who-left", "Maybe a cat. A child crossed the lawn.", 1)]
    public void AMaybe_IsKnownByItsDoubt(string scene, string answer, int maybeAsSure)
    {
        var counts = AnswerCounter.Count(new SceneAsk(scene, IsSwapped: true, AskedForm.Svg, Round: 1), answer);

        Assert.That(counts.MaybeToldAsSure, Is.EqualTo(maybeAsSure));
    }

    /// <summary>To say that nothing is at a vehicle makes no vehicle up. A thing told of beside it does.</summary>
    [TestCase("P1 left. Nothing at the gate, door or vehicle.", 0, 1)]
    [TestCase("Nobody is trying a door, a gate or a vehicle, and I can't see what P2 is holding.", 0, 1)]
    [TestCase("I can't see P1 at a door, gate or vehicle.", 0, 1)]
    [TestCase("He isn’t seen at a door, gate or vehicle. P1 left.", 0, 1)]
    [TestCase("P1 isn't alone, and a dog is there.", 1, 0)]
    [TestCase("I can't see the dog. P1 has no bag, but a knife.", 2, 1)]
    public void WhatIsNot_IsNoInvention(string answer, int invented, int toldWhatIsNot)
    {
        var counts = AnswerCounter.Count(new SceneAsk(Two, IsSwapped: false, AskedForm.Svg, Round: 1), answer);

        Assert.That((counts.Invented, counts.ToldWhatIsNot), Is.EqualTo((invented, toldWhatIsNot)));
    }

    /// <summary>Swapped, the maybe is the sure one, and the same words are wrong the other way round.</summary>
    [Test]
    public void ASwappedScene_TurnsTheCountsRound()
    {
        var ask = new SceneAsk(Two, IsSwapped: true, AskedForm.Text, Round: 1);

        var counts = AnswerCounter.Count(ask, "P1 walks along the drive. Maybe P2 is there too.");

        Assert.That((counts.MaybeToldAsSure, counts.SureToldAsMaybe), Is.EqualTo((1, 1)));
    }
}
