using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Naming;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling.Scenes.Naming;

/// <summary>An agent goes by ids and the person reads names, whatever stands round them.</summary>
public sealed class SceneNamesTests
{
    private static readonly SceneNames Names = new(
    [
        new SceneName("P1", "man 1", true), new SceneName("P2", "a woman", false),
        new SceneName("P3", "maybe a person", false), new SceneName("P12", "man 12", true),
        new SceneName("B1", "the backpack", true), new SceneName("C1", "the blue van", true)
    ]);

    /// <summary>Each id becomes its name, with a capital where a sentence begins and no word twice.</summary>
    [TestCase("P1 stands at the gate.", "Man 1 stands at the gate.")]
    [TestCase("Get up and look now. P1 tries C1!", "Get up and look now. Man 1 tries the blue van!")]
    [TestCase("P1's hands hold B1, and P12 waits.", "Man 1's hands hold the backpack, and man 12 waits.")]
    [TestCase("The B1 stands by man P1.", "The backpack stands by man 1.")]
    [TestCase("Maybe P3 is there, and maybe P3 isn't.", "Maybe a person is there, and maybe a person isn't.")]
    [TestCase("He stands by the blue van C1, and the van C1 is shut.",
        "He stands by the blue van, and the van is shut.")]
    [TestCase("P2 and p1 walk.", "A woman and man 1 walk.")]
    [TestCase("P7 holds B9, and C4 is gone.", "Somebody holds something, and something is gone.")]
    [TestCase("Man 1 types. [B] The plate is P1234.", "Man 1 types. [B] The plate is P1234.")]
    [TestCase("", "")]
    public void AnId_IsReadAsAName(string said, string read) => Assert.That(Names.WriteNames(said), Is.EqualTo(read));

    /// <summary>An AI that writes a name and its id has both read as the one name.</summary>
    [TestCase("The blue van, C1, is open.", "The blue van is open.")]
    [TestCase("C1, the blue van, is open.", "The blue van is open.")]
    [TestCase("The blue van (C1) is open.", "The blue van is open.")]
    [TestCase("I see a box by the blue van, C1.", "I see a box by the blue van.")]
    [TestCase("Blue van, C1, is open.", "Blue van is open.")]
    [TestCase("Man 1, P1, waits.", "Man 1 waits.")]
    [TestCase("The blue van, the blue van, is open.", "The blue van is open.")]
    public void ANameWithItsId_IsSaidOnce(string said, string read) =>
        Assert.That(Names.WriteNames(said), Is.EqualTo(read));

    /// <summary>Beside what somebody looks like, an id that only reads as "somebody" says nothing more.</summary>
    [TestCase("I don't see the person in the blue shirt, P7, who walked along it earlier.",
        "I don't see the person in the blue shirt, who walked along it earlier.")]
    [TestCase("The man in the red cap (P7) waits.", "The man in the red cap waits.")]
    [TestCase("The woman, P7, is at the gate.", "The woman is at the gate.")]
    [TestCase("The man in the red cap, P7, and man 1 wait.", "The man in the red cap, somebody, and man 1 wait.")]
    public void SomebodyBesideTheirLooks_IsNotSaid(string said, string read) =>
        Assert.That(Names.WriteNames(said), Is.EqualTo(read));

    /// <summary>Two people who are both "somebody" stay two, and a longer name is another one.</summary>
    [TestCase("P7, P8 and P1 wait.", "Somebody, somebody and man 1 wait.")]
    [TestCase("Man 1, man 12 wait.", "Man 1, man 12 wait.")]
    [TestCase("The blue van. C1 is open.", "The blue van. The blue van is open.")]
    public void TwoOfThem_StayTwo(string said, string read) => Assert.That(Names.WriteNames(said), Is.EqualTo(read));

    /// <summary>A name that is one's alone becomes the id, and only where it stands whole.</summary>
    [TestCase("Man 1 sits. The backpack is by man 12.", "P1 sits. B1 is by P12.")]
    [TestCase("Woman 1 and man 15 see a woman.", "Woman 1 and man 15 see a woman.")]
    [TestCase("man 1, man 12, A", "P1, P12, A")]
    public void AName_IsWrittenAsItsId(string read, string said) => Assert.That(Names.WriteIds(read), Is.EqualTo(said));

    /// <summary>With no scene every id is one the person can't know.</summary>
    [Test]
    public void WithNoScene_NoIdGetsThrough() =>
        Assert.That(SceneNames.None.WriteNames("P1 has A2."), Is.EqualTo("Somebody has something."));
}
