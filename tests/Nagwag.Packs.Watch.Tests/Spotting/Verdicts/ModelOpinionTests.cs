using Nagwag.Packs.Watch.Reading.Doing.Parsing;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Parsing;
using Nagwag.Packs.Watch.Spotting.Verdicts;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following;
using Nagwag.Packs.Watch.Tests.Reading.Doing;

namespace Nagwag.Packs.Watch.Tests.Spotting.Verdicts;

/// <summary>What a model's answer comes to once its count is held against the rest it said.</summary>
public sealed class ModelOpinionTests
{
    /// <summary>The count decides. What stands against it makes a mismatch, and a label alone never does.</summary>
    [TestCase("""{"now":"sits","people":1}""", ModelSaid.Person)]
    [TestCase("""{"now":"sits","people":0}""", ModelSaid.Nobody)]
    [TestCase("""{"now":"sits","people":null,"seen":"clear"}""", ModelSaid.CannotTell)]
    [TestCase("""{"now":"sits"}""", ModelSaid.CannotTell)]
    [TestCase("""{"now":"sits","closeups":["person"],"people":0}""", ModelSaid.Mismatch)]
    [TestCase("""{"now":"sits","closeups":["animal"],"people":1}""", ModelSaid.Person)]
    [TestCase("""{"now":"sits","closeups":["thing"],"people":1}""", ModelSaid.Person)]
    [TestCase("""{"now":"sits","closeups":["animal"],"people":0}""", ModelSaid.Nobody)]
    [TestCase("""{"now":"sits","somebody":"yes","people":0}""", ModelSaid.Mismatch)]
    [TestCase("""{"now":"sits","somebody":"no","people":1}""", ModelSaid.Mismatch)]
    [TestCase("""{"now":"sits","somebody":"cannot_tell","people":2}""", ModelSaid.Mismatch)]
    [TestCase("""{"now":"sits","somebody":"yes","people":2}""", ModelSaid.Person)]
    [TestCase("""{"now":"sits","somebody":"no","people":0}""", ModelSaid.Nobody)]
    [TestCase("""{"now":"sits","somebody":"cannot_tell","people":0}""", ModelSaid.CannotTell)]
    public void OfAPacket_TheCountIsHeldAgainstTheRest(string said, ModelSaid expected)
    {
        var answer = new DoingParser(Questions.About(6).Photos, Questions.Room).Read(said);

        Assert.That(ModelOpinion.Of(answer).Said, Is.EqualTo(expected));
    }

    /// <summary>In a look a listed person counts too, so one beside a count of nobody is a mismatch.</summary>
    [Test]
    public void OfALook_AListedPersonBesideNobody_IsAMismatch()
    {
        var answer = new StoryParser(StoryLimits.Default, scale: null)
            .Read(FollowRig.AMan().Replace("\"people\":1", "\"people\":0"));

        var opinion = ModelOpinion.Of(answer);

        Assert.That((opinion.Said, opinion.People), Is.EqualTo((ModelSaid.Mismatch, 1)));
    }

    /// <summary>No answer says nothing of who is there.</summary>
    [Test]
    public void NoAnswer_IsNeverNobody() =>
        Assert.That(ModelOpinion.NoAnswer.Said, Is.EqualTo(ModelSaid.CannotTell));
}
