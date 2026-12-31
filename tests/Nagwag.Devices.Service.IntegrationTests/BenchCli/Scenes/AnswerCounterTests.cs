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
            Is.EqualTo(new AnswerCounts(maybeAsSure, sureAsMaybe, invented, clothes, unknownIds, took)));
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
