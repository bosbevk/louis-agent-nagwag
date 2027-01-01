using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Doubts;

/// <summary>
/// Somebody who is still there in the same clothes is the same one, also when the reader calls them only a person. So
/// there is no doubt, nobody beside them, and nothing to tell but what is new.
/// </summary>
public sealed class StillTheSameTests
{
    private const string AMan = "man jacket orange none shoes ?";

    /// <summary>"Person" never speaks against whoever is still there, and neither does a missing number.</summary>
    [TestCase("man jacket orange none shoes ?", "person jacket orange cannot_tell shoes 1")]
    [TestCase("man jacket orange none shoes ?", "person jacket orange cannot_tell shoes ?")]
    [TestCase("man jacket orange none shoes ?", "man jacket orange none shoes ?")]
    [TestCase("woman dress blue none boots ?", "person dress blue none shoes 1")]
    public void InTheSameClothes_NobodyIsDoubted(string before, string now)
    {
        var visit = new PlayedVisit();
        visit.See(Who(before, "standing", "stands looking towards camera", spot: "right"));

        var chat = visit.Tell(Who(now, "standing", "stands looking towards camera"));

        Assert.Multiple(() =>
        {
            Assert.That(chat, Is.Empty);
            Assert.That(visit.Last.People.Single().IsUnsure, Is.False);
            Assert.That(visit.Scene, Does.Contain(" 1 person.").And.Not.Contain("another one")
                .And.Not.Contain("still the same").And.Not.Contain("maybe"));
        });
    }

    /// <summary>Other clothes are a doubt as ever, and so is one of whom too little can be seen.</summary>
    [TestCase("person jacket blue none boots 1")]
    [TestCase("person cannot_tell cannot_tell cannot_tell cannot_tell ?")]
    public void InOtherClothes_TheyAreDoubted(string now)
    {
        var visit = new PlayedVisit();
        visit.See(Who(AMan, "standing"));
        visit.See(Who(now, "standing"));

        Assert.That(visit.Last.People.Single().IsUnsure, Is.True);
    }

    /// <summary>
    /// The whole visit: a woman goes, a man comes, he is read as only a person, then as a man, and he goes. Each of it
    /// is told once, with no doubt and no second person.
    /// </summary>
    [Test]
    public void AManAfterAWoman_IsToldOnceAndNeverDoubted()
    {
        var visit = new PlayedVisit();
        var woman = Who("woman dress blue none boots ?", "walking", "walks past the fence", spot: "left");
        var man = Who(AMan, "standing", "stands looking towards camera", spot: "right");
        visit.See(woman);
        visit.See(woman);
        visit.See();
        var gone = visit.Tell();

        var came = visit.Tell(man);
        var asAPerson = visit.Tell(Who("person jacket orange cannot_tell shoes 2", "standing",
            "stands looking towards camera"));
        var scene = visit.Scene;
        var again = visit.Tell(man);
        visit.See();
        var left = visit.Tell();

        Assert.Multiple(() =>
        {
            Assert.That(gone, Is.Not.Empty);
            Assert.That(left, Is.Not.Empty);
            Assert.That(came, Is.Not.Empty.And.Not.Contain("may"));
            Assert.That((asAPerson, again), Is.EqualTo(("", "")));
            Assert.That(scene, Does.Contain(" 1 person.").And.Not.Contain("hidden").And.Not.Contain("maybe"));
        });
    }

    /// <summary>With two people there, one whom the reader gave no number may be either of them.</summary>
    [Test]
    public void BesideSomebodyElse_ThereIsStillADoubt()
    {
        var visit = new PlayedVisit();
        visit.See(Who(AMan, "standing"), Who("woman dress blue none boots ?", "standing"));
        visit.See(Who("person jacket orange none shoes ?", "standing"));

        Assert.That(visit.Last.People.Single().IsUnsure, Is.True);
    }
}
