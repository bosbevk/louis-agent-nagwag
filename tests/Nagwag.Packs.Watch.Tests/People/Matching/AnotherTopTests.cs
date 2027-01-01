using Nagwag.Packs.Watch.Tests.Movements.Story.Room;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.People.Matching;

/// <summary>
/// Somebody left, and whoever comes next wears another garment of another colour. That is somebody else, whatever
/// number the reader gives them.
/// </summary>
public sealed class AnotherTopTests
{
    private const string Her = "woman shirt blue none shoes ?";

    /// <summary>
    /// The second visitor is read as a man once and as a person after that, with the first one's number, in a jacket
    /// that turns from red to orange. They are one new person through all of it.
    /// </summary>
    [Test]
    public void TheSecondVisitor_IsNeverTheFirst()
    {
        var visit = AfterHer();
        string[] looks =
        [
            "man jacket red none shoes else", "person jacket red none shoes 1", "person jacket orange none shoes 1"
        ];
        List<(int?, bool)> named = [];
        foreach (var look in looks)
        {
            visit.See(Who(look, "standing"));
            var who = visit.Last.People.Single();
            named.Add((who.Number, who.OnlyLooksAlike && !who.IsStillHere));
        }

        Assert.That(named, Is.EqualTo(new (int?, bool)[] { (2, false), (2, false), (2, false) }),
            "one new person, of whom no doubt has to be told");
        Assert.That(visit.Story, Does.Not.Contain("looks like"));
    }

    /// <summary>One of the two alone may be read wrong, and what can't be told proves nothing.</summary>
    [TestCase("woman jacket red none shoes 1", 2)]
    [TestCase("woman coat orange none shoes 1", 2)]
    [TestCase("woman shirt red none shoes 1", 1)]
    [TestCase("woman hoodie red none shoes 1", 1)]
    [TestCase("woman jacket blue none shoes 1", 1)]
    [TestCase("woman jacket grey none shoes 1", 1)]
    [TestCase("woman jacket cannot_tell none shoes 1", 1)]
    [TestCase("woman cannot_tell red none shoes 1", 1)]
    public void OnlyAnotherGarmentInAnotherColour_IsSomebodyElse(string looks, int number)
    {
        var visit = AfterHer();

        visit.See(Who(looks, "standing"));

        Assert.That(visit.Last.People.Single().Number, Is.EqualTo(number));
    }

    /// <summary>A visit in which a woman in a blue shirt came and went.</summary>
    private static PlayedVisit AfterHer()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Her, "walking"));
        visit.See();
        visit.See();
        return visit;
    }
}
