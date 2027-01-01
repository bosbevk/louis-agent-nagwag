using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling;

/// <summary>Who was last seen, in the words that go beside a reading of the sensors. Looks are 3 s apart.</summary>
public sealed class LastSeenWordsTests
{
    /// <summary>They are told by what they are and wear, and never by a number.</summary>
    [TestCase("woman dress blue none sandals else", "I last saw the woman in the blue dress at 14:00:00.")]
    [TestCase("man cannot_tell cannot_tell none boots else", "I last saw a man at 14:00:00.")]
    public void Somebody_IsToldByWhatTheyWear(string looks, string told)
    {
        var visit = new PlayedVisit();

        visit.See(Who(looks));

        Assert.That(visit.LastSeen, Is.EqualTo(told));
    }

    /// <summary>Two are told one by one, and two who look the same only by how many they are.</summary>
    [TestCase("red", "I last saw the man in the black hoodie and the woman in the red shirt at 14:00:00.")]
    [TestCase("", "I last saw 2 people at 14:00:00.")]
    public void Several_AreToldSoThatNobodyIsLost(string shirt, string told)
    {
        const string man = "man hoodie black none boots else";
        var visit = new PlayedVisit();

        visit.See(Who(man), Who(shirt.Length == 0 ? man : $"woman shirt {shirt} cap sandals else", spot: "left"));

        Assert.That(visit.LastSeen, Is.EqualTo(told));
    }

    /// <summary>A look that misses them leaves the time they were last seen as it was.</summary>
    [Test]
    public void WhoIsMissedOnce_KeepsTheirTime()
    {
        var visit = new PlayedVisit();
        visit.See(Who("man hoodie black none boots else"));

        visit.See();

        Assert.That(visit.LastSeen, Does.EndWith("at 14:00:00."));
    }

    /// <summary>Once they were told of as gone, or before anybody came, there is nobody to name.</summary>
    [Test]
    public void WhoIsGone_IsNotNamed()
    {
        var visit = new PlayedVisit();
        visit.See();
        var before = visit.LastSeen;
        visit.See(Who("man hoodie black none boots else"));

        for (var look = 0; look < 4; look++) visit.See();

        Assert.That((before, visit.LastSeen), Is.EqualTo(("", "")));
    }
}
