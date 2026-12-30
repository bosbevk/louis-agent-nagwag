using Nagwag.Packs.Watch.Reading.Story;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room;

/// <summary>
/// An animal that the reader put among the people: it is no person to the visit, and goes as any animal does.
/// </summary>
public sealed class ListedAnimalTests
{
    private const string Dog = """{"kind":"dog","spot":"left","posture":"standing","does":"looks up"}""";

    private const string Man =
        """
        {"kind":"man","spot":"right","posture":"sitting","does":"types","clothing":"hoodie","colour":"black",
        "hat":"none","shoes":"boots"}
        """;

    /// <summary>
    /// It gets no person's number, and after two looks without it, it is gone. Quiet sensors make that no sooner.
    /// </summary>
    [Test]
    public void ADogAmongThePeople_HasNoNumber_AndGoesAfterTwoLooks([Values] bool isQuiet)
    {
        var visit = new PlayedVisit { IsQuiet = isQuiet };

        var came = visit.See(Read(0, Dog));
        var people = visit.Last.People;
        string[] then = [visit.See(Read(0)), visit.See(Read(0))];

        Assert.Multiple(() =>
        {
            Assert.That(came, Is.EqualTo("The dog is there: on the left, looks up."));
            Assert.That(people, Is.Empty);
            Assert.That(then, Is.EqualTo(new[] { "", "The dog is no longer seen, and wasn't seen leaving." }));
        });
    }

    /// <summary>A man beside a dog is missed and gone as he would be without it.</summary>
    [Test]
    public void TheManBesideIt_IsStillMissed()
    {
        var visit = new PlayedVisit();
        visit.See(Read(1, Man, Dog));

        string[] then = [visit.See(Read(0, Dog)), visit.See(Read(0, Dog))];

        Assert.That(then, Is.EqualTo(new[] { "", "Man 1 is no longer seen, and wasn't seen leaving." }));
    }

    /// <summary>
    /// A model that counts one person more than it lists may have seen one it didn't list, so nobody is gone by that,
    /// whatever else is on the list.
    /// </summary>
    [Test]
    public void WhileMorePeopleAreCountedThanListed_NobodyIsGone()
    {
        var visit = new PlayedVisit();
        visit.See(Read(1, Man));

        string[] then = [visit.See(Read(1, Dog)), visit.See(Read(1, Dog))];

        Assert.That(then, Has.None.Contains("no longer seen"));
    }

    private static StoryReading Read(int people, params string[] persons) => StoryForm.Read(
        $$"""
          {"people":{{people}},"writing_to_you":false,"persons":[{{string.Join(',', persons)}}],"others":[],
          "changed":"","cannot_see":""}
          """, StoryLimits.Default, scale: null);
}
