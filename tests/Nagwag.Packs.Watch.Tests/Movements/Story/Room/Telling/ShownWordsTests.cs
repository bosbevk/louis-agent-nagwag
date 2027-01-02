using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling;

/// <summary>Who the newest look showed, which answers "anybody there now?" for a moment. Looks are 3 s apart.</summary>
public sealed class ShownWordsTests
{
    private const string Man = "man hoodie black none boots else";

    /// <summary>One is told by what they wear and where they were, and one of no known kind is "the one".</summary>
    [TestCase("person shirt blue none shoes else", "middle",
        "The one in the blue shirt was there at 14:00:00, in the middle.")]
    [TestCase("woman dress blue none sandals else", "left",
        "The woman in the blue dress was there at 14:00:00, on the left.")]
    [TestCase("man cannot_tell cannot_tell none boots else", "cannot_tell", "A man was there at 14:00:00.")]
    [TestCase("person cannot_tell cannot_tell none boots else", "right",
        "Somebody was there at 14:00:00, on the right.")]
    public void One_IsToldByClothesAndPlace(string looks, string spot, string told)
    {
        var visit = new PlayedVisit();

        visit.See(Who(looks, spot: spot));

        Assert.That(visit.Shown, Is.EqualTo(told));
    }

    /// <summary>Two are told one by one, and two who look the same by how many they are.</summary>
    [TestCase("woman shirt red cap sandals else",
        "The man in the black hoodie and the woman in the red shirt were there at 14:00:00.")]
    [TestCase(Man, "2 people were there at 14:00:00.")]
    public void Several_AreToldWithNoPlace(string other, string told)
    {
        var visit = new PlayedVisit();

        visit.See(Who(Man), Who(other, spot: "left"));

        Assert.That(visit.Shown, Is.EqualTo(told));
    }

    /// <summary>A look that misses them shows nobody, though they still count as there.</summary>
    [Test]
    public void WhoThatLookMissed_IsNotToldOf()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Man));

        visit.See();

        Assert.That((visit.Shown, visit.LastSeen),
            Is.EqualTo(("", "I last saw the man in the black hoodie at 14:00:00.")));
    }
}
