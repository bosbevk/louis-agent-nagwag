using Nagwag.Packs.Watch.Messages.Open;
using Nagwag.Packs.Watch.Movements.Story.Things;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Things;

/// <summary>
/// The safety list: every word on it, so none is ever lost by a change nobody meant, and what does and doesn't name one
/// in a model's words.
/// </summary>
public sealed class ThingWordsTests
{
    /// <summary>The whole list, as the person reads it. A word is taken off it only by changing this too.</summary>
    [Test]
    public void TheList_HoldsEachOfThese() => Assert.That(Enum.GetValues<WatchedThing>().Select(ThingWords.NameOf),
        Is.EqualTo((string[])
        [
            "gun", "pistol", "rifle", "shotgun", "revolver", "firearm", "knife", "dagger", "axe", "hatchet", "panga",
            "machete", "sword", "spear", "bat", "baton", "knobkierie", "crowbar", "hammer", "iron bar", "metal bar",
            "tyre iron", "bolt cutter", "weapon"
        ]));

    /// <summary>Each is found by its own word, in capitals too, and by more than one of it.</summary>
    [TestCaseSource(nameof(All))]
    public void EachThing_IsFoundByItsWord(WatchedThing thing)
    {
        var name = ThingWords.NameOf(thing);
        var more = thing is WatchedThing.Knife ? "knives" : $"{name}s";

        Assert.That((string[])[$"a black {name}", $"{name.ToUpperInvariant()}, torch", $"two {more} in a bag"],
            Has.All.Matches<string>(words => ThingWords.FindIn(words).SequenceEqual([thing])));
    }

    /// <summary>Only whole words name a thing, and not one that is said not to be there.</summary>
    [TestCase("baseball bat", "Bat")]
    [TestCase("tire iron", "TyreIron")]
    [TestCase("an ax over his shoulder", "Axe")]
    [TestCase("not a bat but a knife", "Knife")]
    [TestCase("no. a bat lies there", "Bat")]
    [TestCase("a gun and a panga", "Gun, Panga")]
    [TestCase("something that may be a weapon", "Weapon")]
    [TestCase("battery", "")]
    [TestCase("a bathrobe", "")]
    [TestCase("handgunner's guide", "")]
    [TestCase("no knife", "")]
    [TestCase("he isn\u2019t holding a bat", "")]
    [TestCase("he no longer holds the bat", "")]
    [TestCase("without a weapon", "")]
    [TestCase("", "")]
    public void Words_NameAThing_OrNone(string words, string things) =>
        Assert.That(string.Join(", ", ThingWords.FindIn(words)), Is.EqualTo(things));

    private static IEnumerable<WatchedThing> All => Enum.GetValues<WatchedThing>();
}
