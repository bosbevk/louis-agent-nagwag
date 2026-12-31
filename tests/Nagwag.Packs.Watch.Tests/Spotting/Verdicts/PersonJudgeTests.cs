using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Tests.Spotting.Verdicts;

/// <summary>What the program makes of who is there, for all that the finder and a model can say together.</summary>
public sealed class PersonJudgeTests
{
    /// <summary>Every pair has its one verdict, and a look that failed is never nobody.</summary>
    [TestCase(ModelSaid.Person, SpotterSaid.Person, PersonVerdict.Person)]
    [TestCase(ModelSaid.Person, SpotterSaid.PersonOrAnimal, PersonVerdict.Maybe)]
    [TestCase(ModelSaid.Person, SpotterSaid.None, PersonVerdict.Maybe)]
    [TestCase(ModelSaid.Person, SpotterSaid.NotLooked, PersonVerdict.Person)]
    [TestCase(ModelSaid.Nobody, SpotterSaid.Person, PersonVerdict.Maybe)]
    [TestCase(ModelSaid.Nobody, SpotterSaid.PersonOrAnimal, PersonVerdict.Maybe)]
    [TestCase(ModelSaid.Nobody, SpotterSaid.None, PersonVerdict.Nobody)]
    [TestCase(ModelSaid.Nobody, SpotterSaid.NotLooked, PersonVerdict.Nobody)]
    [TestCase(ModelSaid.Mismatch, SpotterSaid.Person, PersonVerdict.Maybe)]
    [TestCase(ModelSaid.Mismatch, SpotterSaid.PersonOrAnimal, PersonVerdict.Maybe)]
    [TestCase(ModelSaid.Mismatch, SpotterSaid.None, PersonVerdict.Maybe)]
    [TestCase(ModelSaid.Mismatch, SpotterSaid.NotLooked, PersonVerdict.Maybe)]
    [TestCase(ModelSaid.CannotTell, SpotterSaid.Person, PersonVerdict.Maybe)]
    [TestCase(ModelSaid.CannotTell, SpotterSaid.PersonOrAnimal, PersonVerdict.Maybe)]
    [TestCase(ModelSaid.CannotTell, SpotterSaid.None, null)]
    [TestCase(ModelSaid.CannotTell, SpotterSaid.NotLooked, null)]
    public void EachPair_HasItsVerdict(ModelSaid model, SpotterSaid finder, PersonVerdict? verdict) =>
        Assert.That(PersonJudge.Judge(finder, model), Is.EqualTo(verdict));

    /// <summary>Whatever comes late, the verdict never goes down.</summary>
    [Test]
    public void LateFinds_OnlyRaise([Values] SpotterSaid late, [Values] ModelSaid model)
    {
        var before = PersonJudge.Judge(SpotterSaid.NotLooked, model);

        var after = PersonJudge.JudgeLate(before, late, model);

        Assert.That(after ?? (PersonVerdict)(-1), Is.GreaterThanOrEqualTo(before ?? (PersonVerdict)(-1)));
    }
}
