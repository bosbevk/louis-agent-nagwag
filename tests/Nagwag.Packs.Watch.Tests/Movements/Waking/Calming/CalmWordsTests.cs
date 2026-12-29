using Nagwag.Packs.Watch.Movements.Waking.Calming;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Calming;

/// <summary>
/// What calms is taken out of an answer, and never news with it: in any doubt the whole sentence goes and is said to
/// be gone.
/// </summary>
public sealed class CalmWordsTests
{
    /// <summary>Each way to calm somebody is found, and alone in its sentence it leaves nothing behind.</summary>
    [TestCase("No need to get up.")]
    [TestCase("There's no need to worry yet.")]
    [TestCase("No need to look.")]
    [TestCase("You needn't get up.")]
    [TestCase("You needn\u2019t get up.")]
    [TestCase("You don't have to get up.")]
    [TestCase("Nothing needs you.")]
    [TestCase("Nothing that needs you.")]
    [TestCase("Nothing here needs you right now.")]
    [TestCase("Nothing to worry about.")]
    [TestCase("It doesn't need you.")]
    [TestCase("You can stay in bed.")]
    [TestCase("You can relax.")]
    [TestCase("You can go back to sleep now.")]
    [TestCase("All clear!")]
    [TestCase("All is well.")]
    [TestCase("It's over.")]
    [TestCase("It is over now.")]
    [TestCase("You're safe.")]
    [TestCase("It is safe.")]
    public void EachCalmingSentence_GoesWhole(string words) =>
        Assert.That(CalmWords.TakeOut(words), Is.EqualTo(new CalmCut("", WasCut: true, MayHaveLostNews: false)));

    /// <summary>Beside news only the calming part goes, up to its joint.</summary>
    [TestCase("Man 1 stands there, so no need to get up yet.", "Man 1 stands there.")]
    [TestCase("Man 1 stands there so no need to get up.", "Man 1 stands there.")]
    [TestCase("Man 1 stands there; nothing needs you.", "Man 1 stands there.")]
    [TestCase("Man 1 stands there \u2014 nothing to worry about.", "Man 1 stands there.")]
    [TestCase("Man 1, in the blue shirt, has left, which means all is well.", "Man 1, in the blue shirt, has left.")]
    [TestCase("No need to get up, but man 2 is at the gate.", "Man 2 is at the gate.")]
    [TestCase("Man 1 sits, no need to worry, and man 2 leaves.", "Man 1 sits, and man 2 leaves.")]
    [TestCase("Man 1 sits at the desk. Nothing that needs you. The gate is open.",
        "Man 1 sits at the desk. The gate is open.")]
    [TestCase("Get up and look now, nothing to worry about.", "Get up and look now.")]
    public void BesideNews_OnlyTheCalmingPartGoes(string words, string left) =>
        Assert.That(CalmWords.TakeOut(words), Is.EqualTo(new CalmCut(left, WasCut: true, MayHaveLostNews: false)));

    /// <summary>
    /// News in one breath with what calms, or that somebody isn't there, goes with its sentence, and that is said.
    /// </summary>
    [TestCase("Nothing needs you while man 2 climbs the wall.", "")]
    [TestCase("Man 1 is safe.", "")]
    [TestCase("Man 1 isn't there any more, so no need to get up.", "")]
    [TestCase("The gate is open. Nobody is there, so all is well.", "The gate is open.")]
    public void InDoubt_TheSentenceGoes_AndThatIsSaid(string words, string left) =>
        Assert.That(CalmWords.TakeOut(words), Is.EqualTo(new CalmCut(left, WasCut: true, MayHaveLostNews: true)));

    /// <summary>What only looks like it stays, letter for letter.</summary>
    [TestCase("Man 1 opens the safe.")]
    [TestCase("The door of the safe is open.")]
    [TestCase("The place isn't safe.")]
    [TestCase("The bat lies there, it's over by the gate.")]
    [TestCase("It's not all clear what he holds.")]
    [TestCase("Man 1 needs help.")]
    [TestCase("I can't see much.")]
    [TestCase("Get up: nobody at the gate is safe.")]
    [TestCase("")]
    public void AnythingElse_Stays(string words) =>
        Assert.That(CalmWords.TakeOut(words), Is.EqualTo(new CalmCut(words, WasCut: false, MayHaveLostNews: false)));

    /// <summary>That it couldn't see is no word of what isn't there, so it stays.</summary>
    [Test]
    public void ThatItCouldntSee_Stays() =>
        Assert.That(CalmWords.TakeOut("I can't see much, but nothing to worry about.").Said,
            Is.EqualTo("I can't see much."));

    /// <summary>A "get up" is one, unless it says that they needn't.</summary>
    [TestCase("Get up and look now.", true)]
    [TestCase("Please get up!", true)]
    [TestCase("No need to get up.", false)]
    [TestCase("You needn't get up.", false)]
    [TestCase("You don't have to get up.", false)]
    [TestCase("No need to worry. Get up and look now.", true)]
    [TestCase("Man 1 gets up.", false)]
    public void AGetUp_IsOne_UnlessItIsDenied(string words, bool isOne) =>
        Assert.That(CalmWords.TellToGetUp(words), Is.EqualTo(isOne));
}
