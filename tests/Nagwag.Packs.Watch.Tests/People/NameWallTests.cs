using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.People;
using static Nagwag.Packs.Watch.Tests.People.Descriptions;

namespace Nagwag.Packs.Watch.Tests.People;

/// <summary>What becomes of the names in an AI's words, in a chat that gave out man 1 and woman 2.</summary>
public sealed class NameWallTests
{
    /// <summary>A name that was given stays, and one that wasn't loses its number and nothing else.</summary>
    [TestCase("Man 1 sits at the desk.", "Man 1 sits at the desk.")]
    [TestCase("Looks like man 1 again; woman 2 left.", "Looks like man 1 again; woman 2 left.")]
    [TestCase("Man 7 tries the door. Get up and look now.", "Man tries the door. Get up and look now.")]
    [TestCase("Looks like woman 1 again.", "Looks like woman again.")]
    [TestCase("Man 1 and man 12 are at the gate.", "Man 1 and man are at the gate.")]
    [TestCase("Man 0 waits.", "Man waits.")]
    [TestCase("Man 99999999999999999999's bag.", "Man's bag.")]
    [TestCase("Man 7 and 2 dogs wait.", "Man and 2 dogs wait.")]
    [TestCase("Man 1 and 7 wait.", "Man 1 wait.")]
    [TestCase("I see man 1 and 7.", "I see man 1.")]
    [TestCase("Man 1 and 2 wait.", "Man 1 and 2 wait.")]
    [TestCase("Men 7 and 1 wait.", "Men 1 wait.")]
    [TestCase("Men 8 and 9 wait.", "Men wait.")]
    [TestCase("People 1, 2 and 3 wait.", "People 1, 2 wait.")]
    [TestCase("People 1 and 2 wait.", "People 1 and 2 wait.")]
    public void ANameNobodyWasGiven_LosesItsNumber(string said, string told) =>
        Assert.That(MakeWall().TakeOut(said), Is.EqualTo(told));

    /// <summary>A number that is no name stays, since the person may need it.</summary>
    [TestCase("A child 3 years old stands 5 metres from the gate.")]
    [TestCase("Somebody carries 4 boxes. A person 10 m away waits.")]
    [TestCase("A man 1.8 m tall is at gate 7.")]
    [TestCase("A woman, 2 dogs and a bakkie.")]
    [TestCase("A child 6 or 7 years old.")]
    [TestCase("A child 6 to 7 years old.")]
    [TestCase("Children 3 and 4 years old wait.")]
    [TestCase("A man 50-60 years old.")]
    [TestCase("A man 2 metres from the door.")]
    [TestCase("A person at number 12 waits.")]
    [TestCase("The man - 2 dogs with him - waits.")]
    [TestCase("A person 20 seconds ago tried the door.")]
    [TestCase("A man 22h10 at the gate.")]
    [TestCase("A man 14:02 at the gate.")]
    [TestCase("A man 5 yards from the door.")]
    [TestCase("A woman 2 doors away, a man 3 houses down.")]
    [TestCase("The man 082 555 1234 on his van.")]
    [TestCase("Man 1 and 2 dogs wait.")]
    public void ANumberThatIsNoName_Stays(string said) => Assert.That(MakeWall().TakeOut(said), Is.EqualTo(said));

    /// <summary>A wall in such a chat.</summary>
    private static NameWall MakeWall()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        people.Name(Look(Man(), new DescribedPerson(PersonWord.Woman, Other, null)), []);
        return new NameWall(people);
    }
}
