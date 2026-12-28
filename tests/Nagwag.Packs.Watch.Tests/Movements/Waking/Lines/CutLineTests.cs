using Nagwag.Packs.Watch.Movements.Waking.Lines;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Lines;

/// <summary>Where a line that was cut to its bound ends.</summary>
public sealed class CutLineTests
{
    /// <summary>At its last whole sentence, or with none at its last whole word.</summary>
    [TestCase("A man stands by the car, partly hidden. Nothing moves.", "A man stands by the car, partly hidden. N",
        "A man stands by the car, partly hidden.")]
    [TestCase("The gate is open. A man walks in! He looks about him.", "The gate is open. A man walks in! He loo",
        "The gate is open. A man walks in!")]
    [TestCase("A man stands about 2.5 m from the gate and looks", "A man stands about 2.5 m from the ga",
        "A man stands about 2.5 m from the...")]
    [TestCase("A man stands by the car, looking", "A man stands by the car, look", "A man stands by the car...")]
    [TestCase("A man stands by the car and looks", "A man stands by the car and ", "A man stands by the car and...")]
    [TestCase("Somebodyisverylongindeed", "Somebody", "Somebody...")]
    public void ACutLine_EndsWhole(string whole, string cut, string expected) =>
        Assert.That(CutLine.End(whole, cut, _ => true), Is.EqualTo(expected));

    /// <summary>Where ending after the sentences would lose somebody, it ends at its last whole word instead.</summary>
    [Test]
    public void SentencesThatLoseSomebody_AreNotWhereItEnds() =>
        Assert.That(CutLine.End("It is dark. A man stands here today.", "It is dark. A man stan", _ => false),
            Is.EqualTo("It is dark. A man..."));
}
